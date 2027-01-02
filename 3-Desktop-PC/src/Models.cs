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
        public string RadikalFile;
        public string F0rc3File;
        public string Continent;

        public CountryInfo(string code, string nameEn, string nameVi, string cityHint, string file, string continent, string radFile = null, string f0File = null)
        {
            Code = code;
            NameEn = nameEn;
            NameVi = nameVi;
            CityHint = cityHint;
            SoliSpiritFile = file;
            RadikalFile = radFile ?? file;
            F0rc3File = f0File ?? (radFile ?? file);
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
            Id = id; Name = name; Primary = primary; Secondary = secondary; DescEn = descEn; DescVi = descVi;
        }
    }

    public sealed class VpnNode
    {
        public string Id;
        public string Country;
        public string Protocol;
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
        public int BestPingMs;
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
            string dnsStr = (DnsServers != null && DnsServers.Length > 0) ? string.Join(", ", DnsServers) : "Auto (DHCP)";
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
        public string LastCountry = "VN";
        public string ThemeMode = "dark";         // "dark" | "light" | "auto"
        public string AccentPalette = "ocean";    // "ocean" | "emerald" | "sunset" | "sakura" | "violet" | "frost" | "custom"
        public string TextColorMode = "auto";     // "auto" | "white" | "ice" | "cream" | "ink" | "cyan" | "gold" | "custom"
        public string CustomTextHex = "";
        public string CustomAccentHex = "";
        public string WallpaperPath = "";
        public int WallpaperDimPercent = 52;
    }

    public static class Catalog
    {
        public static readonly string[] ContinentCodes = new string[] { "ALL", "AS", "EU", "NA", "SA", "AF", "OC" };

        // 66 countries verified 4/4 independent live Xray + Steam rounds across multi-repo feeds
        public static readonly CountryInfo[] Countries = new CountryInfo[]
        {
            // Asia (18)
            new CountryInfo("VN", "Vietnam", "Vi\u1EC7t Nam", "Hanoi / HCMC", "Vietnam.txt", "AS"),
            new CountryInfo("JP", "Japan", "Nh\u1EADt B\u1EA3n", "Tokyo", "Japan.txt", "AS"),
            new CountryInfo("SG", "Singapore", "Singapore", "Singapore", "Singapore.txt", "AS"),
            new CountryInfo("HK", "Hong Kong", "H\u1ED3ng K\u00F4ng", "Hong Kong", "Hong_Kong.txt", "AS"),
            new CountryInfo("KR", "South Korea", "H\u00E0n Qu\u1ED1c", "Seoul", "South_Korea.txt", "AS"),
            new CountryInfo("TW", "Taiwan", "\u0110\u00E0i Loan", "Taipei", "Taiwan.txt", "AS"),
            new CountryInfo("IN", "India", "\u1EA4n \u0110\u1ED9", "Mumbai", "India.txt", "AS"),
            new CountryInfo("TH", "Thailand", "Th\u00E1i Lan", "Bangkok", "Thailand.txt", "AS"),
            new CountryInfo("AE", "UAE", "UAE (Dubai)", "Dubai", "United_Arab_Emirates.txt", "AS"),
            new CountryInfo("ID", "Indonesia", "Indonesia", "Jakarta", "Indonesia.txt", "AS"),
            new CountryInfo("MY", "Malaysia", "Malaysia", "Kuala Lumpur", "Malaysia.txt", "AS"),
            new CountryInfo("PH", "Philippines", "Philippines", "Manila", "Philippines.txt", "AS"),
            new CountryInfo("IL", "Israel", "Israel", "Tel Aviv", "Israel.txt", "AS"),
            new CountryInfo("SA", "Saudi Arabia", "\u1EA2 R\u1EADp X\u00EA \u00DAt", "Riyadh", "Saudi_Arabia.txt", "AS"),
            new CountryInfo("KZ", "Kazakhstan", "Kazakhstan", "Almaty", "Kazakhstan.txt", "AS"),
            new CountryInfo("KH", "Cambodia", "Campuchia", "Phnom Penh", "Cambodia.txt", "AS"),
            new CountryInfo("LK", "Sri Lanka", "Sri Lanka", "Colombo", "Sri_Lanka.txt", "AS"),
            new CountryInfo("AM", "Armenia", "Armenia", "Yerevan", "Armenia.txt", "AS"),

            // Europe (35)
            new CountryInfo("UA", "Ukraine", "Ukraine", "Kyiv", "Ukraine.txt", "EU"),
            new CountryInfo("DE", "Germany", "\u0110\u1EE9c", "Frankfurt", "Germany.txt", "EU"),
            new CountryInfo("GB", "United Kingdom", "Anh Qu\u1ED1c", "London", "United_Kingdom.txt", "EU"),
            new CountryInfo("NL", "Netherlands", "H\u00E0 Lan", "Amsterdam", "The_Netherlands.txt", "EU", "The_Netherlands.txt", "Netherlands.txt"),
            new CountryInfo("FR", "France", "Ph\u00E1p", "Paris", "France.txt", "EU"),
            new CountryInfo("CH", "Switzerland", "Th\u1EE5y S\u0129", "Zurich", "Switzerland.txt", "EU"),
            new CountryInfo("TR", "Turkey", "Th\u1ED5 Nh\u0129 K\u1EF3", "Istanbul", "T%C3%BCrkiye.txt", "EU", "Turkey.txt", "Turkey.txt"),
            new CountryInfo("PL", "Poland", "Ba Lan", "Warsaw", "Poland.txt", "EU"),
            new CountryInfo("IT", "Italy", "\u00DD", "Milan / Rome", "Italy.txt", "EU"),
            new CountryInfo("ES", "Spain", "T\u00E2y Ban Nha", "Madrid", "Spain.txt", "EU"),
            new CountryInfo("SE", "Sweden", "Th\u1EE5y \u0110i\u1EC3n", "Stockholm", "Sweden.txt", "EU"),
            new CountryInfo("NO", "Norway", "Na Uy", "Oslo", "Norway.txt", "EU"),
            new CountryInfo("FI", "Finland", "Ph\u1EA7n Lan", "Helsinki", "Finland.txt", "EU"),
            new CountryInfo("DK", "Denmark", "\u0110an M\u1EA1ch", "Copenhagen", "Denmark.txt", "EU"),
            new CountryInfo("AT", "Austria", "\u00C1o", "Vienna", "Austria.txt", "EU"),
            new CountryInfo("BE", "Belgium", "B\u1EC9", "Brussels", "Belgium.txt", "EU"),
            new CountryInfo("CZ", "Czechia", "C\u1ED9ng h\u00F2a S\u00E9c", "Prague", "Czechia.txt", "EU"),
            new CountryInfo("IE", "Ireland", "Ireland", "Dublin", "Ireland.txt", "EU"),
            new CountryInfo("PT", "Portugal", "B\u1ED3 \u0110\u00E0o Nha", "Lisbon", "Portugal.txt", "EU"),
            new CountryInfo("RO", "Romania", "Romania", "Bucharest", "Romania.txt", "EU"),
            new CountryInfo("HU", "Hungary", "Hungary", "Budapest", "Hungary.txt", "EU"),
            new CountryInfo("BG", "Bulgaria", "Bulgaria", "Sofia", "Bulgaria.txt", "EU"),
            new CountryInfo("GR", "Greece", "Hy L\u1EA1p", "Athens", "Greece.txt", "EU"),
            new CountryInfo("LT", "Lithuania", "Litva", "Vilnius", "Lithuania.txt", "EU"),
            new CountryInfo("LV", "Latvia", "Latvia", "Riga", "Latvia.txt", "EU"),
            new CountryInfo("EE", "Estonia", "Estonia", "Tallinn", "Estonia.txt", "EU"),
            new CountryInfo("HR", "Croatia", "Croatia", "Zagreb", "Croatia.txt", "EU"),
            new CountryInfo("SK", "Slovakia", "Slovakia", "Bratislava", "Slovakia.txt", "EU"),
            new CountryInfo("SI", "Slovenia", "Slovenia", "Ljubljana", "Slovenia.txt", "EU"),
            new CountryInfo("LU", "Luxembourg", "Luxembourg", "Luxembourg", "Luxembourg.txt", "EU"),
            new CountryInfo("RS", "Serbia", "Serbia", "Belgrade", "Serbia.txt", "EU"),
            new CountryInfo("MD", "Moldova", "Moldova", "Chisinau", "Moldova.txt", "EU"),
            new CountryInfo("IS", "Iceland", "Iceland", "Reykjavik", "Iceland.txt", "EU"),
            new CountryInfo("AL", "Albania", "Albania", "Tirana", "Albania.txt", "EU"),
            new CountryInfo("RU", "Russia", "Nga", "Moscow", "Russia.txt", "EU"),

            // North America (3)
            new CountryInfo("US", "United States", "Hoa K\u1EF3", "New York / LA", "United_States.txt", "NA"),
            new CountryInfo("CA", "Canada", "Canada", "Toronto", "Canada.txt", "NA"),
            new CountryInfo("MX", "Mexico", "Mexico", "Mexico City", "Mexico.txt", "NA"),

            // South America (5)
            new CountryInfo("BR", "Brazil", "Brazil", "Sao Paulo", "Brazil.txt", "SA"),
            new CountryInfo("AR", "Argentina", "Argentina", "Buenos Aires", "Argentina.txt", "SA"),
            new CountryInfo("CO", "Colombia", "Colombia", "Bogota", "Colombia.txt", "SA"),
            new CountryInfo("CL", "Chile", "Chile", "Santiago", "Chile.txt", "SA"),
            new CountryInfo("PE", "Peru", "Peru", "Lima", "Peru.txt", "SA"),

            // Africa (3)
            new CountryInfo("ZA", "South Africa", "Nam Phi", "Johannesburg", "South_Africa.txt", "AF"),
            new CountryInfo("EG", "Egypt", "Ai C\u1EADp", "Cairo", "Egypt.txt", "AF"),
            new CountryInfo("NG", "Nigeria", "Nigeria", "Lagos", "Nigeria.txt", "AF"),

            // Oceania (2)
            new CountryInfo("AU", "Australia", "\u00DAc", "Sydney", "Australia.txt", "OC"),
            new CountryInfo("NZ", "New Zealand", "New Zealand", "Auckland", "New_Zealand.txt", "OC")
        };

        public static readonly Dictionary<string, CountryInfo> CountryMap =
            Countries.ToDictionary(c => c.Code, c => c, StringComparer.OrdinalIgnoreCase);

        public static readonly DnsPreset[] DnsPresets = new DnsPreset[]
        {
            new DnsPreset("cf", "Cloudflare", "1.1.1.1", "1.0.0.1", "Ultra-fast privacy DNS (Recommended)", "Nhanh nh\u1EA5t & b\u1EA3o m\u1EADt cao (Khuy\u00EAn d\u00F9ng)"),
            new DnsPreset("google", "Google Public DNS", "8.8.8.8", "8.8.4.4", "Reliable global routing", "\u1ED4n \u0111\u1ECBnh to\u00E0n c\u1EA7u"),
            new DnsPreset("adguard", "AdGuard AdBlock", "94.140.14.14", "94.140.15.15", "Blocks ads, trackers & popups", "Ch\u1EB7n qu\u1EA3ng c\u00E1o & tr\u00ECnh theo d\u00F5i"),
            new DnsPreset("quad9", "Quad9 Security", "9.9.9.9", "149.112.112.112", "Blocks phishing & malware domains", "Ch\u1EB7n m\u00E3 \u0111\u1ED9c & web gi\u1EA3 m\u1EA1o"),
            new DnsPreset("opendns", "Cisco OpenDNS", "208.67.222.222", "208.67.220.220", "Fast enterprise-grade DNS", "DNS t\u1ED1c \u0111\u1ED9 cao c\u1EE7a Cisco")
        };

        public static string[] CountryKeywords(string code)
        {
            string c = (code ?? "").ToUpperInvariant();
            CountryInfo ci;
            var list = new List<string> { "-" + c, "_" + c, " " + c };
            if (CountryMap.TryGetValue(c, out ci))
            {
                list.Add(ci.NameEn);
                string firstCity = (ci.CityHint ?? "").Split('/')[0].Trim();
                if (firstCity.Length >= 3) list.Add(firstCity);
            }
            if (c == "GB") { list.Add("-UK"); list.Add(" UK"); list.Add("Britain"); }
            if (c == "US") { list.Add("USA"); list.Add("Los Angeles"); list.Add("New York"); }
            if (c == "TR") { list.Add("T\u00FCrkiye"); }
            if (c == "KR") { list.Add("Korea"); }
            if (c == "AE") { list.Add("Emirates"); }
            if (c == "CZ") { list.Add("Czech"); }
            if (c == "VN") { list.Add("Viet Nam"); list.Add("Saigon"); }
            // Regional Indicator flag emoji for country code
            if (c.Length == 2 && c[0] >= 'A' && c[0] <= 'Z' && c[1] >= 'A' && c[1] <= 'Z')
            {
                string flag = char.ConvertFromUtf32(0x1F1E6 + (c[0] - 'A')) + char.ConvertFromUtf32(0x1F1E6 + (c[1] - 'A'));
                list.Insert(0, flag);
            }
            return list.ToArray();
        }
    }
}
