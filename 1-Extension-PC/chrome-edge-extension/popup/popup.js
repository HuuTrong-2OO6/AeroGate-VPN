import { HELPER_BASE, CONTINENT_CODES, SUPPORTED_COUNTRIES, COUNTRY_MAP } from '../src/countries.js';
import { LANGUAGES, getT } from '../src/i18n.js';

const STORAGE_KEY = 'aerogateState';
const TERMS_LOCAL_KEY = 'aerogate_terms_accepted_v1';

const els = {
  helperPill: document.getElementById('helperPill'),
  helperText: document.getElementById('helperText'),
  topbarLang: document.getElementById('topbarLang'),
  settingsLang: document.getElementById('settingsLang'),
  offlineBanner: document.getElementById('offlineBanner'),
  offlineTitle: document.getElementById('offlineTitle'),
  offlineDesc: document.getElementById('offlineDesc'),
  btnRetryHelper: document.getElementById('btnRetryHelper'),
  heroCard: document.getElementById('heroCard'),
  powerBtn: document.getElementById('powerBtn'),
  heroStatus: document.getElementById('heroStatus'),
  heroSub: document.getElementById('heroSub'),
  ipPill: document.getElementById('ipPill'),
  errorBanner: document.getElementById('errorBanner'),
  heroActions: document.getElementById('heroActions'),
  btnSwitchNode: document.getElementById('btnSwitchNode'),
  btnCheckIp: document.getElementById('btnCheckIp'),
  countriesTitle: document.getElementById('countriesTitle'),
  countriesSubtitle: document.getElementById('countriesSubtitle'),
  btnPingAll: document.getElementById('btnPingAll'),
  countrySearch: document.getElementById('countrySearch'),
  btnClearSearch: document.getElementById('btnClearSearch'),
  continentBar: document.getElementById('continentBar'),
  countryList: document.getElementById('countryList'),
  btnAddConfig: document.getElementById('btnAddConfig'),
  btnSettings: document.getElementById('btnSettings'),
  addConfigDialog: document.getElementById('addConfigDialog'),
  addConfigForm: document.getElementById('addConfigForm'),
  addModalTitle: document.getElementById('addModalTitle'),
  assignCountryLabel: document.getElementById('assignCountryLabel'),
  pasteUriLabel: document.getElementById('pasteUriLabel'),
  customCountry: document.getElementById('customCountry'),
  customInput: document.getElementById('customInput'),
  addConfigMsg: document.getElementById('addConfigMsg'),
  btnCancelAdd: document.getElementById('btnCancelAdd'),
  btnSaveConfig: document.getElementById('btnSaveConfig'),
  settingsDialog: document.getElementById('settingsDialog'),
  settingsModalTitle: document.getElementById('settingsModalTitle'),
  languageLabel: document.getElementById('languageLabel'),
  dnsSelect: document.getElementById('dnsSelect'),
  customDnsRow: document.getElementById('customDnsRow'),
  customDnsInput: document.getElementById('customDnsInput'),
  btnSaveDns: document.getElementById('btnSaveDns'),
  chkSystemProxy: document.getElementById('chkSystemProxy'),
  webrtcLabel: document.getElementById('webrtcLabel'),
  chkWebrtc: document.getElementById('chkWebrtc'),
  btnExportJson: document.getElementById('btnExportJson'),
  btnToggleImport: document.getElementById('btnToggleImport'),
  importBox: document.getElementById('importBox'),
  importTextarea: document.getElementById('importTextarea'),
  btnConfirmImport: document.getElementById('btnConfirmImport'),
  savedConfigsLabel: document.getElementById('savedConfigsLabel'),
  customCountSpan: document.getElementById('customCountSpan'),
  customList: document.getElementById('customList'),
  settingsMsg: document.getElementById('settingsMsg'),
  btnViewTerms: document.getElementById('btnViewTerms'),
  btnCloseSettings: document.getElementById('btnCloseSettings'),
  termsDialog: document.getElementById('termsDialog'),
  chkAcceptTerms: document.getElementById('chkAcceptTerms'),
  btnAcceptTerms: document.getElementById('btnAcceptTerms')
};

