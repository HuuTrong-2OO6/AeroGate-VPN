import { HELPER_BASE, SUPPORTED_COUNTRIES, COUNTRY_MAP } from '../src/countries.js';

const STORAGE_KEY = 'aerogateState';

const els = {
  helperPill: document.getElementById('helperPill'),
  helperText: document.getElementById('helperText'),
  offlineBanner: document.getElementById('offlineBanner'),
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
  btnPingAll: document.getElementById('btnPingAll'),
  countryList: document.getElementById('countryList'),
  btnAddConfig: document.getElementById('btnAddConfig'),
  btnSettings: document.getElementById('btnSettings'),
  addConfigDialog: document.getElementById('addConfigDialog'),
  addConfigForm: document.getElementById('addConfigForm'),
  customCountry: document.getElementById('customCountry'),
  customInput: document.getElementById('customInput'),
  addConfigMsg: document.getElementById('addConfigMsg'),
  settingsDialog: document.getElementById('settingsDialog'),
  chkWebrtc: document.getElementById('chkWebrtc'),
  btnExportJson: document.getElementById('btnExportJson'),
  btnToggleImport: document.getElementById('btnToggleImport'),
  importBox: document.getElementById('importBox'),
  importTextarea: document.getElementById('importTextarea'),
  btnConfirmImport: document.getElementById('btnConfirmImport'),
  customCountSpan: document.getElementById('customCountSpan'),
  customList: document.getElementById('customList'),
  settingsMsg: document.getElementById('settingsMsg')
};

let currentState = {
  helperOnline: false,
  xrayVersion: '',
  status: 'disconnected',
  selectedCountry: 'JP',
  activeNode: null,
  connectingStep: '',
  connectedSince: 0,
  lastError: null,
  countryPings: {},
  scanningPings: false,
  customCount: 0,
  webrtcProtection: true,
  ipResult: null
};

let clockInterval = null;

function formatDuration(sec) {
  const h = Math.floor(sec / 3600);
  const m = Math.floor((sec % 3600) / 60);
  const s = sec % 60;
  const pad = (n) => String(n).padStart(2, '0');
  return h > 0 ? `${h}:${pad(m)}:${pad(s)}` : `${pad(m)}:${pad(s)}`;
}

function populateCountrySelect() {
  els.customCountry.innerHTML = '';
  for (const c of SUPPORTED_COUNTRIES) {
    const opt = document.createElement('option');
    opt.value = c.code;
    opt.textContent = `${c.flag} ${c.nameVi} (${c.code})`;
    els.customCountry.appendChild(opt);
  }
}

