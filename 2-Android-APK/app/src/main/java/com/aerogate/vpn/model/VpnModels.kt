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
    val continent: String, // AS, EU, NA, SA, AF, OC
    val radikalFile: String = soliSpiritFile,
    val f0rc3File: String = radikalFile
)

val CONTINENT_CODES = listOf("ALL", "AS", "EU", "NA", "SA", "AF", "OC")

val SUPPORTED_COUNTRIES = listOf(
    // Asia (18) — 4-round live verified across 5 auto-updating GitHub repos
    CountryInfo("VN", "Việt Nam", "Vietnam", "🇻🇳", "Hanoi / HCMC", "Vietnam.txt", "AS"),
    CountryInfo("JP", "Nhật Bản", "Japan", "🇯🇵", "Tokyo", "Japan.txt", "AS"),
    CountryInfo("SG", "Singapore", "Singapore", "🇸🇬", "Singapore", "Singapore.txt", "AS"),
    CountryInfo("HK", "Hồng Kông", "Hong Kong", "🇭🇰", "Hong Kong", "Hong_Kong.txt", "AS"),
    CountryInfo("KR", "Hàn Quốc", "South Korea", "🇰🇷", "Seoul", "South_Korea.txt", "AS"),
    CountryInfo("TW", "Đài Loan", "Taiwan", "🇹🇼", "Taipei", "Taiwan.txt", "AS"),
    CountryInfo("IN", "Ấn Độ", "India", "🇮🇳", "Mumbai", "India.txt", "AS"),
    CountryInfo("TH", "Thái Lan", "Thailand", "🇹🇭", "Bangkok", "Thailand.txt", "AS"),
    CountryInfo("AE", "UAE (Dubai)", "UAE", "🇦🇪", "Dubai", "United_Arab_Emirates.txt", "AS"),
    CountryInfo("ID", "Indonesia", "Indonesia", "🇮🇩", "Jakarta", "Indonesia.txt", "AS"),
    CountryInfo("MY", "Malaysia", "Malaysia", "🇲🇾", "Kuala Lumpur", "Malaysia.txt", "AS"),
    CountryInfo("PH", "Philippines", "Philippines", "🇵🇭", "Manila", "Philippines.txt", "AS"),
    CountryInfo("IL", "Israel", "Israel", "🇮🇱", "Tel Aviv", "Israel.txt", "AS"),
    CountryInfo("SA", "Ả Rập Xê Út", "Saudi Arabia", "🇸🇦", "Riyadh", "Saudi_Arabia.txt", "AS"),
    CountryInfo("KZ", "Kazakhstan", "Kazakhstan", "🇰🇿", "Almaty", "Kazakhstan.txt", "AS"),
    CountryInfo("KH", "Campuchia", "Cambodia", "🇰🇭", "Phnom Penh", "Cambodia.txt", "AS"),
    CountryInfo("LK", "Sri Lanka", "Sri Lanka", "🇱🇰", "Colombo", "Sri_Lanka.txt", "AS"),
    CountryInfo("AM", "Armenia", "Armenia", "🇦🇲", "Yerevan", "Armenia.txt", "AS"),

    // Europe (35)
    CountryInfo("UA", "Ukraine", "Ukraine", "🇺🇦", "Kyiv", "Ukraine.txt", "EU"),
    CountryInfo("DE", "Đức", "Germany", "🇩🇪", "Frankfurt", "Germany.txt", "EU"),
    CountryInfo("GB", "Anh Quốc", "United Kingdom", "🇬🇧", "London", "United_Kingdom.txt", "EU"),
    CountryInfo("NL", "Hà Lan", "Netherlands", "🇳🇱", "Amsterdam", "The_Netherlands.txt", "EU", "The_Netherlands.txt", "Netherlands.txt"),
    CountryInfo("FR", "Pháp", "France", "🇫🇷", "Paris", "France.txt", "EU"),
    CountryInfo("CH", "Thụy Sĩ", "Switzerland", "🇨🇭", "Zurich", "Switzerland.txt", "EU"),
    CountryInfo("TR", "Thổ Nhĩ Kỳ", "Turkey", "🇹🇷", "Istanbul", "T%C3%BCrkiye.txt", "EU", "Turkey.txt", "Turkey.txt"),
    CountryInfo("PL", "Ba Lan", "Poland", "🇵🇱", "Warsaw", "Poland.txt", "EU"),
    CountryInfo("IT", "Ý", "Italy", "🇮🇹", "Milan", "Italy.txt", "EU"),
    CountryInfo("ES", "Tây Ban Nha", "Spain", "🇪🇸", "Madrid", "Spain.txt", "EU"),
    CountryInfo("SE", "Thụy Điển", "Sweden", "🇸🇪", "Stockholm", "Sweden.txt", "EU"),
    CountryInfo("NO", "Na Uy", "Norway", "🇳🇴", "Oslo", "Norway.txt", "EU"),
    CountryInfo("FI", "Phần Lan", "Finland", "🇫🇮", "Helsinki", "Finland.txt", "EU"),
    CountryInfo("DK", "Đan Mạch", "Denmark", "🇩🇰", "Copenhagen", "Denmark.txt", "EU"),
    CountryInfo("AT", "Áo", "Austria", "🇦🇹", "Vienna", "Austria.txt", "EU"),
    CountryInfo("BE", "Bỉ", "Belgium", "🇧🇪", "Brussels", "Belgium.txt", "EU"),
    CountryInfo("CZ", "Séc", "Czechia", "🇨🇿", "Prague", "Czechia.txt", "EU"),
    CountryInfo("IE", "Ireland", "Ireland", "🇮🇪", "Dublin", "Ireland.txt", "EU"),
    CountryInfo("PT", "Bồ Đào Nha", "Portugal", "🇵🇹", "Lisbon", "Portugal.txt", "EU"),
    CountryInfo("RO", "Romania", "Romania", "🇷🇴", "Bucharest", "Romania.txt", "EU"),
    CountryInfo("HU", "Hungary", "Hungary", "🇭🇺", "Budapest", "Hungary.txt", "EU"),
    CountryInfo("BG", "Bulgaria", "Bulgaria", "🇧🇬", "Sofia", "Bulgaria.txt", "EU"),
    CountryInfo("GR", "Hy Lạp", "Greece", "🇬🇷", "Athens", "Greece.txt", "EU"),
    CountryInfo("LT", "Litva", "Lithuania", "🇱🇹", "Vilnius", "Lithuania.txt", "EU"),
    CountryInfo("LV", "Latvia", "Latvia", "🇱🇻", "Riga", "Latvia.txt", "EU"),
    CountryInfo("EE", "Estonia", "Estonia", "🇪🇪", "Tallinn", "Estonia.txt", "EU"),
    CountryInfo("HR", "Croatia", "Croatia", "🇭🇷", "Zagreb", "Croatia.txt", "EU"),
    CountryInfo("SK", "Slovakia", "Slovakia", "🇸🇰", "Bratislava", "Slovakia.txt", "EU"),
    CountryInfo("SI", "Slovenia", "Slovenia", "🇸🇮", "Ljubljana", "Slovenia.txt", "EU"),
    CountryInfo("LU", "Luxembourg", "Luxembourg", "🇱🇺", "Luxembourg", "Luxembourg.txt", "EU"),
    CountryInfo("RS", "Serbia", "Serbia", "🇷🇸", "Belgrade", "Serbia.txt", "EU"),
    CountryInfo("MD", "Moldova", "Moldova", "🇲🇩", "Chisinau", "Moldova.txt", "EU"),
    CountryInfo("IS", "Iceland", "Iceland", "🇮🇸", "Reykjavik", "Iceland.txt", "EU"),
    CountryInfo("AL", "Albania", "Albania", "🇦🇱", "Tirana", "Albania.txt", "EU"),
    CountryInfo("RU", "Nga", "Russia", "🇷🇺", "Moscow", "Russia.txt", "EU"),

    // North America (3)
    CountryInfo("US", "Hoa Kỳ", "United States", "🇺🇸", "New York / LA", "United_States.txt", "NA"),
    CountryInfo("CA", "Canada", "Canada", "🇨🇦", "Toronto", "Canada.txt", "NA"),
    CountryInfo("MX", "Mexico", "Mexico", "🇲🇽", "Mexico City", "Mexico.txt", "NA"),

    // South America (5)
    CountryInfo("BR", "Brazil", "Brazil", "🇧🇷", "São Paulo", "Brazil.txt", "SA"),
    CountryInfo("AR", "Argentina", "Argentina", "🇦🇷", "Buenos Aires", "Argentina.txt", "SA"),
    CountryInfo("CO", "Colombia", "Colombia", "🇨🇴", "Bogotá", "Colombia.txt", "SA"),
    CountryInfo("CL", "Chile", "Chile", "🇨🇱", "Santiago", "Chile.txt", "SA"),
    CountryInfo("PE", "Peru", "Peru", "🇵🇪", "Lima", "Peru.txt", "SA"),

    // Africa (3)
    CountryInfo("ZA", "Nam Phi", "South Africa", "🇿🇦", "Johannesburg", "South_Africa.txt", "AF"),
    CountryInfo("EG", "Ai Cập", "Egypt", "🇪🇬", "Cairo", "Egypt.txt", "AF"),
    CountryInfo("NG", "Nigeria", "Nigeria", "🇳🇬", "Lagos", "Nigeria.txt", "AF"),

    // Oceania (2)
    CountryInfo("AU", "Úc", "Australia", "🇦🇺", "Sydney", "Australia.txt", "OC"),
    CountryInfo("NZ", "New Zealand", "New Zealand", "🇳🇿", "Auckland", "New_Zealand.txt", "OC")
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