const PRESET_DNS = new Set(['1.1.1.1', '8.8.8.8', '94.140.14.14', '9.9.9.9']);

let currentState = {
  language: 'en',
  selectedContinent: 'ALL',
  searchQuery: '',
  termsAccepted: false,
  dnsServer: '1.1.1.1',
  systemProxy: false,
  helperOnline: false,
  xrayVersion: '',
  status: 'disconnected',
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

let clockInterval = null;

function t() {
  return getT(currentState.language);
}

function countryName(code) {
  return t().countries[code] || COUNTRY_MAP[code]?.nameEn || code;
}

function formatDuration(sec) {
  const h = Math.floor(sec / 3600);
  const m = Math.floor((sec % 3600) / 60);
  const s = sec % 60;
  const pad = (n) => String(n).padStart(2, '0');
  return h > 0 ? `${h}:${pad(m)}:${pad(s)}` : `${pad(m)}:${pad(s)}`;
}

function populateLanguageSelects() {
  els.topbarLang.innerHTML = '';
  els.settingsLang.innerHTML = '';
  for (const lang of LANGUAGES) {
    const o1 = document.createElement('option');
    o1.value = lang.code;
    o1.textContent = lang.shortLabel;
    els.topbarLang.appendChild(o1);

    const o2 = document.createElement('option');
    o2.value = lang.code;
    o2.textContent = lang.nativeName;
    els.settingsLang.appendChild(o2);
  }
}

function populateCountrySelect() {
  const prev = els.customCountry.value || currentState.selectedCountry || 'JP';
  els.customCountry.innerHTML = '';
  for (const c of SUPPORTED_COUNTRIES) {
    const opt = document.createElement('option');
    opt.value = c.code;
    opt.textContent = `${c.flag} ${countryName(c.code)} (${c.code})`;
    els.customCountry.appendChild(opt);
  }
  els.customCountry.value = prev;
}

function applyStaticLabels() {
  const tr = t();
  document.documentElement.lang = currentState.language || 'en';
  els.topbarLang.value = currentState.language || 'en';
  els.settingsLang.value = currentState.language || 'en';
  els.btnAddConfig.textContent = tr.addConfigBtn;
  els.btnSettings.title = tr.settingsTitleAttr;
  els.offlineTitle.textContent = tr.offlineTitle;
  els.offlineDesc.textContent = tr.offlineDesc;
  els.btnRetryHelper.textContent = tr.retryHelperBtn;
  els.btnSwitchNode.textContent = tr.switchNodeBtn;
  if (!els.btnCheckIp.disabled) els.btnCheckIp.textContent = tr.checkIpBtn;
  els.countriesTitle.textContent = tr.countriesTitle;
  els.countriesSubtitle.textContent = tr.countriesSubtitle;
  if (els.countrySearch) els.countrySearch.placeholder = tr.searchPlaceholder || 'Search country...';
  els.addModalTitle.textContent = tr.addModalTitle;
  els.assignCountryLabel.textContent = tr.assignCountryLabel;
  els.pasteUriLabel.textContent = tr.pasteUriLabel;
  els.customInput.placeholder = tr.pasteUriPlaceholder;
  els.btnCancelAdd.textContent = tr.cancelBtn;
  els.btnSaveConfig.textContent = tr.saveConnectBtn;
  els.settingsModalTitle.textContent = tr.settingsModalTitle;
  els.languageLabel.textContent = tr.languageLabel;
  els.webrtcLabel.textContent = tr.webrtcLabel;
  els.btnExportJson.textContent = tr.exportJsonBtn;
  els.btnToggleImport.textContent = tr.importJsonBtn;
  els.importTextarea.placeholder = tr.importPlaceholder;
  els.btnConfirmImport.textContent = tr.confirmImportBtn;
  els.savedConfigsLabel.textContent = tr.savedConfigsLabel;
  els.btnCloseSettings.textContent = tr.closeBtn;
  populateCountrySelect();
}

function formatConnectingStep() {
  const tr = t();
  const meta = currentState.connectingStepMeta;
  if (meta?.key === 'scanning') {
    return tr.connectingScanning(countryName(meta.country || currentState.selectedCountry));
  }
  if (meta?.key === 'verifying') {
    return tr.connectingVerifying(meta.ms);
  }
  if (meta?.key === 'starting') {
    return tr.connectingStarting(meta.protocol || 'Xray', meta.ms || 0);
  }
  return currentState.connectingStep || tr.connectingDefault;
}

function renderState(st) {
  currentState = { ...currentState, ...st };
  const tr = t();
  applyStaticLabels();

  els.helperPill.dataset.online = String(Boolean(currentState.helperOnline));
  els.helperText.textContent = currentState.helperOnline
    ? tr.helperOnline(currentState.xrayVersion || '26.12.31')
    : tr.helperOffline;
  els.offlineBanner.hidden = Boolean(currentState.helperOnline);

  const stName = currentState.status || 'disconnected';
  els.heroCard.dataset.status = stName;

  const activeCountryCode = currentState.activeNode?.country || currentState.selectedCountry || 'JP';
  const cInfo = COUNTRY_MAP[activeCountryCode] || SUPPORTED_COUNTRIES[0];
  const cLabel = countryName(activeCountryCode);

  if (stName === 'connected') {
    els.heroStatus.textContent = `${tr.statusConnected} · ${cInfo.flag} ${cLabel}`;
    updateConnectedSubtitle();
    els.heroActions.hidden = false;
  } else if (stName === 'connecting') {
    els.heroStatus.textContent = `${tr.statusConnecting} · ${cInfo.flag} ${cLabel}`;
    els.heroSub.textContent = formatConnectingStep();
    els.heroActions.hidden = true;
  } else {
    els.heroStatus.textContent = `${tr.statusReady} · ${cInfo.flag} ${cLabel}`;
    els.heroSub.textContent = tr.heroTapHint;
    els.heroActions.hidden = true;
  }

  if (currentState.ipResult?.ip) {
    const ip = currentState.ipResult;
    const loc = [ip.city, ip.country].filter(Boolean).join(', ');
    els.ipPill.textContent = `IP: ${ip.ip} · ${loc} (${ip.latencyMs}ms)`;
    els.ipPill.hidden = false;
  } else {
    els.ipPill.hidden = true;
  }

  if (currentState.lastError) {
    els.errorBanner.textContent = currentState.lastError === 'HELPER_OFFLINE'
      ? tr.helperNotRunningErr
      : currentState.lastError;
    els.errorBanner.hidden = false;
  } else {
    els.errorBanner.hidden = true;
  }

  els.btnPingAll.disabled = Boolean(currentState.scanningPings);
  els.btnPingAll.textContent = currentState.scanningPings ? tr.pingingBtn : tr.pingBtn;
  els.chkWebrtc.checked = currentState.webrtcProtection !== false;
  els.chkSystemProxy.checked = Boolean(currentState.systemProxy);

  const curDns = currentState.dnsServer || '1.1.1.1';
  if (PRESET_DNS.has(curDns)) {
    els.dnsSelect.value = curDns;
    els.customDnsRow.hidden = true;
  } else {
    els.dnsSelect.value = 'custom';
    els.customDnsInput.value = curDns;
    els.customDnsRow.hidden = false;
  }

  renderContinents();
  renderCountries();
}

function updateConnectedSubtitle() {
  if (currentState.status !== 'connected' || !currentState.activeNode) return;
  const n = currentState.activeNode;
  const elapsed = currentState.connectedSince
    ? Math.max(0, Math.floor((Date.now() - currentState.connectedSince) / 1000))
    : 0;
  const steamBadge = n.steamOk ? ' · Steam ✓' : '';
  els.heroSub.textContent = `${n.protocol} · ${n.latencyMs}ms${steamBadge} · ${formatDuration(elapsed)}`;
}

function renderContinents() {
  const tr = t();
  const active = currentState.selectedContinent || 'ALL';
  els.continentBar.innerHTML = '';
  for (const code of CONTINENT_CODES) {
    const count = code === 'ALL'
      ? SUPPORTED_COUNTRIES.length
      : SUPPORTED_COUNTRIES.filter((c) => c.continent === code).length;
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'continent-chip';
    btn.dataset.active = String(active === code);
    btn.textContent = `${tr.continents[code] || code} (${count})`;
    btn.addEventListener('click', () => {
      currentState.selectedContinent = code;
      renderContinents();
      renderCountries();
    });
    els.continentBar.appendChild(btn);
  }
}

function normalizeSearchText(str) {
  return String(str || '')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'd')
    .toLowerCase()
    .trim();
}

