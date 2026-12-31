[English](README.md) | [简体中文](README-zh.md) | [日本語](README-ja.md) | [Tiếng Việt](README-vi.md)

# AeroGate VPN v1.0 (Xray-core グローバル版)

**Xray-core v26.12.31** ベースのオープンソース VPN クライアント（**VLESS / REALITY / Trojan / VMess / Shadowsocks** 対応）。**6大陸・29か国**（ベトナム 🇻🇳 を含む）のノードに対応し、検索バー、**カスタム DNS**、**Windows GUI インストーラー (`AeroGate-VPNSetup.exe`)**、**Android 単体 APK** を提供します。

### 主な機能
- **Windows セットアップウィザード (`AeroGate-VPNSetup.exe`)**：**MIT ライセンス & 利用規約同意**、**カスタム DNS**（`1.1.1.1` / `8.8.8.8` / AdGuard `94.140.14.14` / Quad9 `9.9.9.9`）、**バックグラウンド自動起動サービス**、および **Windows システムプロキシ**（Steam クライアント・ゲームランチャー・Chrome/Edge 対応）を一括設定。
- **Android 単体 APK (`AeroGateVPN-Android.apk`)**：ネイティブ `libv2ray.aar` + `hev-socks5-tunnel` 内蔵、カスタム DNS および IPv4/IPv6 フルルーティング対応。
- **検索バー + Ping 近い順ソート & Steam 疎通検証**：全29か国を約4秒でスキャンし、QUIC `UDP/443` 自動ブロックで Steam や海外決済ポータルへ安定接続。
- **7言語対応 UI**：English（デフォルト）、中文 (简体)、日本語、한국어、Tiếng Việt、Українська、Português (BR)。

### ダウンロード
[GitHub Releases](https://github.com/HuuTrong-2OO6/AeroGate-VPN/releases) から取得してください：
1. **Windows PC**：**`AeroGate-VPNSetup.exe`** を実行してインストール（ポータブル版は `AeroGateVPN-Extension-Windows.zip`、手順は [`1-Extension-PC/READSETUP.md`](1-Extension-PC/READSETUP.md)）。
2. **Android**：**`AeroGateVPN-Android.apk`** を直接インストール。

### ライセンス・利用規約
**[MIT License](LICENSE)** の下で公開されています。**[利用規約・プライバシーポリシー](TERMS_AND_PRIVACY.md)** および **[サードパーティライセンス](THIRD_PARTY_LICENSES.md)** をご確認ください。
