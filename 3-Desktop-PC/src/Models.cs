using System;
using System.Collections.Generic;
using System.Linq;

namespace AeroGateDesktop
{
    public sealed class CountryInfo
    {
        public string Code;
        public string NameEn;
        public string NameVi;
        public string CityHint;
        public string SoliSpiritFile;
        public string Continent;

        public CountryInfo(string code, string nameEn, string nameVi, string cityHint, string file, string continent)
        {
            Code = code;
            NameEn = nameEn;
            NameVi = nameVi;
            CityHint = cityHint;
            SoliSpiritFile = file;
            Continent = continent;
        }
    }

    public sealed class DnsPreset
    {
        public string Id;
        public string Name;
        public string Primary;
        public string Secondary;
        public string DescEn;
        public string DescVi;

        public DnsPreset(string id, string name, string primary, string secondary, string descEn, string descVi)
        {
            Id = id;
            Name = name;
            Primary = primary;
            Secondary = secondary;
            DescEn = descEn;
            DescVi = descVi;
        }
    }

    public sealed class VpnNode
    {
        public string Id;
        public string Country;
        public string Protocol; // VLESS, TROJAN, VMESS, SHADOWSOCKS, SOCKS5, HTTP
        public string Host;
        public int Port;
        public string RawUri;
        public string Label;
        public int LatencyMs;
        public string Source;
        public bool IsCustom;
        public bool Verified;
        public bool SteamOk;
        public string ExitCountry;
    }

    public sealed class CountryPingSummary
    {
        public string CountryCode;
        public int BestPingMs; // <= 0 means unknown
        public int AliveCount;
        public int TotalCount;
    }

    public sealed class IpCheckResult
    {
        public string Ip;
        public string Country;
        public string CountryCode;
        public string City;
        public string Isp;
        public long LatencyMs;
        public bool ViaVpn;
    }

    public sealed class AdapterDnsInfo
    {
        public string Name;
        public string Description;
        public string InterfaceType;
        public string[] DnsServers;
        public bool IsDhcpDns;

        public string FormatSummary()
        {
            string dnsStr = (DnsServers != null && DnsServers.Length > 0)
                ? string.Join(", ", DnsServers)
                : "Auto (DHCP)";
            return Name + " (" + dnsStr + ")";
        }
    }

    public sealed class AppSettings
    {
        public string Language = "en";
        public string DnsPrimary = "1.1.1.1";
        public string DnsSecondary = "1.0.0.1";
        public bool AutoSystemProxy = true;
        public bool MinimizeToTray = true;
        public bool TermsAccepted = true;
        public string LastCountry = "JP";
        public string ThemeMode = "dark";         // "dark" | "light" | "auto"
        public string AccentPalette = "ocean";    // "ocean" | "emerald" | "sunset" | "sakura" | "violet" | "frost"
        public string WallpaperPath = "";
        public int WallpaperDimPercent = 58;      // 15..88 overlay opacity for contrast
    }

    public static class Catalog
    {
        public static readonly string[] ContinentCodes = new string[] { "ALL", "AS", "EU", "NA", "SA", "AF", "OC" };