function renderCountries() {
  const tr = t();
  const pings = currentState.countryPings || {};
  const continent = currentState.selectedContinent || 'ALL';
  const rawQuery = (currentState.searchQuery || '').trim();
  const q = normalizeSearchText(rawQuery);
  const filtered = q
    ? SUPPORTED_COUNTRIES.filter((c) => {
        const hay = normalizeSearchText(`${countryName(c.code)} ${c.nameEn} ${c.code} ${c.cityHint}`);
        return hay.includes(q);
      })
    : (continent === 'ALL'
        ? SUPPORTED_COUNTRIES
        : SUPPORTED_COUNTRIES.filter((c) => c.continent === continent));
  const sorted = [...filtered].sort((a, b) => {
    const pa = pings[a.code]?.bestPingMs ?? 999999;
    const pb = pings[b.code]?.bestPingMs ?? 999999;
    if (pa !== pb) return pa - pb;
    return SUPPORTED_COUNTRIES.indexOf(a) - SUPPORTED_COUNTRIES.indexOf(b);
  });

  els.countryList.innerHTML = '';
  if (sorted.length === 0) {
    const empty = document.createElement('li');
    empty.className = 'empty-search';
    empty.textContent = tr.noSearchMatch || 'No matching countries found.';
    els.countryList.appendChild(empty);
    return;
  }
  for (const c of sorted) {
    const summary = pings[c.code];
    const isConnected = currentState.status === 'connected' && currentState.activeNode?.country === c.code;
    const isConnecting = currentState.status === 'connecting' && currentState.selectedCountry === c.code;
    const isSelected = currentState.selectedCountry === c.code;

    const li = document.createElement('li');
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'country-item';
    btn.dataset.country = c.code;
    btn.dataset.selected = String(isSelected);
    btn.dataset.connected = String(isConnected);
    btn.dataset.connecting = String(isConnecting);

    const left = document.createElement('div');
    left.className = 'country-left';

    const flag = document.createElement('span');
    flag.className = 'flag';
    flag.textContent = c.flag;

    const textWrap = document.createElement('div');
    const nameEl = document.createElement('div');
    nameEl.className = 'country-name';
    nameEl.textContent = countryName(c.code);
    const codeSpan = document.createElement('span');
    codeSpan.className = 'country-code';
    codeSpan.textContent = c.code;
    nameEl.appendChild(codeSpan);

    const meta = document.createElement('div');
    meta.className = 'country-meta';
    if (isConnected) meta.textContent = tr.rowConnected;
    else if (isConnecting) meta.textContent = tr.rowConnecting;
    else if (summary?.aliveCount > 0) meta.textContent = `${c.cityHint} · ${tr.rowNodesReady(summary.aliveCount)}`;
    else meta.textContent = c.cityHint;

    textWrap.append(nameEl, meta);
    left.append(flag, textWrap);
    btn.appendChild(left);

    if (isConnecting) {
      const sp = document.createElement('span');
      sp.className = 'mini-spinner';
      btn.appendChild(sp);
    } else if (isConnected) {
      const b = document.createElement('span');
      b.className = 'ping-badge good';
      b.textContent = 'ON';
      btn.appendChild(b);
    } else if (summary?.bestPingMs != null) {
      const ms = summary.bestPingMs;
      const b = document.createElement('span');
      b.className = `ping-badge ${ms <= 120 ? 'good' : ms <= 260 ? 'mid' : 'high'}`;
      b.textContent = `${ms}ms`;
      btn.appendChild(b);
    } else {
      const b = document.createElement('span');
      b.className = 'ping-badge neutral';
      b.textContent = currentState.scanningPings ? '...' : '--';
      btn.appendChild(b);
    }

    btn.addEventListener('click', () => {
      if (isConnected) return;
      triggerInstantConnect(c.code, false);
    });

    li.appendChild(btn);
    els.countryList.appendChild(li);
  }
}