function renderState(st) {
  currentState = { ...currentState, ...st };

  // Helper online pill
  els.helperPill.dataset.online = String(Boolean(currentState.helperOnline));
  els.helperText.textContent = currentState.helperOnline
    ? `Xray-core ${currentState.xrayVersion || '26.12.31'} · Sẵn sàng`
    : 'PC Helper chưa chạy';
  els.offlineBanner.hidden = Boolean(currentState.helperOnline);

  // Hero card
  const stName = currentState.status || 'disconnected';
  els.heroCard.dataset.status = stName;

  const activeCountryCode = currentState.activeNode?.country || currentState.selectedCountry || 'JP';
  const cInfo = COUNTRY_MAP[activeCountryCode] || SUPPORTED_COUNTRIES[0];

  if (stName === 'connected') {
    els.heroStatus.textContent = `Đã kết nối · ${cInfo.flag} ${cInfo.nameVi}`;
    updateConnectedSubtitle();
    els.heroActions.hidden = false;
  } else if (stName === 'connecting') {
    els.heroStatus.textContent = `Đang kết nối · ${cInfo.flag} ${cInfo.nameVi}`;
    els.heroSub.textContent = currentState.connectingStep || 'Đang tìm & xác thực node Xray nhanh nhất...';
    els.heroActions.hidden = true;
  } else {
    els.heroStatus.textContent = `Sẵn sàng · ${cInfo.flag} ${cInfo.nameVi}`;
    els.heroSub.textContent = 'Chạm nút nguồn hoặc chọn quốc gia bên dưới';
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
    els.errorBanner.textContent = currentState.lastError;
    els.errorBanner.hidden = false;
  } else {
    els.errorBanner.hidden = true;
  }

  els.btnPingAll.disabled = Boolean(currentState.scanningPings);
  els.btnPingAll.textContent = currentState.scanningPings ? 'Đang đo...' : '⟳ Đo lại ping';
  els.chkWebrtc.checked = currentState.webrtcProtection !== false;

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

function renderCountries() {
  const pings = currentState.countryPings || {};
  const sorted = [...SUPPORTED_COUNTRIES].sort((a, b) => {
    const pa = pings[a.code]?.bestPingMs ?? 999999;
    const pb = pings[b.code]?.bestPingMs ?? 999999;
    if (pa !== pb) return pa - pb;
    return SUPPORTED_COUNTRIES.indexOf(a) - SUPPORTED_COUNTRIES.indexOf(b);
  });

  els.countryList.innerHTML = '';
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
    nameEl.textContent = c.nameVi;
    const codeSpan = document.createElement('span');
    codeSpan.className = 'country-code';
    codeSpan.textContent = c.code;
    nameEl.appendChild(codeSpan);

    const meta = document.createElement('div');
    meta.className = 'country-meta';
    if (isConnected) meta.textContent = 'Đang kết nối qua Xray-core';
    else if (isConnecting) meta.textContent = 'Đang tìm & kết nối node nhanh nhất...';
    else if (summary?.aliveCount > 0) meta.textContent = `${c.cityHint} · ${summary.aliveCount} node sẵn sàng`;
    else meta.textContent = c.cityHint;

    textWrap.append(nameEl, meta);
    left.append(flag, textWrap);
    btn.appendChild(left);

    // Right status indicator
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
  // Instant 0ms optimistic render BEFORE awaiting any message
  renderState({
    ...currentState,
    selectedCountry: countryCode,
    status: 'connecting',
    activeNode: null,
    connectingStep: `Đang tìm node ${COUNTRY_MAP[countryCode]?.nameVi || countryCode} ping thấp nhất...`,
    lastError: null,
    ipResult: null
  });
  chrome.runtime.sendMessage({ type: 'CONNECT', country: countryCode, rotate });
}

// -------------------- Event Listeners --------------------

els.powerBtn.addEventListener('click', () => {
  if (currentState.status === 'connected' || currentState.status === 'connecting') {
    renderState({
      ...currentState,
      status: 'disconnected',
      activeNode: null,
      connectingStep: '',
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
  els.btnCheckIp.disabled = true;
  els.btnCheckIp.textContent = 'Đang kiểm tra...';
  chrome.runtime.sendMessage({ type: 'CHECK_IP' }, (res) => {
    els.btnCheckIp.disabled = false;
    els.btnCheckIp.textContent = '🌐 Kiểm tra IP';
    if (res?.ok && res.ipResult) {
      renderState({ ...currentState, ipResult: res.ipResult });
    } else {
      renderState({ ...currentState, lastError: res?.error || 'Không kiểm tra được IP.' });
    }
  });
});

els.btnPingAll.addEventListener('click', () => {
  renderState({ ...currentState, scanningPings: true });
  chrome.runtime.sendMessage({ type: 'PING_ALL', force: true });
});

els.btnRetryHelper.addEventListener('click', () => {
  chrome.runtime.sendMessage({ type: 'SYNC_STATUS' }, (res) => {
    if (res?.state) renderState(res.state);
  });
});

// Close buttons for native dialogs
document.querySelectorAll('[data-close]').forEach((btn) => {
  btn.addEventListener('click', () => {
    const dlg = document.getElementById(btn.dataset.close);
    dlg?.close();
  });
});

els.btnAddConfig.addEventListener('click', () => {
  els.customCountry.value = currentState.selectedCountry || 'JP';
  els.customInput.value = '';
  els.addConfigMsg.hidden = true;
  els.addConfigDialog.showModal();
});

els.addConfigForm.addEventListener('submit', async (e) => {
  e.preventDefault();
  const country = els.customCountry.value;
  const input = els.customInput.value.trim();
  if (!input) {
    els.addConfigMsg.textContent = 'Vui lòng dán link cấu hình hoặc URL subscription.';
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
      els.addConfigMsg.textContent = data.error || 'Không thể lưu cấu hình.';
      els.addConfigMsg.hidden = false;
      return;
    }
    els.addConfigDialog.close();
    triggerInstantConnect(country, false);
  } catch {
    els.addConfigMsg.textContent = 'PC Helper chưa chạy — hãy mở Start-AeroGate-Helper.bat trước.';
    els.addConfigMsg.hidden = false;
  }
});

async function loadCustomNodesList() {
  els.customList.innerHTML = '';
  try {
    const res = await fetch(`${HELPER_BASE}/api/custom`);
    const data = await res.json();
    const list = data.customNodes || [];
    els.customCountSpan.textContent = String(list.length);
    if (list.length === 0) {
      const li = document.createElement('li');
      li.className = 'custom-row';
      li.textContent = 'Chưa có cấu hình riêng (đang dùng nguồn Xray GitHub).';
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
      del.textContent = 'Xóa';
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

els.btnExportJson.addEventListener('click', async () => {
  try {
    const res = await fetch(`${HELPER_BASE}/api/custom/export`);
    const txt = await res.text();
    await navigator.clipboard.writeText(txt);
    els.settingsMsg.textContent = 'Đã sao chép JSON cấu hình vào bộ nhớ tạm.';
    els.settingsMsg.hidden = false;
  } catch {
    els.settingsMsg.textContent = 'PC Helper chưa chạy.';
    els.settingsMsg.hidden = false;
  }
});

els.btnToggleImport.addEventListener('click', () => {
  els.importBox.hidden = !els.importBox.hidden;
});

els.btnConfirmImport.addEventListener('click', async () => {
  try {
    const payload = JSON.parse(els.importTextarea.value.trim());
    const res = await fetch(`${HELPER_BASE}/api/custom/import`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });
    const data = await res.json();
    els.settingsMsg.textContent = data.ok ? `Đã nhập ${data.added} cấu hình.` : (data.error || 'Lỗi nhập JSON.');
    els.settingsMsg.hidden = false;
    els.importTextarea.value = '';
    els.importBox.hidden = true;
    loadCustomNodesList();
  } catch {
    els.settingsMsg.textContent = 'JSON không hợp lệ hoặc PC Helper chưa chạy.';
    els.settingsMsg.hidden = false;
  }
});

// Live sync via chrome.storage.onChanged
chrome.storage.onChanged.addListener((changes, area) => {
  if (area === 'local' && changes[STORAGE_KEY]?.newValue) {
    renderState(changes[STORAGE_KEY].newValue);
  }
});

// Init
populateCountrySelect();
chrome.storage.local.get(STORAGE_KEY).then((res) => {
  if (res[STORAGE_KEY]) renderState(res[STORAGE_KEY]);
  chrome.runtime.sendMessage({ type: 'SYNC_STATUS' }, (resp) => {
    if (resp?.state) renderState(resp.state);
  });
});

clockInterval = setInterval(updateConnectedSubtitle, 1000);
window.addEventListener('unload', () => clearInterval(clockInterval));