        public static readonly CountryInfo[] Countries = new CountryInfo[]
        {
            // Asia (9)
            new CountryInfo("VN", "Vietnam", "Việt Nam", "Hanoi / HCMC", "Vietnam.txt", "AS"),
            new CountryInfo("JP", "Japan", "Nhật Bản", "Tokyo", "Japan.txt", "AS"),
            new CountryInfo("SG", "Singapore", "Singapore", "Singapore", "Singapore.txt", "AS"),
            new CountryInfo("HK", "Hong Kong", "Hồng Kông", "Hong Kong", "Hong_Kong.txt", "AS"),
            new CountryInfo("KR", "South Korea", "Hàn Quốc", "Seoul", "South_Korea.txt", "AS"),
            new CountryInfo("TW", "Taiwan", "Đài Loan", "Taipei", "Taiwan.txt", "AS"),
            new CountryInfo("IN", "India", "Ấn Độ", "Mumbai", "India.txt", "AS"),
            new CountryInfo("TH", "Thailand", "Thái Lan", "Bangkok", "Thailand.txt", "AS"),
            new CountryInfo("AE", "UAE", "UAE (Dubai)", "Dubai", "United_Arab_Emirates.txt", "AS"),

            // Europe (8)
            new CountryInfo("UA", "Ukraine", "Ukraine", "Kyiv", "Ukraine.txt", "EU"),
            new CountryInfo("DE", "Germany", "Đức", "Frankfurt", "Germany.txt", "EU"),
            new CountryInfo("GB", "United Kingdom", "Anh Quốc", "London", "United_Kingdom.txt", "EU"),
            new CountryInfo("NL", "Netherlands", "Hà Lan", "Amsterdam", "The_Netherlands.txt", "EU"),
            new CountryInfo("FR", "France", "Pháp", "Paris", "France.txt", "EU"),
            new CountryInfo("CH", "Switzerland", "Thụy Sĩ", "Zurich", "Switzerland.txt", "EU"),
            new CountryInfo("TR", "Turkey", "Thổ Nhĩ Kỳ", "Istanbul", "T%C3%BCrkiye.txt", "EU"),
            new CountryInfo("PL", "Poland", "Ba Lan", "Warsaw", "Poland.txt", "EU"),

            // North America (3)
            new CountryInfo("US", "United States", "Hoa Kỳ", "New York / LA", "United_States.txt", "NA"),
            new CountryInfo("CA", "Canada", "Canada", "Toronto", "Canada.txt", "NA"),
            new CountryInfo("MX", "Mexico", "Mexico", "Mexico City", "Mexico.txt", "NA"),

            // South America (3)
            new CountryInfo("BR", "Brazil", "Brazil", "Sao Paulo", "Brazil.txt", "SA"),
            new CountryInfo("AR", "Argentina", "Argentina", "Buenos Aires", "Argentina.txt", "SA"),
            new CountryInfo("CO", "Colombia", "Colombia", "Bogota", "Colombia.txt", "SA"),

            // Africa (3)
            new CountryInfo("ZA", "South Africa", "Nam Phi", "Johannesburg", "South_Africa.txt", "AF"),
            new CountryInfo("EG", "Egypt", "Ai Cập", "Cairo", "Egypt.txt", "AF"),
            new CountryInfo("NG", "Nigeria", "Nigeria", "Lagos", "Nigeria.txt", "AF"),

            // Oceania & Pacific (3)
            new CountryInfo("AU", "Australia", "Úc", "Sydney", "Australia.txt", "OC"),
            new CountryInfo("NZ", "New Zealand", "New Zealand", "Auckland", "New_Zealand.txt", "OC"),
            new CountryInfo("ID", "Indonesia", "Indonesia", "Jakarta / Bali", "Indonesia.txt", "OC")
        };

        public static readonly Dictionary<string, CountryInfo> CountryMap =
            Countries.ToDictionary(c => c.Code, c => c, StringComparer.OrdinalIgnoreCase);

        public static readonly DnsPreset[] DnsPresets = new DnsPreset[]
        {
            new DnsPreset("cf", "Cloudflare", "1.1.1.1", "1.0.0.1", "Ultra-fast privacy DNS (Recommended)", "Nhanh nhất & bảo mật cao (Khuyên dùng)"),
            new DnsPreset("google", "Google Public DNS", "8.8.8.8", "8.8.4.4", "Reliable global routing", "Ổn định toàn cầu"),
            new DnsPreset("adguard", "AdGuard AdBlock", "94.140.14.14", "94.140.15.15", "Blocks ads, trackers & popups", "Chặn quảng cáo & trình theo dõi"),
            new DnsPreset("quad9", "Quad9 Security", "9.9.9.9", "149.112.112.112", "Blocks phishing & malware domains", "Chặn mã độc & web giả mạo"),
            new DnsPreset("opendns", "Cisco OpenDNS", "208.67.222.222", "208.67.220.220", "Fast enterprise-grade DNS", "DNS tốc độ cao của Cisco")
        };