function triggerInstantConnect(countryCode, rotate = false) {
  renderState({
    ...currentState,
    selectedCountry: countryCode,
    status: 'connecting',
    activeNode: null,
    connectingStep: '',
    connectingStepMeta: { key: 'scanning', country: countryCode },
    lastError: null,
    ipResult: null
  });
  chrome.runtime.sendMessage({ type: 'CONNECT', country: countryCode, rotate }, () => {
    if (chrome.runtime.lastError) {
      // Service worker was sleeping or needs reload; retry sync
      renderState({ ...currentState, status: 'disconnected', lastError: t().helperNotRunningErr });
    }
  });
}

function handleLanguageChange(newLang) {
  renderState({ ...currentState, language: newLang });
  chrome.runtime.sendMessage({ type: 'SET_LANGUAGE', language: newLang });
}

els.topbarLang.addEventListener('change', () => handleLanguageChange(els.topbarLang.value));
els.settingsLang.addEventListener('change', () => handleLanguageChange(els.settingsLang.value));

els.powerBtn.addEventListener('click', () => {
  if (currentState.status === 'connected' || currentState.status === 'connecting') {
    renderState({
      ...currentState,
      status: 'disconnected',
      activeNode: null,
      connectingStep: '',
      connectingStepMeta: null,
      ipResult: null
    });
    chrome.runtime.sendMessage({ type: 'DISCONNECT' });
  } else {
    triggerInstantConnect(currentState.selectedCountry || 'JP', false);
  }
});

