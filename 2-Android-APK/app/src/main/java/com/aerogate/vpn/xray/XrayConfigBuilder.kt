package com.aerogate.vpn.xray

import android.util.Base64
import com.aerogate.vpn.model.VpnNode
import com.aerogate.vpn.model.VpnProtocol
import org.json.JSONArray
import org.json.JSONObject
import java.net.URI
import java.net.URLDecoder
import java.nio.charset.StandardCharsets

/**
 * Parses standard VLESS / Trojan / VMess / Shadowsocks / SOCKS5 / HTTP share URIs
 * into VpnNode objects and builds self-contained Xray-core JSON configurations.
 */
object XrayConfigBuilder {

    fun parseShareUri(rawLine: String, countryCode: String, source: String = "github", isCustom: Boolean = false): VpnNode? {
        val trimmed = rawLine.trim().replace("&amp;", "&")
        if (trimmed.isEmpty() || trimmed.startsWith("#")) return null
        val scheme = trimmed.substringBefore("://", "").lowercase()
        val proto = VpnProtocol.fromScheme(scheme) ?: return null

        return try {
            when (proto) {
                VpnProtocol.VLESS, VpnProtocol.TROJAN, VpnProtocol.SOCKS5, VpnProtocol.HTTP -> {
                    val uri = URI(sanitizeUriForJava(trimmed))
                    val host = uri.host?.trim()?.removeSurrounding("[", "]") ?: return null
                    val port = if (uri.port > 0) uri.port else if (proto == VpnProtocol.HTTP && scheme == "http") 80 else 443
                    if (host.isEmpty() || port !in 1..65535) return null
                    val fragment = uri.rawFragment?.let { safeDecode(it) }.orEmpty().trim()
                    val label = fragment.ifEmpty { "$countryCode ${proto.displayName} ($host)" }
                    val id = "${if (isCustom) "custom-" else ""}${countryCode.lowercase()}-${proto.name.lowercase()}-${host.lowercase()}:$port-${trimmed.hashCode()}"
                    VpnNode(id, countryCode, proto, host, port, trimmed, label, 9999, source, isCustom)
                }
                VpnProtocol.VMESS -> {
                    val b64 = trimmed.removePrefix("vmess://").substringBefore("#").trim()
                    val json = JSONObject(decodeBase64Flexible(b64))
                    val host = json.optString("add", "").trim()
                    val port = json.optString("port", "").toIntOrNull() ?: json.optInt("port", -1)
                    val uuid = json.optString("id", "").trim()
                    if (host.isEmpty() || port !in 1..65535 || uuid.isEmpty()) return null
                    val ps = json.optString("ps", "").trim().ifEmpty { "$countryCode VMESS ($host)" }
                    val id = "${if (isCustom) "custom-" else ""}${countryCode.lowercase()}-vmess-${host.lowercase()}:$port-${trimmed.hashCode()}"
                    VpnNode(id, countryCode, VpnProtocol.VMESS, host, port, trimmed, ps, 9999, source, isCustom)
                }
                VpnProtocol.SHADOWSOCKS -> {
                    val parsed = parseShadowsocksParts(trimmed) ?: return null
                    val id = "${if (isCustom) "custom-" else ""}${countryCode.lowercase()}-ss-${parsed.host.lowercase()}:${parsed.port}-${trimmed.hashCode()}"
                    VpnNode(
                        id = id,
                        country = countryCode,
                        protocol = VpnProtocol.SHADOWSOCKS,
                        host = parsed.host,
                        port = parsed.port,
                        rawUri = trimmed,
                        label = parsed.label.ifEmpty { "$countryCode SS (${parsed.host})" },
                        latencyMs = 9999,
                        source = source,
                        isCustom = isCustom
                    )
                }
            }
        } catch (_: Exception) {
            null
        }
    }

