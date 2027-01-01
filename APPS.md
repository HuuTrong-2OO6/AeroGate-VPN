# 📱💻 AeroGate VPN v1.0.0 — Ready-to-Install Apps (Windows & Android)

> **Don't want to build from source?** AeroGate VPN comes with **ready-to-install apps** for both **Windows PC** and **Android phones** — powered by **Xray-core v26.12.31** across **29 countries on 6 continents** (including 🇻🇳 Vietnam), with instant country search, Custom DNS, and Steam verification.

---

## ⚡ Direct Downloads (v1.0.0 Official Release)

| Platform | App File | Direct Download | Notes |
| :--- | :--- | :--- | :--- |
| **Android Phone / Tablet** | **`AeroGateVPN-Android.apk`** | [**⬇️ Download Android APK**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Android.apk) | **100% standalone** — embeds Xray-core + `tun2socks`, no PC needed (Android 10+) |
| **Windows 10 / 11 App Installer** | **`AeroGate-VPNSetup.exe`** | [**⬇️ Download Windows Setup**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGate-VPNSetup.exe) | GUI Setup Wizard: MIT License, Custom DNS, Windows Background Service & System Proxy |
| **Windows Portable (Chrome / Edge)** | **`AeroGateVPN-Extension-Windows.zip`** | [**⬇️ Download Portable ZIP**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Extension-Windows.zip) | Portable Chrome/Edge Extension + 1-click `Run-AeroGate-VPN.bat` |

👉 All releases & checksums: **[GitHub Releases — AeroGate VPN](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases)**

---

## 📱 1. Android App (`AeroGateVPN-Android.apk`)

Runs completely standalone on your phone — no PC, no extra apps, no root required.

### Features
- **Embedded Xray-core v26.12.31** (`libv2ray.aar`) + **`hev-socks5-tunnel` v2.21.0** (full IPv4 & IPv6 TUN routing).
- **29 Countries across 6 Continents** (Asia 9 incl. 🇻🇳 Vietnam, Europe 8, North America 3, South America 3, Africa 3, Oceania 3).
- **Instant Accent-Insensitive Search Bar** (search `viet`, `VN`, `Tokyo`, `Japan`, `London`…).
- **Near → Far Auto Ping Sorting** + **Steam ✓** verification & automatic QUIC `UDP/443` block.
- **Custom DNS** (`1.1.1.1`, `8.8.8.8`, AdGuard `94.140.14.14`, Quad9 `9.9.9.9`, or custom IPv4).
- **7 UI Languages**: English (default), 中文 (简体), 日本語, 한국어, Tiếng Việt, Українська, Português (BR).
- **Import Your Own Configs (`+ Config`)**: supports `vless://`, `trojan://`, `vmess://`, `ss://`, and Subscription URLs.

### How to Install on Android (3 Steps)
1. Download [**`AeroGateVPN-Android.apk`**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Android.apk) on your Android 10+ phone.
2. Tap the downloaded `.apk` file and allow *"Install unknown apps"* if prompted.
3. Open **AeroGate VPN** → accept the 1-time MIT License & Terms → search or tap any country to connect!

📖 Detailed guide & developer build steps: [`2-Android-APK/READSETUP-ANDROID.md`](2-Android-APK/READSETUP-ANDROID.md)

---

## 💻 2. Windows PC App Installer (`AeroGate-VPNSetup.exe`)

Installs the local **Xray-core v26.12.31** engine + **Chrome & Edge Extension** with a single guided Windows wizard.

### Features
- **1-Click Setup Wizard** with MIT License & Terms acceptance.
- **Custom DNS** (`1.1.1.1`, `8.8.8.8`, AdGuard `94.140.14.14`, Quad9 `9.9.9.9`, or custom IPv4).
- **Windows Background Service (Auto-Start)**: keeps Xray-core Helper running silently in the background so you never have to start it manually.
- **Windows System Proxy (Optional)**: routes **Steam Desktop**, game launchers, Discord, and all browsers through Xray-core.
- **Clean Uninstaller** registered in Windows *Apps & Features*.

### How to Install on Windows (3 Steps)
1. Download and double-click [**`AeroGate-VPNSetup.exe`**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGate-VPNSetup.exe).
2. Accept the MIT License & Terms, pick your DNS / Background Service options, and click **Install**.
3. Load the installed `chrome-edge-extension/` folder into Chrome (`chrome://extensions`) or Edge (`edge://extensions`) with **Developer mode → Load unpacked**.

📖 Detailed extension guide: [`1-Extension-PC/READSETUP.md`](1-Extension-PC/READSETUP.md)

---

## 🇻🇳 Tóm tắt nhanh (Tiếng Việt)

Repo này có sẵn **đủ cả 2 bản App cài đặt trực tiếp** (không cần tự build code):
1. **App Android độc lập ([`AeroGateVPN-Android.apk`](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGateVPN-Android.apk)):** Tải về điện thoại Android 10+, bấm cài là dùng ngay — có sẵn lõi Xray-core bên trong, 29 quốc gia (có 🇻🇳 Việt Nam), thanh tìm kiếm không dấu, chọn DNS riêng, vào mượt Steam & cổng nạp quốc tế.
2. **Bộ cài Windows PC ([`AeroGate-VPNSetup.exe`](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/download/v1.0.0/AeroGate-VPNSetup.exe)):** Giao diện cài đặt chuẩn Windows có chấp nhận Giấy phép MIT, chọn DNS riêng, tự khởi động chạy ngầm cùng Windows (Service) và System Proxy cho Steam Desktop + Extension Chrome/Edge.

---

## License
Released under the **[MIT License](LICENSE)** — see **[Terms of Use & Privacy Policy](TERMS_AND_PRIVACY.md)** and **[Third-Party Licenses](THIRD_PARTY_LICENSES.md)**.
