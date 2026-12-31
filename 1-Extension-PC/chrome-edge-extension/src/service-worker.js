import { HELPER_BASE, COUNTRY_MAP } from './countries.js';

const STORAGE_KEY = 'aerogateState';
const DEFAULT_STATE = {
  language: 'en',
  termsAccepted: false,
  dnsServer: '1.1.1.1',
  systemProxy: false,
  helperOnline: false,
  xrayVersion: '',
  status: 'disconnected', // disconnected | connecting | connected | error
  selectedCountry: 'JP',
  activeNode: null,
  connectingStep: '',
  connectingStepMeta: null,
  connectedSince: 0,
  lastError: null,
  countryPings: {},
  scanningPings: false,
  customCount: 0,
  webrtcProtection: true,
  ipResult: null
};

let activePollTimer = null;
let actionSeq = 0;

async function getState() {
  const res = await chrome.storage.local.get(STORAGE_KEY);
  return { ...DEFAULT_STATE, ...(res[STORAGE_KEY] || {}) };
}

async function patchState(patch) {
  const cur = await getState();
  const next = { ...cur, ...patch };
  await chrome.storage.local.set({ [STORAGE_KEY]: next });
  updateBadge(next);
  return next;
}

function updateBadge(st) {
  if (st.status === 'connected' && st.activeNode?.country) {
    chrome.action.setBadgeText({ text: st.activeNode.country });
    chrome.action.setBadgeBackgroundColor({ color: '#16A34A' });
  } else if (st.status === 'connecting') {
    chrome.action.setBadgeText({ text: '...' });
    chrome.action.setBadgeBackgroundColor({ color: '#D97706' });
  } else {
    chrome.action.setBadgeText({ text: '' });
  }
}

async function applyBrowserProxy(socksPort = 10808, webrtcProtect = true) {
  const config = {
    mode: 'fixed_servers',
    rules: {
      singleProxy: {
        scheme: 'socks5',
        host: '127.0.0.1',
        port: Number(socksPort) || 10808
      },
      bypassList: [
        '127.0.0.1',
        'localhost',
        '[::1]',
        '*.local',
        '192.168.*',
        '10.*',
        'raw.githubusercontent.com'
      ]
    }
  };
  await chrome.proxy.settings.set({ value: config, scope: 'regular' });
  if (webrtcProtect && chrome.privacy?.network?.webRTCIPHandlingPolicy) {
    try {
      await chrome.privacy.network.webRTCIPHandlingPolicy.set({
        value: 'disable_non_proxied_udp'
      });
    } catch {}
  }
}

async function clearBrowserProxy() {
  try {
    await chrome.proxy.settings.clear({ scope: 'regular' });
  } catch {}
  if (chrome.privacy?.network?.webRTCIPHandlingPolicy) {
    try {
      await chrome.privacy.network.webRTCIPHandlingPolicy.set({ value: 'default' });
    } catch {}
  }
}

async function helperFetch(path, options = {}, timeoutMs = 4500) {
  const ctrl = new AbortController();
  const timer = setTimeout(() => ctrl.abort(), timeoutMs);
  try {
    const headers = { ...(options.headers || {}) };
    if (options.body && !headers['Content-Type']) {
      headers['Content-Type'] = 'application/json';
    }
    const res = await fetch(`${HELPER_BASE}${path}`, {
      ...options,
      signal: ctrl.signal,
      headers
    });
    const data = await res.json().catch(() => ({}));
    return { ok: res.ok, status: res.status, data };
  } catch (err) {
    return { ok: false, offline: true, error: err?.message || 'Helper offline' };
  } finally {
    clearTimeout(timer);
  }
}

async function syncFromHelper() {
  const cur = await getState();
  let r = await helperFetch('/api/status', { method: 'GET' }, 2500);
  if (!r.ok || r.offline || !r.data?.ok) {
    // Clear any stale browser proxy that might block loopback and retry once
    await clearBrowserProxy();
    r = await helperFetch('/api/status', { method: 'GET' }, 2500);
  }
  if (!r.ok || r.offline || !r.data?.ok) {
    return await patchState({
      helperOnline: false,
      status: 'disconnected',
      activeNode: null,
      connectingStep: '',
      connectingStepMeta: null,
      connectedSince: 0
    });
  }

  const d = r.data;
  if (d.state === 'connected' && d.node) {
    await applyBrowserProxy(d.socksPort || 10808, cur.webrtcProtection);
  } else if (d.state === 'disconnected' || d.state === 'error') {
    await clearBrowserProxy();
  }

  return await patchState({
    helperOnline: true,
    xrayVersion: d.xrayVersion || '26.12.31',
    status: d.state || 'disconnected',
    selectedCountry: d.country || cur.selectedCountry || 'JP',
    activeNode: d.node || null,
    dnsServer: d.dnsServer || cur.dnsServer || '1.1.1.1',
    systemProxy: typeof d.systemProxy === 'boolean' ? d.systemProxy : Boolean(cur.systemProxy),
    termsAccepted: Boolean(cur.termsAccepted || d.termsAccepted),
    connectingStep: d.connectingStep || '',
    connectingStepMeta: d.connectingStepMeta || null,
    connectedSince: d.connectedSince || 0,
    lastError: d.lastError || null,
    countryPings: d.countryPings || cur.countryPings || {},
    scanningPings: Boolean(d.scanningPings),
    customCount: Number(d.customCount || 0)
  });
}

