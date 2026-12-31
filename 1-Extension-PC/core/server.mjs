import http from 'node:http';
import fs from 'node:fs';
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
const XRAY_BIN = path.join(__dirname, 'bin', process.platform === 'win32' ? 'xray.exe' : 'xray');
const CUSTOM_FILE = path.join(__dirname, 'custom-nodes.json');
const RUNTIME_DIR = path.join(__dirname, 'runtime');
fs.mkdirSync(RUNTIME_DIR, { recursive: true });

const API_PORT = 17890;
const SOCKS_PORT = 10808;
const HTTP_PORT = 10809;
const SOLISPIRIT_BASE = 'https://raw.githubusercontent.com/SoliSpirit/v2ray-configs/main/Countries';
const BARRYFAR_URL = 'https://raw.githubusercontent.com/barry-far/V2ray-config/main/All_Configs_Sub.txt';
const STEAM_PROBE_URL = 'https://store.steampowered.com/favicon.ico';
const FALLBACK_PROBE_URL = 'https://www.gstatic.com/generate_204';

const RAW_CACHE_TTL_MS = 10 * 60 * 1000;
const PING_CACHE_TTL_MS = 3 * 60 * 1000;

let xrayVersion = '26.12.31';
try {
  const out = execFileSync(XRAY_BIN, ['version'], { encoding: 'utf8', timeout: 3000 });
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
  fs.writeFileSync(CUSTOM_FILE, JSON.stringify({ version: 2, app: 'AeroGateVPN', customNodes: nodes }, null, 2), 'utf8');
  pingedPoolCache.clear();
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

function selectDiverseSample(pool, maxCount) {
  if (pool.length <= maxCount) return pool;
  const customs = pool.filter((n) => n.isCustom);
  const nonCustom = pool.filter((n) => !n.isCustom);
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
  const map = {
    UA: ['🇺🇦', 'Ukraine', 'Kyiv', '-UA', '_UA', ' UA'],
    JP: ['🇯🇵', 'Japan', 'Tokyo', 'Osaka', '-JP', '_JP', ' JP'],
    US: ['🇺🇸', 'United States', 'USA', 'Los Angeles', 'New York', '-US', '_US', ' US'],
    BR: ['🇧🇷', 'Brazil', 'Sao Paulo', 'São Paulo', '-BR', '_BR', ' BR'],
    HK: ['🇭🇰', 'Hong Kong', 'HongKong', '-HK', '_HK', ' HK'],
    KR: ['🇰🇷', 'Korea', 'Seoul', '-KR', '_KR', ' KR'],
    SG: ['🇸🇬', 'Singapore', '-SG', '_SG', ' SG']
  };
  return map[code] || [code];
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

  const fetched = [];
  const soliText = await fetchText(`${SOLISPIRIT_BASE}/${country.soliSpiritFile}`, 8500);
  if (soliText) {
    for (const line of decodeSubscriptionLines(soliText)) {
      const node = parseShareUri(line, countryCode, 'SoliSpirit', false);
      if (node && buildOutboundObject(node)) {
        fetched.push(node);
        if (fetched.length >= 220) break;
      }
    }
  }

  if (fetched.length < 20) {
    const barryLines = await getBarryFarLines();
    const kws = countryKeywords(countryCode);
    for (const line of barryLines) {
      const hash = line.includes('#') ? line.slice(line.indexOf('#') + 1) : '';
      if (!hash) continue;
      if (kws.some((k) => hash.toLowerCase().includes(k.toLowerCase()))) {
        const node = parseShareUri(line, countryCode, 'BarryFar', false);
        if (node && buildOutboundObject(node)) {
          fetched.push(node);
          if (fetched.length >= 140) break;
        }
      }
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
    await Promise.all(SUPPORTED_COUNTRIES.map(async (c) => {
      const pool = await getRawNodesForCountry(c.code, forceRefresh);
      if (pool.length === 0) {
        runtimeState.countryPings[c.code] = { countryCode: c.code, bestPingMs: null, aliveCount: 0, totalCount: 0 };
        return;
      }
      const sample = selectDiverseSample(pool, 36);
      const measured = await mapWithConcurrency(sample, 24, async (n) => ({
        ...n,
        latencyMs: await measureTcpLatency(n.host, n.port, 1050)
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
    }));
  } finally {
    runtimeState.scanningPings = false;
  }
  return runtimeState.countryPings;
}

async function getPingSortedNodes(countryCode, forceSweep = false) {
  const now = Date.now();
  const customs = loadCustomNodes().filter((n) => n.country === countryCode);
  const cached = pingedPoolCache.get(countryCode);
  if (!forceSweep && cached && now - cached.measuredAt < PING_CACHE_TTL_MS && cached.nodes.length >= 6) {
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

async function raceWaveWithXray(wave, token) {
  const basePort = await findConsecutiveFreeBasePort(wave.length);
  const built = buildMultiProbeXrayConfig(wave, basePort);
  if (!built) return { steamWinner: null, fallbackWinner: null };

  const cfgPath = path.join(RUNTIME_DIR, `probe-${token}-${Date.now()}.json`);
  fs.writeFileSync(cfgPath, JSON.stringify(built.config), 'utf8');

  if (activeProbeProc) {
    killProc(activeProbeProc);
    activeProbeProc = null;
  }

  const proc = spawn(XRAY_BIN, ['run', '-c', cfgPath], { stdio: 'ignore', windowsHide: true });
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
        const singlePath = path.join(RUNTIME_DIR, `chk-${token}-${validNodes.length}.json`);
        fs.writeFileSync(singlePath, JSON.stringify(single.config), 'utf8');
        try {
          execFileSync(XRAY_BIN, ['run', '-test', '-c', singlePath], { stdio: 'ignore', timeout: 1200 });
          validNodes.push(n);
        } catch {}
        try { fs.unlinkSync(singlePath); } catch {}
      }
      if (validNodes.length === 0 || token !== connectToken) {
        return { steamWinner: null, fallbackWinner: null };
      }
      const rebuilt = buildMultiProbeXrayConfig(validNodes, basePort);
      fs.writeFileSync(cfgPath, JSON.stringify(rebuilt.config), 'utf8');
      const proc2 = spawn(XRAY_BIN, ['run', '-c', cfgPath], { stdio: 'ignore', windowsHide: true });
      activeProbeProc = proc2;
      ready = await waitForPortOpen(rebuilt.mapping[0].port, 2000);
      if (!ready || token !== connectToken) {
        killProc(proc2);
        if (activeProbeProc === proc2) activeProbeProc = null;
        return { steamWinner: null, fallbackWinner: null };
      }
      built.mapping.length = 0;
      built.mapping.push(...rebuilt.mapping);
    }
    if (!ready || token !== connectToken) {
      return { steamWinner: null, fallbackWinner: null };
    }

    let steamWinner = null;
    let fallbackWinner = null;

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
            const steamRes = await probeHttpsViaHttpProxy(item.port, STEAM_PROBE_URL, 3800, false);
            if (steamRes.ok && !resolved && token === connectToken) {
              steamWinner = {
                ...item.node,
                latencyMs: steamRes.latencyMs,
                verified: true,
                steamOk: true
              };
              done();
              return;
            }
            if (resolved || token !== connectToken) return;
            const fbRes = await probeHttpsViaHttpProxy(item.port, FALLBACK_PROBE_URL, 2600, false);
            if (fbRes.ok && !resolved && token === connectToken) {
              const cand = {
                ...item.node,
                latencyMs: fbRes.latencyMs,
                verified: true,
                steamOk: false
              };
              if (!fallbackWinner || cand.latencyMs < fallbackWinner.latencyMs) {
                fallbackWinner = cand;
              }
            }
          } finally {
            remaining--;
            if (remaining <= 0) done();
          }
        })();
      }
    });

    return { steamWinner, fallbackWinner };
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
  const cfg = buildMainXrayConfig(node, { socksPort: SOCKS_PORT, httpPort: HTTP_PORT });
  if (!cfg) throw new Error(`Không build được cấu hình Xray cho ${node.protocol}`);

  const cfgPath = path.join(RUNTIME_DIR, 'active-config.json');
  fs.writeFileSync(cfgPath, JSON.stringify(cfg, null, 2), 'utf8');

  const proc = spawn(XRAY_BIN, ['run', '-c', cfgPath], { stdio: 'ignore', windowsHide: true });
  activeXrayProc = proc;

  proc.once('exit', () => {
    if (activeXrayProc === proc) {
      activeXrayProc = null;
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
}

function stopActiveTunnel(resetState = true) {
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

    const maxTest = candidates.slice(0, 36);
    const waveSize = 6;
    let winner = null;
    let bestFallback = null;

    for (let i = 0; i < maxTest.length; i += waveSize) {
      if (myToken !== connectToken) return null;
      const wave = maxTest.slice(i, i + waveSize);
      const minTcp = Math.min(...wave.map((n) => n.latencyMs));
      const hint = minTcp < 9000 ? ` (${minTcp}ms)` : '';
      runtimeState.connectingStep = `Verifying Xray + Steam${hint}...`;
      runtimeState.connectingStepMeta = { key: 'verifying', ms: minTcp < 9000 ? minTcp : null };

      const { steamWinner, fallbackWinner } = await raceWaveWithXray(wave, myToken);
      if (myToken !== connectToken) return null;

      if (steamWinner) {
        winner = steamWinner;
        break;
      }
      if (fallbackWinner && (!bestFallback || fallbackWinner.latencyMs < bestFallback.latencyMs)) {
        bestFallback = fallbackWinner;
      }
      if (bestFallback && i >= waveSize) {
        winner = bestFallback;
        break;
      }
    }

    winner = winner || bestFallback;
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
  return {
    ok: true,
    helperVersion: '2.0.0',
    xrayVersion,
    state: runtimeState.state,
    country: runtimeState.country,
    node: runtimeState.node,
    socksPort: SOCKS_PORT,
    httpPort: HTTP_PORT,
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
          sendJson(res, 200, { ...buildStatusPayload(), ok: Boolean(winner) });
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
