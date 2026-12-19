# ✨ Cute Bubble Neon Cursor & 120 FPS FX Studio

![Cute Bubble Neon Cursors Preview](src/preview_assets/qa_contact_sheet.png)

Trọn bộ **17 con trỏ chuột động dáng tròn bầu đáng yêu (Bubble Jelly Neon)** dành cho **Windows 10 / 11** (`.ani` & `.cur` đa độ phân giải `32x32`, `48x48`, `64x64`), đi kèm ứng dụng hiệu ứng màn hình thời gian thực **120 / 144 / 240 FPS** siêu mượt và siêu nhẹ (`0% CPU` khi chuột đứng yên).

---

## 🌟 Tính năng nổi bật

- **🍬 17 Con Trỏ Động Tròn Cute (`.ani` & `.cur`)**: Bo tròn mềm mại mọi góc cạnh, hiệu ứng phát sáng Neon đa sắc, ánh bóng Jelly, tim hồng nhịp thở và sao 4 cánh lấp lánh.
- **⚡ Hiệu ứng Màn hình 120 / 144 / 240 FPS (`NeonCyberpunkStudio.exe`)**:
  - **Click Chuột Trái**: Sóng bong bóng đôi mềm mại + hạt kẹo bóng & ngôi sao 4 cánh bo tròn (`✦`).
  - **Click Chuột Phải**: Hoa Sakura 5 cánh tròn xoay mượt mà.
  - **Đuôi Kẹo Neon**: Dải ánh sáng bo tròn nội suy mịn không gãy khúc kèm bong bóng nhỏ bay lơ lửng.
  - **Vòng Ngọc Xoay**: 4 viên ngọc pastel xoay nhẹ quanh mũi chuột (tùy chọn bật/tắt).
  - **5 Bảng màu Kẹo Neon**: *Candy Cyber*, *Peach & Lavender*, *Mint Jelly*, *Sunset Berry*, *Cloud Dream*.
- **🖱 Cài đặt & Khôi phục 1-Click**: Tự động sao lưu bộ chuột Windows cũ và áp dụng trực tiếp không cần khởi động lại máy.
- **🌐 Trang Xem Trước 120 FPS (`Preview.html`)**: Xem trực tiếp cả 17 con trỏ ở 120 khung hình/giây và thử tương tác ngay trên trình duyệt.

---

## 🚀 Hướng dẫn cài đặt nhanh

### Cách 1: Dùng Bảng điều khiển (Khuyên dùng)
1. Tải dự án về máy và mở **`NeonCyberpunkStudio.exe`**.
2. Bấm **✨ KÍCH HOẠT CHUỘT TRÒN CUTE** để đổi ngay toàn bộ 17 con trỏ Windows.
3. Tùy chỉnh bảng màu, tốc độ khung hình (**120 / 144 / 240 FPS**), sau đó bấm **🔽 Ẩn xuống Khay hệ thống** để chạy nền.
4. Khi muốn quay lại chuột mặc định của Windows, bấm **↩ KHÔI PHỤC MẶC ĐỊNH**.

### Cách 2: Dùng Script 1-Click hoặc `Install.inf`
- Nháy đúp **`CaiDat-ChuotNeon.bat`** để kích hoạt ngay, hoặc **`KhoiPhuc-ChuotMacDinh.bat`** để gỡ.
- Hoặc vào thư mục `Cursors/`, chuột phải vào **`Install.inf`** → chọn **Install**.

---

## 📂 Cấu trúc thư mục

```text
├── NeonCyberpunkStudio.exe     # Ứng dụng chính (Cài chuột 1-click + Hiệu ứng màn hình 120/144/240 FPS)
├── CaiDat-ChuotNeon.bat        # Script kích hoạt nhanh bộ chuột
├── KhoiPhuc-ChuotMacDinh.bat   # Script khôi phục chuột Windows mặc định
├── Preview.html                # Trang web xem trước & thử nghiệm tương tác 120 FPS
├── HUONG_DAN.md                # Hướng dẫn chi tiết tiếng Việt
├── Cursors/                    # 17 file .ani, 17 file .cur (Multi-DPI 32/48/64) & Install.inf
└── src/                        # Mã nguồn C# (CursorGenerator.cs & NeonCyberpunkStudio.cs)
```

---

## 🛠 Tự biên dịch từ mã nguồn (Tùy chọn)

Không cần cài thêm thư viện ngoài — sử dụng trực tiếp trình biên dịch C# có sẵn trên mọi máy Windows 10/11:

```powershell
# 1. Tạo lại bộ 17 con trỏ (.ani / .cur) và ảnh sprite 120 FPS
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /optimize+ /r:System.Drawing.dll /out:src\CursorGenerator.exe src\CursorGenerator.cs
.\src\CursorGenerator.exe .

# 2. Biên dịch ứng dụng NeonCyberpunkStudio.exe
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /optimize+ /target:winexe /win32icon:src\app.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:NeonCyberpunkStudio.exe src\NeonCyberpunkStudio.cs
```
