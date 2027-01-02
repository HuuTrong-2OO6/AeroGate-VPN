package com.aerogate.vpn.data

import android.content.Context
import android.util.Base64
import com.aerogate.vpn.i18n.AppStrings
import com.aerogate.vpn.model.COUNTRY_MAP
import com.aerogate.vpn.model.IpCheckResult
import com.aerogate.vpn.model.SUPPORTED_COUNTRIES
import com.aerogate.vpn.model.VpnNode
import com.aerogate.vpn.model.VpnProtocol
import com.aerogate.vpn.xray.XrayConfigBuilder
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.async
import kotlinx.coroutines.awaitAll
import kotlinx.coroutines.cancel
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.launch
import kotlinx.coroutines.sync.Semaphore
import kotlinx.coroutines.sync.withPermit
import kotlinx.coroutines.withContext
import libv2ray.CoreCallbackHandler
import libv2ray.Libv2ray
import org.json.JSONArray
import org.json.JSONObject
import java.io.BufferedReader
import java.io.InputStreamReader
import java.net.HttpURLConnection
import java.net.InetSocketAddress
import java.net.Proxy
import java.net.ServerSocket
import java.net.Socket
import java.net.URL
import java.nio.charset.StandardCharsets
import java.util.concurrent.ConcurrentHashMap
import kotlin.math.max

data class CountryPingSummary(
    val countryCode: String,
    val bestPingMs: Int?,
    val aliveCount: Int,
    val totalCount: Int
)

class XrayRepository(private val context: Context) {

    private val prefs = context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
    private val rawPoolCache = ConcurrentHashMap<String, CachedRawPool>()
    private val pingedPoolCache = ConcurrentHashMap<String, CachedPingPool>()

    @Volatile
    private var f0rc3RunLinesCache: Pair<Long, List<String>>? = null
    private var barryFarLinesCache: Pair<Long, List<String>>? = null

    @Volatile
    private var xrayEnvInitialized = false

    private data class CachedRawPool(val fetchedAtMs: Long, val nodes: List<VpnNode>)
    private data class CachedPingPool(val measuredAtMs: Long, val nodes: List<VpnNode>)

    fun ensureXrayEnv() {
        if (!xrayEnvInitialized) {
            runCatching { Libv2ray.initCoreEnv(context.filesDir.absolutePath, "") }
            xrayEnvInitialized = true
        }
    }

    fun getXrayVersion(): String = runCatching {
        Libv2ray.checkVersionX().ifBlank { "26.12.31" }
    }.getOrDefault("26.12.31")

    // -------------------- Custom Configs & Persistence --------------------

    fun getCustomNodes(): List<VpnNode> {
        val raw = prefs.getString(KEY_CUSTOM_NODES, null) ?: return emptyList()
        return runCatching {
            val arr = JSONArray(raw)
            buildList {
                for (i in 0 until arr.length()) {
                    VpnNode.fromJson(arr.getJSONObject(i), forceCustom = true)?.let { add(it) }
                }
            }
        }.getOrDefault(emptyList())
    }

    private fun saveCustomNodes(nodes: List<VpnNode>) {
        val arr = JSONArray()
        nodes.forEach { arr.put(it.toJson()) }
        prefs.edit().putString(KEY_CUSTOM_NODES, arr.toString()).apply()
        pingedPoolCache.clear()
    }

    suspend fun addCustomInput(rawInput: String, countryCode: String): Pair<Int, String> = withContext(Dispatchers.IO) {
        val strings = AppStrings.forContext(context)
        val trimmed = rawInput.trim()
        if (trimmed.isEmpty()) return@withContext 0 to strings.emptyUriError

        val linesToParse = if (trimmed.startsWith("http://", true) || trimmed.startsWith("https://", true)) {
            val singleLine = !trimmed.contains("\n")
            val isProxyHttp = singleLine && trimmed.contains("@") && !trimmed.contains(".txt") && !trimmed.contains("sub")
            if (isProxyHttp) {
                listOf(trimmed)
            } else {
                val downloaded = fetchTextUrl(trimmed, 9000)
                    ?: return@withContext 0 to strings.subDownloadError
                decodeSubscriptionLines(downloaded)
            }
        } else {
            decodeSubscriptionLines(trimmed)
        }

        val parsed = linesToParse.mapNotNull { line ->
            val node = XrayConfigBuilder.parseShareUri(line, countryCode, source = "custom", isCustom = true)
            if (node != null && XrayConfigBuilder.buildXrayConfigJson(node, 0) != null) node else null
        }.take(60)

        if (parsed.isEmpty()) {
            return@withContext 0 to strings.invalidUriError
        }

        val existing = getCustomNodes().toMutableList()
        val existingKeys = existing.map { "${it.country}|${it.rawUri}" }.toMutableSet()
        var added = 0
        for (n in parsed) {
            val k = "${n.country}|${n.rawUri}"
            if (existingKeys.add(k)) {
                existing.add(0, n)
                added++
            }
        }
        saveCustomNodes(existing)
        val cName = strings.countryNames[countryCode] ?: COUNTRY_MAP[countryCode]?.nameEn ?: countryCode
        added to strings.addedConfigsToast(added, cName)
    }

