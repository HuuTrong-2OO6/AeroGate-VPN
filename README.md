# AeroGate VPN v2.2 (Xray-core Architecture)

Open-source **Xray-core v26.12.31** VPN supporting **VLESS / REALITY / Trojan / VMess / Shadowsocks / SOCKS5 / HTTP** across **7 countries**:

🇺🇦 **Ukraine (`UA`)** · 🇯🇵 **Japan (`JP`)** · 🇺🇸 **United States (`US`)** · 🇧🇷 **Brazil (`BR`)** · 🇭🇰 **Hong Kong (`HK`)** · 🇰🇷 **South Korea (`KR`)** · 🇸🇬 **Singapore (`SG`)**

- **Multi-Language UI (English Default)**: Instant switcher for **English**, **中文 (简体)**, **日本語**, **한국어**, **Tiếng Việt**, **Українська**, and **Português (BR)**.
- **Near-to-Far Ping Sorting**: Automatically measures all 7 countries in ~2 seconds and sorts lowest ping → highest ping.
- **Steam & Global Top-Up Ready**: Real Xray-core verification against Steam + automatic `UDP/443` QUIC blocking for `store.steampowered.com` and regional portals (e.g. `topup.gryphline.com`).

---

## Choose Your Edition

This repository is cleanly split into **2 standalone editions**:

### 1. Chrome & Edge Extension (Windows PC) → [`1-Extension-PC/`](1-Extension-PC/)
- **Download ready-to-run bundle**: **`AeroGateVPN-Extension-Windows.zip`** from [Releases](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases)
- **Full setup guide**: Read [`1-Extension-PC/READSETUP.md`](1-Extension-PC/READSETUP.md)
- **Quick start**:
  1. Double-click **`Run-AeroGate-VPN.bat`** (the only launcher file — starts silently in the background; double-click again to stop).
  2. Load **`1-Extension-PC/chrome-edge-extension/`** in `chrome://extensions` or `edge://extensions` (Developer mode → Load unpacked).

### 2. Android App (APK) → [`2-Android-APK/`](2-Android-APK/)
- **Download ready-to-install APK**: **`AeroGateVPN-Android.apk`** from [Releases](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases)
- **Guide & build instructions**: Read [`2-Android-APK/README.md`](2-Android-APK/README.md)
- **Quick start**: Install `AeroGateVPN-Android.apk` on Android 10+ and tap any country — 100% standalone, no helper needed.

---

## Repository Layout

```text
AeroGate-VPN/
├── 1-Extension-PC/
│   ├── Run-AeroGate-VPN.bat       # Single one-click launcher (Start / Stop)
│   ├── READSETUP.md               # Step-by-step Chrome & Edge setup guide
│   ├── chrome-edge-extension/     # Manifest V3 extension (Load Unpacked)
│   └── core/                      # Internal Xray-core Node.js helper
├── 2-Android-APK/
│   ├── README.md                  # Android install & source build guide
│   └── app/                       # Jetpack Compose + libv2ray + hev-socks5-tunnel
├── sample-servers.json            # Sample JSON for custom config Import/Export
└── README.md
```