els.btnSwitchNode.addEventListener('click', () => {
  const code = currentState.activeNode?.country || currentState.selectedCountry || 'JP';
  triggerInstantConnect(code, true);
});

els.btnCheckIp.addEventListener('click', () => {
  const tr = t();
  els.btnCheckIp.disabled = true;
  els.btnCheckIp.textContent = tr.checkingIpBtn;
  chrome.runtime.sendMessage({ type: 'CHECK_IP' }, (res) => {
    els.btnCheckIp.disabled = false;
    els.btnCheckIp.textContent = t().checkIpBtn;
    if (res?.ok && res.ipResult) {
      renderState({ ...currentState, ipResult: res.ipResult });
    } else {
      renderState({ ...currentState, lastError: t().ipCheckFailed });
    }
  });
});

els.btnPingAll.addEventListener('click', () => {
  renderState({ ...currentState, scanningPings: true });
  chrome.runtime.sendMessage({ type: 'PING_ALL', force: true });
});

if (els.countrySearch) {
  els.countrySearch.addEventListener('input', () => {
    currentState.searchQuery = els.countrySearch.value;
    if (els.btnClearSearch) els.btnClearSearch.hidden = currentState.searchQuery.length === 0;
    renderCountries();
  });
}

if (els.btnClearSearch) {
  els.btnClearSearch.addEventListener('click', () => {
    currentState.searchQuery = '';
    if (els.countrySearch) {
      els.countrySearch.value = '';
      els.countrySearch.focus();
    }
    els.btnClearSearch.hidden = true;
    renderCountries();
  });
}

els.btnRetryHelper.addEventListener('click', () => {
  chrome.runtime.sendMessage({ type: 'SYNC_STATUS' }, (res) => {
    if (res?.state) renderState(res.state);
  });
});

document.querySelectorAll('[data-close]').forEach((btn) => {
  btn.addEventListener('click', () => {
    document.getElementById(btn.dataset.close)?.close();
  });
});

els.btnAddConfig.addEventListener('click', () => {
  populateCountrySelect();
  els.customCountry.value = currentState.selectedCountry || 'JP';
  els.customInput.value = '';
  els.addConfigMsg.hidden = true;
  els.addConfigDialog.showModal();
});

