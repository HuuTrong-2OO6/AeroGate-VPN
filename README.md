# AeroGate VPN v2.0 (Xray-core Architecture)

Hệ thống VPN mã nguồn mở chạy lõi **Xray-core v26.12.31** (hỗ trợ **VLESS / REALITY / Trojan / VMess / Shadowsocks / SOCKS5 / HTTP**) tối ưu cho **7 quốc gia**:

- 🇺🇦 **Ukraine (`UA`)**
- 🇯🇵 **Nhật Bản (`JP`)**
- 🇺🇸 **Hoa Kỳ (`US`)**
- 🇧🇷 **Brazil (`BR`)**
- 🇭🇰 **Hồng Kông (`HK`)**
- 🇰🇷 **Hàn Quốc (`KR`)**
- 🇸🇬 **Singapore (`SG`)**

---

## Điểm nâng cấp cốt lõi ở v2.0

1. **Lõi Xray-core thật thay cho proxy mở kém ổn định**:
   - **Android APK**: Tích hợp trực tiếp **`2dust/AndroidLibXrayLite` (`libv2ray.aar` v26.12.31)** + **`hev-socks5-tunnel` v2.21.0** (`tun2socks` + `mapdns`, hỗ trợ IPv4 + IPv6 toàn thiết bị).
   - **Windows Chrome & Edge**: Bộ **PC Helper** bọc **`XTLS/Xray-core` (`xray.exe` v26.12.31)**, điều khiển 1-chạm từ Extension Manifest V3.
   - Tự động chặn `UDP/443` (QUIC) trong định tuyến Xray giúp Chrome/Edge và ứng dụng truy cập mượt **`store.steampowered.com`**, cổng nạp quốc tế như **Endfield JP (`topup.gryphline.com`)**, và Cloudflare mà không gặp lỗi `ERR_QUIC_PROTOCOL_ERROR`.
2. **Thuật toán ping gần → xa (`Near-to-Far`) + Kết nối tức thì node đầu tiên vượt qua kiểm tra**:
   - Tự động quét ping TCP song song cả 7 quốc gia trong ~2 giây và sắp xếp danh sách từ ping thấp nhất đến cao nhất.
   - Khi chạm một quốc gia, ứng dụng phản hồi ngay lập tức (0ms spinner), đua song song các node ping thấp nhất bằng kiểm tra thực tế qua Xray-core tới **`store.steampowered.com`** và kết nối ngay node đầu tiên thành công.
3. **Giao diện tối giản chỉ 7 quốc gia**:
   - Không còn danh sách hàng chục IP rườm rà.
   - Có nút **`⟳ Đo lại ping`**, **`↻ Đổi node khác`**, **`🌐 Kiểm tra IP`**, và hộp thoại **`+ Config`** hỗ trợ dán link `vless://`, `trojan://`, `vmess://`, `ss://` hoặc URL Subscription riêng (đồng bộ Xuất/Nhập JSON giữa Android và PC).

---

## 1. Cài đặt trên Android

- Cài trực tiếp file APK dựng sẵn tại: `dist/AeroGateVPN-Android.apk` (hoặc giải nén `dist/AeroGateVPN-Android-APK.zip`).
- Yêu cầu: Android 10+ (API 29+), hỗ trợ đầy đủ `arm64-v8a`, `armeabi-v7a`, `x86`, `x86_64`.
- Mở **AeroGate VPN** → chạm trực tiếp quốc gia muốn vào (ví dụ **Nhật Bản**) → đồng ý cấp quyền VPN lần đầu → xong!

---

## 2. Cài đặt trên Chrome & Microsoft Edge (Windows)

### Bước 1: Chạy PC Helper (Xray-core)
Mở thư mục `pc-helper/` và chạy một trong hai file:
- `Start-AeroGate-Helper.bat` — mở kèm cửa sổ trạng thái (dễ theo dõi).
- `Start-AeroGate-Background.vbs` — chạy ẩn hoàn toàn dưới nền (không hiện cửa sổ console).
- Khi muốn tắt hẳn Helper: chạy `Stop-AeroGate-Helper.bat`.

*(Yêu cầu Node.js 18+. Helper mở API nội bộ `http://127.0.0.1:17890`, SOCKS5 `127.0.0.1:10808`, HTTP `127.0.0.1:10809`.)*

### Bước 2: Nạp Extension vào Chrome hoặc Edge
1. Mở `chrome://extensions` (Chrome) hoặc `edge://extensions` (Edge).
2. Bật **Developer mode (Chế độ nhà phát triển)**.
3. Nhấn **Load unpacked (Tải tiện ích đã giải nén)** và chọn thư mục `extension/` (hoặc giải nén `dist/AeroGateVPN-Extension-Chrome-Edge.zip`).
4. Mở popup **AeroGate VPN**, thấy trạng thái xanh `Xray-core 26.12.31 · Sẵn sàng` → chạm bất kỳ quốc gia nào trong 7 nước để kết nối ngay!

---

## Cấu trúc thư mục

```text
D:\VPN project\
├── android/            # Mã nguồn Android Jetpack Compose + libv2ray.aar + hev-socks5-tunnel.aar
├── pc-helper/          # Windows local Xray-core helper (server.mjs, xray-parser.mjs, bin/xray.exe)
├── extension/          # Extension Manifest V3 cho Chrome & Edge
├── dist/               # Thành phẩm đóng gói sẵn (APK, ZIP Android, ZIP Extension)
├── sample-servers.json # File JSON mẫu để Nhập/Xuất cấu hình riêng
└── README.md
```