    /**
     * Builds a full self-contained Xray-core JSON config for either:
     * - Tunnel mode (socksPort > 0): listens on 127.0.0.1:socksPort with SOCKS5 TCP+UDP + sniffing + QUIC block
     * - Outbound-delay test mode (socksPort == 0): minimal outbound-only config for Libv2ray.measureOutboundDelay()
     */
    fun buildXrayConfigJson(node: VpnNode, socksPort: Int, dnsServer: String = "1.1.1.1"): String? {
        val outbound = buildOutbound(node) ?: return null

        val root = JSONObject()
        root.put("log", JSONObject().put("loglevel", "warning"))

        if (socksPort > 0) {
            val cleanDns = dnsServer.trim().takeIf {
                it.matches(Regex("""^\d{1,3}(\.\d{1,3}){3}$"""))
            } ?: "1.1.1.1"
            val dnsArr = JSONArray().put(cleanDns)
            if (cleanDns != "1.1.1.1") dnsArr.put("1.1.1.1") else dnsArr.put("8.8.8.8")
            root.put("dns", JSONObject().apply {
                put("servers", dnsArr)
                put("queryStrategy", "UseIP")
            })

            val socksInbound = JSONObject().apply {
                put("tag", "socks-in")
                put("listen", "127.0.0.1")
                put("port", socksPort)
                put("protocol", "socks")
                put("settings", JSONObject().apply {
                    put("auth", "noauth")
                    put("udp", true)
                })
                put("sniffing", JSONObject().apply {
                    put("enabled", true)
                    put("destOverride", JSONArray().put("http").put("tls"))
                    put("routeOnly", true)
                })
            }
            root.put("inbounds", JSONArray().put(socksInbound))
        }

        val outbounds = JSONArray()
            .put(outbound)
            .put(JSONObject().put("tag", "direct").put("protocol", "freedom"))
            .put(JSONObject().put("tag", "block").put("protocol", "blackhole"))
        root.put("outbounds", outbounds)

        if (socksPort > 0) {
            val rules = JSONArray()
                // Block QUIC UDP/443 cleanly so Chrome & apps use reliable TCP HTTP/2 over VLESS/Trojan/SS
                .put(JSONObject().apply {
                    put("type", "field")
                    put("network", "udp")
                    put("port", "443")
                    put("outboundTag", "block")
                })
                .put(JSONObject().apply {
                    put("type", "field")
                    put("ip", JSONArray().put("127.0.0.0/8").put("::1/128"))
                    put("outboundTag", "direct")
                })
            root.put("routing", JSONObject().apply {
                put("domainStrategy", "AsIs")
                put("rules", rules)
            })
        }

        return root.toString()
    }

    private fun buildOutbound(node: VpnNode): JSONObject? {
        return try {
            when (node.protocol) {
                VpnProtocol.VLESS -> buildVlessOutbound(node.rawUri)
                VpnProtocol.TROJAN -> buildTrojanOutbound(node.rawUri)
                VpnProtocol.VMESS -> buildVmessOutbound(node.rawUri)
                VpnProtocol.SHADOWSOCKS -> buildShadowsocksOutbound(node.rawUri)
                VpnProtocol.SOCKS5 -> buildSocksOutbound(node.rawUri)
                VpnProtocol.HTTP -> buildHttpOutbound(node.rawUri)
            }
        } catch (_: Exception) {
            null
        }
    }

    private fun buildVlessOutbound(rawUri: String): JSONObject? {
        val uri = URI(sanitizeUriForJava(rawUri))
        val uuid = uri.rawUserInfo?.let { safeDecode(it) }?.trim() ?: return null
        val host = uri.host?.trim()?.removeSurrounding("[", "]") ?: return null
        val port = if (uri.port > 0) uri.port else 443
        if (uuid.isEmpty() || host.isEmpty()) return null
        val q = parseQuery(uri.rawQuery)

        val settings = JSONObject().apply {
            put("address", host)
            put("port", port)
            put("id", uuid)
            put("encryption", q["encryption"]?.ifEmpty { "none" } ?: "none")
            val flow = q["flow"].orEmpty()
            if (flow.isNotEmpty()) put("flow", flow)
        }
        val stream = buildStreamSettings(
            network = q["type"] ?: "tcp",
            security = q["security"] ?: "none",
            sni = q["sni"] ?: q["peer"] ?: q["host"] ?: host,
            fp = q["fp"] ?: "chrome",
            alpn = q["alpn"],
            pbk = q["pbk"],
            sid = q["sid"],
            spx = q["spx"],
            wsHost = q["host"] ?: "",
            path = q["path"] ?: "/",
            serviceName = q["serviceName"] ?: "",
            headerType = q["headerType"] ?: "",
            mode = q["mode"] ?: ""
        ) ?: return null

        return JSONObject().apply {
            put("tag", "proxy")
            put("protocol", "vless")
            put("settings", settings)
            put("streamSettings", stream)
        }
    }

