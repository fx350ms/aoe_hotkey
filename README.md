# AoE Hotkey Mod

Công cụ giao diện cấu hình phím tắt, Profile và cải tiến trải nghiệm (QoL) cho **Age of Empires: Rise of Rome HD**.

> **Nguyên tắc:** **KHÔNG cheat, KHÔNG ăn gian** — không đọc bản đồ/tài nguyên địch, không can thiệp chỉ số game. Chỉ tập trung tùy chỉnh phím bấm, quản lý Profile và thao tác điều khiển tiện lợi tương tự AoE2.

## Tính năng chính

### 1. Ứng dụng giao diện cấu hình (`build\AoE-Hotkey-Config.exe`)
- **Quản lý Profile:**
  - **`Mặc định (Gốc AoE)`**: Khóa cứng (chỉ đọc, không cho phép sửa/xóa).
  - **`QWERTY (Theo vị trí ô)`**: Ánh xạ phím theo đúng vị trí lưới `QWERTY / ASDFGH` trên màn hình lệnh, kèm sẵn bộ xử lý các phím dễ xung đột và cho phép tùy chỉnh riêng từng phím bị conflict.
  - **`Cơ bản + Lạc đà/Quẩy A`**: Giữ phím truyền thống, đổi riêng Lạc đà & Quẩy đá sang `A`, Phù thủy sang `Q`, nâng cấp theo lưới `QWERTY / ASDFG`.
  - Hỗ trợ **Tạo mới / Nhân bản**, **Lưu**, **Xóa**, và **Áp dụng vào Game** ngay lập tức (game đang mở tự nạp lại sau ~1.5 giây).
- **4 tab tùy chỉnh trực quan (có bắt phím trực tiếp & cảnh báo trùng phím):**
  1. **Xin quân / Lính:** Đủ 24 dòng quân/thuyền nhóm theo từng nhà (TC, BB, BA, BL, BY, BK, BP, BC).
  2. **Xây nhà:** Đủ 17 loại nhà.
  3. **Nâng cấp (Lưới `QWERTY` / `ASDFG`):** Mô phỏng trực quan 2 hàng × 6 ô nút lệnh; quy tắc riêng cho **Nhà Phù thủy (Temple)** luôn ưu tiên phím **`Q`** để xin Phù thủy, các nâng cấp tự tránh xung đột.
  4. **Cải tiến & Cài đặt:** Chọn thư mục game, bật/tắt QoL, cài/gỡ `dsound.dll`, xem log.

### 2. Cải tiến trải nghiệm (QoL) trong game (`build\dsound.dll`)
- **Tìm dân / quân đứng chơi:** `.` (dân rảnh tiếp theo), `Shift + .` (chọn toàn bộ dân rảnh, tối đa 25), `,` (quân rảnh tiếp theo).
- **Cắm cờ tập kết (Rally Point) kiểu AoE2:** Chọn Nhà chính / Nhà quân rồi click chuột phải vào tài nguyên, nhà đang xây, kẻ địch hoặc mặt đất để hiện cờ dò đường và tự điều khiển dân/quân vừa sinh ra.
- **Sửa lỗi mất click chuột phải:** Khắc phục lỗi bỏ lệnh khi click nhanh hoặc vừa rê chuột vừa click.

## Cấu trúc thư mục

```text
aoe_hotkey/
├── app/
│   └── AoEHotkeyConfig.cs  # Ứng dụng giao diện cấu hình (C# WinForms)
├── src/
│   ├── aoe_hotkey.c        # Mã nguồn C độc lập (biên dịch ra dsound.dll 32-bit)
│   └── dsound.def          # 12 hàm export của DirectSound proxy
├── scripts/
│   ├── build.ps1           # Biên dịch cả dsound.dll và AoE-Hotkey-Config.exe
│   ├── install.ps1         # Cài / gỡ mod vào thư mục game
│   ├── CAI_MOD.bat         # Chạy nhanh cài mod
│   └── GO_MOD.bat          # Chạy nhanh gỡ mod
├── tools/
│   └── reh.py              # Script hỗ trợ dịch ngược empires.exe (pefile + capstone)
├── profiles/               # Thư mục lưu các Profile phím tắt (*.ini)
├── aoe_hotkey.ini          # File cấu hình mẫu
└── requirements.txt        # Dependencies Python (ziglang, pefile, capstone)
```

## Biên dịch & Sử dụng

```powershell
# Biên dịch ra build\dsound.dll và build\AoE-Hotkey-Config.exe
powershell -ExecutionPolicy Bypass -File scripts\build.ps1 -DeployTo "D:\repos\AOE\game_files"

# Mở giao diện cấu hình
Start-Process build\AoE-Hotkey-Config.exe
```
