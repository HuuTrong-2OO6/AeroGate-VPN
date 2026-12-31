# AeroGate VPN — Android APK Edition

> **Edition 2 (Android Standalone App)** — Embeds official **`2dust/AndroidLibXrayLite` (`libv2ray.aar` v26.12.31)** + **`hev-socks5-tunnel` v2.21.0** (`tun2socks` + `mapdns` with full IPv4 & IPv6 routing). Runs 100% standalone on your phone with no external helper required.

## Install Pre-built APK (Recommended)

1. Download **`AeroGateVPN-Android.apk`** from [GitHub Releases](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases).
2. Open the `.apk` file on your Android 10+ (API 29+) device and allow installation from unknown sources if prompted.
3. Open **AeroGate VPN** → choose your language (`EN`, `中文`, `日本語`, `한국어`, `VI`, `UK`, `PT`) → tap any of the 7 countries to connect immediately!

Supported ABIs: `arm64-v8a`, `armeabi-v7a`, `x86`, `x86_64`.

---

## Build from Source (Developers)

1. Download the two native AAR libraries into `app/libs/`:
   ```powershell
   New-Item -ItemType Directory -Force -Path "app\libs" | Out-Null
   curl.exe -fL -o "app\libs\libv2ray.aar" "https://github.com/2dust/AndroidLibXrayLite/releases/download/v26.12.31/libv2ray.aar"
   curl.exe -fL -o "app\libs\hev-socks5-tunnel.aar" "https://github.com/heiher/hev-socks5-tunnel/releases/download/2.21.0/hev-socks5-tunnel.aar"
   ```
2. Set your Android SDK path in `local.properties` (`sdk.dir=...`).
3. Build the APK:
   ```powershell
   .\gradlew.bat assembleDebug
   ```
   Output: `app/build/outputs/apk/debug/app-debug.apk`.