    private fun buildTrojanOutbound(rawUri: String): JSONObject? {
        val uri = URI(sanitizeUriForJava(rawUri))
        val password = uri.rawUserInfo?.let { safeDecode(it) }?.trim() ?: return null
        val host = uri.host?.trim()?.removeSurrounding("[", "]") ?: return null
        val port = if (uri.port > 0) uri.port else 443
        if (password.isEmpty() || host.isEmpty()) return null
        val q = parseQuery(uri.rawQuery)

        val settings = JSONObject().apply {
            put("address", host)
            put("port", port)
            put("password", password)
        }
        val stream = buildStreamSettings(
            network = q["type"] ?: "tcp",
            security = q["security"]?.ifEmpty { "tls" } ?: "tls",
            sni = q["sni"] ?: q["peer"] ?: q["host"] ?: host,
            fp = q["fp"] ?: "chrome",
            alpn = q["alpn"],
            pbk = q["pbk"],
            sid = q["sid"],
            spx = q["spx"],
            wsHost = q["host"] ?: "",
            path = q["path"] ?: "/",
            serviceName = q["serviceName"] ?: "",
            headerType = q["headerType"] ?: "",
            mode = q["mode"] ?: ""
        ) ?: return null

        return JSONObject().apply {
            put("tag", "proxy")
            put("protocol", "trojan")
            put("settings", settings)
            put("streamSettings", stream)
        }
    }

    private fun buildVmessOutbound(rawUri: String): JSONObject? {
        val b64 = rawUri.removePrefix("vmess://").substringBefore("#").trim()
        val json = JSONObject(decodeBase64Flexible(b64))
        val host = json.optString("add", "").trim()
        val port = json.optString("port", "").toIntOrNull() ?: json.optInt("port", -1)
        val uuid = json.optString("id", "").trim()
        if (host.isEmpty() || port !in 1..65535 || uuid.isEmpty()) return null

        val settings = JSONObject().apply {
            put("address", host)
            put("port", port)
            put("id", uuid)
            put("security", json.optString("scy", "auto").ifEmpty { "auto" })
        }
        val tlsRaw = json.optString("tls", "").lowercase()
        val security = if (tlsRaw == "tls" || tlsRaw == "1" || tlsRaw == "true") "tls" else "none"
        val wsHost = json.optString("host", "")
        val sni = json.optString("sni", "").ifEmpty { wsHost.ifEmpty { host } }
        val stream = buildStreamSettings(
            network = json.optString("net", "tcp").ifEmpty { "tcp" },
            security = security,
            sni = sni,
            fp = json.optString("fp", "chrome").ifEmpty { "chrome" },
            alpn = json.optString("alpn", "").ifEmpty { null },
            pbk = null,
            sid = null,
            spx = null,
            wsHost = wsHost,
            path = json.optString("path", "/").ifEmpty { "/" },
            serviceName = json.optString("path", ""),
            headerType = json.optString("type", ""),
            mode = ""
        ) ?: return null

        return JSONObject().apply {
            put("tag", "proxy")
            put("protocol", "vmess")
            put("settings", settings)
            put("streamSettings", stream)
        }
    }

    private fun buildShadowsocksOutbound(rawUri: String): JSONObject? {
        val p = parseShadowsocksParts(rawUri) ?: return null
        val methodLower = p.method.lowercase()
        val allowedMethods = setOf(
            "aes-128-gcm", "aes-256-gcm", "chacha20-ietf-poly1305", "chacha20-poly1305",
            "xchacha20-ietf-poly1305", "2022-blake3-aes-128-gcm", "2022-blake3-aes-256-gcm",
            "2022-blake3-chacha20-poly1305", "none", "plain"
        )
        if (methodLower !in allowedMethods) return null
        if (methodLower.startsWith("2022-blake3-")) {
            val expectedLen = if (methodLower.contains("128")) 16 else 32
            val rawBytes = runCatching { Base64.decode(p.password.trim(), Base64.DEFAULT) }.getOrNull() ?: return null
            if (rawBytes.size != expectedLen) return null
        }

        val settings = JSONObject().apply {
            put("address", p.host)
            put("port", p.port)
            put("method", methodLower)
            put("password", p.password)
        }
        return JSONObject().apply {
            put("tag", "proxy")
            put("protocol", "shadowsocks")
            put("settings", settings)
        }
    }

