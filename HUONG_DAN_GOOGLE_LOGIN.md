# Hướng dẫn triển khai Google Login và Quy trình đặt lịch

## 📋 TÓM TẮT THAY ĐỔI

Hệ thống đã được cập nhật để:
1. **Chỉ tạo TAIKHOAN_BENHNHAN** khi đăng nhập Google (MABN = NULL)
2. **Chỉ tạo BENHNHAN** khi người dùng thực sự đặt lịch khám
3. **Yêu cầu đăng nhập** trước khi cho phép đặt lịch

---

## 🔄 QUY TRÌNH HOẠT ĐỘNG

### 1. Khách truy cập website (chưa đăng nhập)
- ✅ Có thể xem thông tin bác sĩ, phòng khám, lịch làm việc
- ❌ Khi bấm "Đặt lịch" → Yêu cầu đăng nhập

### 2. Đăng nhập Google
- Google trả về: `GoogleId`, `Email`, `Họ tên`, `Avatar`
- Hệ thống kiểm tra `TAIKHOAN_BENHNHAN` theo `Email`:
  - **Nếu đã tồn tại**: Cập nhật thông tin, lưu Session
  - **Nếu chưa tồn tại**: Tạo mới `TAIKHOAN_BENHNHAN` với `MABN = NULL`
- **KHÔNG tạo BENHNHAN** lúc này

### 3. Đặt lịch khám
- Kiểm tra đăng nhập (Session)
- Kiểm tra `MABN` trong `TAIKHOAN_BENHNHAN`:
  - **Nếu MABN != NULL**: Đã có hồ sơ → Sử dụng MABN hiện có
  - **Nếu MABN = NULL**: Tạo mới `BENHNHAN` → Gán `MABN` vào `TAIKHOAN_BENHNHAN`

---

## 📝 CÁC FILE ĐÃ THAY ĐỔI

### 1. `Controllers/TaiKhoanController.cs`
**Thêm các action:**
- `GoogleLoginCallback()`: Xử lý callback từ Google OAuth
  - Chỉ tạo `TAIKHOAN_BENHNHAN` với `MABN = NULL`
  - Lưu thông tin vào Session
- `CheckLoginStatus()`: Kiểm tra trạng thái đăng nhập (JSON API)
- `GoogleLogout()`: Đăng xuất Google user

### 2. `Controllers/HomeController.cs`
**Sửa các action:**
- `NhapThongTinBenhNhan()`: 
  - ✅ Kiểm tra đăng nhập trước khi cho phép nhập thông tin
  - ✅ Pre-fill thông tin nếu đã có MABN
- `LuuDatLich()`:
  - ✅ Kiểm tra đăng nhập
  - ✅ Kiểm tra MABN trong TAIKHOAN_BENHNHAN
  - ✅ Tạo BENHNHAN nếu MABN = NULL
  - ✅ Liên kết MABN với TAIKHOAN_BENHNHAN

### 3. `Views/Home/DatLichKham.cshtml`
- ✅ Thêm kiểm tra đăng nhập khi bấm "Tiếp theo"
- ✅ Redirect đến trang đăng nhập nếu chưa đăng nhập

### 4. `Views/Home/NhapThongTinBenhNhan.cshtml`
- ✅ Pre-fill thông tin bệnh nhân nếu đã có MABN
- ✅ Hiển thị thông báo khi có thông tin sẵn

### 5. `Views/TaiKhoan/DangNhap.cshtml`
- ✅ Thêm nút đăng nhập Google
- ✅ Tích hợp Google Sign-In API

---

## ⚙️ CẤU HÌNH GOOGLE OAUTH

### Bước 1: Tạo Google OAuth Client ID
1. Truy cập [Google Cloud Console](https://console.cloud.google.com/)
2. Tạo project mới hoặc chọn project hiện có
3. Vào **APIs & Services** → **Credentials**
4. Click **Create Credentials** → **OAuth client ID**
5. Chọn **Web application**
6. Thêm **Authorized JavaScript origins**: `http://localhost:xxxx` (port của bạn)
7. Thêm **Authorized redirect URIs**: `http://localhost:xxxx/TaiKhoan/DangNhap`
8. Copy **Client ID**

### Bước 2: Cập nhật Client ID
Mở file `Views/TaiKhoan/DangNhap.cshtml` và thay thế:
```javascript
client_id: 'YOUR_GOOGLE_CLIENT_ID', // ⚠️ THAY BẰNG CLIENT ID THẬT CỦA BẠN
```

---

## 🗄️ CẤU TRÚC DATABASE

### Bảng `TAIKHOAN_BENHNHAN`
- `MADK`: ID tự tăng
- `GOOGLE_ID`: ID từ Google
- `EMAIL`: Email (NOT NULL)
- `HOTEN`: Họ tên
- `HINHANH`: Link avatar
- `MABN`: **Có thể NULL** - Chỉ có giá trị sau khi đặt lịch lần đầu

### Bảng `BENHNHAN`
- Chỉ chứa bệnh nhân thực sự đã đặt lịch
- Được tạo khi user đặt lịch lần đầu tiên

---

## 🔐 SESSION VARIABLES

Sau khi đăng nhập Google, các biến Session được lưu:
- `Session["GoogleUser"]`: Email
- `Session["GoogleId"]`: Google ID
- `Session["MABN"]`: Mã bệnh nhân (có thể NULL)
- `Session["HoTen"]`: Họ tên

---

## ✅ TESTING CHECKLIST

- [ ] Đăng nhập Google → Kiểm tra TAIKHOAN_BENHNHAN được tạo với MABN = NULL
- [ ] Đặt lịch lần đầu → Kiểm tra BENHNHAN được tạo và MABN được gán
- [ ] Đặt lịch lần 2 → Kiểm tra sử dụng MABN hiện có
- [ ] Chưa đăng nhập → Không thể đặt lịch
- [ ] Pre-fill thông tin khi đã có MABN

---

## 🐛 XỬ LÝ LỖI

### Lỗi: "Bạn cần đăng nhập để đặt lịch khám"
- **Nguyên nhân**: Session không có `GoogleUser`
- **Giải pháp**: Đăng nhập lại bằng Google

### Lỗi: "Không tìm thấy thông tin tài khoản"
- **Nguyên nhân**: Email trong Session không tồn tại trong DB
- **Giải pháp**: Đăng nhập lại

### Lỗi: Google Sign-In không hoạt động
- **Nguyên nhân**: Client ID chưa được cấu hình đúng
- **Giải pháp**: Kiểm tra Client ID trong `DangNhap.cshtml`

---

## 📌 LƯU Ý

1. **MABN Generation**: Hiện tại sử dụng `Count() + 1`, có thể cải thiện bằng cách:
   - Sử dụng sequence trong SQL Server
   - Hoặc lấy MAX(MABN) và tăng lên

2. **Concurrent Booking**: Nếu nhiều user đặt lịch cùng lúc, có thể xảy ra conflict khi tạo MABN. Nên sử dụng transaction hoặc lock.

3. **Email Validation**: Đảm bảo email từ Google là unique trong `TAIKHOAN_BENHNHAN`.

---

## 🎯 KẾT QUẢ

✅ Không tạo rác trong bảng BENHNHAN  
✅ Chỉ lưu bệnh nhân thực sự đi khám  
✅ Dễ quản lý giữa User Login và Hồ sơ Bệnh nhân  
✅ Trải nghiệm người dùng tốt hơn với pre-fill thông tin