    fun deleteCustomNode(nodeId: String) {
        val updated = getCustomNodes().filterNot { it.id == nodeId }
        saveCustomNodes(updated)
    }

    fun exportCustomNodesJson(): String {
        val root = JSONObject().apply {
            put("version", 2)
            put("app", "AeroGateVPN")
            val arr = JSONArray()
            getCustomNodes().forEach { arr.put(it.toJson()) }
            put("customNodes", arr)
        }
        return root.toString(2)
    }

    fun importCustomNodesJson(rawJson: String): Pair<Int, String> {
        val strings = AppStrings.forContext(context)
        return try {
            val trimmed = rawJson.trim()
            val arr = if (trimmed.startsWith("[")) {
                JSONArray(trimmed)
            } else {
                val obj = JSONObject(trimmed)
                obj.optJSONArray("customNodes") ?: obj.optJSONArray("servers") ?: JSONArray()
            }
            val existing = getCustomNodes().toMutableList()
            val existingKeys = existing.map { "${it.country}|${it.rawUri}" }.toMutableSet()
            var added = 0
            for (i in 0 until arr.length()) {
                val item = arr.optJSONObject(i) ?: continue
                val node = VpnNode.fromJson(item, forceCustom = true) ?: continue
                if (XrayConfigBuilder.buildXrayConfigJson(node, 0) == null) continue
                val key = "${node.country}|${node.rawUri}"
                if (existingKeys.add(key)) {
                    existing.add(0, node)
                    added++
                }
            }
            saveCustomNodes(existing)
            added to strings.importedConfigsToast(added)
        } catch (e: Exception) {
            0 to "${strings.invalidJsonError}: ${e.message}"
        }
    }

    // -------------------- Live GitHub V2Ray / Xray Feeds --------------------

    private suspend fun getRawNodesForCountry(countryCode: String, forceRefresh: Boolean = false): List<VpnNode> =
        withContext(Dispatchers.IO) {
            val now = System.currentTimeMillis()
            val customForCountry = getCustomNodes().filter { it.country == countryCode }
            val cached = rawPoolCache[countryCode]
            if (!forceRefresh && cached != null && (now - cached.fetchedAtMs) < RAW_CACHE_TTL_MS && cached.nodes.isNotEmpty()) {
                return@withContext dedupeAndPrioritize(customForCountry + cached.nodes)
            }

            val country = COUNTRY_MAP[countryCode] ?: return@withContext customForCountry
            val fetched = mutableListOf<VpnNode>()
            val radikalFile = if (country.soliSpiritFile == "T%C3%BCrkiye.txt") "Turkey.txt" else country.soliSpiritFile
            val keywords = countryMatchKeywords(countryCode)

            // 1. Always include F0rc3Run curated country-matched nodes first (high real-geo accuracy)
            for (line in getF0rc3RunLines()) {
                val hashPart = line.substringAfter("#", "")
                if (hashPart.isEmpty()) continue
                val decodedHash = runCatching { java.net.URLDecoder.decode(hashPart, "UTF-8") }.getOrDefault(hashPart)
                if (keywords.any { decodedHash.contains(it, ignoreCase = true) }) {
                    val node = XrayConfigBuilder.parseShareUri(line, countryCode, source = "F0rc3Run", isCustom = false)
                        ?: continue
                    if (isValidRemoteHost(node.host) && XrayConfigBuilder.buildXrayConfigJson(node, 0) != null) {
                        fetched.add(node)
                    }
                }
            }

            // 2. Primary dual feeds: SoliSpirit + 0xRadikal per-country lists
            val sources = listOf(
                "SoliSpirit" to "$SOLISPIRIT_BASE/${country.soliSpiritFile}",
                "0xRadikal" to "$RADIKAL_BASE/$radikalFile"
            )
            for ((srcName, url) in sources) {
                val txt = fetchTextUrl(url, 7500) ?: continue
                if (txt.isBlank()) continue
                for (line in decodeSubscriptionLines(txt)) {
                    val node = XrayConfigBuilder.parseShareUri(line, countryCode, source = srcName, isCustom = false)
                        ?: continue
                    if (isValidRemoteHost(node.host) && XrayConfigBuilder.buildXrayConfigJson(node, 0) != null) {
                        fetched.add(node)
                    }
                    if (fetched.size >= 280) break
                }
            }

            // 3. Supplement barry-far if distinct /24 subnets are fewer than 12
            val uniqueSubnets = fetched.map { subnet24Key(it.host) }.toSet().size
            if (uniqueSubnets < 12) {
                for (line in getBarryFarLines()) {
                    val hashPart = line.substringAfter("#", "")
                    if (hashPart.isEmpty()) continue
                    val decodedHash = runCatching { java.net.URLDecoder.decode(hashPart, "UTF-8") }.getOrDefault(hashPart)
                    if (keywords.any { decodedHash.contains(it, ignoreCase = true) }) {
                        val node = XrayConfigBuilder.parseShareUri(line, countryCode, source = "BarryFar", isCustom = false)
                            ?: continue
                        if (isValidRemoteHost(node.host) && XrayConfigBuilder.buildXrayConfigJson(node, 0) != null) {
                            fetched.add(node)
                        }
                        if (fetched.size >= 220) break
                    }
                }
            }

            val cleaned = dedupeAndPrioritize(fetched)
            if (cleaned.isNotEmpty()) {
                rawPoolCache[countryCode] = CachedRawPool(now, cleaned)
            }
            dedupeAndPrioritize(customForCountry + cleaned)
        }