function stopPolling() {
  if (activePollTimer) {
    clearInterval(activePollTimer);
    activePollTimer = null;
  }
}

function startPollingUntilSettled(seq) {
  stopPolling();
  let ticks = 0;
  activePollTimer = setInterval(async () => {
    if (seq !== actionSeq) {
      stopPolling();
      return;
    }
    ticks++;
    const st = await syncFromHelper();
    if (!st.helperOnline || (st.status !== 'connecting' && !st.scanningPings) || ticks >= 90) {
      stopPolling();
    }
  }, 450);
}

async function handleConnect(country, rotate = false) {
  const code = String(country || 'JP').toUpperCase();
  if (!COUNTRY_MAP[code]) return;

  const seq = ++actionSeq;
  // Immediate state update for 0ms UI feedback
  await patchState({
    selectedCountry: code,
    status: 'connecting',
    activeNode: null,
    connectingStep: '',
    connectingStepMeta: { key: 'scanning', country: code },
    lastError: null,
    ipResult: null
  });

  await clearBrowserProxy();

  const res = await helperFetch('/api/connect', {
    method: 'POST',
    body: JSON.stringify({ country: code, rotate })
  }, 3500);

  if (seq !== actionSeq) return;

  if (!res.ok || res.offline) {
    await patchState({
      helperOnline: false,
      status: 'error',
      connectingStep: '',
      connectingStepMeta: null,
      lastError: 'HELPER_OFFLINE'
    });
    return;
  }

  startPollingUntilSettled(seq);
}

async function handleDisconnect() {
  actionSeq++;
  stopPolling();
  await clearBrowserProxy();
  await patchState({
    status: 'disconnected',
    activeNode: null,
    connectingStep: '',
    connectedSince: 0,
    lastError: null,
    ipResult: null
  });
  await helperFetch('/api/disconnect', { method: 'POST' }, 2500);
}

async function handlePingAll(force = true) {
  const seq = ++actionSeq;
  await patchState({ scanningPings: true });
  const r = await helperFetch(`/api/ping-all?async=1&force=${force ? '1' : '0'}`, { method: 'POST' }, 3000);
  if (r.offline || !r.ok) {
    await patchState({ helperOnline: false, scanningPings: false });
    return;
  }
  startPollingUntilSettled(seq);
}

chrome.runtime.onInstalled.addListener(() => {
  chrome.alarms.create('aerogate-health', { periodInMinutes: 1 });
  syncFromHelper();
});

chrome.runtime.onStartup.addListener(() => {
  clearBrowserProxy();
  syncFromHelper();
});

chrome.alarms.onAlarm.addListener((alarm) => {
  if (alarm.name === 'aerogate-health') {
    syncFromHelper();
  }
});

chrome.runtime.onMessage.addListener((msg, _sender, sendResponse) => {
  if (!msg || !msg.type) return false;

  if (msg.type === 'SYNC_STATUS') {
    syncFromHelper().then((st) => sendResponse({ ok: true, state: st }));
    return true;
  }

  if (msg.type === 'CONNECT') {
    // Do NOT block sendResponse — fire asynchronously for instant 0ms UI response
    handleConnect(msg.country, Boolean(msg.rotate));
    sendResponse({ ok: true });
    return false;
  }

  if (msg.type === 'DISCONNECT') {
    handleDisconnect().then(() => sendResponse({ ok: true }));
    return true;
  }

  if (msg.type === 'PING_ALL') {
    handlePingAll(Boolean(msg.force));
    sendResponse({ ok: true });
    return false;
  }

  if (msg.type === 'CHECK_IP') {
    helperFetch('/api/check-ip', { method: 'GET' }, 9000).then(async (r) => {
      if (r.ok && r.data?.ok) {
        await patchState({ ipResult: r.data });
        sendResponse({ ok: true, ipResult: r.data });
      } else {
        sendResponse({ ok: false, error: r.data?.error || 'IP_CHECK_FAILED' });
      }
    });
    return true;
  }

  if (msg.type === 'SET_LANGUAGE') {
    patchState({ language: String(msg.language || 'en') }).then(() => sendResponse({ ok: true }));
    return true;
  }

  if (msg.type === 'UPDATE_HELPER_SETTINGS') {
    const patch = {};
    if (typeof msg.dnsServer === 'string') patch.dnsServer = msg.dnsServer;
    if (typeof msg.systemProxy === 'boolean') patch.systemProxy = msg.systemProxy;
    if (typeof msg.termsAccepted === 'boolean') patch.termsAccepted = msg.termsAccepted;
    patchState(patch).then(async () => {
      const r = await helperFetch('/api/settings', {
        method: 'POST',
        body: JSON.stringify(patch)
      }, 3500);
      sendResponse({ ok: r.ok || Boolean(patch.termsAccepted), data: r.data, error: r.data?.error });
    });
    return true;
  }

  if (msg.type === 'SET_WEBRTC') {
    getState().then(async (cur) => {
      const enabled = Boolean(msg.enabled);
      await patchState({ webrtcProtection: enabled });
      if (cur.status === 'connected') {
        await applyBrowserProxy(10808, enabled);
      }
      sendResponse({ ok: true });
    });
    return true;
  }

  return false;
});
