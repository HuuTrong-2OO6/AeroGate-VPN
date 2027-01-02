using System;
using System.Collections.Generic;

namespace AeroGateDesktop
{
    public sealed class LangOption
    {
        public string Code;
        public string ShortLabel;
        public string NativeName;

        public LangOption(string code, string shortLabel, string nativeName)
        {
            Code = code;
            ShortLabel = shortLabel;
            NativeName = nativeName;
        }

        public override string ToString()
        {
            return ShortLabel;
        }
    }

    public sealed class UiText
    {
        public string TabVpn;
        public string TabDns;
        public string BtnAddConfig;
        public string BtnSettings;
        public string StatusReady;
        public string StatusConnecting;
        public string StatusConnected;
        public string TapHint;
        public string BtnSwitchNode;
        public string BtnCheckIp;
        public string BtnCheckingIp;
        public string CountriesTitle;
        public string SearchPlaceholder;
        public string NoSearchMatch;
        public string BtnPing;
        public string BtnPinging;
        public string SysProxyLabel;
        public string RowConnected;
        public string RowConnecting;
        public string NodesReadyFmt;
        public string DnsSectionTitle;
        public string DnsAdapterLabel;
        public string DnsCurrentLabel;
        public string DnsPresetsTitle;
        public string DnsPrimaryLabel;
        public string DnsSecondaryLabel;
        public string BtnApplyXrayDns;
        public string BtnApplyWinDns;
        public string BtnResetWinDns;
        public string BtnFlushDns;
        public string BtnTestDnsPing;
        public string DnsXrayAppliedFmt;
        public string DnsWinAppliedFmt;
        public string DnsWinResetOk;
        public string DnsFlushedOk;
        public string DnsInvalidIp;
        public string SettingsTitle;
        public string ChkAutoStart;
        public string ChkAutoProxy;
        public string ChkMinTray;
        public string BtnExportJson;
        public string BtnImportJson;
        public string BtnViewLicense;
        public string BtnClose;
        public string AddConfigTitle;
        public string AddConfigHint;
        public string BtnSaveConnect;
        public string BtnCancel;
        public string TermsTitle;
        public string TermsCheckLabel;
        public string BtnAcceptContinue;
        public string TrayShow;
        public string TrayDisconnect;
        public string TrayResetDns;
        public string TrayQuit;
        public Dictionary<string, string> Continents;
        public Dictionary<string, string> Countries;
    }

    public static class I18n
    {
        public static readonly LangOption[] Languages = new LangOption[]
        {
            new LangOption("en", "EN", "English"),
            new LangOption("vi", "VI", "Ti\u1EBFng Vi\u1EC7t"),
            new LangOption("zh", "\u4E2D\u6587", "\u4E2D\u6587 (\u7B80\u4F53)"),
            new LangOption("ja", "\u65E5\u672C\u8A9E", "\u65E5\u672C\u8A9E"),
            new LangOption("ko", "\uD55C\uAD6D\uC5B4", "\uD55C\uAD6D\uC5B4"),
            new LangOption("uk", "UK", "\u0423\u043A\u0440\u0430\u0457\u043D\u0441\u044C\u043A\u0430"),
            new LangOption("pt", "PT", "Portugu\u00EAs (BR)")
        };

        private static readonly Dictionary<string, UiText> Map = BuildMap();

        public static UiText Get(string lang)
        {
            UiText t;
            if (!string.IsNullOrEmpty(lang) && Map.TryGetValue(lang.ToLowerInvariant(), out t))
                return t;
            return Map["en"];
        }

        public static string CountryName(string lang, string code)
        {
            UiText t = Get(lang);
            string n;
            if (t.Countries != null && t.Countries.TryGetValue(code, out n)) return n;
            CountryInfo c;
            if (Catalog.CountryMap.TryGetValue(code, out c))
                return string.Equals(lang, "vi", StringComparison.OrdinalIgnoreCase) ? c.NameVi : c.NameEn;
            return code;
        }

        public static string ContinentName(string lang, string code)
        {
            UiText t = Get(lang);
            string n;
            if (t.Continents != null && t.Continents.TryGetValue(code, out n)) return n;
            return code;
        }