    private fun getF0rc3RunLines(): List<String> {
        val now = System.currentTimeMillis()
        val cached = f0rc3RunLinesCache
        if (cached != null && (now - cached.first) < RAW_CACHE_TTL_MS && cached.second.isNotEmpty()) {
            return cached.second
        }
        val text = fetchTextUrl(F0RC3RUN_URL, 7500) ?: return emptyList()
        val lines = decodeSubscriptionLines(text)
        if (lines.isNotEmpty()) {
            f0rc3RunLinesCache = now to lines
        }
        return lines
    }

    private fun getBarryFarLines(): List<String> {
        val now = System.currentTimeMillis()
        val cached = barryFarLinesCache
        if (cached != null && (now - cached.first) < RAW_CACHE_TTL_MS && cached.second.isNotEmpty()) {
            return cached.second
        }
        val text = fetchTextUrl(BARRYFAR_URL, 9000) ?: return emptyList()
        val lines = decodeSubscriptionLines(text)
        if (lines.isNotEmpty()) {
            barryFarLinesCache = now to lines
        }
        return lines
    }

    // -------------------- Stage 1: Near-to-Far TCP Ping Sweep --------------------

    suspend fun measureAllCountriesBestPing(forceRefresh: Boolean = false): Map<String, CountryPingSummary> =
        coroutineScope {
            val fetchSem = Semaphore(10)
            val pingSem = Semaphore(64)
            val deferreds = SUPPORTED_COUNTRIES.map { country ->
                async(Dispatchers.IO) {
                    val pool = fetchSem.withPermit {
                        getRawNodesForCountry(country.code, forceRefresh = forceRefresh)
                    }
                    if (pool.isEmpty()) {
                        return@async country.code to CountryPingSummary(country.code, null, 0, 0)
                    }
                    // Sample 12 diverse candidates per country so 28 countries finish in ~2.5s
                    val sample = selectDiverseSample(pool, maxCount = 12)
                    val measured = sweepTcpLatency(sample, timeoutMs = 950, sem = pingSem)
                    val alive = measured.filter { it.latencyMs < 9000 }.sortedBy { it.latencyMs }
                    if (alive.isNotEmpty()) {
                        val merged = mergePinged(alive, pingedPoolCache[country.code]?.nodes.orEmpty())
                        pingedPoolCache[country.code] = CachedPingPool(System.currentTimeMillis(), merged)
                    }
                    val best = alive.firstOrNull()?.latencyMs
                    country.code to CountryPingSummary(
                        countryCode = country.code,
                        bestPingMs = best,
                        aliveCount = alive.size,
                        totalCount = pool.size
                    )
                }
            }
            deferreds.awaitAll().toMap()
        }

