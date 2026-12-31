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
    val soliSpiritFile: String,
    val continent: String // AS, EU, NA, SA, AF, OC
)

val CONTINENT_CODES = listOf("ALL", "AS", "EU", "NA", "SA", "AF", "OC")

val SUPPORTED_COUNTRIES = listOf(
    // Asia (9)
    CountryInfo("VN", "Việt Nam", "Vietnam", "\uD83C\uDDFB\uD83C\uDDF3", "Hanoi / HCMC", "Vietnam.txt", "AS"),
    CountryInfo("JP", "Nhật Bản", "Japan", "\uD83C\uDDEF\uD83C\uDDF5", "Tokyo", "Japan.txt", "AS"),
    CountryInfo("SG", "Singapore", "Singapore", "\uD83C\uDDF8\uD83C\uDDEC", "Singapore", "Singapore.txt", "AS"),
    CountryInfo("HK", "Hồng Kông", "Hong Kong", "\uD83C\uDDED\uD83C\uDDF0", "Hong Kong", "Hong_Kong.txt", "AS"),
    CountryInfo("KR", "Hàn Quốc", "South Korea", "\uD83C\uDDF0\uD83C\uDDF7", "Seoul", "South_Korea.txt", "AS"),
    CountryInfo("TW", "Đài Loan", "Taiwan", "\uD83C\uDDF9\uD83C\uDDFC", "Taipei", "Taiwan.txt", "AS"),
    CountryInfo("IN", "Ấn Độ", "India", "\uD83C\uDDEE\uD83C\uDDF3", "Mumbai", "India.txt", "AS"),
    CountryInfo("TH", "Thái Lan", "Thailand", "\uD83C\uDDF9\uD83C\uDDED", "Bangkok", "Thailand.txt", "AS"),
    CountryInfo("AE", "UAE (Dubai)", "UAE", "\uD83C\uDDE6\uD83C\uDDEA", "Dubai", "United_Arab_Emirates.txt", "AS"),

    // Europe (8)
    CountryInfo("UA", "Ukraine", "Ukraine", "\uD83C\uDDFA\uD83C\uDDE6", "Kyiv", "Ukraine.txt", "EU"),
    CountryInfo("DE", "Đức", "Germany", "\uD83C\uDDE9\uD83C\uDDEA", "Frankfurt", "Germany.txt", "EU"),
    CountryInfo("GB", "Anh Quốc", "United Kingdom", "\uD83C\uDDEC\uD83C\uDDE7", "London", "United_Kingdom.txt", "EU"),
    CountryInfo("NL", "Hà Lan", "Netherlands", "\uD83C\uDDF3\uD83C\uDDF1", "Amsterdam", "The_Netherlands.txt", "EU"),
    CountryInfo("FR", "Pháp", "France", "\uD83C\uDDEB\uD83C\uDDF7", "Paris", "France.txt", "EU"),
    CountryInfo("CH", "Thụy Sĩ", "Switzerland", "\uD83C\uDDE8\uD83C\uDDED", "Zurich", "Switzerland.txt", "EU"),
    CountryInfo("TR", "Thổ Nhĩ Kỳ", "Turkey", "\uD83C\uDDF9\uD83C\uDDF7", "Istanbul", "T%C3%BCrkiye.txt", "EU"),
    CountryInfo("PL", "Ba Lan", "Poland", "\uD83C\uDDF5\uD83C\uDDF1", "Warsaw", "Poland.txt", "EU"),

    // North America (3)
    CountryInfo("US", "Hoa Kỳ", "United States", "\uD83C\uDDFA\uD83C\uDDF8", "New York / LA", "United_States.txt", "NA"),
    CountryInfo("CA", "Canada", "Canada", "\uD83C\uDDE8\uD83C\uDDE6", "Toronto", "Canada.txt", "NA"),
    CountryInfo("MX", "Mexico", "Mexico", "\uD83C\uDDF2\uD83C\uDDFD", "Mexico City", "Mexico.txt", "NA"),

    // South America (3)
    CountryInfo("BR", "Brazil", "Brazil", "\uD83C\uDDE7\uD83C\uDDF7", "São Paulo", "Brazil.txt", "SA"),
    CountryInfo("AR", "Argentina", "Argentina", "\uD83C\uDDE6\uD83C\uDDF7", "Buenos Aires", "Argentina.txt", "SA"),
    CountryInfo("CO", "Colombia", "Colombia", "\uD83C\uDDE8\uD83C\uDDF4", "Bogotá", "Colombia.txt", "SA"),

    // Africa (3)
    CountryInfo("ZA", "Nam Phi", "South Africa", "\uD83C\uDDFF\uD83C\uDDE6", "Johannesburg", "South_Africa.txt", "AF"),
    CountryInfo("EG", "Ai Cập", "Egypt", "\uD83C\uDDEA\uD83C\uDDEC", "Cairo", "Egypt.txt", "AF"),
    CountryInfo("NG", "Nigeria", "Nigeria", "\uD83C\uDDF3\uD83C\uDDEC", "Lagos", "Nigeria.txt", "AF"),

    // Oceania & Pacific (3)
    CountryInfo("AU", "Úc", "Australia", "\uD83C\uDDE6\uD83C\uDDFA", "Sydney", "Australia.txt", "OC"),
    CountryInfo("NZ", "New Zealand", "New Zealand", "\uD83C\uDDF3\uD83C\uDDFF", "Auckland", "New_Zealand.txt", "OC"),
    CountryInfo("ID", "Indonesia", "Indonesia", "\uD83C\uDDEE\uD83C\uDDE9", "Jakarta / Bali", "Indonesia.txt", "OC")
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
