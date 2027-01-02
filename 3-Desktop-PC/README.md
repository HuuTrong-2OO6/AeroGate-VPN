# 💻 AeroGate VPN Desktop (`AeroGateVPN-PC.exe`) — Standalone Windows VPN & DNS App

> **Edition 3 (Standalone Windows Desktop App — v1.0.0)** — A single self-contained **~13.7 MB** Windows application that embeds **Xray-core v26.12.31** directly inside the executable. **No Node.js, no browser extension, and no `.bat` scripts required!**

---

## ⚡ Download & Run (1 Click)

1. Download [**`AeroGateVPN-PC.exe` (Latest)**](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases/latest/download/AeroGateVPN-PC.exe).
2. Double-click **`AeroGateVPN-PC.exe`** — no installation required (fully portable; move it anywhere!).
3. Use all 3 built-in tabs directly (no intrusive startup popups):
   - **Tab 1 — VPN (66 Verified Countries with Full-Color Flags):** Search or click any of the **66 live-verified countries** across 6 continents (4-round live tested across 5 daily auto-updating GitHub repos) with crisp vector national flags, real exit-IP country verification (**Steam ✓** & accurate Steam currency like `UAH ₴`), and automatic **Windows System Proxy** for Steam Desktop, Chrome, Edge, Firefox & Discord.
   - **Tab 2 — DNS Changer:** Switch **Xray Tunnel DNS** (instant, no admin) OR **Windows Network Adapter DNS** (OS-wide even with VPN off) between **Cloudflare (`1.1.1.1`)**, **Google (`8.8.8.8`)**, **AdGuard AdBlock (`94.140.14.14`)**, **Quad9 (`9.9.9.9`)**, **Cisco OpenDNS (`208.67.222.222`)**, **Custom IPv4**, or **Reset to Auto (DHCP)** + **Test DNS Speed** + **Flush DNS Cache**.
   - **Tab 3 — Appearance & Wallpaper Themes:** Light/Dark/Auto modes, choose any custom wallpaper image with **automatic WCAG AAA text contrast calculation**, quick contrast-tested text color swatches, full custom Text & Accent color pickers, and 6 accent palettes.

---

## ✨ Key Features
- **Zero Dependencies:** Uses Windows built-in .NET Framework 4.x and extracts its embedded `xray.exe` automatically to `%LOCALAPPDATA%\AeroGateVPN-PC\bin\`.
- **Real Exit-Country Verification:** Checks Cloudflare trace (`loc == countryCode`) + `/24` subnet diversity during node racing so Ukraine gives real **Kyiv, UA (`UAH ₴`)**, Japan gives **Tokyo, JP**, Vietnam gives **Hanoi, VN**, etc.
- **Full Windows DNS Switcher:** Detects active Ethernet/Wi-Fi adapters, displays live current DNS, benchmarks all 5 DNS providers in parallel, applies static IPv4 Primary + Secondary DNS, flushes cache, and resets back to DHCP in 1 click.
- **System Tray & Auto-Start:** Minimizes cleanly to the Windows System Tray (blue icon idle / green icon connected), optional Start with Windows, and automatically restores Windows System Proxy on disconnect or exit.
- **7 UI Languages (English Default):** English, Tiếng Việt, 中文 (简体), 日本語, 한국어, Українська, Português (BR).

---

## 🛠️ Build from Source (Windows)

Requires only built-in Windows PowerShell + .NET Framework `csc.exe` (no Visual Studio required):
```powershell
cd 3-Desktop-PC
.\build.ps1
```
Output: `..\dist\AeroGateVPN-PC.exe`.
Run automated verification: `..\dist\AeroGateVPN-PC.exe --selftest`.