    private suspend fun getPingSortedNodes(countryCode: String, forceSweep: Boolean = false): List<VpnNode> =
        withContext(Dispatchers.IO) {
            val now = System.currentTimeMillis()
            val customNodes = getCustomNodes().filter { it.country == countryCode }
            val cached = pingedPoolCache[countryCode]
            if (!forceSweep && cached != null && (now - cached.measuredAtMs) < PING_CACHE_TTL_MS && cached.nodes.size >= 15) {
                val merged = (customNodes + cached.nodes).distinctBy { it.id }
                return@withContext merged.sortedWith(compareBy<VpnNode> { !it.isCustom }.thenBy { it.latencyMs })
            }

            val rawPool = getRawNodesForCountry(countryCode, forceRefresh = false)
            if (rawPool.isEmpty()) return@withContext emptyList()

            val sample = selectDiverseSample(rawPool, maxCount = 85)
            val sem = Semaphore(55)
            val measured = sweepTcpLatency(sample, timeoutMs = 1150, sem = sem)
            val alive = measured.filter { it.latencyMs < 9000 }
                .sortedWith(compareBy<VpnNode> { !it.isCustom }.thenBy { it.latencyMs })

            val finalList = if (alive.isNotEmpty()) alive else sample.take(18)
            pingedPoolCache[countryCode] = CachedPingPool(now, finalList)
            finalList
        }

    private suspend fun sweepTcpLatency(
        nodes: List<VpnNode>,
        timeoutMs: Int,
        sem: Semaphore
    ): List<VpnNode> = coroutineScope {
        nodes.map { node ->
            async(Dispatchers.IO) {
                sem.withPermit {
                    val rtt = measureTcpConnectMs(node.host, node.port, timeoutMs)
                    node.copy(latencyMs = rtt)
                }
            }
        }.awaitAll()
    }

    private fun measureTcpConnectMs(host: String, port: Int, timeoutMs: Int): Int {
        val start = System.nanoTime()
        return try {
            Socket().use { sock ->
                sock.connect(InetSocketAddress(host, port), timeoutMs)
            }
            max(1, ((System.nanoTime() - start) / 1_000_000L).toInt())
        } catch (_: Exception) {
            9999
        }
    }

    // -------------------- Stage 2: Instant First-Winner Xray-core Verification --------------------

    suspend fun findFastestWorkingNode(
        countryCode: String,
        excludeIds: Set<String> = emptySet(),
        onProgress: (String) -> Unit = {}
    ): VpnNode? = withContext(Dispatchers.IO) {
        ensureXrayEnv()
        val strings = AppStrings.forContext(context)
        val countryName = strings.countryNames[countryCode] ?: COUNTRY_MAP[countryCode]?.nameEn ?: countryCode

        onProgress(strings.scanningNearToFar(countryName))
        var candidates = getPingSortedNodes(countryCode, forceSweep = false)
            .filterNot { it.id in excludeIds }

        if (candidates.isEmpty()) {
            // Re-fetch & re-sweep fresh if excluded all cached ones
            candidates = getPingSortedNodes(countryCode, forceSweep = true)
                .filterNot { it.id in excludeIds }
        }
        if (candidates.isEmpty()) return@withContext null

        val maxTest = prioritizeDiverseSubnets(candidates, maxPerSubnet = 2).take(32)
        val waveSize = 8
        var bestGeoFallback: VpnNode? = null
        var bestAnySteam: VpnNode? = null
        var bestAnyFallback: VpnNode? = null

        for (waveStart in maxTest.indices step waveSize) {
            val wave = maxTest.subList(waveStart, minOf(waveStart + waveSize, maxTest.size))
            val minTcp = wave.minOfOrNull { it.latencyMs }?.takeIf { it < 9000 }
            val hint = if (minTcp != null) " (${minTcp}ms)" else ""
            onProgress(strings.verifyingXraySteam(hint))

            val res = raceWaveForFirstWinner(wave, countryCode)
            if (res.geoSteamWinner != null) {
                return@withContext res.geoSteamWinner
            }
            if (res.geoFallbackWinner != null) {
                val cur = bestGeoFallback
                if (cur == null || res.geoFallbackWinner.latencyMs < cur.latencyMs) {
                    bestGeoFallback = res.geoFallbackWinner
                }
            }
            if (res.anySteamWinner != null) {
                val cur = bestAnySteam
                if (cur == null || res.anySteamWinner.latencyMs < cur.latencyMs) {
                    bestAnySteam = res.anySteamWinner
                }
            }
            if (res.anyFallbackWinner != null) {
                val cur = bestAnyFallback
                if (cur == null || res.anyFallbackWinner.latencyMs < cur.latencyMs) {
                    bestAnyFallback = res.anyFallbackWinner
                }
            }
        }

        bestGeoFallback ?: bestAnySteam ?: bestAnyFallback
    }