        private static Dictionary<string, UiText> BuildMap()
        {
            var dict = new Dictionary<string, UiText>();

            var en = new UiText
            {
                TabVpn = "VPN (66 Countries)",
                TabDns = "DNS Changer",
                BtnAddConfig = "+ Config",
                BtnSettings = "Settings",
                StatusReady = "Ready",
                StatusConnecting = "Connecting",
                StatusConnected = "Connected",
                TapHint = "Click Power or pick any country below to connect",
                BtnSwitchNode = "Switch Node",
                BtnCheckIp = "Check IP",
                BtnCheckingIp = "Checking...",
                CountriesTitle = "66 Countries (Near -> Far)",
                SearchPlaceholder = "Search country, city, or code (e.g. Vietnam, UA, JP)...",
                NoSearchMatch = "No matching countries found.",
                BtnPing = "Ping",
                BtnPinging = "Pinging...",
                SysProxyLabel = "Route all PC apps (Windows System Proxy: Steam, Chrome, Edge, Discord)",
                RowConnected = "Connected via Xray-core",
                RowConnecting = "Finding verified node...",
                NodesReadyFmt = "{0} nodes ready",
                DnsSectionTitle = "Windows & Xray DNS Manager",
                DnsAdapterLabel = "Active Network Adapter:",
                DnsCurrentLabel = "Current Windows DNS:",
                DnsPresetsTitle = "Quick DNS Presets (Click to select)",
                DnsPrimaryLabel = "Primary IPv4 DNS:",
                DnsSecondaryLabel = "Secondary IPv4 DNS:",
                BtnApplyXrayDns = "Apply to VPN Tunnel DNS",
                BtnApplyWinDns = "Apply to Windows Adapter (Admin)",
                BtnResetWinDns = "Reset Windows DNS (Auto / DHCP)",
                BtnFlushDns = "Flush DNS Cache",
                BtnTestDnsPing = "Test DNS Speed",
                DnsXrayAppliedFmt = "VPN Xray DNS updated to {0}. Reconnect VPN if active.",
                DnsWinAppliedFmt = "Windows DNS for '{0}' set to {1} / {2} and cache flushed!",
                DnsWinResetOk = "Windows DNS reset to Automatic (DHCP) and cache flushed!",
                DnsFlushedOk = "Windows DNS resolver cache flushed!",
                DnsInvalidIp = "Please enter valid IPv4 addresses (e.g. 1.1.1.1 and 1.0.0.1).",
                SettingsTitle = "Settings & Custom Configs",
                ChkAutoStart = "Launch AeroGate VPN automatically when Windows starts",
                ChkAutoProxy = "Automatically enable Windows System Proxy when VPN connects",
                ChkMinTray = "Minimize to System Tray when closing window",
                BtnExportJson = "Export Configs JSON",
                BtnImportJson = "Import Configs JSON",
                BtnViewLicense = "MIT License & Terms",
                BtnClose = "Close",
                AddConfigTitle = "Add Custom Xray Config",
                AddConfigHint = "Paste vless://, trojan://, vmess://, ss:// links (one per line) or Subscription URL:",
                BtnSaveConnect = "Save & Connect",
                BtnCancel = "Cancel",
                TermsTitle = "MIT License & Terms of Use",
                TermsCheckLabel = "I have read and accept the MIT License & Terms of Use",
                BtnAcceptContinue = "Accept & Continue",
                TrayShow = "Open AeroGate VPN",
                TrayDisconnect = "Disconnect VPN",
                TrayResetDns = "Reset Windows DNS (Auto)",
                TrayQuit = "Quit AeroGate VPN",
                Continents = new Dictionary<string, string>
                {
                    { "ALL", "All" }, { "AS", "Asia" }, { "EU", "Europe" },
                    { "NA", "N. America" }, { "SA", "S. America" }, { "AF", "Africa" }, { "OC", "Oceania" }
                },
                Countries = new Dictionary<string, string>
                {
                    { "VN", "Vietnam" }, { "JP", "Japan" }, { "SG", "Singapore" }, { "HK", "Hong Kong" },
                    { "KR", "South Korea" }, { "TW", "Taiwan" }, { "IN", "India" }, { "TH", "Thailand" }, { "AE", "UAE" },
                    { "UA", "Ukraine" }, { "DE", "Germany" }, { "GB", "United Kingdom" }, { "NL", "Netherlands" },
                    { "FR", "France" }, { "CH", "Switzerland" }, { "TR", "Turkey" }, { "PL", "Poland" },
                    { "US", "United States" }, { "CA", "Canada" }, { "MX", "Mexico" },
                    { "BR", "Brazil" }, { "AR", "Argentina" }, { "CO", "Colombia" },
                    { "ZA", "South Africa" }, { "EG", "Egypt" }, { "NG", "Nigeria" },
                    { "AU", "Australia" }, { "NZ", "New Zealand" }, { "ID", "Indonesia" }
                }
            };
            dict["en"] = en;

            var vi = new UiText
            {
                TabVpn = "VPN (66 Qu\u1ED1c gia)",
                TabDns = "\u0110\u1ED5i DNS PC",
                BtnAddConfig = "+ Config",
                BtnSettings = "C\u00E0i \u0111\u1EB7t",
                StatusReady = "S\u1EB5n s\u00E0ng",
                StatusConnecting = "\u0110ang k\u1EBFt n\u1ED1i",
                StatusConnected = "\u0110\u00E3 k\u1EBFt n\u1ED1i",
                TapHint = "B\u1EA5m n\u00FAt ngu\u1ED3n ho\u1EB7c ch\u1ECDn 1 qu\u1ED1c gia b\u00EAn d\u01B0\u1EDBi",
                BtnSwitchNode = "\u0110\u1ED5i node kh\u00E1c",
                BtnCheckIp = "Ki\u1EC3m tra IP",
                BtnCheckingIp = "\u0110ang ki\u1EC3m tra...",
                CountriesTitle = "66 Qu\u1ED1c gia (Ping g\u1EA7n -> xa)",
                SearchPlaceholder = "T\u00ECm t\u00EAn n\u01B0\u1EDBc, th\u00E0nh ph\u1ED1, m\u00E3 (VD: viet, UA, JP)...",
                NoSearchMatch = "Kh\u00F4ng t\u00ECm th\u1EA5y qu\u1ED1c gia ph\u00F9 h\u1EE3p.",
                BtnPing = "\u0110o ping",
                BtnPinging = "\u0110ang \u0111o...",
                SysProxyLabel = "\u0110\u1ECBnh tuy\u1EBFn to\u00E0n m\u00E1y (Windows System Proxy: Steam, Chrome, Edge, Discord)",
                RowConnected = "\u0110ang k\u1EBFt n\u1ED1i qua Xray-core",
                RowConnecting = "\u0110ang x\u00E1c th\u1EF1c IP th\u1EADt & Steam...",
                NodesReadyFmt = "{0} node s\u1EB5n s\u00E0ng",
                DnsSectionTitle = "Tr\u00ECnh \u0111\u1ED5i DNS Windows & Xray",
                DnsAdapterLabel = "Card m\u1EA1ng \u0111ang d\u00F9ng:",
                DnsCurrentLabel = "DNS Windows hi\u1EC7n t\u1EA1i:",
                DnsPresetsTitle = "Ch\u1ECDn nhanh m\u00E1y ch\u1EE7 DNS",
                DnsPrimaryLabel = "DNS ch\u00EDnh (IPv4):",
                DnsSecondaryLabel = "DNS ph\u1EE5 (IPv4):",
                BtnApplyXrayDns = "\u00C1p d\u1EE5ng cho VPN Xray",
                BtnApplyWinDns = "\u0110\u1ED5i DNS Card m\u1EA1ng Windows (Admin)",
                BtnResetWinDns = "\u0110\u1EB7t l\u1EA1i DNS T\u1EF1 \u0111\u1ED9ng (DHCP)",
                BtnFlushDns = "X\u00F3a b\u1ED9 nh\u1EDB \u0111\u1EC7m DNS",
                BtnTestDnsPing = "\u0110o t\u1ED1c \u0111\u1ED9 5 DNS",
                DnsXrayAppliedFmt = "\u0110\u00E3 \u0111\u1ED5i DNS VPN Xray sang {0}.",
                DnsWinAppliedFmt = "\u0110\u00E3 \u0111\u1ED5i DNS Windows cho '{0}' th\u00E0nh {1} / {2} v\u00E0 l\u00E0m m\u1EDBi cache!",
                DnsWinResetOk = "\u0110\u00E3 \u0111\u1EB7t l\u1EA1i DNS Windows v\u1EC1 T\u1EF1 \u0111\u1ED9ng (DHCP)!",
                DnsFlushedOk = "\u0110\u00E3 x\u00F3a b\u1ED9 nh\u1EDB \u0111\u1EC7m DNS Windows!",
                DnsInvalidIp = "Vui l\u00F2ng nh\u1EADp \u0111\u1ECBa ch\u1EC9 IPv4 h\u1EE3p l\u1EC7 (VD: 1.1.1.1 v\u00E0 1.0.0.1).",
                SettingsTitle = "C\u00E0i \u0111\u1EB7t & C\u1EA5u h\u00ECnh ri\u00EAng",
                ChkAutoStart = "T\u1EF1 kh\u1EDFi \u0111\u1ED9ng AeroGate VPN c\u00F9ng Windows",
                ChkAutoProxy = "T\u1EF1 b\u1EADt Windows System Proxy khi k\u1EBFt n\u1ED1i VPN",
                ChkMinTray = "Thu nh\u1ECF v\u00E0o khay h\u1EC7 th\u1ED1ng (System Tray) khi \u0111\u00F3ng c\u1EEDa s\u1ED5",
                BtnExportJson = "Xu\u1EA5t Config JSON",
                BtnImportJson = "Nh\u1EADp Config JSON",
                BtnViewLicense = "Gi\u1EA5y ph\u00E9p MIT & \u0110i\u1EC1u kho\u1EA3n",
                BtnClose = "\u0110\u00F3ng",
                AddConfigTitle = "Th\u00EAm c\u1EA5u h\u00ECnh Xray ri\u00EAng",
                AddConfigHint = "D\u00E1n link vless://, trojan://, vmess://, ss:// (m\u1ED7i d\u00F2ng 1 link) ho\u1EB7c URL Sub:",
                BtnSaveConnect = "L\u01B0u & K\u1EBFt n\u1ED1i",
                BtnCancel = "H\u1EE7y",
                TermsTitle = "Gi\u1EA5y ph\u00E9p MIT & \u0110i\u1EC1u kho\u1EA3n s\u1EED d\u1EE5ng",
                TermsCheckLabel = "T\u00F4i \u0111\u00E3 \u0111\u1ECDc v\u00E0 \u0111\u1ED3ng \u00FD v\u1EDBi Gi\u1EA5y ph\u00E9p MIT & \u0110i\u1EC1u kho\u1EA3n",
                BtnAcceptContinue = "\u0110\u1ED3ng \u00FD & Ti\u1EBFp t\u1EE5c",
                TrayShow = "M\u1EDF AeroGate VPN",
                TrayDisconnect = "Ng\u1EAFt k\u1EBFt n\u1ED1i VPN",
                TrayResetDns = "\u0110\u1EB7t l\u1EA1i DNS T\u1EF1 \u0111\u1ED9ng",
                TrayQuit = "Tho\u00E1t h\u1EB3n AeroGate VPN",
                Continents = new Dictionary<string, string>
                {
                    { "ALL", "T\u1EA5t c\u1EA3" }, { "AS", "Ch\u00E2u \u00C1" }, { "EU", "Ch\u00E2u \u00C2u" },
                    { "NA", "B\u1EAFc M\u1EF9" }, { "SA", "Nam M\u1EF9" }, { "AF", "Ch\u00E2u Phi" }, { "OC", "\u0110\u1EA1i D\u01B0\u01A1ng" }
                },
                Countries = new Dictionary<string, string>
                {
                    { "VN", "Vi\u1EC7t Nam" }, { "JP", "Nh\u1EADt B\u1EA3n" }, { "SG", "Singapore" }, { "HK", "H\u1ED3ng K\u00F4ng" },
                    { "KR", "H\u00E0n Qu\u1ED1c" }, { "TW", "\u0110\u00E0i Loan" }, { "IN", "\u1EA4n \u0110\u1ED9" }, { "TH", "Th\u00E1i Lan" }, { "AE", "UAE (Dubai)" },
                    { "UA", "Ukraine" }, { "DE", "\u0110\u1EE9c" }, { "GB", "Anh Qu\u1ED1c" }, { "NL", "H\u00E0 Lan" },
                    { "FR", "Ph\u00E1p" }, { "CH", "Th\u1EE5y S\u0129" }, { "TR", "Th\u1ED5 Nh\u0129 K\u1EF3" }, { "PL", "Ba Lan" },
                    { "US", "Hoa K\u1EF3" }, { "CA", "Canada" }, { "MX", "Mexico" },
                    { "BR", "Brazil" }, { "AR", "Argentina" }, { "CO", "Colombia" },
                    { "ZA", "Nam Phi" }, { "EG", "Ai C\u1EADp" }, { "NG", "Nigeria" },
                    { "AU", "\u00DAc" }, { "NZ", "New Zealand" }, { "ID", "Indonesia" }
                }
            };
            dict["vi"] = vi;

            dict["zh"] = CloneWith(en, "VPN (66 \u56FD\u5BB6)", "DNS \u5207\u6362", "+ \u914D\u7F6E", "\u8BBE\u7F6E",
                "\u5C31\u7EEA", "\u6B63\u5728\u8FDE\u63A5", "\u5DF2\u8FDE\u63A5",
                "66 \u4E2A\u56FD\u5BB6/\u5730\u533A (\u7531\u8FD1\u5230\u8FDC)", "\u641C\u7D22\u56FD\u5BB6\u3001\u57CE\u5E02\u6216\u4EE3\u7801 (\u5982 \u8D8A\u5357, UA, JP)...",
                "\u6D4B\u901F", "\u5207\u6362\u8282\u70B9", "\u68C0\u6D4B IP",
                new Dictionary<string, string> { { "ALL", "\u5168\u90E8" }, { "AS", "\u4E9A\u6D32" }, { "EU", "\u6B27\u6D32" }, { "NA", "\u5317\u7F8E" }, { "SA", "\u5357\u7F8E" }, { "AF", "\u975E\u6D32" }, { "OC", "\u5927\u6D0B\u6D32" } },
                new Dictionary<string, string> {
                    { "VN", "\u8D8A\u5357" }, { "JP", "\u65E5\u672C" }, { "SG", "\u65B0\u52A0\u5761" }, { "HK", "\u9999\u6E2F" },
                    { "KR", "\u97E9\u56FD" }, { "TW", "\u53F0\u6E7E" }, { "IN", "\u5370\u5EA6" }, { "TH", "\u6CF0\u56FD" }, { "AE", "\u963F\u8054\u914B" },
                    { "UA", "\u4E4C\u514B\u5170" }, { "DE", "\u5FB7\u56FD" }, { "GB", "\u82F1\u56FD" }, { "NL", "\u8377\u5170" },
                    { "FR", "\u6CD5\u56FD" }, { "CH", "\u745E\u58EB" }, { "TR", "\u571F\u8033\u5176" }, { "PL", "\u6CE2\u5170" },
                    { "US", "\u7F8E\u56FD" }, { "CA", "\u52A0\u62FF\u5927" }, { "MX", "\u58A8\u897F\u54E5" },
                    { "BR", "\u5DF4\u897F" }, { "AR", "\u963F\u6839\u5EF7" }, { "CO", "\u54E5\u4F26\u6BD4\u4E9A" },
                    { "ZA", "\u5357\u975E" }, { "EG", "\u57C3\u53CA" }, { "NG", "\u5C3C\u65E5\u5229\u4E9A" },
                    { "AU", "\u6FB3\u5927\u5229\u4E9A" }, { "NZ", "\u65B0\u897F\u5170" }, { "ID", "\u5370\u5EA6\u5C3C\u897F\u4E9A" }
                });

            dict["ja"] = CloneWith(en, "VPN (66\u304B\u56FD)", "DNS \u5207\u66FF", "+ \u8FFD\u52A0", "\u8A2D\u5B9A",
                "\u5F85\u6A5F\u4E2D", "\u63A5\u7D9A\u4E2D", "\u63A5\u7D9A\u6E08\u307F",
                "66\u304B\u56FD (Ping \u8FD1\u3044\u9806)", "\u56FD\u540D\u30FB\u90FD\u5E02\u30FB\u30B3\u30FC\u30C9\u3067\u691C\u7D22 (\u4F8B: \u30D9\u30C8\u30CA\u30E0, UA, JP)...",
                "\u518D\u8A08\u6E2C", "\u30CE\u30FC\u30C9\u5207\u66FF", "IP\u78BA\u8A8D",
                new Dictionary<string, string> { { "ALL", "\u3059\u3079\u3066" }, { "AS", "\u30A2\u30B8\u30A2" }, { "EU", "\u6B27\u5DDE" }, { "NA", "\u5317\u7C73" }, { "SA", "\u5357\u7C73" }, { "AF", "\u30A2\u30D5\u30EA\u30AB" }, { "OC", "\u30AA\u30BB\u30A2\u30CB\u30A2" } },
                new Dictionary<string, string> {
                    { "VN", "\u30D9\u30C8\u30CA\u30E0" }, { "JP", "\u65E5\u672C" }, { "SG", "\u30B7\u30F3\u30AC\u30DD\u30FC\u30EB" }, { "HK", "\u9999\u6E2F" },
                    { "KR", "\u97D3\u56FD" }, { "TW", "\u53F0\u6E7E" }, { "IN", "\u30A4\u30F3\u30C9" }, { "TH", "\u30BF\u30A4" }, { "AE", "UAE" },
                    { "UA", "\u30A6\u30AF\u30E9\u30A4\u30CA" }, { "DE", "\u30C9\u30A4\u30C4" }, { "GB", "\u30A4\u30AE\u30EA\u30B9" }, { "NL", "\u30AA\u30E9\u30F3\u30C0" },
                    { "FR", "\u30D5\u30E9\u30F3\u30B9" }, { "CH", "\u30B9\u30A4\u30B9" }, { "TR", "\u30C8\u30EB\u30B3" }, { "PL", "\u30DD\u30FC\u30E9\u30F3\u30C9" },
                    { "US", "\u30A2\u30E1\u30EA\u30AB" }, { "CA", "\u30AB\u30CA\u30C0" }, { "MX", "\u30E1\u30AD\u30B7\u30B3" },
                    { "BR", "\u30D6\u30E9\u30B8\u30EB" }, { "AR", "\u30A2\u30EB\u30BC\u30F3\u30C1\u30F3" }, { "CO", "\u30B3\u30ED\u30F3\u30D3\u30A2" },
                    { "ZA", "\u5357\u30A2\u30D5\u30EA\u30AB" }, { "EG", "\u30A8\u30B8\u30D7\u30C8" }, { "NG", "\u30CA\u30A4\u30B8\u30A7\u30EA\u30A2" },
                    { "AU", "\u30AA\u30FC\u30B9\u30C8\u30E9\u30EA\u30A2" }, { "NZ", "\u30CB\u30E5\u30FC\u30B8\u30FC\u30E9\u30F3\u30C9" }, { "ID", "\u30A4\u30F3\u30C9\u30CD\u30B7\u30A2" }
                });

            dict["ko"] = CloneWith(en, "VPN (66\uAC1C \uAD6D\uAC00)", "DNS \uBCC0\uACBD", "+ \uCD94\uAC00", "\uC124\uC815",
                "\uC900\uBE44\uB428", "\uC5F0\uACB0 \uC911", "\uC5F0\uACB0\uB428",
                "66\uAC1C \uAD6D\uAC00 (\uD551 \uAC00\uAE4C\uC6B4 \uC21C)", "\uAD6D\uAC00, \uB3C4\uC2DC, \uCF54\uB4DC \uAC80\uC0C9 (\uC608: \uBCA0\uD2B8\uB0A8, UA, JP)...",
                "\uD551 \uCE21\uC815", "\uB178\uB4DC \uBCC0\uACBD", "IP \uD655\uC778",
                new Dictionary<string, string> { { "ALL", "\uC804\uCCB4" }, { "AS", "\uC544\uC2DC\uC544" }, { "EU", "\uC720\uB7FD" }, { "NA", "\uBD81\uBBF8" }, { "SA", "\uB0A8\uBBF8" }, { "AF", "\uC544\uD504\uB9AC\uCE74" }, { "OC", "\uC624\uC138\uC544\uB2C8\uC544" } },
                new Dictionary<string, string> {
                    { "VN", "\uBCA0\uD2B8\uB0A8" }, { "JP", "\uC77C\uBCF8" }, { "SG", "\uC2F1\uAC00\uD3EC\uB974" }, { "HK", "\uD64D\uCF69" },
                    { "KR", "\uB300\uD55C\uBBFC\uAD6D" }, { "TW", "\uB300\uB9CC" }, { "IN", "\uC778\uB3C4" }, { "TH", "\uD0DC\uAD6D" }, { "AE", "\uC544\uB78D\uC5D0\uBBF8\uB9AC\uD2B8" },
                    { "UA", "\uC6B0\uD06C\uB77C\uC774\uB098" }, { "DE", "\uB3C5\uC77C" }, { "GB", "\uC601\uAD6D" }, { "NL", "\uB124\uB35C\uB780\uB4DC" },
                    { "FR", "\uD504\uB791\uC2A4" }, { "CH", "\uC2A4\uC704\uC2A4" }, { "TR", "\uD280\uB974\uD0A4\uC608" }, { "PL", "\uD3F4\uB780\uB4DC" },
                    { "US", "\uBBF8\uAD6D" }, { "CA", "\uCE90\uB098\uB2E4" }, { "MX", "\uBA55\uC2DC\uCF54" },
                    { "BR", "\uBE0C\uB77C\uC9C8" }, { "AR", "\uC544\uB974\uD5E8\uD2F0\uB098" }, { "CO", "\uCF5C\uB86C\uBE44\uC544" },
                    { "ZA", "\uB0A8\uC544\uD504\uB9AC\uCE74" }, { "EG", "\uC774\uC9D1\uD2B8" }, { "NG", "\uB098\uC774\uC9C0\uB9AC\uC544" },
                    { "AU", "\uD638\uC8FC" }, { "NZ", "\uB274\uC9C8\uB79C\uB4DC" }, { "ID", "\uC778\uB3C4\uB124\uC2DC\uC544" }
                });

            dict["uk"] = CloneWith(en, "VPN (66 \u043A\u0440\u0430\u0457\u043D)", "DNS \u043C\u0435\u043D\u0435\u0434\u0436\u0435\u0440", "+ \u041A\u043E\u043D\u0444\u0456\u0433", "\u041D\u0430\u043B\u0430\u0448\u0442.",
                "\u0413\u043E\u0442\u043E\u0432\u043E", "\u041F\u0456\u0434\u043A\u043B\u044E\u0447\u0435\u043D\u043D\u044F", "\u041F\u0456\u0434\u043A\u043B\u044E\u0447\u0435\u043D\u043E",
                "66 \u043A\u0440\u0430\u0457\u043D (\u041F\u0456\u043D\u0433 \u0431\u043B\u0438\u0436\u0447\u0435 -> \u0434\u0430\u043B\u0456)", "\u041F\u043E\u0448\u0443\u043A \u043A\u0440\u0430\u0457\u043D\u0438, \u043C\u0456\u0441\u0442\u0430 \u0430\u0431\u043E \u043A\u043E\u0434\u0443...",
                "\u041F\u0456\u043D\u0433", "\u0417\u043C\u0456\u043D\u0438\u0442\u0438 \u0432\u0443\u0437\u043E\u043B", "\u041F\u0435\u0440\u0435\u0432\u0456\u0440\u0438\u0442\u0438 IP",
                new Dictionary<string, string> { { "ALL", "\u0423\u0441\u0456" }, { "AS", "\u0410\u0437\u0456\u044F" }, { "EU", "\u0404\u0432\u0440\u043E\u043F\u0430" }, { "NA", "\u041F\u043D. \u0410\u043C\u0435\u0440\u0438\u043A\u0430" }, { "SA", "\u041F\u0434. \u0410\u043C\u0435\u0440\u0438\u043A\u0430" }, { "AF", "\u0410\u0444\u0440\u0438\u043A\u0430" }, { "OC", "\u041E\u043A\u0435\u0430\u043D\u0456\u044F" } },
                new Dictionary<string, string> {
                    { "VN", "\u0412\u02BC\u0454\u0442\u043D\u0430\u043C" }, { "JP", "\u042F\u043F\u043E\u043D\u0456\u044F" }, { "SG", "\u0421\u0456\u043D\u0433\u0430\u043F\u0443\u0440" }, { "HK", "\u0413\u043E\u043D\u043A\u043E\u043D\u0433" },
                    { "KR", "\u041F\u0456\u0432\u0434\u0435\u043D\u043D\u0430 \u041A\u043E\u0440\u0435\u044F" }, { "TW", "\u0422\u0430\u0439\u0432\u0430\u043D\u044C" }, { "IN", "\u0406\u043D\u0434\u0456\u044F" }, { "TH", "\u0422\u0430\u0457\u043B\u0430\u043D\u0434" }, { "AE", "\u041E\u0410\u0415" },
                    { "UA", "\u0423\u043A\u0440\u0430\u0457\u043D\u0430" }, { "DE", "\u041D\u0456\u043C\u0435\u0447\u0447\u0438\u043D\u0430" }, { "GB", "\u0412\u0435\u043B\u0438\u043A\u0430 \u0411\u0440\u0438\u0442\u0430\u043D\u0456\u044F" }, { "NL", "\u041D\u0456\u0434\u0435\u0440\u043B\u0430\u043D\u0434\u0438" },
                    { "FR", "\u0424\u0440\u0430\u043D\u0446\u0456\u044F" }, { "CH", "\u0428\u0432\u0435\u0439\u0446\u0430\u0440\u0456\u044F" }, { "TR", "\u0422\u0443\u0440\u0435\u0447\u0447\u0438\u043D\u0430" }, { "PL", "\u041F\u043E\u043B\u044C\u0449\u0430" },
                    { "US", "\u0421\u0428\u0410" }, { "CA", "\u041A\u0430\u043D\u0430\u0434\u0430" }, { "MX", "\u041C\u0435\u043A\u0441\u0438\u043A\u0430" },
                    { "BR", "\u0411\u0440\u0430\u0437\u0438\u043B\u0456\u044F" }, { "AR", "\u0410\u0440\u0433\u0435\u043D\u0442\u0438\u043D\u0430" }, { "CO", "\u041A\u043E\u043B\u0443\u043C\u0431\u0456\u044F" },
                    { "ZA", "\u041F\u0410\u0420" }, { "EG", "\u0404\u0433\u0438\u043F\u0435\u0442" }, { "NG", "\u041D\u0456\u0433\u0435\u0440\u0456\u044F" },
                    { "AU", "\u0410\u0432\u0441\u0442\u0440\u0430\u043B\u0456\u044F" }, { "NZ", "\u041D\u043E\u0432\u0430 \u0417\u0435\u043B\u0430\u043D\u0434\u0456\u044F" }, { "ID", "\u0406\u043D\u0434\u043E\u043D\u0435\u0437\u0456\u044F" }
                });

            dict["pt"] = CloneWith(en, "VPN (66 Pa\u00EDses)", "Trocar DNS", "+ Config", "Ajustes",
                "Pronto", "Conectando", "Conectado",
                "66 Pa\u00EDses (Ping mais baixo)", "Buscar pa\u00EDs, cidade ou c\u00F3digo (ex: Vietn\u00E3, UA, JP)...",
                "Ping", "Trocar N\u00F3", "Verificar IP",
                new Dictionary<string, string> { { "ALL", "Todos" }, { "AS", "\u00C1sia" }, { "EU", "Europa" }, { "NA", "Am. Norte" }, { "SA", "Am. Sul" }, { "AF", "\u00C1frica" }, { "OC", "Oceania" } },
                new Dictionary<string, string> {
                    { "VN", "Vietn\u00E3" }, { "JP", "Jap\u00E3o" }, { "SG", "Singapura" }, { "HK", "Hong Kong" },
                    { "KR", "Coreia do Sul" }, { "TW", "Taiwan" }, { "IN", "\u00CDndia" }, { "TH", "Tail\u00E2ndia" }, { "AE", "Emirados \u00C1rabes" },
                    { "UA", "Ucr\u00E2nia" }, { "DE", "Alemanha" }, { "GB", "Reino Unido" }, { "NL", "Pa\u00EDses Baixos" },
                    { "FR", "Fran\u00E7a" }, { "CH", "Su\u00ED\u00E7a" }, { "TR", "Turquia" }, { "PL", "Pol\u00F4nia" },
                    { "US", "Estados Unidos" }, { "CA", "Canad\u00E1" }, { "MX", "M\u00E9xico" },
                    { "BR", "Brasil" }, { "AR", "Argentina" }, { "CO", "Col\u00F4mbia" },
                    { "ZA", "\u00C1frica do Sul" }, { "EG", "Egito" }, { "NG", "Nig\u00E9ria" },
                    { "AU", "Austr\u00E1lia" }, { "NZ", "Nova Zel\u00E2ndia" }, { "ID", "Indon\u00E9sia" }
                });

            return dict;
        }