    private fun buildSocksOutbound(rawUri: String): JSONObject? {
        val uri = URI(sanitizeUriForJava(rawUri))
        val host = uri.host?.trim()?.removeSurrounding("[", "]") ?: return null
        val port = if (uri.port > 0) uri.port else 1080
        val settings = JSONObject().apply {
            put("address", host)
            put("port", port)
            val ui = uri.rawUserInfo
            if (!ui.isNullOrEmpty()) {
                val u = safeDecode(ui.substringBefore(":"))
                val p = if (ui.contains(":")) safeDecode(ui.substringAfter(":")) else ""
                if (u.isNotEmpty()) {
                    put("user", u)
                    put("pass", p)
                }
            }
        }
        return JSONObject().apply {
            put("tag", "proxy")
            put("protocol", "socks")
            put("settings", settings)
        }
    }

    private fun buildHttpOutbound(rawUri: String): JSONObject? {
        val uri = URI(sanitizeUriForJava(rawUri))
        val host = uri.host?.trim()?.removeSurrounding("[", "]") ?: return null
        val port = if (uri.port > 0) uri.port else if (rawUri.startsWith("https://")) 443 else 8080
        val settings = JSONObject().apply {
            put("address", host)
            put("port", port)
            val ui = uri.rawUserInfo
            if (!ui.isNullOrEmpty()) {
                val u = safeDecode(ui.substringBefore(":"))
                val p = if (ui.contains(":")) safeDecode(ui.substringAfter(":")) else ""
                if (u.isNotEmpty()) {
                    put("user", u)
                    put("pass", p)
                }
            }
        }
        val out = JSONObject().apply {
            put("tag", "proxy")
            put("protocol", "http")
            put("settings", settings)
        }
        if (rawUri.startsWith("https://", ignoreCase = true)) {
            out.put("streamSettings", JSONObject().apply {
                put("security", "tls")
                put("tlsSettings", JSONObject().put("serverName", host))
            })
        }
        return out
    }

    private fun buildStreamSettings(
        network: String,
        security: String,
        sni: String,
        fp: String,
        alpn: String?,
        pbk: String?,
        sid: String?,
        spx: String?,
        wsHost: String,
        path: String,
        serviceName: String,
        headerType: String,
        mode: String
    ): JSONObject? {
        val netNorm = when (network.lowercase()) {
            "ws", "websocket" -> "ws"
            "grpc" -> "grpc"
            "httpupgrade" -> "httpupgrade"
            "xhttp", "splithttp" -> "xhttp"
            "tcp", "raw", "" -> "tcp"
            else -> return null // Skip exotic unsupported transports like kcp/quic
        }
        val secNorm = when (security.lowercase()) {
            "reality" -> "reality"
            "tls", "xtls" -> "tls"
            "none", "" -> "none"
            else -> "none"
        }

        val stream = JSONObject()
        stream.put("network", netNorm)
        stream.put("security", secNorm)

        when (secNorm) {
            "tls" -> {
                val tls = JSONObject().apply {
                    if (sni.isNotEmpty()) put("serverName", sni)
                    if (fp.isNotEmpty()) put("fingerprint", fp)
                    if (!alpn.isNullOrBlank()) {
                        val arr = JSONArray()
                        alpn.split(",").map { it.trim() }.filter { it.isNotEmpty() }.forEach { arr.put(it) }
                        if (arr.length() > 0) put("alpn", arr)
                    }
                }
                stream.put("tlsSettings", tls)
            }
            "reality" -> {
                val publicKey = pbk?.trim().orEmpty()
                if (publicKey.length < 40) return null
                val cleanSid = sid.orEmpty().trim()
                if (cleanSid.isNotEmpty() && (!cleanSid.matches(Regex("^[0-9a-fA-F]+$")) || cleanSid.length > 16)) {
                    return null
                }
                val reality = JSONObject().apply {
                    put("serverName", sni)
                    put("fingerprint", fp.ifEmpty { "chrome" })
                    put("publicKey", publicKey)
                    put("shortId", cleanSid)
                    put("spiderX", spx?.ifEmpty { "/" } ?: "/")
                }
                stream.put("realitySettings", reality)
            }
        }

        when (netNorm) {
            "ws" -> {
                val ws = JSONObject().apply {
                    put("path", path.ifEmpty { "/" })
                    if (wsHost.isNotEmpty()) put("host", wsHost)
                }
                stream.put("wsSettings", ws)
            }
            "grpc" -> {
                stream.put("grpcSettings", JSONObject().apply {
                    put("serviceName", serviceName)
                    put("multiMode", mode.equals("multi", ignoreCase = true))
                })
            }
            "httpupgrade" -> {
                stream.put("httpupgradeSettings", JSONObject().apply {
                    put("path", path.ifEmpty { "/" })
                    if (wsHost.isNotEmpty()) put("host", wsHost)
                })
            }
            "xhttp" -> {
                stream.put("xhttpSettings", JSONObject().apply {
                    put("path", path.ifEmpty { "/" })
                    if (wsHost.isNotEmpty()) put("host", wsHost)
                })
            }
            "tcp" -> {
                if (headerType.equals("http", ignoreCase = true)) {
                    val req = JSONObject().apply {
                        put("path", JSONArray().put(path.ifEmpty { "/" }))
                        if (wsHost.isNotEmpty()) {
                            put("headers", JSONObject().put("Host", JSONArray().put(wsHost)))
                        }
                    }
                    stream.put("tcpSettings", JSONObject().put("header", JSONObject().apply {
                        put("type", "http")
                        put("request", req)
                    }))
                }
            }
        }

        return stream
    }