    private data class WaveResult(
        val geoSteamWinner: VpnNode?,
        val geoFallbackWinner: VpnNode?,
        val anySteamWinner: VpnNode?,
        val anyFallbackWinner: VpnNode?
    )

    private fun probeExitCountry(node: VpnNode): String? {
        val port = runCatching { ServerSocket(0).use { it.localPort } }.getOrNull() ?: return null
        val cfg = XrayConfigBuilder.buildXrayConfigJson(node, socksPort = port) ?: return null
        val ctrl = Libv2ray.newCoreController(object : CoreCallbackHandler {
            override fun onEmitStatus(p0: Long, p1: String?): Long = 0L
            override fun shutdown(): Long = 0L
            override fun startup(): Long = 0L
        })
        return try {
            ctrl.startLoop(cfg, 0)
            val proxy = Proxy(Proxy.Type.SOCKS, InetSocketAddress("127.0.0.1", port))
            val trace = fetchTextUrl("https://www.cloudflare.com/cdn-cgi/trace", 3600, proxy)
            trace?.let { Regex("loc=([A-Z]{2})").find(it)?.groupValues?.getOrNull(1) }
        } catch (_: Exception) {
            null
        } finally {
            runCatching { if (ctrl.isRunning) ctrl.stopLoop() }
        }
    }

    private suspend fun raceWaveForFirstWinner(wave: List<VpnNode>, expectedCountry: String): WaveResult = coroutineScope {
        val geoSteamDeferred = CompletableDeferred<VpnNode?>()
        var geoFallback: VpnNode? = null
        var anySteam: VpnNode? = null
        var anyFallback: VpnNode? = null
        val lock = Any()

        val scope = CoroutineScope(coroutineContext + SupervisorJob())
        val jobs = wave.map { node ->
            scope.launch(Dispatchers.IO) {
                val cfg = XrayConfigBuilder.buildXrayConfigJson(node, socksPort = 0) ?: return@launch

                // 1. Real Steam HTTPS probe through Xray-core outbound
                val steamDelay = runCatching {
                    Libv2ray.measureOutboundDelay(cfg, STEAM_PROBE_URL, 3600L)
                }.getOrDefault(-1L)

                if (steamDelay > 0L) {
                    val exitLoc = if (node.isCustom) expectedCountry else probeExitCountry(node)
                    val geoMatch = node.isCustom || exitLoc.equals(expectedCountry, ignoreCase = true)
                    val verifiedNode = node.copy(
                        latencyMs = steamDelay.toInt(),
                        verified = true,
                        steamOk = true
                    )
                    if (geoMatch) {
                        if (geoSteamDeferred.complete(verifiedNode)) {
                            scope.cancel()
                        }
                    } else {
                        synchronized(lock) {
                            val prev = anySteam
                            if (prev == null || verifiedNode.latencyMs < prev.latencyMs) {
                                anySteam = verifiedNode
                            }
                        }
                    }
                    return@launch
                }

                // 2. Secondary probe (gstatic 204) in case Steam briefly throttled
                val fallbackDelay = runCatching {
                    Libv2ray.measureOutboundDelay(cfg, FALLBACK_PROBE_URL, 2600L)
                }.getOrDefault(-1L)

                if (fallbackDelay > 0L) {
                    val exitLoc = if (node.isCustom) expectedCountry else probeExitCountry(node)
                    val geoMatch = node.isCustom || exitLoc.equals(expectedCountry, ignoreCase = true)
                    val verifiedNode = node.copy(
                        latencyMs = fallbackDelay.toInt(),
                        verified = true,
                        steamOk = false
                    )
                    synchronized(lock) {
                        if (geoMatch) {
                            val prev = geoFallback
                            if (prev == null || verifiedNode.latencyMs < prev.latencyMs) {
                                geoFallback = verifiedNode
                            }
                        } else {
                            val prev = anyFallback
                            if (prev == null || verifiedNode.latencyMs < prev.latencyMs) {
                                anyFallback = verifiedNode
                            }
                        }
                    }
                }
            }
        }

        scope.launch {
            jobs.forEach { runCatching { it.join() } }
            if (!geoSteamDeferred.isCompleted) {
                geoSteamDeferred.complete(null)
            }
        }

        val geoSteamWinner = geoSteamDeferred.await()
        scope.cancel()
        WaveResult(
            geoSteamWinner = geoSteamWinner,
            geoFallbackWinner = geoFallback,
            anySteamWinner = anySteam,
            anyFallbackWinner = anyFallback
        )
    }