        private static UiText CloneWith(
            UiText b, string tabVpn, string tabDns, string addBtn, string settingsBtn,
            string ready, string connecting, string connected,
            string title, string searchPh, string pingBtn, string switchBtn, string ipBtn,
            Dictionary<string, string> continents, Dictionary<string, string> countries)
        {
            return new UiText
            {
                TabVpn = tabVpn,
                TabDns = tabDns,
                BtnAddConfig = addBtn,
                BtnSettings = settingsBtn,
                StatusReady = ready,
                StatusConnecting = connecting,
                StatusConnected = connected,
                TapHint = b.TapHint,
                BtnSwitchNode = switchBtn,
                BtnCheckIp = ipBtn,
                BtnCheckingIp = b.BtnCheckingIp,
                CountriesTitle = title,
                SearchPlaceholder = searchPh,
                NoSearchMatch = b.NoSearchMatch,
                BtnPing = pingBtn,
                BtnPinging = b.BtnPinging,
                SysProxyLabel = b.SysProxyLabel,
                RowConnected = b.RowConnected,
                RowConnecting = b.RowConnecting,
                NodesReadyFmt = b.NodesReadyFmt,
                DnsSectionTitle = b.DnsSectionTitle,
                DnsAdapterLabel = b.DnsAdapterLabel,
                DnsCurrentLabel = b.DnsCurrentLabel,
                DnsPresetsTitle = b.DnsPresetsTitle,
                DnsPrimaryLabel = b.DnsPrimaryLabel,
                DnsSecondaryLabel = b.DnsSecondaryLabel,
                BtnApplyXrayDns = b.BtnApplyXrayDns,
                BtnApplyWinDns = b.BtnApplyWinDns,
                BtnResetWinDns = b.BtnResetWinDns,
                BtnFlushDns = b.BtnFlushDns,
                BtnTestDnsPing = b.BtnTestDnsPing,
                DnsXrayAppliedFmt = b.DnsXrayAppliedFmt,
                DnsWinAppliedFmt = b.DnsWinAppliedFmt,
                DnsWinResetOk = b.DnsWinResetOk,
                DnsFlushedOk = b.DnsFlushedOk,
                DnsInvalidIp = b.DnsInvalidIp,
                SettingsTitle = b.SettingsTitle,
                ChkAutoStart = b.ChkAutoStart,
                ChkAutoProxy = b.ChkAutoProxy,
                ChkMinTray = b.ChkMinTray,
                BtnExportJson = b.BtnExportJson,
                BtnImportJson = b.BtnImportJson,
                BtnViewLicense = b.BtnViewLicense,
                BtnClose = b.BtnClose,
                AddConfigTitle = b.AddConfigTitle,
                AddConfigHint = b.AddConfigHint,
                BtnSaveConnect = b.BtnSaveConnect,
                BtnCancel = b.BtnCancel,
                TermsTitle = b.TermsTitle,
                TermsCheckLabel = b.TermsCheckLabel,
                BtnAcceptContinue = b.BtnAcceptContinue,
                TrayShow = b.TrayShow,
                TrayDisconnect = b.TrayDisconnect,
                TrayResetDns = b.TrayResetDns,
                TrayQuit = b.TrayQuit,
                Continents = continents,
                Countries = countries
            };
        }
    }
}
