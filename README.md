[English](README.md) | [简体中文](README-zh.md) | [日本語](README-ja.md) | [Tiếng Việt](README-vi.md) | **[📱💻 Download Apps (Windows & Android)](APPS.md)**

# AeroGate VPN v1.0 (Xray-core Global Suite)

[![License: MIT](https://img.shields.io/badge/License-MIT-38bdf8.svg)](LICENSE)
[![Xray-core](https://img.shields.io/badge/Xray--core-v26.12.31-22c55e.svg)](https://github.com/XTLS/Xray-core)
[![Countries](https://img.shields.io/badge/Countries-29%20%7C%206%20Continents-f59e0b.svg)](#29-supported-countries-6-continents)
[![Platforms](https://img.shields.io/badge/Platforms-Windows%20%7C%20Chrome%20%7C%20Edge%20%7C%20Android-818cf8.svg)](#choose-your-edition)

Open-source **Xray-core v26.12.31** VPN supporting **VLESS / REALITY / Trojan / VMess / Shadowsocks / SOCKS5 / HTTP** across **29 popular countries on all 6 continents** (including Vietnam 🇻🇳), with instant country search and live multi-source node pools.

## ⬇️ Direct Downloads (1 Click — Latest v1.0.0)

| Platform | Direct Download Link | Highlights |
| :--- | :--- | :--- |
| **💻 Windows PC Desktop App (`.exe`)** | [**⬇️ Download `AeroGateVPN-PC.exe`**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/latest/download/AeroGateVPN-PC.exe) | Standalone 1-file app (13.6 MB) — **VPN (29 Countries) + Windows DNS Changer + Light/Dark/Wallpaper Themes + Native Startup**. No Node.js or browser extension required. |
| **📱 Android Phone App (`.apk`)** | [**⬇️ Download `AeroGateVPN-Android.apk`**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/latest/download/AeroGateVPN-Android.apk) | Standalone Android 10+ APK — embeds Xray-core v26.12.31 + `hev-socks5-tunnel`, 29 countries, search & Custom DNS. |

*Looking for the Chrome/Edge Browser Extension edition?* Download [**`AeroGate-VPNSetup.exe`**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/latest/download/AeroGate-VPNSetup.exe) or [**`AeroGateVPN-Extension-Windows.zip`**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/latest/download/AeroGateVPN-Extension-Windows.zip) · See **[`APPS.md`](APPS.md)** for full details.

### Key Highlights
- **Windows GUI Installer (`AeroGate-VPNSetup.exe`)**: One-click Setup Wizard with **MIT License & Terms acceptance**, **Custom DNS** (`1.1.1.1`, `8.8.8.8`, `AdGuard 94.140.14.14`, `Quad9 9.9.9.9`, or Custom IP), **Windows Background Service** (auto-start on logon), and optional **Windows System Proxy** (routes Steam Desktop, game launchers, Discord, Chrome & Edge).
- **Standalone Android APK (`AeroGateVPN-Android.apk`)**: Embeds native Go `AndroidLibXrayLite` (`libv2ray.aar` v26.12.31) + `hev-socks5-tunnel` v2.21.0 with Custom DNS, full IPv4/IPv6 TUN routing, and first-run License & Terms acceptance.
- **Near-to-Far Ping Sorting + Search + Steam Verification**: Sweeps all 29 countries in ~4 seconds, lets you search by country name/city/code, ranks lowest ping → highest ping, blocks QUIC `UDP/443`, and connects cleanly to **Steam** and regional top-up portals (e.g., **Endfield JP `topup.gryphline.com`**).
- **7 UI Languages (English Default)**: **English**, **中文 (简体)**, **日本語**, **한국어**, **Tiếng Việt**, **Українська**, and **Português (BR)**.

---

## Choose Your Edition

Download directly from [GitHub Releases](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases):

### 1. Windows PC & Browser Extension → [`1-Extension-PC/`](1-Extension-PC/)
- **Recommended Installer**: Download **`AeroGate-VPNSetup.exe`**
  1. Double-click `AeroGate-VPNSetup.exe`.
  2. Read & accept the **MIT License and Terms of Use**.
  3. Pick your **Custom DNS**, toggle **Background Service (Auto-start)** and **Windows System Proxy**, and click **Install**.
  4. Load the installed `chrome-edge-extension/` folder into Chrome (`chrome://extensions`) or Edge (`edge://extensions`).
- **Portable ZIP**: Download **`AeroGateVPN-Extension-Windows.zip`** — read [`1-Extension-PC/READSETUP.md`](1-Extension-PC/READSETUP.md) and double-click `Run-AeroGate-VPN.bat`.

### 2. Android Standalone App → [`2-Android-APK/`](2-Android-APK/)
- Download **`AeroGateVPN-Android.apk`** (Android 10+ / API 29+, `arm64-v8a` / `armeabi-v7a` / `x86` / `x86_64`).
- Tap to install, accept the License & Terms on first launch, and connect with 1 tap — no external helper required. See [`2-Android-APK/README.md`](2-Android-APK/README.md).

### 3. Windows Standalone Desktop App (VPN + DNS Changer) → [`3-Desktop-PC/`](3-Desktop-PC/)
- Download **`AeroGateVPN-PC.exe`** (~13.6 MB, single standalone `.exe`, **no Node.js or browser extension required**).
- Includes **29-Country Geo-Verified Xray VPN** + **Windows Network Adapter DNS Changer** (Cloudflare, Google, AdGuard, Quad9, OpenDNS, Custom IPv4, Reset DHCP, DNS Speed Test & Flush Cache) + System Tray. See [`3-Desktop-PC/README.md`](3-Desktop-PC/README.md).

---

## 29 Supported Countries (6 Continents)

| Continent | Countries |
| :--- | :--- |
| **Asia (9)** | 🇻🇳 Vietnam (`VN`) · 🇯🇵 Japan (`JP`) · 🇸🇬 Singapore (`SG`) · 🇭🇰 Hong Kong (`HK`) · 🇰🇷 South Korea (`KR`) · 🇹🇼 Taiwan (`TW`) · 🇮🇳 India (`IN`) · 🇹🇭 Thailand (`TH`) · 🇦🇪 UAE (`AE`) |
| **Europe (8)** | 🇺🇦 Ukraine (`UA`) · 🇩🇪 Germany (`DE`) · 🇬🇧 United Kingdom (`GB`) · 🇳🇱 Netherlands (`NL`) · 🇫🇷 France (`FR`) · 🇨🇭 Switzerland (`CH`) · 🇹🇷 Turkey (`TR`) · 🇵🇱 Poland (`PL`) |
| **North America (3)** | 🇺🇸 United States (`US`) · 🇨🇦 Canada (`CA`) · 🇲🇽 Mexico (`MX`) |
| **South America (3)** | 🇧🇷 Brazil (`BR`) · 🇦🇷 Argentina (`AR`) · 🇨🇴 Colombia (`CO`) |
| **Africa (3)** | 🇿🇦 South Africa (`ZA`) · 🇪🇬 Egypt (`EG`) · 🇳🇬 Nigeria (`NG`) |
| **Oceania & Pacific (3)** | 🇦🇺 Australia (`AU`) · 🇳🇿 New Zealand (`NZ`) · 🇮🇩 Indonesia (`ID`) |

---

## License & Legal

- Licensed under the **[MIT License](LICENSE)** — Copyright © 2026-2027 [HuuTrong-2OO6](https://github.com/HuuTrong-2OO6).
- Read **[Terms of Use & Privacy Policy](TERMS_AND_PRIVACY.md)** and **[Third-Party Licenses](THIRD_PARTY_LICENSES.md)**.
