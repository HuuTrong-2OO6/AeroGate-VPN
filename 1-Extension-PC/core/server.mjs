import http from 'node:http';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import net from 'node:net';
import { spawn, execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import {
  SUPPORTED_COUNTRIES,
  COUNTRY_MAP,
  decodeSubscriptionLines,
  parseShareUri,
  buildOutboundObject,
  buildMainXrayConfig,
  buildMultiProbeXrayConfig,
  measureTcpLatency,
  probeHttpsViaHttpProxy
} from './xray-parser.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const XRAY_NAME = process.platform === 'win32' ? 'xray.exe' : 'xray';
const LOCAL_XRAY_BIN = path.join(__dirname, 'bin', XRAY_NAME);
const DATA_DIR = process.platform === 'win32' && process.env.LOCALAPPDATA
  ? path.join(process.env.LOCALAPPDATA, 'AeroGateVPN', 'data')
  : path.join(os.homedir(), '.aerogate-vpn');
const CACHED_XRAY_BIN = path.join(DATA_DIR, 'bin', XRAY_NAME);
const CUSTOM_FILE = path.join(DATA_DIR, 'custom-nodes.json');
const SETTINGS_FILE = path.join(DATA_DIR, 'settings.json');
const LEGACY_CUSTOM_FILE = path.join(__dirname, 'custom-nodes.json');
const LEGACY_SETTINGS_FILE = path.join(__dirname, 'settings.json');
const RUNTIME_DIR = path.join(os.tmpdir(), 'aerogate-vpn-runtime');

function ensureDir(dir) {
  try { fs.mkdirSync(dir, { recursive: true }); } catch {}
}

ensureDir(DATA_DIR);
ensureDir(RUNTIME_DIR);

// One-time migration from local folder (e.g. written by AeroGate-VPNSetup.exe) into persistent DATA_DIR
try {
  if (fs.existsSync(LEGACY_SETTINGS_FILE) && !fs.existsSync(SETTINGS_FILE)) {
    fs.copyFileSync(LEGACY_SETTINGS_FILE, SETTINGS_FILE);
  }
  if (fs.existsSync(LEGACY_CUSTOM_FILE) && !fs.existsSync(CUSTOM_FILE)) {
    fs.copyFileSync(LEGACY_CUSTOM_FILE, CUSTOM_FILE);
  }
} catch {}

// Cache xray binary inside DATA_DIR so moving/renaming the project folder live never breaks active tunnels
try {
  if (fs.existsSync(LOCAL_XRAY_BIN)) {
    ensureDir(path.dirname(CACHED_XRAY_BIN));
    const srcStat = fs.statSync(LOCAL_XRAY_BIN);
    const dstStat = fs.existsSync(CACHED_XRAY_BIN) ? fs.statSync(CACHED_XRAY_BIN) : null;
    if (!dstStat || dstStat.size !== srcStat.size) {
      fs.copyFileSync(LOCAL_XRAY_BIN, CACHED_XRAY_BIN);
    }
  }
} catch {}

function getXrayBin() {
  if (fs.existsSync(LOCAL_XRAY_BIN)) return LOCAL_XRAY_BIN;
  if (fs.existsSync(CACHED_XRAY_BIN)) return CACHED_XRAY_BIN;
  throw new Error('Xray-core binary not found. Please double-click Run-AeroGate-VPN.bat in the current folder.');
}

const API_PORT = 17890;
const SOCKS_PORT = 10808;
const HTTP_PORT = 10809;
const F0RC3_COUNTRY_BASE = 'https://raw.githubusercontent.com/F0rc3Run/F0rc3Run/main/splitted-by-country';
const F0RC3RUN_URL = 'https://raw.githubusercontent.com/F0rc3Run/F0rc3Run/main/Best-Results/proxies.txt';
const RADIKAL_BASE = 'https://raw.githubusercontent.com/0xRadikal/Free-v2ray-Configs/main/Countries';
const SOLISPIRIT_BASE = 'https://raw.githubusercontent.com/SoliSpirit/v2ray-configs/main/Countries';
const TESTED_URL = 'https://raw.githubusercontent.com/MohammadBahemmat/V2ray-Collector/main/Tested.txt';
const BARRYFAR_URL = 'https://raw.githubusercontent.com/barry-far/V2ray-config/main/All_Configs_Sub.txt';
const STEAM_PROBE_URL = 'https://store.steampowered.com/favicon.ico';
const FALLBACK_PROBE_URL = 'https://www.gstatic.com/generate_204';
const GEO_TRACE_URL = 'https://www.cloudflare.com/cdn-cgi/trace';

const RAW_CACHE_TTL_MS = 10 * 60 * 1000;
const PING_CACHE_TTL_MS = 3 * 60 * 1000;

let xrayVersion = '26.12.31';
try {
  const out = execFileSync(getXrayBin(), ['version'], { encoding: 'utf8', timeout: 3000 });
  const m = out.match(/Xray\s+([^\s(]+)/i);
  if (m) xrayVersion = m[1];
} catch {}

// -------------------- Runtime State --------------------

const rawPoolCache = new Map();
const pingedPoolCache = new Map();
let barryFarCache = null;

const runtimeState = {
  state: 'disconnected', // 'disconnected' | 'connecting' | 'connected' | 'error'
  country: 'JP',
  node: null,
  connectingStep: '',
  connectingStepMeta: null,
  connectedSince: 0,
  lastError: null,
  countryPings: {},
  scanningPings: false,
  excludedIds: new Set(),
  excludedCountry: ''
};

let activeXrayProc = null;
let activeProbeProc = null;
let connectToken = 0;

// -------------------- Custom Nodes Storage --------------------

function loadCustomNodes() {
  try {
    if (!fs.existsSync(CUSTOM_FILE)) return [];
    const data = JSON.parse(fs.readFileSync(CUSTOM_FILE, 'utf8'));
    const arr = Array.isArray(data) ? data : (data.customNodes || []);
    return arr.filter((n) => n && COUNTRY_MAP[n.country] && n.rawUri);
  } catch {
    return [];
  }
}

function saveCustomNodes(nodes) {
  ensureDir(DATA_DIR);
  fs.writeFileSync(CUSTOM_FILE, JSON.stringify({ version: 2, app: 'AeroGateVPN', customNodes: nodes }, null, 2), 'utf8');
  pingedPoolCache.clear();
}

// -------------------- Settings (DNS, Windows System Proxy, Terms) --------------------

const DEFAULT_SETTINGS = {
  dnsServer: '1.1.1.1',
  systemProxy: false,
  termsAccepted: false
};

function isValidIpv4(ip) {
  const s = String(ip || '').trim();
  const parts = s.split('.');
  if (parts.length !== 4) return false;
  return parts.every((p) => /^\d+$/.test(p) && Number(p) >= 0 && Number(p) <= 255);
}

function loadSettings() {
  try {
    if (!fs.existsSync(SETTINGS_FILE)) return { ...DEFAULT_SETTINGS };
    const data = JSON.parse(fs.readFileSync(SETTINGS_FILE, 'utf8'));
    return {
      dnsServer: isValidIpv4(data.dnsServer) ? String(data.dnsServer).trim() : DEFAULT_SETTINGS.dnsServer,
      systemProxy: Boolean(data.systemProxy),
      termsAccepted: Boolean(data.termsAccepted)
    };
  } catch {
    return { ...DEFAULT_SETTINGS };
  }
}

function saveSettings(next) {
  const merged = {
    ...loadSettings(),
    ...next
  };
  if (!isValidIpv4(merged.dnsServer)) merged.dnsServer = '1.1.1.1';
  ensureDir(DATA_DIR);
  fs.writeFileSync(SETTINGS_FILE, JSON.stringify(merged, null, 2), 'utf8');
  return merged;
}

let systemProxyActive = false;

function applyWindowsSystemProxy(enable) {
  if (process.platform !== 'win32') return;
  try {
    const regKey = 'HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings';
    if (enable) {
      execFileSync('reg.exe', ['add', regKey, '/v', 'ProxyEnable', '/t', 'REG_DWORD', '/d', '1', '/f'], { stdio: 'ignore', timeout: 2500 });
      execFileSync('reg.exe', ['add', regKey, '/v', 'ProxyServer', '/t', 'REG_SZ', '/d', `127.0.0.1:${HTTP_PORT}`, '/f'], { stdio: 'ignore', timeout: 2500 });
      execFileSync('reg.exe', ['add', regKey, '/v', 'ProxyOverride', '/t', 'REG_SZ', '/d', 'localhost;127.*;10.*;192.168.*;*.local;<local>', '/f'], { stdio: 'ignore', timeout: 2500 });
      systemProxyActive = true;
    } else if (systemProxyActive || enable === false) {
      execFileSync('reg.exe', ['add', regKey, '/v', 'ProxyEnable', '/t', 'REG_DWORD', '/d', '0', '/f'], { stdio: 'ignore', timeout: 2500 });
      systemProxyActive = false;
    }
    // Notify WinINet so running apps (Steam, Edge, Chrome) pick up change immediately
    const ps = 'Add-Type -Namespace W -Name N -MemberDefinition "[DllImport(\\"wininet.dll\\")]public static extern bool InternetSetOption(IntPtr h,int o,IntPtr b,int l);"; [W.N]::InternetSetOption([IntPtr]::Zero,39,[IntPtr]::Zero,0)|Out-Null; [W.N]::InternetSetOption([IntPtr]::Zero,37,[IntPtr]::Zero,0)|Out-Null';
    spawn('powershell.exe', ['-NoProfile', '-WindowStyle', 'Hidden', '-Command', ps], { stdio: 'ignore', windowsHide: true });
  } catch {}
}

// -------------------- Network Fetching & Pools --------------------

async function fetchText(url, timeoutMs = 8500) {
  const ctrl = new AbortController();
  const timer = setTimeout(() => ctrl.abort(), timeoutMs);
  try {
    const res = await fetch(url, {
      signal: ctrl.signal,
      headers: { 'User-Agent': 'AeroGateVPN/2.0 (Windows; Xray-core)' }
    });
    if (!res.ok) return null;
    return await res.text();
  } catch {
    return null;
  } finally {
    clearTimeout(timer);
  }
}

function protocolRank(proto) {
  switch (proto) {
    case 'VLESS': return 0;
    case 'TROJAN': return 1;
    case 'SHADOWSOCKS': return 2;
    case 'VMESS': return 3;
    case 'SOCKS5': return 4;
    default: return 5;
  }
}

function dedupeAndPrioritize(nodes) {
  const seen = new Set();
  const out = [];
  for (const n of nodes) {
    const key = `${n.protocol}:${n.host.toLowerCase()}:${n.port}`;
    if (n.isCustom || !seen.has(key)) {
      seen.add(key);
      out.push(n);
    }
  }
  out.sort((a, b) => {
    if (Boolean(a.isCustom) !== Boolean(b.isCustom)) return a.isCustom ? -1 : 1;
    const pr = protocolRank(a.protocol) - protocolRank(b.protocol);
    if (pr !== 0) return pr;
    return (a.latencyMs || 9999) - (b.latencyMs || 9999);
  });
  return out;
}

function subnet24Key(host) {
  const m = String(host || '').match(/^(\d+\.\d+\.\d+)\.\d+$/);
  return m ? m[1] : String(host || '').toLowerCase();
}

function prioritizeDiverseSubnets(nodes, maxPerSubnet = 2) {
  const primary = [];
  const overflow = [];
  const counts = new Map();
  for (const n of nodes) {
    if (n.isCustom) {
      primary.push(n);
      continue;
    }
    const key = subnet24Key(n.host);
    const cur = counts.get(key) || 0;
    if (cur < maxPerSubnet) {
      counts.set(key, cur + 1);
      primary.push(n);
    } else {
      overflow.push(n);
    }
  }
  return [...primary, ...overflow];
}

function selectDiverseSample(pool, maxCount) {
  const ordered = prioritizeDiverseSubnets(pool, 2);
  if (ordered.length <= maxCount) return ordered;
  const customs = ordered.filter((n) => n.isCustom);
  const nonCustom = ordered.filter((n) => !n.isCustom);
  const byProto = new Map();
  for (const n of nonCustom) {
    if (!byProto.has(n.protocol)) byProto.set(n.protocol, []);
    byProto.get(n.protocol).push(n);
  }
  const order = ['VLESS', 'TROJAN', 'SHADOWSOCKS', 'VMESS', 'SOCKS5', 'HTTP'];
  const result = [...customs];
  let idx = 0;
  while (result.length < maxCount) {
    let added = false;
    for (const p of order) {
      const list = byProto.get(p);
      if (list && idx < list.length) {
        result.push(list[idx]);
        added = true;
        if (result.length >= maxCount) break;
      }
    }
    if (!added) break;
    idx++;
  }
  return result;
}

function countryKeywords(code) {
  const c = COUNTRY_MAP[code];
  const kws = [];
  if (c) {
    if (c.flag) kws.push(c.flag);
    if (c.nameEn) kws.push(c.nameEn);
    if (c.cityHint) {
      for (const part of c.cityHint.split('/')) {
        const trimmed = part.trim();
        if (trimmed.length >= 3) kws.push(trimmed);
      }
    }
  }
  kws.push(`-${code}`, `_${code}`, ` ${code}`);
  const extras = {
    VN: ['Viet Nam', 'Saigon', 'Ho Chi Minh'],
    GB: ['UK', '-UK', ' UK', 'Britain'],
    US: ['USA', 'America', 'Los Angeles', 'Dallas', 'Seattle'],
    TR: ['Türkiye'],
    HK: ['HongKong'],
    KR: ['Korea'],
    AE: ['Emirates'],
    BR: ['Sao Paulo'],
    RU: ['Moscow', 'Saint Petersburg'],
    CZ: ['Czech Republic']
  };
  if (extras[code]) kws.push(...extras[code]);
  return kws;
}

let f0rc3RunCache = null;
let testedCache = null;

async function getF0rc3RunLines() {
  const now = Date.now();
  if (f0rc3RunCache && now - f0rc3RunCache.fetchedAt < RAW_CACHE_TTL_MS) {
    return f0rc3RunCache.lines;
  }
  const text = await fetchText(F0RC3RUN_URL, 7500);
  if (!text) return [];
  const lines = decodeSubscriptionLines(text);
  f0rc3RunCache = { fetchedAt: now, lines };
  return lines;
}

async function getTestedLines() {
  const now = Date.now();
  if (testedCache && now - testedCache.fetchedAt < RAW_CACHE_TTL_MS) {
    return testedCache.lines;
  }
  const text = await fetchText(TESTED_URL, 8500);
  if (!text) return [];
  const lines = decodeSubscriptionLines(text);
  testedCache = { fetchedAt: now, lines };
  return lines;
}

async function getBarryFarLines() {
  const now = Date.now();
  if (barryFarCache && now - barryFarCache.fetchedAt < RAW_CACHE_TTL_MS) {
    return barryFarCache.lines;
  }
  const text = await fetchText(BARRYFAR_URL, 9000);
  if (!text) return [];
  const lines = decodeSubscriptionLines(text);
  barryFarCache = { fetchedAt: now, lines };
  return lines;
}

async function getRawNodesForCountry(countryCode, forceRefresh = false) {
  const now = Date.now();
  const custom = loadCustomNodes().filter((n) => n.country === countryCode);
  const cached = rawPoolCache.get(countryCode);
  if (!forceRefresh && cached && now - cached.fetchedAt < RAW_CACHE_TTL_MS && cached.nodes.length > 0) {
    return dedupeAndPrioritize([...custom, ...cached.nodes]);
  }

  const country = COUNTRY_MAP[countryCode];
  if (!country) return custom;

  const f0rc3File = country.f0rc3File || country.soliSpiritFile;
  const radikalFile = country.radikalFile || (country.soliSpiritFile === 'T%C3%BCrkiye.txt' ? 'Turkey.txt' : country.soliSpiritFile);
  const fetched = [];

  // Pull 3 per-country auto-updating repos + F0rc3Run curated best-results in parallel (multi-year resilience)
  const kws = countryKeywords(countryCode);
  const [f0rc3CountryText, radikalText, soliText, f0rc3BestLines] = await Promise.all([
    fetchText(`${F0RC3_COUNTRY_BASE}/${f0rc3File}`, 7000),
    fetchText(`${RADIKAL_BASE}/${radikalFile}`, 7000),
    fetchText(`${SOLISPIRIT_BASE}/${country.soliSpiritFile}`, 7000),
    getF0rc3RunLines()
  ]);

  // 1. Curated F0rc3Run Best-Results matched by country (highest real-geo hit rate)
  for (const line of f0rc3BestLines) {
    const hash = line.includes('#') ? line.slice(line.indexOf('#') + 1) : '';
    if (!hash) continue;
    let decodedHash = hash;
    try { decodedHash = decodeURIComponent(hash); } catch {}
    if (kws.some((k) => decodedHash.toLowerCase().includes(k.toLowerCase()))) {
      const node = parseShareUri(line, countryCode, 'F0rc3Run', false);
      if (node && buildOutboundObject(node)) {
        fetched.push(node);
      }
    }
  }

  // 2. Per-country auto-updating lists (F0rc3Run + 0xRadikal + SoliSpirit)
  for (const [srcName, text] of [['F0rc3Run', f0rc3CountryText], ['0xRadikal', radikalText], ['SoliSpirit', soliText]]) {
    if (!text) continue;
    for (const line of decodeSubscriptionLines(text)) {
      const node = parseShareUri(line, countryCode, srcName, false);
      if (node && buildOutboundObject(node)) {
        fetched.push(node);
        if (fetched.length >= 280) break;
      }
    }
  }

  // 3. Fallback global pre-tested pools (MohammadBahemmat/Tested.txt + barry-far) if distinct /24 subnets < 12
  let uniqueSubnets = new Set(fetched.map((n) => subnet24Key(n.host))).size;
  if (uniqueSubnets < 12) {
    const [testedLines, barryLines] = await Promise.all([getTestedLines(), getBarryFarLines()]);
    for (const [srcName, lines] of [['TestedPool', testedLines], ['BarryFar', barryLines]]) {
      for (const line of lines) {
        const hash = line.includes('#') ? line.slice(line.indexOf('#') + 1) : '';
        if (!hash) continue;
        let decodedHash = hash;
        try { decodedHash = decodeURIComponent(hash); } catch {}
        if (kws.some((k) => decodedHash.toLowerCase().includes(k.toLowerCase()))) {
          const node = parseShareUri(line, countryCode, srcName, false);
          if (node && buildOutboundObject(node)) {
            fetched.push(node);
            if (fetched.length >= 240) break;
          }
        }
      }
      uniqueSubnets = new Set(fetched.map((n) => subnet24Key(n.host))).size;
      if (uniqueSubnets >= 15) break;
    }
  }

  const cleaned = dedupeAndPrioritize(fetched);
  if (cleaned.length > 0) {
    rawPoolCache.set(countryCode, { fetchedAt: now, nodes: cleaned });
  }
  return dedupeAndPrioritize([...custom, ...cleaned]);
}

async function mapWithConcurrency(items, limit, fn) {
  const results = new Array(items.length);
  let nextIdx = 0;
  async function worker() {
    while (nextIdx < items.length) {
      const i = nextIdx++;
      results[i] = await fn(items[i], i);
    }
  }
  const workers = Array.from({ length: Math.min(limit, items.length) }, () => worker());
  await Promise.all(workers);
  return results;
}

// -------------------- Stage 1: Near-to-Far Ping Sweep --------------------

async function measureAllCountriesPing(forceRefresh = false) {
  if (runtimeState.scanningPings && !forceRefresh) {
    return runtimeState.countryPings;
  }
  runtimeState.scanningPings = true;
  try {
    // Bounded concurrency across 66 countries (12 countries x 8 TCP samples -> ~3.5s global sweep)
    await mapWithConcurrency(SUPPORTED_COUNTRIES, 12, async (c) => {
      const pool = await getRawNodesForCountry(c.code, forceRefresh);
      if (pool.length === 0) {
        runtimeState.countryPings[c.code] = { countryCode: c.code, bestPingMs: null, aliveCount: 0, totalCount: 0 };
        return;
      }
      const sample = selectDiverseSample(pool, 8);
      const measured = await mapWithConcurrency(sample, 8, async (n) => ({
        ...n,
        latencyMs: await measureTcpLatency(n.host, n.port, 900)
      }));
      const alive = measured.filter((n) => n.latencyMs < 9000).sort((a, b) => a.latencyMs - b.latencyMs);
      if (alive.length > 0) {
        pingedPoolCache.set(c.code, { measuredAt: Date.now(), nodes: alive });
      }
      runtimeState.countryPings[c.code] = {
        countryCode: c.code,
        bestPingMs: alive[0]?.latencyMs ?? null,
        aliveCount: alive.length,
        totalCount: pool.length
      };
    });
  } finally {
    runtimeState.scanningPings = false;
  }
  return runtimeState.countryPings;
}

async function getPingSortedNodes(countryCode, forceSweep = false) {
  const now = Date.now();
  const customs = loadCustomNodes().filter((n) => n.country === countryCode);
  const cached = pingedPoolCache.get(countryCode);
  if (!forceSweep && cached && now - cached.measuredAt < PING_CACHE_TTL_MS && cached.nodes.length >= 15) {
    const seen = new Set();
    const merged = [];
    for (const n of [...customs, ...cached.nodes]) {
      if (!seen.has(n.id)) {
        seen.add(n.id);
        merged.push(n);
      }
    }
    return merged.sort((a, b) => (Boolean(a.isCustom) === Boolean(b.isCustom) ? a.latencyMs - b.latencyMs : a.isCustom ? -1 : 1));
  }

  const rawPool = await getRawNodesForCountry(countryCode, false);
  if (rawPool.length === 0) return [];
  const sample = selectDiverseSample(rawPool, 85);
  const measured = await mapWithConcurrency(sample, 45, async (n) => ({
    ...n,
    latencyMs: await measureTcpLatency(n.host, n.port, 1150)
  }));
  const alive = measured
    .filter((n) => n.latencyMs < 9000)
    .sort((a, b) => (Boolean(a.isCustom) === Boolean(b.isCustom) ? a.latencyMs - b.latencyMs : a.isCustom ? -1 : 1));
  const finalList = alive.length > 0 ? alive : sample.slice(0, 18);
  pingedPoolCache.set(countryCode, { measuredAt: now, nodes: finalList });
  runtimeState.countryPings[countryCode] = {
    countryCode,
    bestPingMs: alive[0]?.latencyMs ?? null,
    aliveCount: alive.length,
    totalCount: rawPool.length
  };
  return finalList;
}

// -------------------- Stage 2: Multi-Outbound Xray-core Instant First-Winner --------------------

function findConsecutiveFreeBasePort(count) {
  return new Promise((resolve) => {
    const startPort = 21000 + Math.floor(Math.random() * 15000);
    const tryPort = (base) => {
      const s = net.createServer();
      s.once('error', () => tryPort(base + count + 1));
      s.listen(base, '127.0.0.1', () => {
        s.close(() => resolve(base));
      });
    };
    tryPort(startPort);
  });
}

function waitForPortOpen(port, timeoutMs = 2500) {
  return new Promise((resolve) => {
    const deadline = Date.now() + timeoutMs;
    const attempt = () => {
      const sock = net.connect(port, '127.0.0.1');
      sock.once('connect', () => { sock.destroy(); resolve(true); });
      sock.once('error', () => {
        sock.destroy();
        if (Date.now() >= deadline) resolve(false);
        else setTimeout(attempt, 60);
      });
    };
    attempt();
  });
}

function killProc(proc) {
  if (!proc) return;
  try { proc.kill('SIGTERM'); } catch {}
  try {
    if (process.platform === 'win32' && proc.pid) {
      execFileSync('taskkill', ['/PID', String(proc.pid), '/T', '/F'], { stdio: 'ignore', timeout: 1500 });
    }
  } catch {}
}

async function raceWaveWithXray(wave, token, expectedCountry) {
  const basePort = await findConsecutiveFreeBasePort(wave.length);
  const built = buildMultiProbeXrayConfig(wave, basePort);
  if (!built) return { geoSteamWinner: null, geoFallbackWinner: null, anySteamWinner: null, anyFallbackWinner: null };

  ensureDir(RUNTIME_DIR);
  const xrayBin = getXrayBin();
  const cfgPath = path.join(RUNTIME_DIR, `probe-${token}-${Date.now()}.json`);
  fs.writeFileSync(cfgPath, JSON.stringify(built.config), 'utf8');

  if (activeProbeProc) {
    killProc(activeProbeProc);
    activeProbeProc = null;
  }

  const proc = spawn(xrayBin, ['run', '-c', cfgPath], { stdio: 'ignore', windowsHide: true });
  activeProbeProc = proc;

  try {
    let ready = await waitForPortOpen(built.mapping[0].port, 1600);
    if (!ready && token === connectToken) {
      // One malformed community config may have aborted the batch; isolate valid nodes individually
      killProc(proc);
      if (activeProbeProc === proc) activeProbeProc = null;
      const validNodes = [];
      for (const n of wave) {
        const single = buildMultiProbeXrayConfig([n], basePort);
        if (!single) continue;
        ensureDir(RUNTIME_DIR);
        const singlePath = path.join(RUNTIME_DIR, `chk-${token}-${validNodes.length}.json`);
        fs.writeFileSync(singlePath, JSON.stringify(single.config), 'utf8');
        try {
          execFileSync(xrayBin, ['run', '-test', '-c', singlePath], { stdio: 'ignore', timeout: 1200 });
          validNodes.push(n);
        } catch {}
        try { fs.unlinkSync(singlePath); } catch {}
      }
      if (validNodes.length === 0 || token !== connectToken) {
        return { geoSteamWinner: null, geoFallbackWinner: null, anySteamWinner: null, anyFallbackWinner: null };
      }
      const rebuilt = buildMultiProbeXrayConfig(validNodes, basePort);
      ensureDir(RUNTIME_DIR);
      fs.writeFileSync(cfgPath, JSON.stringify(rebuilt.config), 'utf8');
      const proc2 = spawn(xrayBin, ['run', '-c', cfgPath], { stdio: 'ignore', windowsHide: true });
      activeProbeProc = proc2;
      ready = await waitForPortOpen(rebuilt.mapping[0].port, 2000);
      if (!ready || token !== connectToken) {
        killProc(proc2);
        if (activeProbeProc === proc2) activeProbeProc = null;
        return { geoSteamWinner: null, geoFallbackWinner: null, anySteamWinner: null, anyFallbackWinner: null };
      }
      built.mapping.length = 0;
      built.mapping.push(...rebuilt.mapping);
    }
    if (!ready || token !== connectToken) {
      return { geoSteamWinner: null, geoFallbackWinner: null, anySteamWinner: null, anyFallbackWinner: null };
    }

    let geoSteamWinner = null;
    let geoFallbackWinner = null;
    let anySteamWinner = null;
    let anyFallbackWinner = null;

    await new Promise((resolveAll) => {
      let remaining = built.mapping.length;
      let resolved = false;
      const done = () => {
        if (!resolved) {
          resolved = true;
          resolveAll();
        }
      };

      for (const item of built.mapping) {
        (async () => {
          try {
            // Probe Steam & real exit-country geo (Cloudflare trace) in parallel!
            const [steamRes, traceRes] = await Promise.all([
              probeHttpsViaHttpProxy(item.port, STEAM_PROBE_URL, 3800, false),
              item.node.isCustom
                ? Promise.resolve({ ok: true, body: `loc=${expectedCountry}` })
                : probeHttpsViaHttpProxy(item.port, GEO_TRACE_URL, 3600, true)
            ]);
            if (resolved || token !== connectToken) return;

            const exitLoc = (traceRes?.body?.match(/loc=([A-Z]{2})/) || [])[1] || '';
            const geoMatch = Boolean(item.node.isCustom || (exitLoc && exitLoc === expectedCountry));

            if (steamRes.ok) {
              const cand = {
                ...item.node,
                latencyMs: steamRes.latencyMs,
                verified: true,
                steamOk: true,
                exitCountry: exitLoc || expectedCountry
              };
              if (geoMatch) {
                geoSteamWinner = cand;
                done();
                return;
              }
              if (!anySteamWinner || cand.latencyMs < anySteamWinner.latencyMs) {
                anySteamWinner = cand;
              }
              return;
            }

            const fbRes = await probeHttpsViaHttpProxy(item.port, FALLBACK_PROBE_URL, 2600, false);
            if (fbRes.ok && !resolved && token === connectToken) {
              const cand = {
                ...item.node,
                latencyMs: fbRes.latencyMs,
                verified: true,
                steamOk: false,
                exitCountry: exitLoc || ''
              };
              if (geoMatch) {
                if (!geoFallbackWinner || cand.latencyMs < geoFallbackWinner.latencyMs) {
                  geoFallbackWinner = cand;
                }
              } else if (!anyFallbackWinner || cand.latencyMs < anyFallbackWinner.latencyMs) {
                anyFallbackWinner = cand;
              }
            }
          } finally {
            remaining--;
            if (remaining <= 0) done();
          }
        })();
      }
    });

    return { geoSteamWinner, geoFallbackWinner, anySteamWinner, anyFallbackWinner };
  } finally {
    killProc(proc);
    if (activeProbeProc && activeProbeProc !== proc) {
      killProc(activeProbeProc);
      activeProbeProc = null;
    } else if (activeProbeProc === proc) {
      activeProbeProc = null;
    }
    try { fs.unlinkSync(cfgPath); } catch {}
  }
}

async function startMainXrayTunnel(node) {
  stopActiveTunnel(false);
  const settings = loadSettings();
  const cfg = buildMainXrayConfig(node, {
    socksPort: SOCKS_PORT,
    httpPort: HTTP_PORT,
    dnsServer: settings.dnsServer
  });
  if (!cfg) throw new Error(`Failed to build Xray config for ${node.protocol}`);

  ensureDir(RUNTIME_DIR);
  const xrayBin = getXrayBin();
  const cfgPath = path.join(RUNTIME_DIR, 'active-config.json');
  fs.writeFileSync(cfgPath, JSON.stringify(cfg, null, 2), 'utf8');

  const proc = spawn(xrayBin, ['run', '-c', cfgPath], { stdio: 'ignore', windowsHide: true });
  activeXrayProc = proc;

  proc.once('exit', () => {
    if (activeXrayProc === proc) {
      activeXrayProc = null;
      if (systemProxyActive) applyWindowsSystemProxy(false);
      if (runtimeState.state === 'connected') {
        runtimeState.state = 'disconnected';
        runtimeState.node = null;
        runtimeState.connectedSince = 0;
      }
    }
  });

  const ready = await waitForPortOpen(SOCKS_PORT, 3500);
  if (!ready) {
    killProc(proc);
    if (activeXrayProc === proc) activeXrayProc = null;
    throw new Error('Xray-core failed to bind local port 10808.');
  }

  if (settings.systemProxy) {
    applyWindowsSystemProxy(true);
  }
}

function stopActiveTunnel(resetState = true) {
  if (systemProxyActive) {
    applyWindowsSystemProxy(false);
  }
  if (activeProbeProc) {
    killProc(activeProbeProc);
    activeProbeProc = null;
  }
  if (activeXrayProc) {
    killProc(activeXrayProc);
    activeXrayProc = null;
  }
  if (resetState) {
    runtimeState.state = 'disconnected';
    runtimeState.node = null;
    runtimeState.connectingStep = '';
    runtimeState.connectingStepMeta = null;
    runtimeState.connectedSince = 0;
    runtimeState.lastError = null;
  }
}

async function connectCountryFlow(countryCode, rotate = false) {
  const code = String(countryCode || 'JP').toUpperCase();
  if (!COUNTRY_MAP[code]) throw new Error(`Unsupported country: ${code}`);

  const myToken = ++connectToken;
  if (rotate && runtimeState.excludedCountry === code && runtimeState.node?.id) {
    runtimeState.excludedIds.add(runtimeState.node.id);
  } else if (rotate && runtimeState.node?.id && runtimeState.country === code) {
    runtimeState.excludedCountry = code;
    runtimeState.excludedIds = new Set([runtimeState.node.id]);
  } else if (!rotate) {
    runtimeState.excludedCountry = code;
    runtimeState.excludedIds = new Set();
  }

  stopActiveTunnel(false);
  runtimeState.state = 'connecting';
  runtimeState.country = code;
  runtimeState.node = null;
  runtimeState.lastError = null;
  runtimeState.connectedSince = 0;
  runtimeState.connectingStep = `Scanning ping near → far (${COUNTRY_MAP[code].nameEn})...`;
  runtimeState.connectingStepMeta = { key: 'scanning', country: code };

  try {
    let candidates = (await getPingSortedNodes(code, false)).filter((n) => !runtimeState.excludedIds.has(n.id));
    if (myToken !== connectToken) return null;

    if (candidates.length === 0) {
      candidates = (await getPingSortedNodes(code, true)).filter((n) => !runtimeState.excludedIds.has(n.id));
      if (myToken !== connectToken) return null;
    }

    if (candidates.length === 0) {
      throw new Error(`No responsive ${COUNTRY_MAP[code].nameEn} nodes found.`);
    }

    // Prioritize distinct /24 subnets so a single mislabeled relay farm never crowds out real country IPs
    const maxTest = prioritizeDiverseSubnets(candidates, 2).slice(0, 32);
    const waveSize = 8;
    let winner = null;
    let bestGeoFallback = null;
    let bestAnySteam = null;
    let bestAnyFallback = null;

    for (let i = 0; i < maxTest.length; i += waveSize) {
      if (myToken !== connectToken) return null;
      const wave = maxTest.slice(i, i + waveSize);
      const minTcp = Math.min(...wave.map((n) => n.latencyMs));
      const hint = minTcp < 9000 ? ` (${minTcp}ms)` : '';
      runtimeState.connectingStep = `Verifying Xray + Steam + ${code} IP${hint}...`;
      runtimeState.connectingStepMeta = { key: 'verifying', ms: minTcp < 9000 ? minTcp : null };

      const { geoSteamWinner, geoFallbackWinner, anySteamWinner, anyFallbackWinner } =
        await raceWaveWithXray(wave, myToken, code);
      if (myToken !== connectToken) return null;

      if (geoSteamWinner) {
        winner = geoSteamWinner;
        break;
      }
      if (geoFallbackWinner && (!bestGeoFallback || geoFallbackWinner.latencyMs < bestGeoFallback.latencyMs)) {
        bestGeoFallback = geoFallbackWinner;
      }
      if (anySteamWinner && (!bestAnySteam || anySteamWinner.latencyMs < bestAnySteam.latencyMs)) {
        bestAnySteam = anySteamWinner;
      }
      if (anyFallbackWinner && (!bestAnyFallback || anyFallbackWinner.latencyMs < bestAnyFallback.latencyMs)) {
        bestAnyFallback = anyFallbackWinner;
      }
    }

    winner = winner || bestGeoFallback || bestAnySteam || bestAnyFallback;
    if (!winner) {
      throw new Error(`No ${COUNTRY_MAP[code].nameEn} nodes passed Xray verification. Try re-pinging or adding a custom config.`);
    }

    runtimeState.connectingStep = `Starting Xray tunnel (${winner.protocol} · ${winner.latencyMs}ms)...`;
    runtimeState.connectingStepMeta = { key: 'starting', protocol: winner.protocol, ms: winner.latencyMs };
    await startMainXrayTunnel(winner);
    if (myToken !== connectToken) {
      stopActiveTunnel(false);
      return null;
    }

    runtimeState.state = 'connected';
    runtimeState.country = code;
    runtimeState.node = winner;
    runtimeState.connectingStep = '';
    runtimeState.connectingStepMeta = null;
    runtimeState.connectedSince = Date.now();
    runtimeState.lastError = null;
    return winner;
  } catch (err) {
    if (myToken === connectToken) {
      runtimeState.state = 'error';
      runtimeState.connectingStep = '';
      runtimeState.connectingStepMeta = null;
      runtimeState.lastError = err.message || 'Xray connection failed';
    }
    throw err;
  }
}

async function checkExitIp() {
  const viaProxy = runtimeState.state === 'connected';
  const fetchJson = async (url) => {
    if (viaProxy) {
      const res = await probeHttpsViaHttpProxy(HTTP_PORT, url, 7000, true);
      if (!res.ok || !res.body) return null;
      return { data: JSON.parse(res.body), latencyMs: res.latencyMs };
    }
    const start = Date.now();
    const txt = await fetchText(url, 6000);
    if (!txt) return null;
    return { data: JSON.parse(txt), latencyMs: Math.max(1, Date.now() - start) };
  };

  try {
    const primary = await fetchJson('https://ipwho.is/');
    if (primary?.data?.ip && primary.data.success !== false) {
      return {
        ip: primary.data.ip,
        country: primary.data.country || '',
        countryCode: primary.data.country_code || '',
        city: primary.data.city || '',
        isp: primary.data.connection?.isp || primary.data.isp || '',
        latencyMs: primary.latencyMs,
        viaVpn: viaProxy
      };
    }
  } catch {}

  try {
    const fb = await fetchJson('https://api.country.is/');
    if (fb?.data?.ip) {
      return {
        ip: fb.data.ip,
        country: COUNTRY_MAP[fb.data.country]?.nameVi || fb.data.country || '',
        countryCode: fb.data.country || '',
        city: '',
        isp: viaProxy ? 'Xray Tunnel' : 'Direct',
        latencyMs: fb.latencyMs,
        viaVpn: viaProxy
      };
    }
  } catch {}

  return null;
}

// -------------------- HTTP JSON API Server --------------------

function readBody(req) {
  return new Promise((resolve) => {
    const chunks = [];
    req.on('data', (c) => chunks.push(c));
    req.on('end', () => {
      const raw = Buffer.concat(chunks).toString('utf8');
      try {
        resolve(raw ? JSON.parse(raw) : {});
      } catch {
        resolve({ raw });
      }
    });
  });
}

function sendJson(res, status, data) {
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    'Access-Control-Allow-Origin': '*',
    'Access-Control-Allow-Methods': 'GET, POST, DELETE, OPTIONS',
    'Access-Control-Allow-Headers': 'Content-Type',
    'Access-Control-Allow-Private-Network': 'true'
  });
  res.end(JSON.stringify(data));
}

