# AeroGate VPN v2.0 (Xray-core Architecture)

Open-source **Xray-core v26.12.31** VPN supporting **VLESS / REALITY / Trojan / VMess / Shadowsocks / SOCKS5 / HTTP** across **7 countries**:

- 🇺🇦 **Ukraine (`UA`)**
- 🇯🇵 **Japan (`JP`)**
- 🇺🇸 **United States (`US`)**
- 🇧🇷 **Brazil (`BR`)**
- 🇭🇰 **Hong Kong (`HK`)**
- 🇰🇷 **South Korea (`KR`)**
- 🇸🇬 **Singapore (`SG`)**

### Multi-Language UI (English Default)
Built-in instant language switcher on both **Android** and **Chrome/Edge Extension**:
**English** (default) · **中文 (简体)** · **日本語** · **한국어** · **Tiếng Việt** · **Українська** · **Português (BR)**.

---

## Key Features

1. **Real Xray-core Engine (No Unstable Open HTTP Proxies)**:
   - **Android APK**: Embeds **`2dust/AndroidLibXrayLite` (`libv2ray.aar` v26.12.31)** + **`hev-socks5-tunnel` v2.21.0** (`tun2socks` + `mapdns` with full IPv4 + IPv6 routing).
   - **Chrome & Edge (Windows)**: Manifest V3 extension paired with a lightweight Windows PC Helper wrapping **`XTLS/Xray-core` (`xray.exe` v26.12.31)**.
   - Automatically blocks `UDP/443` (QUIC) in Xray routing so **Steam (`store.steampowered.com`)**, regional game top-up portals (e.g. **Endfield JP `topup.gryphline.com`**), and Cloudflare sites load cleanly without `ERR_QUIC_PROTOCOL_ERROR`.
2. **Near-to-Far Ping Sorting + Instant First-Winner Connect**:
   - Parallel TCP ping sweep across all 7 countries in ~2 seconds, sorted strictly lowest ping → highest ping.
   - Tapping any country shows an instant 0ms spinner and races lowest-ping nodes with real Xray-core HTTPS verification against Steam, connecting immediately to the first winner.
3. **Custom Configs & Subscriptions**:
   - Paste any `vless://`, `trojan://`, `vmess://`, `ss://`, `socks5://`, `http://` link or Subscription URL, and sync custom configs between Android and PC via JSON Export/Import.

---

## Quick Start

### 1. Android
- Download **`AeroGateVPN-Android.apk`** from [GitHub Releases](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases) (or `dist/AeroGateVPN-Android.apk`).
- Requires Android 10+ (API 29+), supports `arm64-v8a`, `armeabi-v7a`, `x86`, `x86_64`.

### 2. Chrome & Microsoft Edge (Windows)
1. If cloned from Git, run `setup-cores.ps1` once to download the official Xray-core binaries (`xray.exe`, `libv2ray.aar`, `hev-socks5-tunnel.aar`).
2. Double-click **`Run-AeroGate-VPN.bat`** to start the silent background PC Helper (`127.0.0.1:17890`). Use **`Stop-AeroGate-VPN.bat`** whenever you want to stop it.
3. Open `chrome://extensions` or `edge://extensions` → enable **Developer mode** → **Load unpacked** → select the `extension/` folder.

---

## Project Structure

```text
AeroGate-VPN/
├── android/               # Android Jetpack Compose app (Xray-core + hev-socks5-tunnel)
├── pc-helper/             # Windows local Xray-core helper (server.mjs + xray-parser.mjs)
├── extension/             # Chrome & Edge Manifest V3 extension (7 UI languages)
├── Run-AeroGate-VPN.bat   # One-click silent Windows helper launcher
├── Stop-AeroGate-VPN.bat  # One-click helper stopper
├── setup-cores.ps1        # Downloads official Xray-core & tun2socks binaries
├── sample-servers.json    # Sample JSON for custom config Import/Export
└── README.md
```