els.addConfigForm.addEventListener('submit', async (e) => {
  e.preventDefault();
  const tr = t();
  const country = els.customCountry.value;
  const input = els.customInput.value.trim();
  if (!input) {
    els.addConfigMsg.textContent = tr.pasteEmptyErr;
    els.addConfigMsg.hidden = false;
    return;
  }
  try {
    const res = await fetch(`${HELPER_BASE}/api/custom`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ country, input })
    });
    const data = await res.json();
    if (!res.ok || !data.ok) {
      els.addConfigMsg.textContent = data.error || tr.saveFailedErr;
      els.addConfigMsg.hidden = false;
      return;
    }
    els.addConfigDialog.close();
    triggerInstantConnect(country, false);
  } catch {
    els.addConfigMsg.textContent = tr.helperNotRunningErr;
    els.addConfigMsg.hidden = false;
  }
});

async function loadCustomNodesList() {
  const tr = t();
  els.customList.innerHTML = '';
  try {
    const res = await fetch(`${HELPER_BASE}/api/custom`);
    const data = await res.json();
    const list = data.customNodes || [];
    els.customCountSpan.textContent = String(list.length);
    if (list.length === 0) {
      const li = document.createElement('li');
      li.className = 'custom-row';
      li.textContent = tr.noCustomConfigs;
      els.customList.appendChild(li);
      return;
    }
    for (const n of list) {
      const li = document.createElement('li');
      li.className = 'custom-row';
      const txt = document.createElement('span');
      txt.className = 'custom-row-text';
      txt.textContent = `${COUNTRY_MAP[n.country]?.flag || ''} ${n.protocol} · ${n.host}:${n.port}`;
      const del = document.createElement('button');
      del.type = 'button';
      del.className = 'btn-del';
      del.textContent = tr.deleteBtn;
      del.addEventListener('click', async () => {
        await fetch(`${HELPER_BASE}/api/custom?id=${encodeURIComponent(n.id)}`, { method: 'DELETE' });
        loadCustomNodesList();
      });
      li.append(txt, del);
      els.customList.appendChild(li);
    }
  } catch {
    els.customCountSpan.textContent = '0';
  }
}

els.btnSettings.addEventListener('click', () => {
  els.settingsMsg.hidden = true;
  els.importBox.hidden = true;
  loadCustomNodesList();
  els.settingsDialog.showModal();
});

els.chkWebrtc.addEventListener('change', () => {
  chrome.runtime.sendMessage({ type: 'SET_WEBRTC', enabled: els.chkWebrtc.checked });
});

els.chkSystemProxy.addEventListener('change', () => {
  const enabled = els.chkSystemProxy.checked;
  currentState.systemProxy = enabled;
  chrome.runtime.sendMessage({ type: 'UPDATE_HELPER_SETTINGS', systemProxy: enabled }, (res) => {
    els.settingsMsg.textContent = res?.ok ? `System Proxy: ${enabled ? 'ON' : 'OFF'}` : t().helperNotRunningErr;
    els.settingsMsg.hidden = false;
  });
});

els.dnsSelect.addEventListener('change', () => {
  if (els.dnsSelect.value === 'custom') {
    els.customDnsRow.hidden = false;
    els.customDnsInput.focus();
    return;
  }
  els.customDnsRow.hidden = true;
  const dns = els.dnsSelect.value;
  currentState.dnsServer = dns;
  chrome.runtime.sendMessage({ type: 'UPDATE_HELPER_SETTINGS', dnsServer: dns }, (res) => {
    els.settingsMsg.textContent = res?.ok ? `DNS updated: ${dns}` : (res?.error || t().helperNotRunningErr);
    els.settingsMsg.hidden = false;
  });
});

els.btnSaveDns.addEventListener('click', () => {
  const dns = els.customDnsInput.value.trim();
  if (!/^\d{1,3}(\.\d{1,3}){3}$/.test(dns)) {
    els.settingsMsg.textContent = 'Please enter a valid IPv4 DNS (e.g. 1.0.0.1).';
    els.settingsMsg.hidden = false;
    return;
  }
  currentState.dnsServer = dns;
  chrome.runtime.sendMessage({ type: 'UPDATE_HELPER_SETTINGS', dnsServer: dns }, (res) => {
    els.settingsMsg.textContent = res?.ok ? `DNS updated: ${dns}` : (res?.error || t().helperNotRunningErr);
    els.settingsMsg.hidden = false;
  });
});