function buildStatusPayload() {
  const settings = loadSettings();
  return {
    ok: true,
    helperVersion: '1.0.0',
    xrayVersion,
    baseDir: __dirname,
    state: runtimeState.state,
    country: runtimeState.country,
    node: runtimeState.node,
    socksPort: SOCKS_PORT,
    httpPort: HTTP_PORT,
    dnsServer: settings.dnsServer,
    systemProxy: settings.systemProxy,
    termsAccepted: settings.termsAccepted,
    connectingStep: runtimeState.connectingStep,
    connectingStepMeta: runtimeState.connectingStepMeta,
    connectedSince: runtimeState.connectedSince,
    lastError: runtimeState.lastError,
    countryPings: runtimeState.countryPings,
    scanningPings: runtimeState.scanningPings,
    customCount: loadCustomNodes().length
  };
}

const server = http.createServer(async (req, res) => {
  const u = new URL(req.url, `http://127.0.0.1:${API_PORT}`);
  const pathname = u.pathname;

  if (req.method === 'OPTIONS') {
    sendJson(res, 200, { ok: true });
    return;
  }

  try {
    if (pathname === '/api/status' && req.method === 'GET') {
      sendJson(res, 200, buildStatusPayload());
      return;
    }

    if (pathname === '/api/ping-all' && (req.method === 'GET' || req.method === 'POST')) {
      const force = u.searchParams.get('force') === '1' || u.searchParams.get('force') === 'true';
      const asyncMode = u.searchParams.get('async') === '1';
      if (asyncMode) {
        measureAllCountriesPing(force).catch(() => {});
        sendJson(res, 200, { ok: true, scanningPings: true, countryPings: runtimeState.countryPings });
      } else {
        const pings = await measureAllCountriesPing(force);
        sendJson(res, 200, { ok: true, scanningPings: false, countryPings: pings });
      }
      return;
    }

    if (pathname === '/api/connect' && req.method === 'POST') {
      const body = await readBody(req);
      const country = String(body.country || runtimeState.country || 'JP').toUpperCase();
      const rotate = Boolean(body.rotate);
      const sync = u.searchParams.get('sync') === '1' || Boolean(body.sync);

      if (sync) {
        try {
          const winner = await connectCountryFlow(country, rotate);
          const okNow = Boolean(winner && runtimeState.state === 'connected' && runtimeState.node);
          sendJson(res, okNow ? 200 : 502, { ...buildStatusPayload(), ok: okNow });
        } catch (err) {
          sendJson(res, 502, { ...buildStatusPayload(), ok: false, error: err.message });
        }
      } else {
        connectCountryFlow(country, rotate).catch(() => {});
        sendJson(res, 200, { ok: true, ...buildStatusPayload() });
      }
      return;
    }

    if (pathname === '/api/disconnect' && req.method === 'POST') {
      connectToken++;
      stopActiveTunnel(true);
      sendJson(res, 200, buildStatusPayload());
      return;
    }

    if (pathname === '/api/check-ip' && req.method === 'GET') {
      const ipInfo = await checkExitIp();
      if (!ipInfo) {
        sendJson(res, 502, { ok: false, error: 'Could not verify exit IP.' });
      } else {
        sendJson(res, 200, { ok: true, ...ipInfo });
      }
      return;
    }

    if (pathname === '/api/custom' && req.method === 'GET') {
      sendJson(res, 200, { ok: true, customNodes: loadCustomNodes() });
      return;
    }

    if (pathname === '/api/custom' && req.method === 'POST') {
      const body = await readBody(req);
      const country = String(body.country || 'JP').toUpperCase();
      const input = String(body.input || '').trim();
      if (!COUNTRY_MAP[country]) {
        sendJson(res, 400, { ok: false, error: 'Invalid country code.' });
        return;
      }
      let lines = [];
      if (/^https?:\/\//i.test(input) && !input.includes('\n') && !input.includes('@')) {
        const subText = await fetchText(input, 9000);
        if (!subText) {
          sendJson(res, 400, { ok: false, error: 'Failed to download Subscription URL.' });
          return;
        }
        lines = decodeSubscriptionLines(subText);
      } else {
        lines = decodeSubscriptionLines(input);
      }

      const parsed = lines
        .map((l) => parseShareUri(l, country, 'custom', true))
        .filter((n) => n && buildOutboundObject(n))
        .slice(0, 60);

      if (parsed.length === 0) {
        sendJson(res, 400, { ok: false, error: 'No valid VLESS/Trojan/VMess/SS links found.' });
        return;
      }

      const existing = loadCustomNodes();
      const keys = new Set(existing.map((n) => `${n.country}|${n.rawUri}`));
      let added = 0;
      for (const n of parsed) {
        const k = `${n.country}|${n.rawUri}`;
        if (!keys.has(k)) {
          keys.add(k);
          existing.unshift(n);
          added++;
        }
      }
      saveCustomNodes(existing);
      sendJson(res, 200, { ok: true, added, customNodes: existing });
      return;
    }

    if (pathname === '/api/custom' && req.method === 'DELETE') {
      const id = u.searchParams.get('id');
      const updated = loadCustomNodes().filter((n) => n.id !== id);
      saveCustomNodes(updated);
      sendJson(res, 200, { ok: true, customNodes: updated });
      return;
    }

    if (pathname === '/api/custom/import' && req.method === 'POST') {
      const body = await readBody(req);
      const arr = Array.isArray(body) ? body : (body.customNodes || body.servers || []);
      const existing = loadCustomNodes();
      const keys = new Set(existing.map((n) => `${n.country}|${n.rawUri}`));
      let added = 0;
      for (const item of arr) {
        if (!item?.rawUri || !COUNTRY_MAP[item.country]) continue;
        const parsed = parseShareUri(item.rawUri, item.country, 'custom', true);
        if (!parsed || !buildOutboundObject(parsed)) continue;
        const k = `${parsed.country}|${parsed.rawUri}`;
        if (!keys.has(k)) {
          keys.add(k);
          existing.unshift(parsed);
          added++;
        }
      }
      saveCustomNodes(existing);
      sendJson(res, 200, { ok: true, added, customNodes: existing });
      return;
    }

    if (pathname === '/api/custom/export' && req.method === 'GET') {
      sendJson(res, 200, { version: 2, app: 'AeroGateVPN', customNodes: loadCustomNodes() });
      return;
    }

    if (pathname === '/api/settings' && req.method === 'GET') {
      sendJson(res, 200, { ok: true, ...loadSettings() });
      return;
    }

    if (pathname === '/api/settings' && req.method === 'POST') {
      const body = await readBody(req);
      const prev = loadSettings();
      const patch = {};
      if (typeof body.dnsServer === 'string') {
        if (!isValidIpv4(body.dnsServer)) {
          sendJson(res, 400, { ok: false, error: 'Invalid IPv4 DNS server address.' });
          return;
        }
        patch.dnsServer = body.dnsServer.trim();
      }
      if (typeof body.systemProxy === 'boolean') patch.systemProxy = body.systemProxy;
      if (typeof body.termsAccepted === 'boolean') patch.termsAccepted = body.termsAccepted;

      const updated = saveSettings(patch);
      if (runtimeState.state === 'connected' && runtimeState.node) {
        if (updated.dnsServer !== prev.dnsServer) {
          // Restart active Xray tunnel seamlessly with new DNS
          await startMainXrayTunnel(runtimeState.node);
        } else if (updated.systemProxy !== prev.systemProxy) {
          applyWindowsSystemProxy(updated.systemProxy);
        }
      }
      sendJson(res, 200, { ok: true, ...updated });
      return;
    }

    if (pathname === '/api/shutdown' && req.method === 'POST') {
      stopActiveTunnel(true);
      sendJson(res, 200, { ok: true });
      setTimeout(() => process.exit(0), 150);
      return;
    }

    sendJson(res, 404, { ok: false, error: 'Not Found' });
  } catch (err) {
    sendJson(res, 500, { ok: false, error: err.message || 'Internal Error' });
  }
});

server.on('error', (err) => {
  if (err && err.code === 'EADDRINUSE') {
    console.log(`[AeroGate PC Helper] Already running on http://127.0.0.1:${API_PORT}!`);
    console.log(`[AeroGate PC Helper] Open the AeroGate VPN extension in Chrome or Edge to connect.`);
    process.exit(0);
  }
  console.error('[AeroGate PC Helper] Server error:', err?.message || err);
  process.exit(1);
});

server.listen(API_PORT, '127.0.0.1', () => {
  console.log(`[AeroGate PC Helper] Running on http://127.0.0.1:${API_PORT} | Xray ${xrayVersion}`);
  console.log(`[AeroGate PC Helper] SOCKS5: 127.0.0.1:${SOCKS_PORT} | HTTP: 127.0.0.1:${HTTP_PORT}`);
  // Warm up near-to-far pings immediately on launch
  measureAllCountriesPing(false).catch(() => {});
});

function cleanupAndExit() {
  stopActiveTunnel(true);
  process.exit(0);
}
process.on('SIGINT', cleanupAndExit);
process.on('SIGTERM', cleanupAndExit);
