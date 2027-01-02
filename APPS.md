# 📱💻 AeroGate VPN v1.0.0 — Ready-to-Install Apps (Windows Desktop, Extension & Android)

> **Don't want to build from source?** AeroGate VPN ships **3 ready-to-use editions** — powered by **Xray-core v26.12.31** across **29 countries on 6 continents** (including 🇻🇳 Vietnam), with accent-insensitive country search, **real exit-country verification** (accurate Steam store region/currency such as Ukraine `UAH ₴`), and **Windows + Xray DNS management**.

---

## ⚡ Direct Downloads (v1.0.0 Official Release)

| Edition | Platform | File | Direct Download | Notes |
| :--- | :--- | :--- | :--- | :--- |
| **Desktop App (VPN + DNS)** | **Windows 10 / 11** | **`AeroGateVPN-PC.exe`** | [**⬇️ Download PC App (.exe)**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-PC.exe) | **Standalone 1-file PC app (~13.6 MB)** — NO Node.js, NO browser extension needed! Built-in VPN + Windows DNS Changer + System Tray |
| **Android App** | **Android 10+** | **`AeroGateVPN-Android.apk`** | [**⬇️ Download Android APK**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Android.apk) | **100% standalone** — embeds Xray-core + `tun2socks`, no PC needed |
| **PC Extension Installer** | **Windows + Chrome / Edge** | **`AeroGate-VPNSetup.exe`** | [**⬇️ Download Setup Wizard**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGate-VPNSetup.exe) | Installs Chrome/Edge Extension + local Xray Helper + Background Service |
| **Portable Extension ZIP** | **Windows + Chrome / Edge** | **`AeroGateVPN-Extension-Windows.zip`** | [**⬇️ Download Portable ZIP**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Extension-Windows.zip) | Portable Chrome/Edge Extension + single `Run-AeroGate-VPN.bat` |

👉 All releases: **[GitHub Releases — AeroGate VPN](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases)**

---

## 💻 1. Standalone Windows Desktop App (`AeroGateVPN-PC.exe`) — Recommended for PC

The easiest way to switch **both VPN and Windows DNS** on PC — double-click and connect immediately!

- **No Node.js, No Browser Extension, No `.bat` files**: embeds `xray.exe` v26.12.31 directly inside one `.exe`.
- **Tab 1 — VPN (29 Countries):** Instant search, 6-continent filters, near → far ping, real exit-IP geo verification (`Steam ✓` + accurate Steam currency), and automatic **Windows System Proxy** (routes Steam Desktop, Chrome, Edge, Firefox, Discord).
- **Tab 2 — DNS Changer:** Switch **Windows Network Adapter DNS** (Ethernet / Wi-Fi) or **Xray Tunnel DNS** between Cloudflare `1.1.1.1`, Google `8.8.8.8`, AdGuard AdBlock `94.140.14.14`, Quad9 `9.9.9.9`, Cisco OpenDNS `208.67.222.222`, Custom IPv4, **Reset Auto (DHCP)**, **Test DNS Speed**, and **Flush DNS Cache**.
- **System Tray + Auto-Start + 7 Languages** (English default, Tiếng Việt, 中文, 日本語, 한국어, Українська, Português).

📖 Full PC App guide: [`3-Desktop-PC/README.md`](3-Desktop-PC/README.md)

---

## 📱 2. Standalone Android App (`AeroGateVPN-Android.apk`)

Runs completely standalone on Android 10+ — embeds native `libv2ray.aar` v26.12.31 + `hev-socks5-tunnel` v2.21.0 with full IPv4/IPv6 TUN routing, 29 countries, search bar, Custom DNS, and 7 languages.

📖 Detailed Android guide: [`2-Android-APK/READSETUP-ANDROID.md`](2-Android-APK/READSETUP-ANDROID.md)

---

## 🧩 3. Chrome & Edge Browser Extension (`AeroGate-VPNSetup.exe` / Portable ZIP)

Prefer controlling VPN directly from Chrome or Microsoft Edge toolbar? Download `AeroGate-VPNSetup.exe` (with Windows Background Service) or `AeroGateVPN-Extension-Windows.zip`.

📖 Detailed Extension guide: [`1-Extension-PC/READSETUP.md`](1-Extension-PC/READSETUP.md)

---

## 🇻🇳 Tóm tắt nhanh (Tiếng Việt)

Repo có sẵn **đủ 3 phiên bản dùng ngay** (không cần tự build code):
1. **App Windows PC độc lập — VPN & Đổi DNS ([`AeroGateVPN-PC.exe`](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-PC.exe)):** Khuyên dùng trên máy tính! Chỉ 1 file `.exe` duy nhất (~13.6 MB), không cần Node.js hay cài Extension; có đủ 2 tab **VPN 29 quốc gia** (lọc đúng IP thật cho Steam) + **Trình đổi DNS Windows & Xray** (Cloudflare, Google, AdGuard, Quad9, OpenDNS, Custom, Reset DHCP, đo tốc độ DNS) + chạy gọn ở khay hệ thống.
2. **App Android độc lập ([`AeroGateVPN-Android.apk`](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Android.apk)):** Cài trực tiếp trên Android 10+, nhúng sẵn Xray-core, không cần PC.
3. **Bản Extension Chrome / Edge ([`AeroGate-VPNSetup.exe`](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGate-VPNSetup.exe) hoặc ZIP):** Dành cho ai thích bật tắt trực tiếp trên thanh công cụ trình duyệt.

---

## License
Released under the **[MIT License](LICENSE)** — see **[Terms of Use & Privacy Policy](TERMS_AND_PRIVACY.md)** and **[Third-Party Licenses](THIRD_PARTY_LICENSES.md)**.
