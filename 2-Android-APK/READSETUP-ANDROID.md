# 📱 AeroGate VPN — Android App Setup Guide (`READSETUP-ANDROID`)

> **Edition 2 (Standalone Android App — v1.0.0)** — Embeds native **`2dust/AndroidLibXrayLite` (`libv2ray.aar` v26.12.31)** + **`hev-socks5-tunnel` v2.21.0** (`tun2socks` + `mapdns` full IPv4/IPv6). **No PC or external helper required.**

---

## ⬇️ Download & Install in 3 Steps

1. **Download the APK** directly from GitHub Releases:
   👉 [**Download `AeroGateVPN-Android.apk` (v1.0.0)**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Android.apk)
2. **Install on your phone** (Android 10+ / API 29+, supports `arm64-v8a`, `armeabi-v7a`, `x86`, `x86_64`):
   - Tap the downloaded `AeroGateVPN-Android.apk` in your Files / Downloads app.
   - If Android prompts *"For your security, your phone isn't allowed to install unknown apps"*, tap **Settings → Allow from this source**, then tap **Install**.
3. **Connect in 1 tap**:
   - Open **AeroGate VPN** and accept the 1-time **MIT License & Terms** prompt.
   - Use the **🔍 Search bar** (e.g. `viet`, `VN`, `Japan`, `Tokyo`, `NL`) or continent filter chips (**All 29**, Asia, Europe, N. America, S. America, Africa, Oceania).
   - Tap any country → tap **OK** on Android's VPN permission dialog → connected with **Steam ✓** verification!

---

## ✨ Key Features on Android
- **29 Countries across 6 Continents** (including 🇻🇳 Vietnam, 🇯🇵 Japan, 🇸🇬 Singapore, 🇭🇰 Hong Kong, 🇰🇷 South Korea, 🇺🇦 Ukraine, 🇩🇪 Germany, 🇬🇧 UK, 🇳🇱 Netherlands, 🇺🇸 USA, 🇧🇷 Brazil, 🇦🇺 Australia, and more).
- **Near → Far Live Ping Ranking**: automatically scans live multi-source Xray pools (`SoliSpirit` + `0xRadikal` + `F0rc3Run` + `barry-far`) and picks the fastest working node.
- **Steam & Global Top-Up Friendly**: blocks QUIC `UDP/443` inside Xray routing so Steam Mobile & regional top-up portals load cleanly.
- **Custom DNS**: switch between Cloudflare (`1.1.1.1`), Google (`8.8.8.8`), AdGuard AdBlock (`94.140.14.14`), Quad9 (`9.9.9.9`), or your own custom IPv4 DNS inside **⚙ Settings**.
- **Custom Configs (`+ Config`)**: paste your own `vless://`, `trojan://`, `vmess://`, `ss://` links or Subscription URLs, and export/import JSON between Android & PC.
- **7 UI Languages**: English (default), 中文 (简体), 日本語, 한국어, Tiếng Việt, Українська, Português (BR).

---

## 🛠️ Troubleshooting

| Issue | Fix |
| :--- | :--- |
| **"App not installed"** | Make sure you are on **Android 10+** and uninstall any older debug build with a different signature first. |
| **A node feels slow or a site blocks it** | Tap **`↻ Switch Node`** to immediately jump to another verified low-ping node in the same country. |
| **Want to verify your new IP** | Tap **`🌐 Check IP`** on the home card while connected. |
| **Want the Windows PC / Chrome / Edge version too?** | See [`APPS.md`](../APPS.md) or [`1-Extension-PC/READSETUP.md`](../1-Extension-PC/READSETUP.md). |