    // -------------------- Live Exit IP Verification --------------------

    suspend fun checkCurrentIp(localSocksPort: Int): IpCheckResult? = withContext(Dispatchers.IO) {
        val proxy = if (localSocksPort > 0) {
            Proxy(Proxy.Type.SOCKS, InetSocketAddress("127.0.0.1", localSocksPort))
        } else {
            Proxy.NO_PROXY
        }

        val start = System.currentTimeMillis()
        // Primary: ipwho.is
        val ipWhoText = fetchTextUrl("https://ipwho.is/", 6500, proxy)
        if (!ipWhoText.isNullOrBlank()) {
            val parsed = runCatching {
                val json = JSONObject(ipWhoText)
                if (json.optBoolean("success", true) && json.optString("ip").isNotEmpty()) {
                    val conn = json.optJSONObject("connection")
                    IpCheckResult(
                        ip = json.optString("ip"),
                        country = json.optString("country", ""),
                        countryCode = json.optString("country_code", ""),
                        city = json.optString("city", ""),
                        isp = conn?.optString("isp", "") ?: json.optString("isp", ""),
                        latencyMs = max(1L, System.currentTimeMillis() - start)
                    )
                } else null
            }.getOrNull()
            if (parsed != null) return@withContext parsed
        }

        // Fallback: api.country.is
        val fallbackStart = System.currentTimeMillis()
        val fallbackText = fetchTextUrl("https://api.country.is/", 5500, proxy)
        if (!fallbackText.isNullOrBlank()) {
            return@withContext runCatching {
                val json = JSONObject(fallbackText)
                val ip = json.optString("ip")
                val cc = json.optString("country")
                if (ip.isNotEmpty()) {
                    val strings = AppStrings.forContext(context)
                    IpCheckResult(
                        ip = ip,
                        country = strings.countryNames[cc] ?: COUNTRY_MAP[cc]?.nameEn ?: cc,
                        countryCode = cc,
                        city = "",
                        isp = "Xray Tunnel",
                        latencyMs = max(1L, System.currentTimeMillis() - fallbackStart)
                    )
                } else null
            }.getOrNull()
        }
        null
    }

    // -------------------- Helpers --------------------

    private fun dedupeAndPrioritize(nodes: List<VpnNode>): List<VpnNode> {
        val seen = HashSet<String>()
        val unique = mutableListOf<VpnNode>()
        for (n in nodes) {
            val key = "${n.protocol.name}:${n.host.lowercase()}:${n.port}"
            if (n.isCustom || seen.add(key)) {
                unique.add(n)
            }
        }
        return unique.sortedWith(
            compareBy<VpnNode> { !it.isCustom }
                .thenBy { protocolRank(it.protocol) }
                .thenBy { it.latencyMs }
        )
    }

    private fun subnet24Key(host: String): String {
        val m = Regex("^(\\d+\\.\\d+\\.\\d+)\\.\\d+$").find(host)
        return m?.groupValues?.getOrNull(1) ?: host.lowercase()
    }

    private fun prioritizeDiverseSubnets(nodes: List<VpnNode>, maxPerSubnet: Int = 2): List<VpnNode> {
        val primary = mutableListOf<VpnNode>()
        val overflow = mutableListOf<VpnNode>()
        val counts = HashMap<String, Int>()
        for (n in nodes) {
            if (n.isCustom) {
                primary.add(n)
                continue
            }
            val key = subnet24Key(n.host)
            val cur = counts[key] ?: 0
            if (cur < maxPerSubnet) {
                counts[key] = cur + 1
                primary.add(n)
            } else {
                overflow.add(n)
            }
        }
        return primary + overflow
    }

    private fun selectDiverseSample(pool: List<VpnNode>, maxCount: Int): List<VpnNode> {
        val ordered = prioritizeDiverseSubnets(pool, maxPerSubnet = 2)
        if (ordered.size <= maxCount) return ordered
        val customs = ordered.filter { it.isCustom }
        val nonCustom = ordered.filterNot { it.isCustom }
        val byProto = nonCustom.groupBy { it.protocol }
        val result = mutableListOf<VpnNode>()
        result.addAll(customs)

        val order = listOf(VpnProtocol.VLESS, VpnProtocol.TROJAN, VpnProtocol.SHADOWSOCKS, VpnProtocol.VMESS, VpnProtocol.SOCKS5, VpnProtocol.HTTP)
        var idx = 0
        while (result.size < maxCount) {
            var addedAny = false
            for (p in order) {
                val list = byProto[p] ?: continue
                if (idx < list.size) {
                    result.add(list[idx])
                    addedAny = true
                    if (result.size >= maxCount) break
                }
            }
            if (!addedAny) break
            idx++
        }
        return result.distinctBy { it.id }
    }