        public static string[] CountryKeywords(string code)
        {
            switch ((code ?? "").ToUpperInvariant())
            {
                case "VN": return new[] { "\uD83C\uDDFB\uD83C\uDDF3", "Vietnam", "Viet Nam", "Hanoi", "Saigon", "Ho Chi Minh", "-VN", "_VN", " VN" };
                case "JP": return new[] { "\uD83C\uDDEF\uD83C\uDDF5", "Japan", "Tokyo", "Osaka", "-JP", "_JP", " JP" };
                case "SG": return new[] { "\uD83C\uDDF8\uD83C\uDDEC", "Singapore", "-SG", "_SG", " SG" };
                case "HK": return new[] { "\uD83C\uDDED\uD83C\uDDF0", "Hong Kong", "HongKong", "-HK", "_HK", " HK" };
                case "KR": return new[] { "\uD83C\uDDF0\uD83C\uDDF7", "Korea", "Seoul", "-KR", "_KR", " KR" };
                case "TW": return new[] { "\uD83C\uDDF9\uD83C\uDDFC", "Taiwan", "Taipei", "-TW", "_TW", " TW" };
                case "IN": return new[] { "\uD83C\uDDEE\uD83C\uDDF3", "India", "Mumbai", "Bangalore", "-IN", "_IN", " IN" };
                case "TH": return new[] { "\uD83C\uDDF9\uD83C\uDDED", "Thailand", "Bangkok", "-TH", "_TH", " TH" };
                case "AE": return new[] { "\uD83C\uDDE6\uD83C\uDDEA", "UAE", "Dubai", "Emirates", "-AE", "_AE", " AE" };
                case "UA": return new[] { "\uD83C\uDDFA\uD83C\uDDE6", "Ukraine", "Kyiv", "-UA", "_UA", " UA" };
                case "DE": return new[] { "\uD83C\uDDE9\uD83C\uDDEA", "Germany", "Frankfurt", "Berlin", "-DE", "_DE", " DE" };
                case "GB": return new[] { "\uD83C\uDDEC\uD83C\uDDE7", "United Kingdom", "London", "-UK", "-GB", " UK", " GB" };
                case "NL": return new[] { "\uD83C\uDDF3\uD83C\uDDF1", "Netherlands", "Amsterdam", "-NL", "_NL", " NL" };
                case "FR": return new[] { "\uD83C\uDDEB\uD83C\uDDF7", "France", "Paris", "-FR", "_FR", " FR" };
                case "CH": return new[] { "\uD83C\uDDE8\uD83C\uDDED", "Switzerland", "Zurich", "-CH", "_CH", " CH" };
                case "TR": return new[] { "\uD83C\uDDF9\uD83C\uDDF7", "Turkey", "T\u00FCrkiye", "Istanbul", "-TR", "_TR", " TR" };
                case "PL": return new[] { "\uD83C\uDDF5\uD83C\uDDF1", "Poland", "Warsaw", "-PL", "_PL", " PL" };
                case "US": return new[] { "\uD83C\uDDFA\uD83C\uDDF8", "United States", "USA", "Los Angeles", "New York", "-US", "_US", " US" };
                case "CA": return new[] { "\uD83C\uDDE8\uD83C\uDDE6", "Canada", "Toronto", "Montreal", "-CA", "_CA", " CA" };
                case "MX": return new[] { "\uD83C\uDDF2\uD83C\uDDFD", "Mexico", "-MX", "_MX", " MX" };
                case "BR": return new[] { "\uD83C\uDDE7\uD83C\uDDF7", "Brazil", "Sao Paulo", "S\u00E3o Paulo", "-BR", "_BR", " BR" };
                case "AR": return new[] { "\uD83C\uDDE6\uD83C\uDDF7", "Argentina", "Buenos Aires", "-AR", "_AR", " AR" };
                case "CO": return new[] { "\uD83C\uDDE8\uD83C\uDDF4", "Colombia", "Bogota", "-CO", "_CO", " CO" };
                case "ZA": return new[] { "\uD83C\uDDFF\uD83C\uDDE6", "South Africa", "Johannesburg", "-ZA", "_ZA", " ZA" };
                case "EG": return new[] { "\uD83C\uDDEA\uD83C\uDDEC", "Egypt", "Cairo", "-EG", "_EG", " EG" };
                case "NG": return new[] { "\uD83C\uDDF3\uD83C\uDDEC", "Nigeria", "Lagos", "-NG", "_NG", " NG" };
                case "AU": return new[] { "\uD83C\uDDE6\uD83C\uDDFA", "Australia", "Sydney", "Melbourne", "-AU", "_AU", " AU" };
                case "NZ": return new[] { "\uD83C\uDDF3\uD83C\uDDFF", "New Zealand", "Auckland", "-NZ", "_NZ", " NZ" };
                case "ID": return new[] { "\uD83C\uDDEE\uD83C\uDDE9", "Indonesia", "Jakarta", "-ID", "_ID", " ID" };
                default: return new[] { code ?? "" };
            }
        }
    }
}
