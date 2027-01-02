using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace AeroGateDesktop
{
    public sealed class XrayEngine : IDisposable
    {
        private const string SOLISPIRIT_BASE = "https://raw.githubusercontent.com/SoliSpirit/v2ray-configs/main/Countries";
        private const string RADIKAL_BASE = "https://raw.githubusercontent.com/0xRadikal/Free-v2ray-Configs/main/Countries";
        private const string F0RC3_COUNTRY_BASE = "https://raw.githubusercontent.com/F0rc3Run/F0rc3Run/main/splitted-by-country";
        private const string F0RC3RUN_URL = "https://raw.githubusercontent.com/F0rc3Run/F0rc3Run/main/Best-Results/proxies.txt";
        private const string TESTED_URL = "https://raw.githubusercontent.com/MohammadBahemmat/V2ray-Collector/main/Tested.txt";
        private const string BARRYFAR_URL = "https://raw.githubusercontent.com/barry-far/V2ray-Config/main/All_Configs_Sub.txt";
        private const string STEAM_PROBE_URL = "https://store.steampowered.com/favicon.ico";
        private const string FALLBACK_PROBE_URL = "https://www.gstatic.com/generate_204";
        private const string GEO_TRACE_URL = "https://www.cloudflare.com/cdn-cgi/trace";

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private static readonly HashSet<string> AllowedSsMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "aes-128-gcm", "aes-256-gcm", "chacha20-ietf-poly1305", "chacha20-poly1305",
            "xchacha20-ietf-poly1305", "2022-blake3-aes-128-gcm", "2022-blake3-aes-256-gcm",
            "2022-blake3-chacha20-poly1305", "none", "plain"
        };

        private readonly string _appDataDir;
        private readonly string _binDir;
        private readonly string _dataDir;
        private readonly string _runtimeDir;
        private readonly string _xrayExePath;
        private readonly string _settingsPath;
        private readonly string _customNodesPath;

        private readonly HttpClient _http;
        private readonly JavaScriptSerializer _json;

        private readonly ConcurrentDictionary<string, CachedPool> _rawCache = new ConcurrentDictionary<string, CachedPool>();
        private readonly ConcurrentDictionary<string, CachedPool> _pingCache = new ConcurrentDictionary<string, CachedPool>();
        private readonly ConcurrentDictionary<string, CountryPingSummary> _countryPings = new ConcurrentDictionary<string, CountryPingSummary>();

        private Tuple<DateTime, List<string>> _f0rc3Cache;
        private Tuple<DateTime, List<string>> _testedCache;
        private Tuple<DateTime, List<string>> _barryCache;
        private readonly object _feedLock = new object();
        private readonly object _procLock = new object();

        private Process _activeProbeProc;
        private Process _activeTunnelProc;
        private int _connectToken;
        private string _excludedCountry = "";
        private HashSet<string> _excludedIds = new HashSet<string>();

        public string XrayVersion { get; private set; }
        public bool IsConnected { get; private set; }
        public bool IsConnecting { get; private set; }
        public VpnNode ActiveNode { get; private set; }
        public int ActiveSocksPort { get; private set; }
        public int ActiveHttpPort { get; private set; }
        public DateTime ConnectedSinceUtc { get; private set; }
        public AppSettings Settings { get; private set; }

        public event Action<string> OnConnectionStep;
        public event Action OnTunnelDropped;

        private sealed class CachedPool
        {
            public DateTime FetchedUtc;
            public List<VpnNode> Nodes;
        }

        private sealed class ProbeOutcome
        {
            public bool Ok;
            public int LatencyMs;
            public string Body;
        }

        private sealed class WaveResult
        {
            public VpnNode GeoSteamWinner;
            public VpnNode GeoFallbackWinner;
            public VpnNode AnySteamWinner;
            public VpnNode AnyFallbackWinner;
        }

        public XrayEngine()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            ServicePointManager.DefaultConnectionLimit = 128;

            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _appDataDir = Path.Combine(localApp, "AeroGateVPN-PC");
            _binDir = Path.Combine(_appDataDir, "bin");
            _dataDir = Path.Combine(_appDataDir, "data");
            _runtimeDir = Path.Combine(Path.GetTempPath(), "aerogate-pc-runtime");
            _xrayExePath = Path.Combine(_binDir, "xray.exe");
            _settingsPath = Path.Combine(_dataDir, "settings.json");
            _customNodesPath = Path.Combine(_dataDir, "custom-nodes.json");

            EnsureDir(_binDir);
            EnsureDir(_dataDir);
            EnsureDir(_runtimeDir);

            _json = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 };
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                UseProxy = false
            };
            _http = new HttpClient(handler);
            _http.Timeout = TimeSpan.FromSeconds(10);
            _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "AeroGateVPN-PC/1.0");

            Settings = LoadSettings();
            XrayVersion = "26.12.31";
            EnsureXrayExtracted();
            DetectXrayVersion();
        }

        private static void EnsureDir(string dir)
        {
            try { Directory.CreateDirectory(dir); } catch { }
        }

        public bool EnsureXrayExtracted()
        {
            EnsureDir(_binDir);
            if (File.Exists(_xrayExePath) && new FileInfo(_xrayExePath).Length > 1000000)
                return true;

            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream res = asm.GetManifestResourceStream("XrayCore.zip"))
                {
                    if (res != null)
                    {
                        using (var archive = new ZipArchive(res, ZipArchiveMode.Read))
                        {
                            foreach (var entry in archive.Entries)
                            {
                                if (string.IsNullOrEmpty(entry.Name)) continue;
                                if (entry.Name.Equals("xray.exe", StringComparison.OrdinalIgnoreCase) ||
                                    entry.Name.Equals("geoip.dat", StringComparison.OrdinalIgnoreCase) ||
                                    entry.Name.Equals("geosite.dat", StringComparison.OrdinalIgnoreCase))
                                {
                                    string dst = Path.Combine(_binDir, entry.Name);
                                    using (var es = entry.Open())
                                    using (var fs = File.Create(dst))
                                    {
                                        es.CopyTo(fs);
                                    }
                                }
                            }
                        }
                        return File.Exists(_xrayExePath);
                    }
                }
            }
            catch { }

            // Dev fallback: check sibling 1-Extension-PC\core\bin\xray.exe
            try
            {
                string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
                string[] probes = new[]
                {
                    Path.Combine(exeDir, "xray.exe"),
                    Path.Combine(exeDir, "bin", "xray.exe"),
                    Path.Combine(exeDir, "..", "1-Extension-PC", "core", "bin", "xray.exe")
                };
                foreach (string p in probes)
                {
                    if (File.Exists(p))
                    {
                        File.Copy(p, _xrayExePath, true);
                        return true;
                    }
                }
            }
            catch { }

            return File.Exists(_xrayExePath);
        }

        private void DetectXrayVersion()
        {
            try
            {
                if (!File.Exists(_xrayExePath)) return;
                var psi = new ProcessStartInfo(_xrayExePath, "version")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };
                using (var p = Process.Start(psi))
                {
                    string outStr = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(2500);
                    var m = Regex.Match(outStr, @"Xray\s+([^\s(]+)", RegexOptions.IgnoreCase);
                    if (m.Success) XrayVersion = m.Groups[1].Value;
                }
            }
            catch { }
        }

        // -------------------- Settings & Custom Nodes Storage --------------------

        public AppSettings LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsPath))
                {
                    string raw = File.ReadAllText(_settingsPath, Encoding.UTF8);
                    var s = _json.Deserialize<AppSettings>(raw);
                    if (s != null)
                    {
                        if (!WindowsNetwork.IsValidIpv4(s.DnsPrimary)) s.DnsPrimary = "1.1.1.1";
                        if (!WindowsNetwork.IsValidIpv4(s.DnsSecondary)) s.DnsSecondary = "1.0.0.1";
                        if (string.IsNullOrWhiteSpace(s.Language)) s.Language = "en";
                        if (string.IsNullOrWhiteSpace(s.LastCountry) || !Catalog.CountryMap.ContainsKey(s.LastCountry))
                            s.LastCountry = "JP";
                        return s;
                    }
                }
            }
            catch { }
            return new AppSettings();
        }

        public void SaveSettings()
        {
            try
            {
                EnsureDir(_dataDir);
                File.WriteAllText(_settingsPath, _json.Serialize(Settings), Utf8NoBom);
            }
            catch { }
        }

        public List<VpnNode> LoadCustomNodes()
        {
            var list = new List<VpnNode>();
            try
            {
                if (!File.Exists(_customNodesPath)) return list;
                string raw = File.ReadAllText(_customNodesPath, Encoding.UTF8);
                var root = _json.DeserializeObject(raw) as Dictionary<string, object>;
                if (root == null) return list;
                object arrObj;
                if (!root.TryGetValue("customNodes", out arrObj)) return list;
                var arr = arrObj as object[];
                if (arr == null) return list;
                foreach (object item in arr)
                {
                    var d = item as Dictionary<string, object>;
                    if (d == null) continue;
                    string cc = GetStr(d, "country").ToUpperInvariant();
                    string uri = GetStr(d, "rawUri");
                    if (!Catalog.CountryMap.ContainsKey(cc) || string.IsNullOrWhiteSpace(uri)) continue;
                    var parsed = ParseShareUri(uri, cc, "custom", true);
                    if (parsed != null) list.Add(parsed);
                }
            }
            catch { }
            return list;
        }

        private void SaveCustomNodes(List<VpnNode> nodes)
        {
            try
            {
                EnsureDir(_dataDir);
                var items = nodes.Select(n => new Dictionary<string, object>
                {
                    { "id", n.Id },
                    { "country", n.Country },
                    { "protocol", n.Protocol },
                    { "host", n.Host },
                    { "port", n.Port },
                    { "rawUri", n.RawUri },
                    { "label", n.Label ?? "" },
                    { "isCustom", true }
                }).ToArray();
                var payload = new Dictionary<string, object>
                {
                    { "version", 2 },
                    { "app", "AeroGateVPN" },
                    { "customNodes", items }
                };
                File.WriteAllText(_customNodesPath, _json.Serialize(payload), Utf8NoBom);
                _pingCache.Clear();
            }
            catch { }
        }

        public async Task<Tuple<int, string>> AddCustomInputAsync(string rawInput, string countryCode)
        {
            string trimmed = (rawInput ?? "").Trim();
            if (string.IsNullOrEmpty(trimmed))
                return Tuple.Create(0, "Please paste a config URI or subscription URL.");

            List<string> lines;
            if ((trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                 trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) &&
                !trimmed.Contains("\n") && !trimmed.Contains("@"))
            {
                string dl = await FetchTextAsync(trimmed, 8500).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(dl))
                    return Tuple.Create(0, "Failed to download subscription URL.");
                lines = DecodeSubscriptionLines(dl);
            }
            else
            {
                lines = DecodeSubscriptionLines(trimmed);
            }

            var existing = LoadCustomNodes();
            var existingKeys = new HashSet<string>(existing.Select(x => x.Country + "|" + x.RawUri));
            int added = 0;

            foreach (string line in lines)
            {
                var node = ParseShareUri(line, countryCode, "custom", true);
                if (node == null || BuildOutboundObject(node) == null) continue;
                string key = node.Country + "|" + node.RawUri;
                if (existingKeys.Add(key))
                {
                    existing.Insert(0, node);
                    added++;
                    if (added >= 60) break;
                }
            }

            if (added == 0)
                return Tuple.Create(0, "No valid vless://, trojan://, vmess://, or ss:// links found.");

            SaveCustomNodes(existing);
            return Tuple.Create(added, "Saved " + added + " custom config(s) for " + countryCode + ".");
        }

        public void DeleteCustomNode(string id)
        {
            var list = LoadCustomNodes().Where(x => x.Id != id).ToList();
            SaveCustomNodes(list);
        }

        public string ExportCustomNodesJson()
        {
            var nodes = LoadCustomNodes();
            var items = nodes.Select(n => new Dictionary<string, object>
            {
                { "id", n.Id },
                { "country", n.Country },
                { "protocol", n.Protocol },
                { "host", n.Host },
                { "port", n.Port },
                { "rawUri", n.RawUri },
                { "label", n.Label ?? "" },
                { "isCustom", true }
            }).ToArray();
            return _json.Serialize(new Dictionary<string, object>
            {
                { "version", 2 },
                { "app", "AeroGateVPN" },
                { "customNodes", items }
            });
        }

        public int ImportCustomNodesJson(string rawJson)
        {
            object parsedObj = _json.DeserializeObject(rawJson);
            object[] arr = parsedObj as object[];
            if (arr == null)
            {
                var dict = parsedObj as Dictionary<string, object>;
                if (dict != null)
                {
                    object o;
                    if (dict.TryGetValue("customNodes", out o) || dict.TryGetValue("servers", out o))
                        arr = o as object[];
                }
            }
            if (arr == null) return 0;

            var existing = LoadCustomNodes();
            var keys = new HashSet<string>(existing.Select(x => x.Country + "|" + x.RawUri));
            int added = 0;
            foreach (object item in arr)
            {
                var d = item as Dictionary<string, object>;
                if (d == null) continue;
                string cc = GetStr(d, "country").ToUpperInvariant();
                string uri = GetStr(d, "rawUri");
                if (!Catalog.CountryMap.ContainsKey(cc) || string.IsNullOrWhiteSpace(uri)) continue;
                var node = ParseShareUri(uri, cc, "custom", true);
                if (node == null || BuildOutboundObject(node) == null) continue;
                if (keys.Add(cc + "|" + uri))
                {
                    existing.Insert(0, node);
                    added++;
                }
            }
            if (added > 0) SaveCustomNodes(existing);
            return added;
        }

        public Dictionary<string, CountryPingSummary> GetPingSnapshot()
        {
            return _countryPings.ToDictionary(kv => kv.Key, kv => kv.Value);
        }

        // -------------------- Live Multi-Source GitHub Feeds --------------------

        private async Task<string> FetchTextAsync(string url, int timeoutMs)
        {
            try
            {
                using (var cts = new CancellationTokenSource(timeoutMs))
                {
                    using (var resp = await _http.GetAsync(url, cts.Token).ConfigureAwait(false))
                    {
                        if (!resp.IsSuccessStatusCode) return null;
                        return await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private async Task<List<string>> GetF0rc3RunLinesAsync()
        {
            lock (_feedLock)
            {
                if (_f0rc3Cache != null && (DateTime.UtcNow - _f0rc3Cache.Item1).TotalMinutes < 10)
                    return _f0rc3Cache.Item2;
            }
            string txt = await FetchTextAsync(F0RC3RUN_URL, 7500).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(txt)) return new List<string>();
            var lines = DecodeSubscriptionLines(txt);
            lock (_feedLock) { _f0rc3Cache = Tuple.Create(DateTime.UtcNow, lines); }
            return lines;
        }

        private async Task<List<string>> GetTestedLinesAsync()
        {
            lock (_feedLock)
            {
                if (_testedCache != null && (DateTime.UtcNow - _testedCache.Item1).TotalMinutes < 10)
                    return _testedCache.Item2;
            }
            string txt = await FetchTextAsync(TESTED_URL, 8000).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(txt)) return new List<string>();
            var lines = DecodeSubscriptionLines(txt);
            lock (_feedLock) { _testedCache = Tuple.Create(DateTime.UtcNow, lines); }
            return lines;
        }

        private async Task<List<string>> GetBarryFarLinesAsync()
        {
            lock (_feedLock)
            {
                if (_barryCache != null && (DateTime.UtcNow - _barryCache.Item1).TotalMinutes < 10)
                    return _barryCache.Item2;
            }
            string txt = await FetchTextAsync(BARRYFAR_URL, 9000).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(txt)) return new List<string>();
            var lines = DecodeSubscriptionLines(txt);
            lock (_feedLock) { _barryCache = Tuple.Create(DateTime.UtcNow, lines); }
            return lines;
        }

        private async Task<List<VpnNode>> GetRawNodesForCountryAsync(string countryCode, bool forceRefresh)
        {
            var custom = LoadCustomNodes().Where(n => n.Country.Equals(countryCode, StringComparison.OrdinalIgnoreCase)).ToList();
            CachedPool cached;
            if (!forceRefresh && _rawCache.TryGetValue(countryCode, out cached) &&
                (DateTime.UtcNow - cached.FetchedUtc).TotalMinutes < 10 && cached.Nodes.Count > 0)
            {
                return DedupeAndPrioritize(custom.Concat(cached.Nodes));
            }

            CountryInfo country;
            if (!Catalog.CountryMap.TryGetValue(countryCode, out country)) return custom;

            string[] kws = Catalog.CountryKeywords(countryCode);

            // Resilient 5-Repo Pull: F0rc3Run (per-country + Best) + 0xRadikal + SoliSpirit in parallel
            var tF0C = FetchTextAsync(F0RC3_COUNTRY_BASE + "/" + country.F0rc3File, 7000);
            var tRad = FetchTextAsync(RADIKAL_BASE + "/" + country.RadikalFile, 7000);
            var tSoli = FetchTextAsync(SOLISPIRIT_BASE + "/" + country.SoliSpiritFile, 7000);
            var tF0Best = GetF0rc3RunLinesAsync();
            await Task.WhenAll(tF0C, tRad, tSoli, tF0Best).ConfigureAwait(false);

            var fetched = new List<VpnNode>();

            // 1. Curated F0rc3Run Best-Results matches first
            foreach (string line in tF0Best.Result)
            {
                int hashIdx = line.IndexOf('#');
                if (hashIdx < 0) continue;
                string decodedHash = SafeUnescape(line.Substring(hashIdx + 1));
                if (kws.Any(k => decodedHash.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    var node = ParseShareUri(line, countryCode, "F0rc3Run", false);
                    if (node != null && BuildOutboundObject(node) != null)
                        fetched.Add(node);
                }
            }

            // 2. Three independent per-country repos (F0rc3Run + 0xRadikal + SoliSpirit)
            var pairList = new[]
            {
                Tuple.Create("F0rc3Run", tF0C.Result),
                Tuple.Create("0xRadikal", tRad.Result),
                Tuple.Create("SoliSpirit", tSoli.Result)
            };
            foreach (var pair in pairList)
            {
                if (string.IsNullOrWhiteSpace(pair.Item2)) continue;
                foreach (string line in DecodeSubscriptionLines(pair.Item2))
                {
                    var node = ParseShareUri(line, countryCode, pair.Item1, false);
                    if (node != null && BuildOutboundObject(node) != null)
                    {
                        fetched.Add(node);
                        if (fetched.Count >= 280) break;
                    }
                }
            }

            // 3. Long-term resilience fallback: MohammadBahemmat/Tested.txt + barry-far if distinct /24 subnets < 10
            int uniqueSubnets = fetched.Select(n => Subnet24Key(n.Host)).Distinct().Count();
            if (uniqueSubnets < 10)
            {
                var tTested = GetTestedLinesAsync();
                var tBarry = GetBarryFarLinesAsync();
                await Task.WhenAll(tTested, tBarry).ConfigureAwait(false);
                var extras = new[] { Tuple.Create("Tested", tTested.Result), Tuple.Create("BarryFar", tBarry.Result) };
                foreach (var ex in extras)
                {
                    foreach (string line in ex.Item2)
                    {
                        int hashIdx = line.IndexOf('#');
                        if (hashIdx < 0) continue;
                        string decodedHash = SafeUnescape(line.Substring(hashIdx + 1));
                        if (kws.Any(k => decodedHash.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            var node = ParseShareUri(line, countryCode, ex.Item1, false);
                            if (node != null && BuildOutboundObject(node) != null)
                            {
                                fetched.Add(node);
                                if (fetched.Count >= 220) break;
                            }
                        }
                    }
                    if (fetched.Count >= 220) break;
                }
            }

            var cleaned = DedupeAndPrioritize(fetched);
            if (cleaned.Count > 0)
                _rawCache[countryCode] = new CachedPool { FetchedUtc = DateTime.UtcNow, Nodes = cleaned };
            return DedupeAndPrioritize(custom.Concat(cleaned));
        }

        // -------------------- Stage 1: Near -> Far TCP Ping Sweep --------------------

        public async Task<Dictionary<string, CountryPingSummary>> MeasureAllCountriesPingAsync(bool forceRefresh)
        {
            var fetchSem = new SemaphoreSlim(12);
            var pingSem = new SemaphoreSlim(80);

            var tasks = Catalog.Countries.Select(async c =>
            {
                List<VpnNode> pool;
                await fetchSem.WaitAsync().ConfigureAwait(false);
                try { pool = await GetRawNodesForCountryAsync(c.Code, forceRefresh).ConfigureAwait(false); }
                finally { fetchSem.Release(); }

                if (pool.Count == 0)
                {
                    _countryPings[c.Code] = new CountryPingSummary { CountryCode = c.Code, BestPingMs = 0, AliveCount = 0, TotalCount = 0 };
                    return;
                }

                var sample = SelectDiverseSample(pool, 8);
                var measured = await SweepTcpAsync(sample, 850, pingSem).ConfigureAwait(false);
                var alive = measured.Where(n => n.LatencyMs < 9000).OrderBy(n => n.LatencyMs).ToList();

                if (alive.Count > 0)
                {
                    CachedPool prev;
                    var merged = MergePinged(alive, _pingCache.TryGetValue(c.Code, out prev) ? prev.Nodes : null);
                    _pingCache[c.Code] = new CachedPool { FetchedUtc = DateTime.UtcNow, Nodes = merged };
                }

                _countryPings[c.Code] = new CountryPingSummary
                {
                    CountryCode = c.Code,
                    BestPingMs = alive.Count > 0 ? alive[0].LatencyMs : 0,
                    AliveCount = alive.Count,
                    TotalCount = pool.Count
                };
            }).ToArray();

            await Task.WhenAll(tasks).ConfigureAwait(false);
            return GetPingSnapshot();
        }

        private async Task<List<VpnNode>> GetPingSortedNodesAsync(string countryCode, bool forceSweep)
        {
            var custom = LoadCustomNodes().Where(n => n.Country.Equals(countryCode, StringComparison.OrdinalIgnoreCase)).ToList();
            CachedPool cached;
            if (!forceSweep && _pingCache.TryGetValue(countryCode, out cached) &&
                (DateTime.UtcNow - cached.FetchedUtc).TotalMinutes < 3 && cached.Nodes.Count >= 12)
            {
                return custom.Concat(cached.Nodes)
                    .GroupBy(n => n.Id).Select(g => g.First())
                    .OrderBy(n => n.IsCustom ? 0 : 1).ThenBy(n => n.LatencyMs)
                    .ToList();
            }

            var rawPool = await GetRawNodesForCountryAsync(countryCode, false).ConfigureAwait(false);
            if (rawPool.Count == 0) return new List<VpnNode>();

            var sample = SelectDiverseSample(rawPool, 80);
            var sem = new SemaphoreSlim(55);
            var measured = await SweepTcpAsync(sample, 1100, sem).ConfigureAwait(false);
            var alive = measured.Where(n => n.LatencyMs < 9000)
                .OrderBy(n => n.IsCustom ? 0 : 1).ThenBy(n => n.LatencyMs)
                .ToList();

            var finalList = alive.Count > 0 ? alive : sample.Take(16).ToList();
            _pingCache[countryCode] = new CachedPool { FetchedUtc = DateTime.UtcNow, Nodes = finalList };
            _countryPings[countryCode] = new CountryPingSummary
            {
                CountryCode = countryCode,
                BestPingMs = alive.Count > 0 ? alive[0].LatencyMs : 0,
                AliveCount = alive.Count,
                TotalCount = rawPool.Count
            };
            return finalList;
        }

        private static async Task<List<VpnNode>> SweepTcpAsync(List<VpnNode> nodes, int timeoutMs, SemaphoreSlim sem)
        {
            var tasks = nodes.Select(async n =>
            {
                await sem.WaitAsync().ConfigureAwait(false);
                try
                {
                    int ms = await MeasureTcpMsAsync(n.Host, n.Port, timeoutMs).ConfigureAwait(false);
                    var copy = CloneNode(n);
                    copy.LatencyMs = ms;
                    return copy;
                }
                finally { sem.Release(); }
            }).ToArray();
            var res = await Task.WhenAll(tasks).ConfigureAwait(false);
            return res.ToList();
        }

        private static async Task<int> MeasureTcpMsAsync(string host, int port, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                using (var tcp = new TcpClient())
                {
                    var connectTask = tcp.ConnectAsync(host, port);
                    var done = await Task.WhenAny(connectTask, Task.Delay(timeoutMs)).ConfigureAwait(false);
                    if (done == connectTask && tcp.Connected)
                        return Math.Max(1, (int)sw.ElapsedMilliseconds);
                }
            }
            catch { }
            return 9999;
        }

        // -------------------- Stage 2: Geo-Verified + Steam Xray Racing --------------------

        public async Task<VpnNode> ConnectCountryAsync(string countryCode, bool rotate)
        {
            string code = (countryCode ?? "JP").ToUpperInvariant();
            if (!Catalog.CountryMap.ContainsKey(code))
                throw new InvalidOperationException("Unsupported country: " + code);

            if (!EnsureXrayExtracted())
                throw new InvalidOperationException("Xray-core binary could not be extracted.");

            int myToken = Interlocked.Increment(ref _connectToken);
            if (rotate && _excludedCountry == code && ActiveNode != null)
            {
                _excludedIds.Add(ActiveNode.Id);
            }
            else if (rotate && ActiveNode != null && ActiveNode.Country == code)
            {
                _excludedCountry = code;
                _excludedIds = new HashSet<string> { ActiveNode.Id };
            }
            else if (!rotate)
            {
                _excludedCountry = code;
                _excludedIds = new HashSet<string>();
            }

            StopActiveTunnel(false);
            IsConnecting = true;
            IsConnected = false;
            ActiveNode = null;

            try
            {
                EmitStep("Scanning ping near -> far (" + Catalog.CountryMap[code].NameEn + ")...");
                var candidates = (await GetPingSortedNodesAsync(code, false).ConfigureAwait(false))
                    .Where(n => !_excludedIds.Contains(n.Id)).ToList();
                if (myToken != _connectToken) return null;

                if (candidates.Count == 0)
                {
                    candidates = (await GetPingSortedNodesAsync(code, true).ConfigureAwait(false))
                        .Where(n => !_excludedIds.Contains(n.Id)).ToList();
                    if (myToken != _connectToken) return null;
                }

                if (candidates.Count == 0)
                    throw new InvalidOperationException("No responsive " + Catalog.CountryMap[code].NameEn + " nodes found.");

                var maxTest = PrioritizeDiverseSubnets(candidates, 2).Take(32).ToList();
                const int waveSize = 8;
                VpnNode winner = null;
                VpnNode bestGeoFallback = null;
                VpnNode bestAnySteam = null;
                VpnNode bestAnyFallback = null;

                for (int i = 0; i < maxTest.Count; i += waveSize)
                {
                    if (myToken != _connectToken) return null;
                    var wave = maxTest.Skip(i).Take(waveSize).ToList();
                    int minTcp = wave.Min(n => n.LatencyMs);
                    string hint = minTcp < 9000 ? (" (" + minTcp + "ms)") : "";
                    EmitStep("Verifying Xray + Steam + " + code + " IP" + hint + "...");

                    var wr = await RaceWaveAsync(wave, myToken, code).ConfigureAwait(false);
                    if (myToken != _connectToken) return null;

                    if (wr.GeoSteamWinner != null)
                    {
                        winner = wr.GeoSteamWinner;
                        break;
                    }
                    if (wr.GeoFallbackWinner != null && (bestGeoFallback == null || wr.GeoFallbackWinner.LatencyMs < bestGeoFallback.LatencyMs))
                        bestGeoFallback = wr.GeoFallbackWinner;
                    if (wr.AnySteamWinner != null && (bestAnySteam == null || wr.AnySteamWinner.LatencyMs < bestAnySteam.LatencyMs))
                        bestAnySteam = wr.AnySteamWinner;
                    if (wr.AnyFallbackWinner != null && (bestAnyFallback == null || wr.AnyFallbackWinner.LatencyMs < bestAnyFallback.LatencyMs))
                        bestAnyFallback = wr.AnyFallbackWinner;
                }

                winner = winner ?? bestGeoFallback ?? bestAnySteam ?? bestAnyFallback;
                if (winner == null)
                    throw new InvalidOperationException("No " + Catalog.CountryMap[code].NameEn + " nodes passed Xray verification.");

                EmitStep("Starting Xray tunnel (" + winner.Protocol + " · " + winner.LatencyMs + "ms)...");
                await StartMainTunnelAsync(winner).ConfigureAwait(false);
                if (myToken != _connectToken)
                {
                    StopActiveTunnel(false);
                    return null;
                }

                IsConnecting = false;
                IsConnected = true;
                ActiveNode = winner;
                ConnectedSinceUtc = DateTime.UtcNow;
                Settings.LastCountry = code;
                SaveSettings();
                return winner;
            }
            catch
            {
                if (myToken == _connectToken)
                {
                    IsConnecting = false;
                    IsConnected = false;
                    ActiveNode = null;
                }
                throw;
            }
        }

        private async Task<WaveResult> RaceWaveAsync(List<VpnNode> wave, int token, string expectedCountry)
        {
            var empty = new WaveResult();
            int basePort = FindConsecutiveFreeBasePort(wave.Count);
            List<Tuple<int, VpnNode>> mapping;
            var cfgObj = BuildMultiProbeXrayConfig(wave, basePort, out mapping);
            if (cfgObj == null || mapping.Count == 0) return empty;

            EnsureDir(_runtimeDir);
            string cfgPath = Path.Combine(_runtimeDir, "probe-" + token + "-" + DateTime.UtcNow.Ticks + ".json");
            File.WriteAllText(cfgPath, _json.Serialize(cfgObj), Utf8NoBom);

            StopProbeProc();
            Process proc = SpawnXray(cfgPath);
            lock (_procLock) { _activeProbeProc = proc; }

            try
            {
                bool ready = await WaitForPortOpenAsync(mapping[0].Item1, 1700).ConfigureAwait(false);
                if (!ready && token == _connectToken)
                {
                    KillProcessTree(proc);
                    var valid = new List<VpnNode>();
                    for (int idx = 0; idx < wave.Count; idx++)
                    {
                        List<Tuple<int, VpnNode>> sm;
                        var singleCfg = BuildMultiProbeXrayConfig(new List<VpnNode> { wave[idx] }, basePort, out sm);
                        if (singleCfg == null) continue;
                        string sp = Path.Combine(_runtimeDir, "chk-" + token + "-" + idx + ".json");
                        File.WriteAllText(sp, _json.Serialize(singleCfg), Utf8NoBom);
                        if (TestXrayConfig(sp)) valid.Add(wave[idx]);
                        TryDeleteFile(sp);
                    }
                    if (valid.Count == 0 || token != _connectToken) return empty;
                    cfgObj = BuildMultiProbeXrayConfig(valid, basePort, out mapping);
                    File.WriteAllText(cfgPath, _json.Serialize(cfgObj), Utf8NoBom);
                    proc = SpawnXray(cfgPath);
                    lock (_procLock) { _activeProbeProc = proc; }
                    ready = await WaitForPortOpenAsync(mapping[0].Item1, 2000).ConfigureAwait(false);
                    if (!ready || token != _connectToken) return empty;
                }
                if (!ready || token != _connectToken) return empty;

                var result = new WaveResult();
                var lockObj = new object();
                var tcs = new TaskCompletionSource<bool>();
                int remaining = mapping.Count;

                foreach (var item in mapping)
                {
                    int localPort = item.Item1;
                    VpnNode node = item.Item2;
                    Task ignoredTask = Task.Run(async () =>
                    {
                        try
                        {
                            var tSteam = ProbeHttpsViaHttpProxyAsync(localPort, STEAM_PROBE_URL, 3800, false);
                            var tTrace = node.IsCustom
                                ? Task.FromResult(new ProbeOutcome { Ok = true, Body = "loc=" + expectedCountry })
                                : ProbeHttpsViaHttpProxyAsync(localPort, GEO_TRACE_URL, 3600, true);
                            await Task.WhenAll(tSteam, tTrace).ConfigureAwait(false);
                            if (tcs.Task.IsCompleted || token != _connectToken) return;

                            string exitLoc = "";
                            if (tTrace.Result != null && !string.IsNullOrEmpty(tTrace.Result.Body))
                            {
                                var m = Regex.Match(tTrace.Result.Body, @"loc=([A-Z]{2})");
                                if (m.Success) exitLoc = m.Groups[1].Value;
                            }
                            bool geoMatch = node.IsCustom || (!string.IsNullOrEmpty(exitLoc) && exitLoc.Equals(expectedCountry, StringComparison.OrdinalIgnoreCase));

                            if (tSteam.Result != null && tSteam.Result.Ok)
                            {
                                var cand = CloneNode(node);
                                cand.LatencyMs = tSteam.Result.LatencyMs;
                                cand.Verified = true;
                                cand.SteamOk = true;
                                cand.ExitCountry = string.IsNullOrEmpty(exitLoc) ? expectedCountry : exitLoc;

                                if (geoMatch)
                                {
                                    lock (lockObj)
                                    {
                                        if (result.GeoSteamWinner == null) result.GeoSteamWinner = cand;
                                    }
                                    tcs.TrySetResult(true);
                                    return;
                                }
                                lock (lockObj)
                                {
                                    if (result.AnySteamWinner == null || cand.LatencyMs < result.AnySteamWinner.LatencyMs)
                                        result.AnySteamWinner = cand;
                                }
                                return;
                            }

                            var fb = await ProbeHttpsViaHttpProxyAsync(localPort, FALLBACK_PROBE_URL, 2600, false).ConfigureAwait(false);
                            if (fb != null && fb.Ok && !tcs.Task.IsCompleted && token == _connectToken)
                            {
                                var cand = CloneNode(node);
                                cand.LatencyMs = fb.LatencyMs;
                                cand.Verified = true;
                                cand.SteamOk = false;
                                cand.ExitCountry = exitLoc;
                                lock (lockObj)
                                {
                                    if (geoMatch)
                                    {
                                        if (result.GeoFallbackWinner == null || cand.LatencyMs < result.GeoFallbackWinner.LatencyMs)
                                            result.GeoFallbackWinner = cand;
                                    }
                                    else if (result.AnyFallbackWinner == null || cand.LatencyMs < result.AnyFallbackWinner.LatencyMs)
                                    {
                                        result.AnyFallbackWinner = cand;
                                    }
                                }
                            }
                        }
                        finally
                        {
                            if (Interlocked.Decrement(ref remaining) <= 0)
                                tcs.TrySetResult(true);
                        }
                    });
                }

                await tcs.Task.ConfigureAwait(false);
                return result;
            }
            finally
            {
                KillProcessTree(proc);
                StopProbeProc();
                TryDeleteFile(cfgPath);
            }
        }

        private async Task StartMainTunnelAsync(VpnNode node)
        {
            StopActiveTunnel(false);
            int socksPort = FindConsecutiveFreeBasePort(2, 10818);
            int httpPort = socksPort + 1;

            var cfg = BuildMainXrayConfig(node, socksPort, httpPort, Settings.DnsPrimary, Settings.DnsSecondary);
            if (cfg == null) throw new InvalidOperationException("Failed to build Xray config.");

            EnsureDir(_runtimeDir);
            string cfgPath = Path.Combine(_runtimeDir, "active-config.json");
            File.WriteAllText(cfgPath, _json.Serialize(cfg), Utf8NoBom);

            Process proc = SpawnXray(cfgPath);
            proc.EnableRaisingEvents = true;
            proc.Exited += (s, e) =>
            {
                bool wasMine = false;
                lock (_procLock)
                {
                    if (_activeTunnelProc == proc)
                    {
                        _activeTunnelProc = null;
                        wasMine = true;
                    }
                }
                if (wasMine)
                {
                    WindowsNetwork.ClearSystemProxyIfOwned();
                    if (IsConnected)
                    {
                        IsConnected = false;
                        ActiveNode = null;
                        var cb = OnTunnelDropped;
                        if (cb != null) cb();
                    }
                }
            };

            lock (_procLock) { _activeTunnelProc = proc; }
            ActiveSocksPort = socksPort;
            ActiveHttpPort = httpPort;

            bool ready = await WaitForPortOpenAsync(socksPort, 3500).ConfigureAwait(false);
            if (!ready)
            {
                KillProcessTree(proc);
                throw new InvalidOperationException("Xray-core failed to bind local proxy port " + socksPort + ".");
            }

            if (Settings.AutoSystemProxy)
            {
                WindowsNetwork.SetSystemProxy(true, httpPort);
            }
        }

        public void Disconnect()
        {
            Interlocked.Increment(ref _connectToken);
            StopActiveTunnel(true);
        }

        private void StopActiveTunnel(bool resetFlags)
        {
            WindowsNetwork.ClearSystemProxyIfOwned();
            StopProbeProc();
            Process p;
            lock (_procLock)
            {
                p = _activeTunnelProc;
                _activeTunnelProc = null;
            }
            if (p != null) KillProcessTree(p);
            if (resetFlags)
            {
                IsConnecting = false;
                IsConnected = false;
                ActiveNode = null;
                ActiveSocksPort = 0;
                ActiveHttpPort = 0;
            }
        }

        private void StopProbeProc()
        {
            Process p;
            lock (_procLock)
            {
                p = _activeProbeProc;
                _activeProbeProc = null;
            }
            if (p != null) KillProcessTree(p);
        }

        public async Task<IpCheckResult> CheckExitIpAsync()
        {
            bool viaVpn = IsConnected && ActiveHttpPort > 0;
            int proxyPort = viaVpn ? ActiveHttpPort : 0;

            try
            {
                var sw = Stopwatch.StartNew();
                string raw = viaVpn
                    ? (await ProbeHttpsViaHttpProxyAsync(proxyPort, "https://ipwho.is/", 7000, true).ConfigureAwait(false)).Body
                    : await FetchTextAsync("https://ipwho.is/", 6500).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    var d = _json.DeserializeObject(raw) as Dictionary<string, object>;
                    if (d != null && !string.IsNullOrEmpty(GetStr(d, "ip")))
                    {
                        var conn = d.ContainsKey("connection") ? d["connection"] as Dictionary<string, object> : null;
                        return new IpCheckResult
                        {
                            Ip = GetStr(d, "ip"),
                            Country = GetStr(d, "country"),
                            CountryCode = GetStr(d, "country_code"),
                            City = GetStr(d, "city"),
                            Isp = conn != null ? GetStr(conn, "isp") : GetStr(d, "isp"),
                            LatencyMs = Math.Max(1, sw.ElapsedMilliseconds),
                            ViaVpn = viaVpn
                        };
                    }
                }
            }
            catch { }

            try
            {
                var sw = Stopwatch.StartNew();
                string raw = viaVpn
                    ? (await ProbeHttpsViaHttpProxyAsync(proxyPort, "https://api.country.is/", 6000, true).ConfigureAwait(false)).Body
                    : await FetchTextAsync("https://api.country.is/", 6000).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    var d = _json.DeserializeObject(raw) as Dictionary<string, object>;
                    if (d != null && !string.IsNullOrEmpty(GetStr(d, "ip")))
                    {
                        string cc = GetStr(d, "country");
                        CountryInfo ci;
                        return new IpCheckResult
                        {
                            Ip = GetStr(d, "ip"),
                            Country = Catalog.CountryMap.TryGetValue(cc, out ci) ? ci.NameEn : cc,
                            CountryCode = cc,
                            City = "",
                            Isp = viaVpn ? "Xray Tunnel" : "Direct",
                            LatencyMs = Math.Max(1, sw.ElapsedMilliseconds),
                            ViaVpn = viaVpn
                        };
                    }
                }
            }
            catch { }

            return null;
        }

        public async Task<string> ProbeSteamCurrencyViaActiveProxyAsync()
        {
            if (!IsConnected || ActiveHttpPort <= 0) return "";
            var res = await ProbeHttpsViaHttpProxyAsync(
                ActiveHttpPort,
                "https://store.steampowered.com/api/appdetails?appids=292030&filters=price_overview",
                7000, true).ConfigureAwait(false);
            if (res == null || string.IsNullOrEmpty(res.Body)) return "";
            var mc = Regex.Match(res.Body, @"""currency""\s*:\s*""([A-Z]{3})""");
            var mp = Regex.Match(res.Body, @"""final_formatted""\s*:\s*""([^""]+)""");
            if (mc.Success) return mc.Groups[1].Value + (mp.Success ? (" (" + mp.Groups[1].Value + ")") : "");
            return "";
        }

        // -------------------- Low-Level HTTPS-over-HTTP-Proxy Probe --------------------

        private static async Task<ProbeOutcome> ProbeHttpsViaHttpProxyAsync(int proxyPort, string urlStr, int timeoutMs, bool readBody)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var uri = new Uri(urlStr);
                string host = uri.Host;
                int port = uri.Port > 0 ? uri.Port : 443;
                string reqPath = uri.PathAndQuery;

                using (var cts = new CancellationTokenSource(timeoutMs))
                using (var tcp = new TcpClient())
                {
                    var connectTask = tcp.ConnectAsync("127.0.0.1", proxyPort);
                    if (await Task.WhenAny(connectTask, Task.Delay(timeoutMs, cts.Token)).ConfigureAwait(false) != connectTask || !tcp.Connected)
                        return new ProbeOutcome { Ok = false, LatencyMs = 9999 };

                    var ns = tcp.GetStream();
                    ns.ReadTimeout = timeoutMs;
                    ns.WriteTimeout = timeoutMs;

                    byte[] connectBytes = Encoding.ASCII.GetBytes("CONNECT " + host + ":" + port + " HTTP/1.1\r\nHost: " + host + ":" + port + "\r\n\r\n");
                    await ns.WriteAsync(connectBytes, 0, connectBytes.Length, cts.Token).ConfigureAwait(false);

                    string connectResp = await ReadHeadersAsync(ns, cts.Token).ConfigureAwait(false);
                    if (string.IsNullOrEmpty(connectResp) || !connectResp.Contains(" 200"))
                        return new ProbeOutcome { Ok = false, LatencyMs = 9999 };

                    using (var ssl = new SslStream(ns, false, (object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors errs) => true))
                    {
                        var authTask = ssl.AuthenticateAsClientAsync(host, null, SslProtocols.Tls12 | SslProtocols.Tls11 | SslProtocols.Tls, false);
                        if (await Task.WhenAny(authTask, Task.Delay(timeoutMs, cts.Token)).ConfigureAwait(false) != authTask)
                            return new ProbeOutcome { Ok = false, LatencyMs = 9999 };
                        await authTask.ConfigureAwait(false);

                        string httpReq = "GET " + reqPath + " HTTP/1.1\r\nHost: " + host + "\r\nUser-Agent: Mozilla/5.0 AeroGateVPN-PC/1.0\r\nAccept: */*\r\nConnection: close\r\n\r\n";
                        byte[] reqBytes = Encoding.ASCII.GetBytes(httpReq);
                        await ssl.WriteAsync(reqBytes, 0, reqBytes.Length, cts.Token).ConfigureAwait(false);
                        await ssl.FlushAsync(cts.Token).ConfigureAwait(false);

                        var ms = new MemoryStream();
                        byte[] buf = new byte[4096];
                        int maxBytes = readBody ? 65536 : 256;
                        while (ms.Length < maxBytes)
                        {
                            var readTask = ssl.ReadAsync(buf, 0, buf.Length, cts.Token);
                            var done = await Task.WhenAny(readTask, Task.Delay(Math.Max(300, timeoutMs - (int)sw.ElapsedMilliseconds), cts.Token)).ConfigureAwait(false);
                            if (done != readTask) break;
                            int n = await readTask.ConfigureAwait(false);
                            if (n <= 0) break;
                            ms.Write(buf, 0, n);
                            if (!readBody && ms.Length >= 16) break;
                        }

                        string raw = Encoding.UTF8.GetString(ms.ToArray());
                        var mCode = Regex.Match(raw, @"^HTTP/\d\.\d\s+(\d{3})");
                        int code = mCode.Success ? int.Parse(mCode.Groups[1].Value) : 0;
                        bool ok = code >= 200 && code < 400;
                        string body = "";
                        int sep = raw.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                        if (sep >= 0) body = raw.Substring(sep + 4);
                        return new ProbeOutcome
                        {
                            Ok = ok,
                            LatencyMs = Math.Max(1, (int)sw.ElapsedMilliseconds),
                            Body = DecodeChunkedIfNeeded(raw, sep, body)
                        };
                    }
                }
            }
            catch
            {
                return new ProbeOutcome { Ok = false, LatencyMs = 9999 };
            }
        }

        private static string DecodeChunkedIfNeeded(string raw, int sep, string body)
        {
            if (sep < 0 || string.IsNullOrEmpty(body)) return body;
            string headers = raw.Substring(0, sep);
            if (headers.IndexOf("Transfer-Encoding: chunked", StringComparison.OrdinalIgnoreCase) < 0)
                return body;
            try
            {
                var sb = new StringBuilder();
                int pos = 0;
                while (pos < body.Length)
                {
                    int lineEnd = body.IndexOf("\r\n", pos, StringComparison.Ordinal);
                    if (lineEnd < 0) break;
                    string hex = body.Substring(pos, lineEnd - pos).Split(';')[0].Trim();
                    int len;
                    if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out len) || len <= 0) break;
                    pos = lineEnd + 2;
                    if (pos + len > body.Length) { sb.Append(body.Substring(pos)); break; }
                    sb.Append(body.Substring(pos, len));
                    pos += len + 2;
                }
                return sb.ToString();
            }
            catch { return body; }
        }

        private static async Task<string> ReadHeadersAsync(NetworkStream ns, CancellationToken ct)
        {
            var sb = new StringBuilder();
            byte[] b = new byte[1];
            while (sb.Length < 2048)
            {
                int n = await ns.ReadAsync(b, 0, 1, ct).ConfigureAwait(false);
                if (n <= 0) break;
                sb.Append((char)b[0]);
                if (sb.Length >= 4 && sb.ToString(sb.Length - 4, 4) == "\r\n\r\n") break;
            }
            return sb.ToString();
        }

        // -------------------- Xray-core 26.12.31 URI Parser & Config Builder --------------------

        public static List<string> DecodeSubscriptionLines(string raw)
        {
            string trimmed = (raw ?? "").Trim();
            if (string.IsNullOrEmpty(trimmed)) return new List<string>();
            bool hasScheme = Regex.IsMatch(trimmed, @"(vless|trojan|vmess|ss|socks5?|https?)://", RegexOptions.IgnoreCase);
            string content = hasScheme ? trimmed : DecodeBase64Flexible(trimmed);
            return content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.StartsWith("#"))
                .ToList();
        }

        public static string DecodeBase64Flexible(string input)
        {
            try
            {
                string cleaned = Regex.Replace((input ?? "").Trim().Replace('-', '+').Replace('_', '/'), @"\s+", "");
                int mod = cleaned.Length % 4;
                if (mod == 2) cleaned += "==";
                else if (mod == 3) cleaned += "=";
                return Encoding.UTF8.GetString(Convert.FromBase64String(cleaned));
            }
            catch { return input ?? ""; }
        }

        public VpnNode ParseShareUri(string rawUri, string countryCode, string source, bool isCustom)
        {
            string s = (rawUri ?? "").Trim();
            if (string.IsNullOrEmpty(s)) return null;
            int schemeIdx = s.IndexOf("://", StringComparison.Ordinal);
            if (schemeIdx <= 0) return null;
            string scheme = s.Substring(0, schemeIdx).ToLowerInvariant();
            string proto;
            switch (scheme)
            {
                case "vless": proto = "VLESS"; break;
                case "trojan": proto = "TROJAN"; break;
                case "vmess": proto = "VMESS"; break;
                case "ss": case "shadowsocks": proto = "SHADOWSOCKS"; break;
                case "socks": case "socks5": case "socks5h": proto = "SOCKS5"; break;
                case "http": case "https": proto = "HTTP"; break;
                default: return null;
            }

            try
            {
                if (proto == "VMESS")
                {
                    string jsonStr = DecodeBase64Flexible(s.Substring(8).Split('#')[0].Trim());
                    var obj = _json.DeserializeObject(jsonStr) as Dictionary<string, object>;
                    if (obj == null) return null;
                    string host = GetStr(obj, "add");
                    int port = GetInt(obj, "port", 0);
                    string id = GetStr(obj, "id");
                    if (!IsValidRemoteHost(host) || port < 1 || port > 65535 || string.IsNullOrEmpty(id)) return null;
                    return MakeNode(countryCode, proto, host, port, s, GetStr(obj, "ps"), source, isCustom);
                }

                if (proto == "SHADOWSOCKS")
                {
                    string host, method, password, label;
                    int port;
                    if (!ParseSsParts(s, out host, out port, out method, out password, out label)) return null;
                    if (!IsValidRemoteHost(host) || port < 1 || port > 65535) return null;
                    if (!AllowedSsMethods.Contains(method) || string.IsNullOrEmpty(password)) return null;
                    return MakeNode(countryCode, proto, host, port, s, label, source, isCustom);
                }

                Uri u;
                if (!Uri.TryCreate(s, UriKind.Absolute, out u)) return null;
                string h = u.Host.Trim('[', ']');
                int pt = u.Port;
                if (pt <= 0) pt = (scheme == "https" || proto == "VLESS" || proto == "TROJAN") ? 443 : 80;
                if (!IsValidRemoteHost(h) || pt < 1 || pt > 65535) return null;
                if ((proto == "VLESS" || proto == "TROJAN") && string.IsNullOrEmpty(u.UserInfo)) return null;
                string lbl = string.IsNullOrEmpty(u.Fragment) ? "" : SafeUnescape(u.Fragment.TrimStart('#'));
                return MakeNode(countryCode, proto, h, pt, s, lbl, source, isCustom);
            }
            catch { return null; }
        }

        private static VpnNode MakeNode(string cc, string proto, string host, int port, string uri, string label, string source, bool isCustom)
        {
            string id = cc + ":" + proto + ":" + host + ":" + port + ":" + Math.Abs(uri.GetHashCode()).ToString("x");
            return new VpnNode
            {
                Id = id,
                Country = cc,
                Protocol = proto,
                Host = host,
                Port = port,
                RawUri = uri,
                Label = label ?? "",
                LatencyMs = 9999,
                Source = source,
                IsCustom = isCustom
            };
        }

        private static bool ParseSsParts(string rawUri, out string host, out int port, out string method, out string password, out string label)
        {
            host = ""; port = 0; method = ""; password = ""; label = "";
            string rest = rawUri.Substring(5);
            int hashIdx = rest.IndexOf('#');
            if (hashIdx >= 0)
            {
                label = SafeUnescape(rest.Substring(hashIdx + 1)).Trim();
                rest = rest.Substring(0, hashIdx);
            }
            int qIdx = rest.IndexOf('?');
            if (qIdx >= 0) rest = rest.Substring(0, qIdx);
            rest = rest.Trim();

            if (rest.Contains("@"))
            {
                int at = rest.LastIndexOf('@');
                string userPart = SafeUnescape(rest.Substring(0, at));
                string hostPart = rest.Substring(at + 1);
                if (!SplitHostPort(hostPart, out host, out port)) return false;
                string cred = userPart.Contains(":") ? userPart : DecodeBase64Flexible(userPart);
                int col = cred.IndexOf(':');
                if (col <= 0) return false;
                method = cred.Substring(0, col).Trim();
                password = cred.Substring(col + 1);
                return true;
            }
            else
            {
                string decoded = DecodeBase64Flexible(rest);
                int at = decoded.LastIndexOf('@');
                if (at <= 0) return false;
                string cred = decoded.Substring(0, at);
                string hostPart = decoded.Substring(at + 1);
                if (!SplitHostPort(hostPart, out host, out port)) return false;
                int col = cred.IndexOf(':');
                if (col <= 0) return false;
                method = cred.Substring(0, col).Trim();
                password = cred.Substring(col + 1);
                return true;
            }
        }

        private static bool SplitHostPort(string authority, out string host, out int port)
        {
            host = ""; port = 0;
            string s = (authority ?? "").Trim();
            if (s.StartsWith("["))
            {
                int close = s.IndexOf(']');
                if (close < 0) return false;
                host = s.Substring(1, close - 1);
                return int.TryParse(s.Substring(close + 1).TrimStart(':'), out port) && port >= 1 && port <= 65535;
            }
            int idx = s.LastIndexOf(':');
            if (idx <= 0) return false;
            host = s.Substring(0, idx);
            return int.TryParse(s.Substring(idx + 1), out port) && port >= 1 && port <= 65535;
        }

        private Dictionary<string, object> BuildOutboundObject(VpnNode node, string tag = "proxy")
        {
            try
            {
                if (node.Protocol == "VMESS")
                {
                    string jsonStr = DecodeBase64Flexible(node.RawUri.Substring(8).Split('#')[0].Trim());
                    var obj = _json.DeserializeObject(jsonStr) as Dictionary<string, object>;
                    if (obj == null) return null;
                    string uuid = GetStr(obj, "id");
                    if (string.IsNullOrEmpty(uuid)) return null;
                    string netType = (GetStr(obj, "net") ?? "tcp").ToLowerInvariant();
                    if (string.IsNullOrEmpty(netType)) netType = "tcp";
                    string sec = GetStr(obj, "tls").Equals("tls", StringComparison.OrdinalIgnoreCase) ? "tls" : "none";
                    string sni = FirstNonEmpty(GetStr(obj, "sni"), GetStr(obj, "host"), node.Host);
                    var stream = BuildStreamSettings(netType, sec, sni, GetStr(obj, "host"), GetStr(obj, "path"), "", "", "", GetStr(obj, "fp"), GetStr(obj, "alpn"));
                    return new Dictionary<string, object>
                    {
                        { "tag", tag },
                        { "protocol", "vmess" },
                        { "settings", new Dictionary<string, object> {
                            { "address", node.Host },
                            { "port", node.Port },
                            { "id", uuid },
                            { "security", FirstNonEmpty(GetStr(obj, "scy"), "auto") }
                        }},
                        { "streamSettings", stream }
                    };
                }

                if (node.Protocol == "SHADOWSOCKS")
                {
                    string h, method, pw, lbl;
                    int pt;
                    if (!ParseSsParts(node.RawUri, out h, out pt, out method, out pw, out lbl)) return null;
                    return new Dictionary<string, object>
                    {
                        { "tag", tag },
                        { "protocol", "shadowsocks" },
                        { "settings", new Dictionary<string, object> {
                            { "address", h },
                            { "port", pt },
                            { "method", method },
                            { "password", pw }
                        }}
                    };
                }

                var u = new Uri(node.RawUri);
                var q = ParseQuery(u.Query);
                string userInfo = SafeUnescape(u.UserInfo);

                if (node.Protocol == "VLESS")
                {
                    string uuid = userInfo.Split(':')[0];
                    if (string.IsNullOrEmpty(uuid)) return null;
                    string netType = FirstNonEmpty(GetQ(q, "type"), "tcp").ToLowerInvariant();
                    string sec = FirstNonEmpty(GetQ(q, "security"), "none").ToLowerInvariant();
                    string pbk = GetQ(q, "pbk");
                    if (sec == "reality" && string.IsNullOrEmpty(pbk)) return null;
                    string flow = (sec == "reality" || sec == "tls") ? GetQ(q, "flow") : "";
                    string sni = FirstNonEmpty(GetQ(q, "sni"), GetQ(q, "host"), node.Host);
                    var settings = new Dictionary<string, object>
                    {
                        { "address", node.Host },
                        { "port", node.Port },
                        { "id", uuid },
                        { "encryption", FirstNonEmpty(GetQ(q, "encryption"), "none") }
                    };
                    if (!string.IsNullOrEmpty(flow)) settings["flow"] = flow;
                    var stream = BuildStreamSettings(netType, sec, sni, GetQ(q, "host"),
                        FirstNonEmpty(GetQ(q, "path"), GetQ(q, "serviceName")), pbk, GetQ(q, "sid"), GetQ(q, "spx"), GetQ(q, "fp"), GetQ(q, "alpn"));
                    return new Dictionary<string, object>
                    {
                        { "tag", tag },
                        { "protocol", "vless" },
                        { "settings", settings },
                        { "streamSettings", stream }
                    };
                }

                if (node.Protocol == "TROJAN")
                {
                    if (string.IsNullOrEmpty(userInfo)) return null;
                    string netType = FirstNonEmpty(GetQ(q, "type"), "tcp").ToLowerInvariant();
                    string sec = FirstNonEmpty(GetQ(q, "security"), "tls").ToLowerInvariant();
                    string pbk = GetQ(q, "pbk");
                    if (sec == "reality" && string.IsNullOrEmpty(pbk)) return null;
                    string sni = FirstNonEmpty(GetQ(q, "sni"), GetQ(q, "host"), node.Host);
                    var stream = BuildStreamSettings(netType, sec, sni, GetQ(q, "host"),
                        FirstNonEmpty(GetQ(q, "path"), GetQ(q, "serviceName")), pbk, GetQ(q, "sid"), GetQ(q, "spx"), GetQ(q, "fp"), GetQ(q, "alpn"));
                    return new Dictionary<string, object>
                    {
                        { "tag", tag },
                        { "protocol", "trojan" },
                        { "settings", new Dictionary<string, object> {
                            { "address", node.Host },
                            { "port", node.Port },
                            { "password", userInfo }
                        }},
                        { "streamSettings", stream }
                    };
                }

                if (node.Protocol == "SOCKS5" || node.Protocol == "HTTP")
                {
                    var sObj = new Dictionary<string, object> { { "address", node.Host }, { "port", node.Port } };
                    if (!string.IsNullOrEmpty(userInfo) && userInfo.Contains(":"))
                    {
                        int c = userInfo.IndexOf(':');
                        sObj["user"] = userInfo.Substring(0, c);
                        sObj["pass"] = userInfo.Substring(c + 1);
                    }
                    return new Dictionary<string, object>
                    {
                        { "tag", tag },
                        { "protocol", node.Protocol == "SOCKS5" ? "socks" : "http" },
                        { "settings", sObj }
                    };
                }
            }
            catch { }
            return null;
        }

        private static Dictionary<string, object> BuildStreamSettings(
            string netType, string sec, string sni, string hostHdr, string pathOrSvc,
            string pbk, string sid, string spx, string fp, string alpn)
        {
            string network = netType;
            if (network == "splithttp") network = "xhttp";
            if (network != "tcp" && network != "raw" && network != "ws" && network != "grpc" && network != "xhttp" && network != "httpupgrade")
                network = "tcp";

            var stream = new Dictionary<string, object>
            {
                { "network", network },
                { "security", (sec == "tls" || sec == "reality") ? sec : "none" }
            };

            if (sec == "tls")
            {
                var tlsObj = new Dictionary<string, object>
                {
                    { "serverName", sni },
                    { "fingerprint", FirstNonEmpty(fp, "chrome") }
                };
                if (!string.IsNullOrEmpty(alpn))
                {
                    var parts = alpn.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
                    if (parts.Length > 0) tlsObj["alpn"] = parts;
                }
                stream["tlsSettings"] = tlsObj;
            }
            else if (sec == "reality")
            {
                var rObj = new Dictionary<string, object>
                {
                    { "serverName", sni },
                    { "fingerprint", FirstNonEmpty(fp, "chrome") },
                    { "publicKey", pbk },
                    { "shortId", sid ?? "" },
                    { "spiderX", FirstNonEmpty(spx, "/") }
                };
                stream["realitySettings"] = rObj;
            }

            if (network == "ws")
            {
                var ws = new Dictionary<string, object> { { "path", FirstNonEmpty(pathOrSvc, "/") } };
                if (!string.IsNullOrEmpty(hostHdr)) ws["host"] = hostHdr;
                stream["wsSettings"] = ws;
            }
            else if (network == "grpc")
            {
                stream["grpcSettings"] = new Dictionary<string, object> { { "serviceName", pathOrSvc ?? "" } };
            }
            else if (network == "xhttp")
            {
                var xh = new Dictionary<string, object> { { "path", FirstNonEmpty(pathOrSvc, "/") } };
                if (!string.IsNullOrEmpty(hostHdr)) xh["host"] = hostHdr;
                stream["xhttpSettings"] = xh;
            }
            else if (network == "httpupgrade")
            {
                var hu = new Dictionary<string, object> { { "path", FirstNonEmpty(pathOrSvc, "/") } };
                if (!string.IsNullOrEmpty(hostHdr)) hu["host"] = hostHdr;
                stream["httpupgradeSettings"] = hu;
            }

            return stream;
        }

        private Dictionary<string, object> BuildMultiProbeXrayConfig(List<VpnNode> nodes, int basePort, out List<Tuple<int, VpnNode>> mapping)
        {
            mapping = new List<Tuple<int, VpnNode>>();
            var inbounds = new List<object>();
            var outbounds = new List<object>();
            var rules = new List<object>();

            int port = basePort;
            for (int i = 0; i < nodes.Count; i++)
            {
                string outTag = "p_" + i;
                var ob = BuildOutboundObject(nodes[i], outTag);
                if (ob == null) continue;
                string inTag = "in_" + i;
                inbounds.Add(new Dictionary<string, object>
                {
                    { "tag", inTag },
                    { "listen", "127.0.0.1" },
                    { "port", port },
                    { "protocol", "http" }
                });
                outbounds.Add(ob);
                rules.Add(new Dictionary<string, object>
                {
                    { "type", "field" },
                    { "inboundTag", new[] { inTag } },
                    { "outboundTag", outTag }
                });
                mapping.Add(Tuple.Create(port, nodes[i]));
                port++;
            }

            if (mapping.Count == 0) return null;
            return new Dictionary<string, object>
            {
                { "log", new Dictionary<string, object> { { "loglevel", "none" } } },
                { "inbounds", inbounds },
                { "outbounds", outbounds },
                { "routing", new Dictionary<string, object> { { "domainStrategy", "AsIs" }, { "rules", rules } } }
            };
        }

        private Dictionary<string, object> BuildMainXrayConfig(VpnNode node, int socksPort, int httpPort, string dnsPrimary, string dnsSecondary)
        {
            var ob = BuildOutboundObject(node, "proxy");
            if (ob == null) return null;
            var dnsServers = new List<string>();
            dnsServers.Add(WindowsNetwork.IsValidIpv4(dnsPrimary) ? dnsPrimary.Trim() : "1.1.1.1");
            if (WindowsNetwork.IsValidIpv4(dnsSecondary) && dnsSecondary.Trim() != dnsServers[0])
                dnsServers.Add(dnsSecondary.Trim());
            if (!dnsServers.Contains("8.8.8.8")) dnsServers.Add("8.8.8.8");

            return new Dictionary<string, object>
            {
                { "log", new Dictionary<string, object> { { "loglevel", "warning" } } },
                { "dns", new Dictionary<string, object> { { "servers", dnsServers } } },
                { "inbounds", new object[] {
                    new Dictionary<string, object> {
                        { "tag", "socks-in" }, { "listen", "127.0.0.1" }, { "port", socksPort },
                        { "protocol", "socks" },
                        { "settings", new Dictionary<string, object> { { "udp", true } } },
                        { "sniffing", new Dictionary<string, object> { { "enabled", true }, { "destOverride", new[] { "http", "tls", "quic" } } } }
                    },
                    new Dictionary<string, object> {
                        { "tag", "http-in" }, { "listen", "127.0.0.1" }, { "port", httpPort },
                        { "protocol", "http" },
                        { "sniffing", new Dictionary<string, object> { { "enabled", true }, { "destOverride", new[] { "http", "tls", "quic" } } } }
                    }
                }},
                { "outbounds", new object[] {
                    ob,
                    new Dictionary<string, object> { { "tag", "direct" }, { "protocol", "freedom" } },
                    new Dictionary<string, object> { { "tag", "block" }, { "protocol", "blackhole" } }
                }},
                { "routing", new Dictionary<string, object> {
                    { "domainStrategy", "IPIfNonMatch" },
                    { "rules", new object[] {
                        // Block QUIC UDP/443 so Steam & regional top-up portals use clean TLS over TCP
                        new Dictionary<string, object> { { "type", "field" }, { "network", "udp" }, { "port", "443" }, { "outboundTag", "block" } },
                        new Dictionary<string, object> { { "type", "field" }, { "ip", new[] { "127.0.0.0/8", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16" } }, { "outboundTag", "direct" } },
                        new Dictionary<string, object> { { "type", "field" }, { "network", "tcp,udp" }, { "outboundTag", "proxy" } }
                    }}
                }}
            };
        }

        // -------------------- Process, Port & Pool Helpers --------------------

        private Process SpawnXray(string cfgPath)
        {
            var psi = new ProcessStartInfo(_xrayExePath, "run -c \"" + cfgPath + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = _binDir
            };
            return Process.Start(psi);
        }

        private bool TestXrayConfig(string cfgPath)
        {
            try
            {
                var psi = new ProcessStartInfo(_xrayExePath, "run -test -c \"" + cfgPath + "\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = _binDir
                };
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit(1400);
                    return p.HasExited && p.ExitCode == 0;
                }
            }
            catch { return false; }
        }

        private static void KillProcessTree(Process p)
        {
            if (p == null) return;
            try { if (!p.HasExited) p.Kill(); } catch { }
            try { p.Dispose(); } catch { }
        }

        private static async Task<bool> WaitForPortOpenAsync(int port, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                try
                {
                    using (var tcp = new TcpClient())
                    {
                        var t = tcp.ConnectAsync("127.0.0.1", port);
                        if (await Task.WhenAny(t, Task.Delay(180)).ConfigureAwait(false) == t && tcp.Connected)
                            return true;
                    }
                }
                catch { }
                await Task.Delay(90).ConfigureAwait(false);
            }
            return false;
        }

        private static int FindConsecutiveFreeBasePort(int count, int startBase = 19400)
        {
            for (int b = startBase; b < startBase + 800; b += Math.Max(2, count))
            {
                bool allFree = true;
                var listeners = new List<TcpListener>();
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        var l = new TcpListener(IPAddress.Loopback, b + i);
                        l.Start();
                        listeners.Add(l);
                    }
                }
                catch { allFree = false; }
                finally
                {
                    foreach (var l in listeners) { try { l.Stop(); } catch { } }
                }
                if (allFree) return b;
            }
            return startBase;
        }

        private static string Subnet24Key(string host)
        {
            var m = Regex.Match(host ?? "", @"^(\d+\.\d+\.\d+)\.\d+$");
            return m.Success ? m.Groups[1].Value : (host ?? "").ToLowerInvariant();
        }

        private static List<VpnNode> PrioritizeDiverseSubnets(List<VpnNode> nodes, int maxPerSubnet)
        {
            var primary = new List<VpnNode>();
            var overflow = new List<VpnNode>();
            var counts = new Dictionary<string, int>();
            foreach (var n in nodes)
            {
                if (n.IsCustom) { primary.Add(n); continue; }
                string key = Subnet24Key(n.Host);
                int c;
                counts.TryGetValue(key, out c);
                if (c < maxPerSubnet)
                {
                    counts[key] = c + 1;
                    primary.Add(n);
                }
                else overflow.Add(n);
            }
            primary.AddRange(overflow);
            return primary;
        }

        private static List<VpnNode> SelectDiverseSample(List<VpnNode> pool, int maxCount)
        {
            var ordered = PrioritizeDiverseSubnets(pool, 2);
            if (ordered.Count <= maxCount) return ordered;
            var result = ordered.Where(n => n.IsCustom).ToList();
            var byProto = ordered.Where(n => !n.IsCustom).GroupBy(n => n.Protocol).ToDictionary(g => g.Key, g => g.ToList());
            string[] order = new[] { "VLESS", "TROJAN", "SHADOWSOCKS", "VMESS", "SOCKS5", "HTTP" };
            int idx = 0;
            while (result.Count < maxCount)
            {
                bool added = false;
                foreach (string p in order)
                {
                    List<VpnNode> list;
                    if (byProto.TryGetValue(p, out list) && idx < list.Count)
                    {
                        result.Add(list[idx]);
                        added = true;
                        if (result.Count >= maxCount) break;
                    }
                }
                if (!added) break;
                idx++;
            }
            return result;
        }

        private static List<VpnNode> DedupeAndPrioritize(IEnumerable<VpnNode> nodes)
        {
            var seen = new HashSet<string>();
            var list = new List<VpnNode>();
            foreach (var n in nodes)
            {
                string key = n.Protocol + ":" + n.Host.ToLowerInvariant() + ":" + n.Port;
                if (n.IsCustom || seen.Add(key)) list.Add(n);
            }
            return list.OrderBy(n => n.IsCustom ? 0 : 1)
                .ThenBy(n => ProtoRank(n.Protocol))
                .ThenBy(n => n.LatencyMs)
                .ToList();
        }

        private static List<VpnNode> MergePinged(List<VpnNode> fresh, List<VpnNode> prev)
        {
            var map = new Dictionary<string, VpnNode>();
            foreach (var n in fresh) map[n.Id] = n;
            if (prev != null)
            {
                foreach (var n in prev)
                    if (!map.ContainsKey(n.Id)) map[n.Id] = n;
            }
            return map.Values.OrderBy(n => n.IsCustom ? 0 : 1).ThenBy(n => n.LatencyMs).Take(80).ToList();
        }

        private static int ProtoRank(string proto)
        {
            switch (proto)
            {
                case "VLESS": return 0;
                case "TROJAN": return 1;
                case "SHADOWSOCKS": return 2;
                case "VMESS": return 3;
                case "SOCKS5": return 4;
                default: return 5;
            }
        }

        private static bool IsValidRemoteHost(string host)
        {
            if (string.IsNullOrWhiteSpace(host)) return false;
            string h = host.Trim().ToLowerInvariant();
            if (h == "localhost" || h == "127.0.0.1" || h == "0.0.0.0" || h == "::1") return false;
            if (h.StartsWith("127.") || h.StartsWith("10.") || h.StartsWith("192.168.")) return false;
            return true;
        }

        private static VpnNode CloneNode(VpnNode n)
        {
            return new VpnNode
            {
                Id = n.Id, Country = n.Country, Protocol = n.Protocol, Host = n.Host, Port = n.Port,
                RawUri = n.RawUri, Label = n.Label, LatencyMs = n.LatencyMs, Source = n.Source,
                IsCustom = n.IsCustom, Verified = n.Verified, SteamOk = n.SteamOk, ExitCountry = n.ExitCountry
            };
        }

        private static Dictionary<string, string> ParseQuery(string query)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query)) return dict;
            string q = query.TrimStart('?');
            foreach (string part in q.Split('&'))
            {
                if (string.IsNullOrEmpty(part)) continue;
                int eq = part.IndexOf('=');
                if (eq > 0)
                    dict[SafeUnescape(part.Substring(0, eq))] = SafeUnescape(part.Substring(eq + 1));
            }
            return dict;
        }

        private static string GetQ(Dictionary<string, string> q, string key)
        {
            string v;
            return q.TryGetValue(key, out v) ? v : "";
        }

        private static string GetStr(Dictionary<string, object> d, string key)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null) return v.ToString().Trim();
            return "";
        }

        private static int GetInt(Dictionary<string, object> d, string key, int def)
        {
            int n;
            return int.TryParse(GetStr(d, key), out n) ? n : def;
        }

        private static string FirstNonEmpty(params string[] vals)
        {
            foreach (string v in vals)
                if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
            return "";
        }

        private static string SafeUnescape(string s)
        {
            try { return Uri.UnescapeDataString(s ?? ""); } catch { return s ?? ""; }
        }

        private static void TryDeleteFile(string p)
        {
            try { if (File.Exists(p)) File.Delete(p); } catch { }
        }

        private void EmitStep(string msg)
        {
            var cb = OnConnectionStep;
            if (cb != null) cb(msg);
        }

        public void Dispose()
        {
            Disconnect();
            try { _http.Dispose(); } catch { }
        }
    }
}