    private fun mergePinged(fresh: List<VpnNode>, previous: List<VpnNode>): List<VpnNode> {
        val map = LinkedHashMap<String, VpnNode>()
        fresh.forEach { map[it.id] = it }
        previous.forEach { if (it.id !in map) map[it.id] = it }
        return map.values.sortedWith(compareBy<VpnNode> { !it.isCustom }.thenBy { it.latencyMs }).take(80)
    }

    private fun protocolRank(p: VpnProtocol): Int = when (p) {
        VpnProtocol.VLESS -> 0
        VpnProtocol.TROJAN -> 1
        VpnProtocol.SHADOWSOCKS -> 2
        VpnProtocol.VMESS -> 3
        VpnProtocol.SOCKS5 -> 4
        VpnProtocol.HTTP -> 5
    }

    private fun isValidRemoteHost(host: String): Boolean {
        val h = host.lowercase()
        if (h.isBlank() || h == "localhost" || h == "127.0.0.1" || h == "0.0.0.0" || h == "::1") return false
        if (h.startsWith("192.168.") || h.startsWith("10.")) return false
        return true
    }

    private fun decodeSubscriptionLines(rawText: String): List<String> {
        val trimmed = rawText.trim()
        val hasDirectScheme = trimmed.contains("vless://") ||
            trimmed.contains("trojan://") ||
            trimmed.contains("vmess://") ||
            trimmed.contains("ss://") ||
            trimmed.contains("socks5://") ||
            trimmed.contains("http://")
        val content = if (hasDirectScheme) {
            trimmed
        } else {
            runCatching {
                val cleaned = trimmed.replace("-", "+").replace("_", "/").replace("\n", "").replace("\r", "")
                val padded = when (cleaned.length % 4) {
                    2 -> "$cleaned=="
                    3 -> "$cleaned="
                    else -> cleaned
                }
                String(Base64.decode(padded, Base64.DEFAULT), StandardCharsets.UTF_8)
            }.getOrDefault(trimmed)
        }
        return content.lineSequence()
            .map { it.trim() }
            .filter { it.isNotEmpty() && !it.startsWith("#") }
            .toList()
    }

    private fun fetchTextUrl(urlStr: String, timeoutMs: Int, proxy: Proxy = Proxy.NO_PROXY): String? {
        return try {
            val conn = (URL(urlStr).openConnection(proxy) as HttpURLConnection).apply {
                requestMethod = "GET"
                connectTimeout = timeoutMs
                readTimeout = timeoutMs
                instanceFollowRedirects = true
                setRequestProperty("User-Agent", "AeroGateVPN/1.0 (Android; Xray-core)")
                setRequestProperty("Accept", "*/*")
            }
            val code = conn.responseCode
            if (code in 200..299) {
                BufferedReader(InputStreamReader(conn.inputStream, StandardCharsets.UTF_8)).use { it.readText() }
            } else {
                null
            }
        } catch (_: Exception) {
            null
        }
    }

