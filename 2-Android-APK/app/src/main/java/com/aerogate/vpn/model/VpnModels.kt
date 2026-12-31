package com.aerogate.vpn.model

import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import org.json.JSONObject

data class CountryInfo(
    val code: String,
    val nameVi: String,
    val nameEn: String,
    val flag: String,
    val cityHint: String,
    val soliSpiritFile: String
)

val SUPPORTED_COUNTRIES = listOf(
    CountryInfo("UA", "Ukraine", "Ukraine", "\uD83C\uDDFA\uD83C\uDDE6", "Kyiv", "Ukraine.txt"),
    CountryInfo("JP", "Nhật Bản", "Japan", "\uD83C\uDDEF\uD83C\uDDF5", "Tokyo", "Japan.txt"),
    CountryInfo("US", "Hoa Kỳ", "United States", "\uD83C\uDDFA\uD83C\uDDF8", "New York / LA", "United_States.txt"),
    CountryInfo("BR", "Brazil", "Brazil", "\uD83C\uDDE7\uD83C\uDDF7", "São Paulo", "Brazil.txt"),
    CountryInfo("HK", "Hồng Kông", "Hong Kong", "\uD83C\uDDED\uD83C\uDDF0", "Hong Kong", "Hong_Kong.txt"),
    CountryInfo("KR", "Hàn Quốc", "South Korea", "\uD83C\uDDF0\uD83C\uDDF7", "Seoul", "South_Korea.txt"),
    CountryInfo("SG", "Singapore", "Singapore", "\uD83C\uDDF8\uD83C\uDDEC", "Singapore", "Singapore.txt")
)

val COUNTRY_MAP: Map<String, CountryInfo> = SUPPORTED_COUNTRIES.associateBy { it.code }

enum class VpnProtocol(val displayName: String) {
    VLESS("VLESS"),
    TROJAN("TROJAN"),
    VMESS("VMESS"),
    SHADOWSOCKS("SS"),
    SOCKS5("SOCKS5"),
    HTTP("HTTP");

    companion object {
        fun fromScheme(scheme: String): VpnProtocol? = when (scheme.lowercase()) {
            "vless" -> VLESS
            "trojan" -> TROJAN
            "vmess" -> VMESS
            "ss", "shadowsocks" -> SHADOWSOCKS
            "socks", "socks5", "socks5h" -> SOCKS5
            "http", "https" -> HTTP
            else -> null
        }
    }
}

data class VpnNode(
    val id: String,
    val country: String,
    val protocol: VpnProtocol,
    val host: String,
    val port: Int,
    val rawUri: String,
    val label: String = "",
    val latencyMs: Int = 9999,
    val source: String = "github",
    val isCustom: Boolean = false,
    val verified: Boolean = false,
    val steamOk: Boolean = false
) {
    fun toJson(): JSONObject = JSONObject().apply {
        put("id", id)
        put("country", country)
        put("protocol", protocol.name)
        put("host", host)
        put("port", port)
        put("rawUri", rawUri)
        put("label", label)
        put("latencyMs", latencyMs)
        put("source", source)
        put("isCustom", isCustom)
        put("verified", verified)
        put("steamOk", steamOk)
    }

    companion object {
        fun fromJson(obj: JSONObject, forceCustom: Boolean = false): VpnNode? {
            val country = obj.optString("country", "").trim().uppercase()
            if (country !in COUNTRY_MAP) return null
            val rawUri = obj.optString("rawUri", "").trim()
            if (rawUri.isEmpty()) return null
            val host = obj.optString("host", "").trim()
            val port = obj.optInt("port", 0)
            if (host.isEmpty() || port !in 1..65535) return null
            val proto = runCatching { VpnProtocol.valueOf(obj.optString("protocol", "VLESS")) }
                .getOrNull() ?: VpnProtocol.fromScheme(rawUri.substringBefore("://")) ?: return null
            val isCustom = forceCustom || obj.optBoolean("isCustom", false)
            val id = obj.optString("id", "").ifEmpty {
                "${if (isCustom) "custom-" else ""}${country.lowercase()}-${proto.name.lowercase()}-${host.lowercase()}:$port-${rawUri.hashCode()}"
            }
            return VpnNode(
                id = id,
                country = country,
                protocol = proto,
                host = host,
                port = port,
                rawUri = rawUri,
                label = obj.optString("label", "").ifEmpty { "$country ${proto.displayName}" },
                latencyMs = obj.optInt("latencyMs", 9999),
                source = obj.optString("source", if (isCustom) "custom" else "github"),
                isCustom = isCustom,
                verified = obj.optBoolean("verified", false),
                steamOk = obj.optBoolean("steamOk", false)
            )
        }
    }
}

data class IpCheckResult(
    val ip: String,
    val country: String,
    val countryCode: String,
    val city: String,
    val isp: String,
    val latencyMs: Long
)

enum class VpnStatus {
    DISCONNECTED,
    CONNECTING,
    CONNECTED,
    ERROR
}

data class VpnRuntimeSnapshot(
    val status: VpnStatus = VpnStatus.DISCONNECTED,
    val activeNode: VpnNode? = null,
    val localSocksPort: Int = 0,
    val txBytes: Long = 0L,
    val rxBytes: Long = 0L,
    val connectedSinceMs: Long = 0L,
    val errorMessage: String? = null
)

object VpnRuntimeStore {
    private val _state = MutableStateFlow(VpnRuntimeSnapshot())
    val state: StateFlow<VpnRuntimeSnapshot> = _state.asStateFlow()

    fun update(transform: (VpnRuntimeSnapshot) -> VpnRuntimeSnapshot) {
        _state.value = transform(_state.value)
    }
}