    private data class SsParts(val method: String, val password: String, val host: String, val port: Int, val label: String)

    private fun parseShadowsocksParts(rawUri: String): SsParts? {
        val noScheme = rawUri.removePrefix("ss://")
        val label = if (noScheme.contains("#")) safeDecode(noScheme.substringAfter("#")).trim() else ""
        val main = noScheme.substringBefore("#").substringBefore("?").trim()
        if (main.contains("@")) {
            val userPart = main.substringBefore("@")
            val hostPort = main.substringAfter("@")
            val decodedUser = if (userPart.contains(":")) safeDecode(userPart) else decodeBase64Flexible(userPart)
            if (!decodedUser.contains(":")) return null
            val method = decodedUser.substringBefore(":").trim()
            val password = decodedUser.substringAfter(":")
            val (host, port) = splitHostPort(hostPort) ?: return null
            return SsParts(method, password, host, port, label)
        } else {
            val decoded = decodeBase64Flexible(main)
            if (!decoded.contains("@")) return null
            val creds = decoded.substringBefore("@")
            val hostPort = decoded.substringAfter("@")
            if (!creds.contains(":")) return null
            val (host, port) = splitHostPort(hostPort) ?: return null
            return SsParts(creds.substringBefore(":").trim(), creds.substringAfter(":"), host, port, label)
        }
    }

    private fun splitHostPort(authority: String): Pair<String, Int>? {
        val s = authority.trim()
        if (s.startsWith("[")) {
            val close = s.indexOf(']')
            if (close < 0) return null
            val host = s.substring(1, close)
            val port = s.substring(close + 1).removePrefix(":").toIntOrNull() ?: return null
            return if (port in 1..65535) host to port else null
        }
        val idx = s.lastIndexOf(':')
        if (idx <= 0) return null
        val host = s.substring(0, idx)
        val port = s.substring(idx + 1).toIntOrNull() ?: return null
        return if (host.isNotEmpty() && port in 1..65535) host to port else null
    }

    private fun parseQuery(rawQuery: String?): Map<String, String> {
        if (rawQuery.isNullOrEmpty()) return emptyMap()
        val map = mutableMapOf<String, String>()
        for (pair in rawQuery.split("&")) {
            val eq = pair.indexOf('=')
            if (eq > 0) {
                val k = safeDecode(pair.substring(0, eq))
                val v = safeDecode(pair.substring(eq + 1))
                map[k] = v
            }
        }
        return map
    }

    private fun sanitizeUriForJava(raw: String): String {
        val hashIdx = raw.indexOf('#')
        val beforeHash = if (hashIdx >= 0) raw.substring(0, hashIdx) else raw
        val afterHash = if (hashIdx >= 0) raw.substring(hashIdx + 1) else null
        val cleanBefore = beforeHash.replace(" ", "%20").replace("|", "%7C").replace("^", "%5E")
        return if (afterHash != null) "$cleanBefore#${afterHash.replace(" ", "%20").replace("|", "%7C")}" else cleanBefore
    }

    private fun safeDecode(s: String): String =
        runCatching { URLDecoder.decode(s, "UTF-8") }.getOrDefault(s)

    private fun decodeBase64Flexible(input: String): String {
        val cleaned = input.trim().replace("-", "+").replace("_", "/").replace("\n", "").replace("\r", "")
        val padded = when (cleaned.length % 4) {
            2 -> "$cleaned=="
            3 -> "$cleaned="
            else -> cleaned
        }
        return String(Base64.decode(padded, Base64.DEFAULT), StandardCharsets.UTF_8)
    }
}