    private fun countryMatchKeywords(code: String): List<String> = when (code) {
        "VN" -> listOf("\uD83C\uDDFB\uD83C\uDDF3", "Vietnam", "Viet Nam", "Hanoi", "Saigon", "Ho Chi Minh", "-VN", "_VN", " VN")
        "JP" -> listOf("\uD83C\uDDEF\uD83C\uDDF5", "Japan", "Tokyo", "Osaka", "-JP", "_JP", " JP")
        "SG" -> listOf("\uD83C\uDDF8\uD83C\uDDEC", "Singapore", "-SG", "_SG", " SG")
        "HK" -> listOf("\uD83C\uDDED\uD83C\uDDF0", "Hong Kong", "HongKong", "-HK", "_HK", " HK")
        "KR" -> listOf("\uD83C\uDDF0\uD83C\uDDF7", "Korea", "Seoul", "-KR", "_KR", " KR")
        "TW" -> listOf("\uD83C\uDDF9\uD83C\uDDFC", "Taiwan", "Taipei", "-TW", "_TW", " TW")
        "IN" -> listOf("\uD83C\uDDEE\uD83C\uDDF3", "India", "Mumbai", "Bangalore", "-IN", "_IN", " IN")
        "TH" -> listOf("\uD83C\uDDF9\uD83C\uDDED", "Thailand", "Bangkok", "-TH", "_TH", " TH")
        "AE" -> listOf("\uD83C\uDDE6\uD83C\uDDEA", "UAE", "Dubai", "Emirates", "-AE", "_AE", " AE")
        "UA" -> listOf("\uD83C\uDDFA\uD83C\uDDE6", "Ukraine", "Kyiv", "-UA", "_UA", " UA")
        "DE" -> listOf("\uD83C\uDDE9\uD83C\uDDEA", "Germany", "Frankfurt", "Berlin", "-DE", "_DE", " DE")
        "GB" -> listOf("\uD83C\uDDEC\uD83C\uDDE7", "United Kingdom", "London", "-UK", "-GB", " UK", " GB")
        "NL" -> listOf("\uD83C\uDDF3\uD83C\uDDF1", "Netherlands", "Amsterdam", "-NL", "_NL", " NL")
        "FR" -> listOf("\uD83C\uDDEB\uD83C\uDDF7", "France", "Paris", "-FR", "_FR", " FR")
        "CH" -> listOf("\uD83C\uDDE8\uD83C\uDDED", "Switzerland", "Zurich", "-CH", "_CH", " CH")
        "TR" -> listOf("\uD83C\uDDF9\uD83C\uDDF7", "Turkey", "Türkiye", "Istanbul", "-TR", "_TR", " TR")
        "PL" -> listOf("\uD83C\uDDF5\uD83C\uDDF1", "Poland", "Warsaw", "-PL", "_PL", " PL")
        "US" -> listOf("\uD83C\uDDFA\uD83C\uDDF8", "United States", "USA", "Los Angeles", "New York", "-US", "_US", " US")
        "CA" -> listOf("\uD83C\uDDE8\uD83C\uDDE6", "Canada", "Toronto", "Montreal", "-CA", "_CA", " CA")
        "MX" -> listOf("\uD83C\uDDF2\uD83C\uDDFD", "Mexico", "-MX", "_MX", " MX")
        "BR" -> listOf("\uD83C\uDDE7\uD83C\uDDF7", "Brazil", "Sao Paulo", "São Paulo", "-BR", "_BR", " BR")
        "AR" -> listOf("\uD83C\uDDE6\uD83C\uDDF7", "Argentina", "Buenos Aires", "-AR", "_AR", " AR")
        "CO" -> listOf("\uD83C\uDDE8\uD83C\uDDF4", "Colombia", "Bogota", "-CO", "_CO", " CO")
        "ZA" -> listOf("\uD83C\uDDFF\uD83C\uDDE6", "South Africa", "Johannesburg", "-ZA", "_ZA", " ZA")
        "EG" -> listOf("\uD83C\uDDEA\uD83C\uDDEC", "Egypt", "Cairo", "-EG", "_EG", " EG")
        "NG" -> listOf("\uD83C\uDDF3\uD83C\uDDEC", "Nigeria", "Lagos", "-NG", "_NG", " NG")
        "AU" -> listOf("\uD83C\uDDE6\uD83C\uDDFA", "Australia", "Sydney", "Melbourne", "-AU", "_AU", " AU")
        "NZ" -> listOf("\uD83C\uDDF3\uD83C\uDDFF", "New Zealand", "Auckland", "-NZ", "_NZ", " NZ")
        "ID" -> listOf("\uD83C\uDDEE\uD83C\uDDE9", "Indonesia", "Jakarta", "-ID", "_ID", " ID")
        else -> listOf(code)
    }

    companion object {
        private const val PREFS_NAME = "aerogate_xray_prefs_v2"
        private const val KEY_CUSTOM_NODES = "custom_nodes_json"
        private const val RAW_CACHE_TTL_MS = 10 * 60 * 1000L
        private const val PING_CACHE_TTL_MS = 3 * 60 * 1000L
        private const val SOLISPIRIT_BASE = "https://raw.githubusercontent.com/SoliSpirit/v2ray-configs/main/Countries"
        private const val RADIKAL_BASE = "https://raw.githubusercontent.com/0xRadikal/Free-v2ray-Configs/main/Countries"
        private const val F0RC3RUN_URL = "https://raw.githubusercontent.com/F0rc3Run/F0rc3Run/main/Best-Results/proxies.txt"
        private const val BARRYFAR_URL = "https://raw.githubusercontent.com/barry-far/V2ray-config/main/All_Configs_Sub.txt"
        private const val STEAM_PROBE_URL = "https://store.steampowered.com/favicon.ico"
        private const val FALLBACK_PROBE_URL = "https://www.gstatic.com/generate_204"
    }
}
