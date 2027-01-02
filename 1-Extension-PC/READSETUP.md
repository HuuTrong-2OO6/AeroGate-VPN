# AeroGate VPN — Chrome & Edge Extension Setup Guide (`READSETUP`)

> **Edition 1 (Windows PC Extension — v1.0.0)** — Powered by **Xray-core v26.12.31** (`VLESS / REALITY / Trojan / VMess / Shadowsocks`) for **66 live-verified countries across all 6 continents** (4-round tested, 5 auto-updating GitHub repos) with **instant search**, **near-to-far ping sorting**, **Steam & regional top-up compatibility**, and **7 UI languages** (**English** default, 中文, 日本語, 한국어, Tiếng Việt, Українська, Português).
>
> **Prefer a 1-click installer or Android app?** Download [**`AeroGate-VPNSetup.exe`**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGate-VPNSetup.exe) (Windows) or [**`AeroGateVPN-Android.apk`**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Android.apk) (Android) — see **[`APPS.md`](../APPS.md)**.

---

## Requirements

- **Windows 10 / 11 (64-bit)**
- **Google Chrome** or **Microsoft Edge**
- **Node.js 18+** — download LTS at [nodejs.org](https://nodejs.org/) *(only needed once)*

---

## Setup in 2 Simple Steps

### Step 1 — Start the Xray-core Helper (1 click)
Double-click **`Run-AeroGate-VPN.bat`** in this folder.

- If you cloned the source from Git, it will **automatically download `xray.exe` v26.12.31** on first run.
- It starts the local Xray-core helper silently in the background (`127.0.0.1:17890`) and closes the console window automatically once you see **`[OK] AeroGate VPN is READY!`**.
- **Want to stop it later?** Just double-click **`Run-AeroGate-VPN.bat`** again and press **`S`** + **`Enter`**.

> **Why is `Run-AeroGate-VPN.bat` needed?**  
> Browser extensions are sandboxed and can only speak plain HTTP/SOCKS5 proxies. The local helper wraps official `xray.exe` so Chrome & Edge get full encrypted **VLESS / REALITY / Trojan / VMess / Shadowsocks** tunnels (plus automatic `UDP/443` QUIC blocking for Steam and regional payment portals).

---

### Step 2 — Load the Extension in Chrome or Microsoft Edge (1 time only)

1. Open your browser extensions page:
   - **Google Chrome**: paste `chrome://extensions` into the address bar.
   - **Microsoft Edge**: paste `edge://extensions` into the address bar.
2. Turn ON **Developer mode** (top-right in Chrome, bottom-left in Edge).
3. Click **Load unpacked**.
4. Select the **`chrome-edge-extension`** folder inside `1-Extension-PC/`.
5. Click the puzzle icon (**Extensions**) on the toolbar and **pin AeroGate VPN**.

---

## How to Use

1. Click the **AeroGate VPN** icon on your toolbar.
2. Confirm the top-left status dot is green: **`Xray-core 26.12.31 · Ready`**.
3. **Switch language** anytime using the top-right selector (`EN`, `中文`, `日本語`, `한국어`, `VI`, `UK`, `PT`) or inside **⚙ Settings**.
4. **Search or click any country** in the 66-country list (sorted automatically from lowest ping → highest ping) to connect immediately.
5. While connected:
   - Click **`↻ Switch Node`** to rotate to a different exit IP in the same country.
   - Click **`🌐 Check IP`** to verify your live exit IP and location.
   - Click **`+ Config`** to add your own `vless://`, `trojan://`, `vmess://`, `ss://` links or Subscription URLs.

---

## Troubleshooting

| Issue | Fix |
| :--- | :--- |
| Popup says **`PC Helper offline`** | Double-click **`Run-AeroGate-VPN.bat`**, wait for `[OK] AeroGate VPN is READY!`, then click **`↻ Retry Helper`** in the popup (or click Reload `↻` on `chrome://extensions`). |
| **`Node.js 18+ is required`** | Install Node.js LTS from [nodejs.org](https://nodejs.org/) and run `Run-AeroGate-VPN.bat` again. |
| A site is slow or blocked on a node | Click **`↻ Switch Node`** to instantly verify and jump to another low-ping node in that country. |
| Want to use on Android instead? | Android does **not** need any helper — install `AeroGateVPN-Android.apk` from [GitHub Releases](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases). |