els.btnViewTerms.addEventListener('click', () => {
  els.settingsDialog.close();
  els.chkAcceptTerms.checked = Boolean(currentState.termsAccepted);
  els.btnAcceptTerms.disabled = !els.chkAcceptTerms.checked;
  els.termsDialog.showModal();
});

els.chkAcceptTerms.addEventListener('change', () => {
  els.btnAcceptTerms.disabled = !els.chkAcceptTerms.checked;
});

els.btnAcceptTerms.addEventListener('click', async () => {
  currentState.termsAccepted = true;
  try { localStorage.setItem(TERMS_LOCAL_KEY, 'true'); } catch {}
  try { await chrome.storage.local.set({ [TERMS_LOCAL_KEY]: true }); } catch {}
  chrome.runtime.sendMessage({ type: 'UPDATE_HELPER_SETTINGS', termsAccepted: true });
  els.termsDialog.close();
});

els.termsDialog.addEventListener('cancel', (e) => {
  if (!currentState.termsAccepted) e.preventDefault();
});

els.btnExportJson.addEventListener('click', async () => {
  const tr = t();
  try {
    const res = await fetch(`${HELPER_BASE}/api/custom/export`);
    const txt = await res.text();
    await navigator.clipboard.writeText(txt);
    els.settingsMsg.textContent = tr.copiedJsonMsg;
    els.settingsMsg.hidden = false;
  } catch {
    els.settingsMsg.textContent = tr.helperNotRunningErr;
    els.settingsMsg.hidden = false;
  }
});

els.btnToggleImport.addEventListener('click', () => {
  els.importBox.hidden = !els.importBox.hidden;
});

els.btnConfirmImport.addEventListener('click', async () => {
  const tr = t();
  try {
    const payload = JSON.parse(els.importTextarea.value.trim());
    const res = await fetch(`${HELPER_BASE}/api/custom/import`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });
    const data = await res.json();
    els.settingsMsg.textContent = data.ok ? tr.importedMsg(data.added) : (data.error || tr.importErrorMsg);
    els.settingsMsg.hidden = false;
    els.importTextarea.value = '';
    els.importBox.hidden = true;
    loadCustomNodesList();
  } catch {
    els.settingsMsg.textContent = tr.importErrorMsg;
    els.settingsMsg.hidden = false;
  }
});

chrome.storage.onChanged.addListener((changes, area) => {
  if (area === 'local' && changes[STORAGE_KEY]?.newValue) {
    renderState(changes[STORAGE_KEY].newValue);
  }
});

populateLanguageSelects();
populateCountrySelect();
chrome.storage.local.get([STORAGE_KEY, TERMS_LOCAL_KEY]).then((res) => {
  const localAccepted = (() => {
    try { return localStorage.getItem(TERMS_LOCAL_KEY) === 'true'; } catch { return false; }
  })() || Boolean(res[TERMS_LOCAL_KEY]);
  const stored = { ...(res[STORAGE_KEY] || currentState) };
  if (localAccepted) stored.termsAccepted = true;
  renderState(stored);
  chrome.runtime.sendMessage({ type: 'SYNC_STATUS' }, (resp) => {
    const finalSt = { ...(resp?.state || stored) };
    if (localAccepted || finalSt.termsAccepted) {
      finalSt.termsAccepted = true;
      try { localStorage.setItem(TERMS_LOCAL_KEY, 'true'); } catch {}
      chrome.storage.local.set({ [TERMS_LOCAL_KEY]: true }).catch(() => {});
    }
    if (resp?.state) renderState(finalSt);
    if (!finalSt.termsAccepted && !els.termsDialog.open) {
      els.chkAcceptTerms.checked = false;
      els.btnAcceptTerms.disabled = true;
      els.termsDialog.showModal();
    }
  });
});

clockInterval = setInterval(updateConnectedSubtitle, 1000);
window.addEventListener('unload', () => clearInterval(clockInterval));
