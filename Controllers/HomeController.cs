using QLPhongKham.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net.Mail;
using System.Web;
using System.Web.Mvc;
using QLPhongKham.ViewModels;

namespace QLPhongKham.Controllers
{
    public class HomeController : Controller
    {
        //
        // GET: /Home/
        DA_QL_PHONGKHAM_FULLEntities db = new DA_QL_PHONGKHAM_FULLEntities();

        public ActionResult BenhNhan()
        {
            var ds = db.BENHNHAN.ToList();
            return View(ds);
        }


        [HttpGet]
        public ActionResult Index()
        {
            return View();
        }
        public ActionResult TrangChu()
        {
            return View();
        }
        public ActionResult GioiThieu()
        {
            return View("GioiThieu");
        }
        // ⭐ ĐỘI NGŨ BÁC SĨ (trang cũ BacSi)
        public ActionResult DoiNguBacSi()
        {
            try
            {
                var dsBacSiTheoKhoa = db.DONVI
                    .Include("BACSI")
                    .Where(dv => dv.BACSI.Any()) // chỉ lấy đơn vị có bác sĩ
                    .ToList();
                return View("BacSi", dsBacSiTheoKhoa);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Content("Lỗi: " + msg);
            }
        }

        // ⭐ LỊCH LÀM VIỆC
        public ActionResult LichLamViec()
        {
            try
            {
                // Lấy tất cả bác sĩ có lịch làm việc
                var today = DateTime.Today;
                var startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
                var endOfWeek = startOfWeek.AddDays(13); // 2 tuần

                var lichLamViec = db.BANGPHANCONG
                    .Include("BACSI")
                    .Include("BACSI.DONVI")
                    .Include("CA_LAMVIEC")
                    .Include("PHONGKHAM")
                    .Where(p => p.NGAYLAM >= startOfWeek && p.NGAYLAM <= endOfWeek)
                    .OrderBy(p => p.NGAYLAM)
                    .ThenBy(p => p.CA_LAMVIEC != null ? p.CA_LAMVIEC.GIOBATDAU : new TimeSpan())
                    .ToList();

                // Nhóm theo bác sĩ và chuyển sang List để dễ xử lý trong view
                var lichTheoBacSi = lichLamViec
                    .GroupBy(p => p.MABS)
                    .Select(g => new
                    {
                        BacSi = g.First().BACSI,
                        LichLam = g.OrderBy(l => l.NGAYLAM).ThenBy(l => l.CA_LAMVIEC != null ? l.CA_LAMVIEC.GIOBATDAU : new TimeSpan()).ToList()
                    })
                    .ToList();

                ViewBag.StartOfWeek = startOfWeek;
                ViewBag.EndOfWeek = endOfWeek;
                ViewBag.LichTheoBacSi = lichTheoBacSi;

                return View();
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Content("Lỗi: " + msg);
            }
        }
  
        public ActionResult ChiTietBacSi(string mabs)
        {
            try
            {
                var bacsi = db.BACSI
                    .Include("DONVI")
                    .FirstOrDefault(b => b.MABS == mabs);

                if (bacsi == null)
                    return HttpNotFound("Không tìm thấy bác sĩ.");

                // Ép EF tải hẳn dữ liệu DONVI (không dùng proxy)
                if (bacsi.DONVI != null)
                    bacsi.DONVI = new DONVI
                    {
                        MADONVI = bacsi.DONVI.MADONVI,
                        TENDONVI = bacsi.DONVI.TENDONVI
                    };

                // Lấy lịch làm việc trong tuần
                var today = DateTime.Today;
                var startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
                var endOfWeek = startOfWeek.AddDays(6);
                var lichlam = db.BANGPHANCONG
                    .Include("PHONGKHAM")      // Nạp luôn đối tượng PHONGKHAM
                    .Include("CA_LAMVIEC")
                    .Where(p => p.MABS == mabs && p.NGAYLAM >= startOfWeek && p.NGAYLAM <= endOfWeek)
                    .OrderBy(p => p.NGAYLAM)
                    .ToList();


                var cungDonVi = db.BACSI
                    .Where(b => b.MADONVI == bacsi.MADONVI && b.MABS != mabs)
                    .ToList();

                ViewBag.LichLam = lichlam;
                ViewBag.CungDonVi = cungDonVi;

                return View(bacsi);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Content("Lỗi: " + msg);
            }
        }
       
        public JsonResult GetSoPhieuHen(string mabs, string ngay)
        {
            DateTime ngayKham = DateTime.Parse(ngay);

            // Lấy tất cả phiếu hẹn trong ngày
            var data = db.PHIEUHENLICHKHAM
                .Where(p => p.MABS == mabs && DbFunctions.TruncateTime(p.NGAYGIOKHAM) == ngayKham.Date)
                .AsEnumerable() // chuyển sang LINQ to Objects để dùng ToString
                .GroupBy(p => p.NGAYGIOKHAM.Value.ToString("HH:mm"))
                .Select(g => new { Gio = g.Key, SoPhieu = g.Count() })
                .ToDictionary(x => x.Gio, x => x.SoPhieu);

            // Đảm bảo tất cả slot có key
            string[] allSlots = { "07:00","07:30","08:00","08:30","09:00","09:30","10:00","10:30","11:00",
                          "13:00","13:30","14:00","14:30","15:00","15:30","16:00","16:30","17:00" };
            foreach (var slot in allSlots)
            {
                if (!data.ContainsKey(slot))
                    data[slot] = 0;
            }

            return Json(data, JsonRequestBehavior.AllowGet);
        }
















        public ActionResult ChuyenKhoa()
        {
            //var dsDonVi = db.DONVI.ToList();
            //return View(dsDonVi);

            try
            {
                var dsDonVi = db.DONVI.ToList();
                return View(dsDonVi);
            }
            catch (Exception ex)
            {
                // Xem lỗi chi tiết (InnerException)
                var msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Content("Lỗi: " + msg);
            }
        }

        public ActionResult DichVu()
        {
            return View("DichVu");
        }

        //public ActionResult DatLichKham()
        //{
        //    return View("DatLichkham");
        //}



        // GET: /Home/DatLichKham
        public ActionResult DatLichKham(string mabs)
        {
            // Lấy danh sách đơn vị (Khoa)
            var donviList = db.DONVI.ToList();
            ViewBag.DonViList = new SelectList(donviList, "MADONVI", "TENDONVI");

            // Ban đầu chưa chọn đơn vị → danh sách bác sĩ rỗng
            ViewBag.BacSiList = new SelectList(Enumerable.Empty<SelectListItem>());

            // ⭐ Nếu có mabs trong URL, lấy thông tin bác sĩ và đơn vị
            if (!string.IsNullOrEmpty(mabs))
            {
                var bacsi = db.BACSI.Include("DONVI").FirstOrDefault(b => b.MABS == mabs);
                if (bacsi != null && bacsi.DONVI != null)
                {
                    ViewBag.MABS = mabs;
                    ViewBag.MADONVI = bacsi.MADONVI;
                }
            }

            return View();
        }

        // API để load bác sĩ theo đơn vị (AJAX)
        public JsonResult GetBacSiByDonVi(string madonvi)
        {
            var bacsiList = db.BACSI
                              .Where(b => b.MADONVI == madonvi)
                              .Select(b => new
                              {
                                  b.MABS,
                                  b.TENBS
                              }).ToList();

            return Json(bacsiList, JsonRequestBehavior.AllowGet);
        }

        // API để lấy chi tiết bác sĩ (AJAX)
        public JsonResult GetChiTietBacSi(string mabs)
        {
            var bs = db.BACSI.Include("DONVI")
                             .FirstOrDefault(b => b.MABS == mabs);

            if (bs == null)
                return Json(null, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                bs.TENBS,
                bs.GIOITINH,
                bs.SDT,
                bs.EMAIL,
                bs.MOTA,
                bs.HINHANH,
                Khoa = bs.DONVI != null ? bs.DONVI.TENDONVI : "Chưa có dữ liệu"
            }, JsonRequestBehavior.AllowGet);
        }
        // Trả về danh sách ngày làm việc của bác sĩ
        [HttpGet]
        public JsonResult GetNgayLamViec(string mabs)
        {
            var days = db.BANGPHANCONG
                .Where(p => p.MABS == mabs && p.TRANGTHAI == "Đang làm")
                .Select(p => p.NGAYLAM)
                .ToList() // Chuyển sang bộ nhớ C#
                .Select(d => d.ToString("yyyy-MM-dd"))
                .ToList();

            return Json(days, JsonRequestBehavior.AllowGet);
        }


        // Trả về ca làm việc trong ngày cụ thể
        [HttpGet]
        public JsonResult GetCaLamViec(string mabs, string ngay)
        {
            DateTime date = DateTime.Parse(ngay);

            var ca = db.BANGPHANCONG
                .Where(p => p.MABS == mabs && p.NGAYLAM == date && p.TRANGTHAI == "Đang làm")
                .Select(p => p.MACA)
                .ToList();

            return Json(ca, JsonRequestBehavior.AllowGet);
        }

        // ⭐ Lấy thông tin bệnh nhân để tự động điền form đặt lịch
        [HttpGet]
        public JsonResult GetThongTinBenhNhan()
        {
            var email = Session["GoogleUser"] as string;
            if (string.IsNullOrEmpty(email))
            {
                return Json(new { success = false, message = "Chưa đăng nhập" }, JsonRequestBehavior.AllowGet);
            }

            var user = db.TAIKHOAN_BENHNHAN.FirstOrDefault(t => t.EMAIL == email);
            if (user == null || string.IsNullOrEmpty(user.MABN))
            {
                return Json(new { success = false, message = "Chưa có thông tin bệnh nhân" }, JsonRequestBehavior.AllowGet);
            }

            var benhNhan = db.BENHNHAN.FirstOrDefault(b => b.MABN == user.MABN);
            if (benhNhan == null)
            {
                return Json(new { success = false, message = "Không tìm thấy hồ sơ bệnh nhân" }, JsonRequestBehavior.AllowGet);
            }

            return Json(new
            {
                success = true,
                tenbn = benhNhan.TENBN ?? "",
                gioitinh = benhNhan.GIOITINH ?? "",
                ngaysinh = benhNhan.NGAYSINH.HasValue ? benhNhan.NGAYSINH.Value.ToString("yyyy-MM-dd") : "",
                cccd = benhNhan.CCCD ?? "",
                diachi = benhNhan.DIACHI ?? "",
                thebhyt = benhNhan.THEBHYT ?? "",
                sdt = benhNhan.SDT ?? "",
                email = benhNhan.EMAIL ?? email
            }, JsonRequestBehavior.AllowGet);
        }

        // ✅ Khi nhấn "Tiếp theo" → chuyển sang trang nhập thông tin bệnh nhân
        [HttpPost]
        public ActionResult NhapThongTinBenhNhan(string madonvi, string mabs, string ngay, string gio)
        {
            // ⭐ KIỂM TRA ĐĂNG NHẬP: Yêu cầu đăng nhập Google trước khi đặt lịch
            var email = Session["GoogleUser"] as string;
            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Bạn cần đăng nhập để đặt lịch khám. Vui lòng đăng nhập bằng Google.";
                TempData["ReturnUrl"] = "/Home/DatLichKham";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            // Lấy thông tin user từ DB
            var user = db.TAIKHOAN_BENHNHAN.FirstOrDefault(t => t.EMAIL == email);
            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy thông tin tài khoản. Vui lòng đăng nhập lại.";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            ViewBag.MADONVI = madonvi;
            ViewBag.MABS = mabs;
            ViewBag.NgayKham = ngay;
            ViewBag.GioKham = gio;
            
            // Nếu đã có MABN, có thể pre-fill thông tin từ BENHNHAN
            if (!string.IsNullOrEmpty(user.MABN))
            {
                var benhNhan = db.BENHNHAN.FirstOrDefault(b => b.MABN == user.MABN);
                if (benhNhan != null)
                {
                    ViewBag.BenhNhan = benhNhan; // Để view có thể pre-fill
                }
            }

            return View();
        }



        [HttpPost]
        public ActionResult LuuDatLich(string tenbn, string gioitinh, DateTime ngaysinh,
                                string cccd, string diachi, string thebhyt,
                                string sdt, string email,
                                string madonvi, string mabs, string ngay, string gio, string trieuchung)
        {
            try
            {
                // ⭐ LOG để debug - kiểm tra giá trị nhận được
                System.Diagnostics.Debug.WriteLine($"=== LUU DAT LICH ===");
                System.Diagnostics.Debug.WriteLine($"Ngày nhận được: {ngay}");
                System.Diagnostics.Debug.WriteLine($"Giờ nhận được: {gio}");
                System.Diagnostics.Debug.WriteLine($"Ngày giờ ghép: {ngay} {gio}");

                // ⭐ KIỂM TRA ĐĂNG NHẬP
                var sessionEmail = Session["GoogleUser"] as string;
                if (string.IsNullOrEmpty(sessionEmail))
                {
                    TempData["Error"] = "Bạn cần đăng nhập để đặt lịch khám.";
                    return RedirectToAction("DangNhap", "TaiKhoan");
                }

                // Lấy thông tin user từ TAIKHOAN_BENHNHAN
                var user = db.TAIKHOAN_BENHNHAN.FirstOrDefault(t => t.EMAIL == sessionEmail);
                if (user == null)
                {
                    TempData["Error"] = "Không tìm thấy thông tin tài khoản.";
                    return RedirectToAction("DangNhap", "TaiKhoan");
                }

                string maBNToUse = null;

                // ⭐ BƯỚC 2: Kiểm tra MABN trong TAIKHOAN_BENHNHAN
                if (!string.IsNullOrEmpty(user.MABN))
                {
                    // Đã có hồ sơ bệnh nhân → sử dụng MABN hiện có
                    maBNToUse = user.MABN;
                    
                    // Có thể cập nhật thông tin bệnh nhân nếu cần
                    var existingBN = db.BENHNHAN.FirstOrDefault(b => b.MABN == maBNToUse);
                    if (existingBN != null)
                    {
                        // Cập nhật thông tin nếu có thay đổi
                        existingBN.TENBN = tenbn;
                        existingBN.GIOITINH = gioitinh;
                        existingBN.NGAYSINH = ngaysinh;
                        existingBN.CCCD = cccd;
                        existingBN.DIACHI = diachi;
                        existingBN.THEBHYT = thebhyt;
                        existingBN.SDT = sdt;
                        existingBN.EMAIL = email;
                    }
                }
                else
                {
                    // ⭐ BƯỚC 3: Chưa có MABN → Tạo hồ sơ bệnh nhân mới
                    // Sinh MABN tự động: BN001, BN002, ...
                    int count = db.BENHNHAN.Count();
                    maBNToUse = "BN" + (count + 1).ToString("D3");

                    // Tạo record trong BENHNHAN
                    var bn = new BENHNHAN
                    {
                        MABN = maBNToUse,
                        TENBN = tenbn,
                        GIOITINH = gioitinh,
                        NGAYSINH = ngaysinh,
                        CCCD = cccd,
                        DIACHI = diachi,
                        THEBHYT = thebhyt,
                        SDT = sdt,
                        EMAIL = email
                    };
                    db.BENHNHAN.Add(bn);

                    // Liên kết: UPDATE BENHNHAN_USER SET MABN = maBNToUse WHERE EMAIL = email
                    user.MABN = maBNToUse;
                    Session["MABN"] = maBNToUse; // Cập nhật session
                }

                // 3️⃣ Tạo mã phiếu hẹn
                string newMaDK = "DK" + (db.PHIEUHENLICHKHAM.Count() + 1).ToString("D3");

                // 4️⃣ Ghép ngày + giờ - ⭐ Sửa để parse đúng format
                DateTime ngayGioKham;
                if (string.IsNullOrEmpty(ngay) || string.IsNullOrEmpty(gio))
                {
                    TempData["Error"] = "Vui lòng chọn đầy đủ ngày và giờ khám.";
                    return RedirectToAction("DatLichKham");
                }

                // Parse ngày giờ với format cụ thể: "yyyy-MM-dd HH:mm"
                string ngayGioString = $"{ngay.Trim()} {gio.Trim()}";
                System.Diagnostics.Debug.WriteLine($"Chuỗi ngày giờ để parse: '{ngayGioString}'");
                
                if (!DateTime.TryParseExact(ngayGioString, "yyyy-MM-dd HH:mm", 
                    System.Globalization.CultureInfo.InvariantCulture, 
                    System.Globalization.DateTimeStyles.None, out ngayGioKham))
                {
                    // Thử format khác nếu không được: "yyyy-MM-dd H:mm" (giờ không có số 0 đứng trước)
                    if (!DateTime.TryParseExact(ngayGioString, "yyyy-MM-dd H:mm",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None, out ngayGioKham))
                    {
                        // Fallback: Parse thông thường
                        if (!DateTime.TryParse(ngayGioString, out ngayGioKham))
                        {
                            System.Diagnostics.Debug.WriteLine($"Lỗi parse ngày giờ: '{ngayGioString}'");
                            TempData["Error"] = $"Định dạng ngày giờ không hợp lệ: {ngayGioString}";
                            return RedirectToAction("DatLichKham");
                        }
                    }
                }
                
                System.Diagnostics.Debug.WriteLine($"Ngày giờ đã parse: {ngayGioKham:yyyy-MM-dd HH:mm:ss}");

                // 5️⃣ Lưu phiếu hẹn
                var phieu = new PHIEUHENLICHKHAM
                {
                    MADK = newMaDK,
                    MABN = maBNToUse,
                    MABS = mabs,
                    MADONVI = madonvi,
                    TRIEUCHUNG = trieuchung,
                    NGAYGIOKHAM = ngayGioKham,
                    NGAYGIODK = DateTime.Now,
                    TRANGTHAI = "Chưa tiếp nhận"
                };
                db.PHIEUHENLICHKHAM.Add(phieu);

                db.SaveChanges();

                TempData["Success"] = "Đặt lịch thành công!";
                return RedirectToAction("TrangChu");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi lưu đặt lịch: " + ex.Message;
                return RedirectToAction("DatLichKham");
            }
        }

        public ActionResult LichSuKhamBenh()
        {
            // ⭐ Lấy email từ session Google (thay vì Session["Email"])
            var email = Session["GoogleUser"] as string;

            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Bạn cần đăng nhập để xem lịch sử khám.";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/Home/LichSuKhamBenh" });
            }

            // ⭐ Kiểm tra email đã tồn tại trong TAIKHOAN_BENHNHAN chưa
            var acc = db.TAIKHOAN_BENHNHAN.FirstOrDefault(x => x.EMAIL == email);

            if (acc == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản. Vui lòng đăng nhập lại.";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/Home/LichSuKhamBenh" });
            }

            // ⭐ Kiểm tra MABN
            if (string.IsNullOrEmpty(acc.MABN))
            {
                // MABN = NULL → Bệnh nhân chưa có lịch sử khám
                ViewBag.HasMABN = false;
                ViewBag.Message = "Bạn chưa có lịch sử khám bệnh. Vui lòng đặt lịch khám để bắt đầu.";
                return View("LichSuKhamBenh", new List<LichSuKhamVM>());
            }

            // ⭐ Có MABN → Lấy lịch sử khám
            string mabn = acc.MABN;
            ViewBag.HasMABN = true;

            // ⭐ CHỈ LẤY LỊCH SỬ KHÁM (PHIEUKHAMBENH) - KHÔNG LẤY LỊCH HẸN
            // Chuyển sang LINQ to Objects để tránh lỗi so sánh collection
            var phieuKhamList = db.PHIEUKHAMBENH
                .Where(pk => pk.MABN == mabn)
                .Include("PHIEUCHIDINH")
                .Include("PHIEUCHIDINH.CHITIETCD")
                .Include("PHIEUCHIDINH.CHITIETCD.DANHMUCDICHVU")
                .Include("TOATHUOC")
                .Include("TOATHUOC.CHITIETTOATHUOC")
                .Include("TOATHUOC.CHITIETTOATHUOC.DANHMUCTHUOC")
                .Include("BACSI")
                .ToList();

            var data = phieuKhamList
                .Select(pk => new LichSuKhamVM
                {
                    MaPK = pk.MAPK,
                    NgayKham = pk.NGAYKHAM ?? DateTime.MinValue,
                    TenBacSi = pk.BACSI != null ? pk.BACSI.TENBS : "",
                    ChanDoan = pk.CHANDOAN,
                    KetLuan = pk.KETLUAN,

                    DichVu = pk.PHIEUCHIDINH != null && pk.PHIEUCHIDINH.Any()
                        ? pk.PHIEUCHIDINH
                            .SelectMany(pcd => pcd.CHITIETCD ?? new List<CHITIETCD>())
                            .Select(cd => new DichVuChiTietVM
                            {
                                TenDichVu = cd.DANHMUCDICHVU != null ? cd.DANHMUCDICHVU.TENDV : "",
                                MoTa = cd.MOTA,
                                KetQua = cd.KETQUA,
                                HinhAnh = cd.HINHANH
                            }).ToList()
                        : new List<DichVuChiTietVM>(),

                    ToaThuoc = pk.TOATHUOC != null && pk.TOATHUOC.Any()
                        ? pk.TOATHUOC
                            .SelectMany(tt => tt.CHITIETTOATHUOC ?? new List<CHITIETTOATHUOC>())
                            .Select(ct => new ThuocChiTietVM
                            {
                                TenThuoc = ct.DANHMUCTHUOC != null ? ct.DANHMUCTHUOC.TENTHUOC : "",
                                DVT = ct.DVT,
                                Sang = ct.SANG ?? 0,
                                Trua = ct.TRUA ?? 0,
                                Toi = ct.TOI ?? 0,
                                Tong = ct.TONGSOLUONG ?? 0
                            }).ToList()
                        : new List<ThuocChiTietVM>()
                })
                .OrderByDescending(x => x.NgayKham)
                .ToList();

            return View("LichSuKhamBenh", data);
        }


        // ⭐ XEM LỊCH HẸN ĐÃ ĐẶT (PHIEUHENLICHKHAM)
        public ActionResult LichHenDaDat()
        {
            // Lấy email từ session Google
            var email = Session["GoogleUser"] as string;

            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Bạn cần đăng nhập để xem lịch hẹn đã đặt.";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/Home/LichHenDaDat" });
            }

            // Kiểm tra email đã tồn tại trong TAIKHOAN_BENHNHAN chưa
            var acc = db.TAIKHOAN_BENHNHAN.FirstOrDefault(x => x.EMAIL == email);

            if (acc == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản. Vui lòng đăng nhập lại.";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/Home/LichHenDaDat" });
            }

            // Kiểm tra MABN
            if (string.IsNullOrEmpty(acc.MABN))
            {
                // MABN = NULL → Bệnh nhân chưa có lịch hẹn
                ViewBag.HasMABN = false;
                ViewBag.Message = "Bạn chưa có lịch hẹn nào. Vui lòng đặt lịch khám để bắt đầu.";
                return View("LichHenDaDat", new List<PHIEUHENLICHKHAM>());
            }

            // ⭐ Có MABN → Lấy lịch hẹn đã đặt (PHIEUHENLICHKHAM)
            string mabn = acc.MABN;
            ViewBag.HasMABN = true;

            var lichHen = db.PHIEUHENLICHKHAM
                .Where(ph => ph.MABN == mabn)
                .Include("BACSI")
                .Include("DONVI")
                .OrderByDescending(ph => ph.NGAYGIOKHAM)
                .ToList();

            return View("LichHenDaDat", lichHen);
        }

        public ActionResult LienHe()
        {
            return View("LienHe");
        }
        public ActionResult NhiKhoa()
        {
            return View("NhiKhoa");
        }
        public ActionResult SieuAm()
        {
            return View("SieuAm");
        }
        public ActionResult ChupXQuang()
        {
            return View("ChupXQuang");
        }
        public ActionResult HeThongPK()
        {
            return View("HeThongPK");
        }
        public ActionResult HoTroTV()
        {
            return View("HoTroTV");
        }
        
        //public ActionResult DangKyTuVan()
        //{
        //    List<DANGKYTUVAN> dktv = db.DANGKYTUVANs.ToList();
        //    return View(dktv);
        //}
        
        //public ActionResult Them()
        //{
        //    return View(new DANGKYTUVAN() { HOTEN = "", EMAIL = "", SDT = "", LOINHAN = "" });
        //}
        //[HttpPost]
        //public ActionResult Them(DANGKYTUVAN model)
        //{
        //    if(string.IsNullOrEmpty(model.SDT)== true)
        //    {
        //        ModelState.AddModelError("", "Số điện thoại không được bỏ trống!");
        //        return View(model);
        //    }
        //    db.DANGKYTUVANs.InsertOnSubmit(model);
        //    db.SubmitChanges();
        //    return RedirectToAction("DangKyTuVan");
   
        //}


        [HttpPost]
        public JsonResult Subscribe(string email)
        {
            if (!string.IsNullOrEmpty(email))
            {
                SendThankYouEmail(email);
                return Json(new { success = true, message = "Cảm ơn bạn đã đăng ký nhận tin tức!" });
            }
            else
            {
                return Json(new { success = false, message = "Vui lòng nhập địa chỉ email hợp lệ." });
            }
        }


        private void SendThankYouEmail(string toEmail)
        {
            try
            {
                //// Lấy 6 sản phẩm đầu tiên từ cơ sở dữ liệu
                //List<SANPHAM> sp = db.SANPHAMs.Take(6).ToList();

                // Khởi tạo phần thân email
                string emailBody = @"
            <html>
                <body style='font-family: Arial, sans-serif; color: #333;'>
                    <div style='max-width: 600px; margin: auto; padding: 20px; border: 1px solid #ddd;'>
                        <h2 style='color: #0056b3;'>Xin chào,</h2>
                        <p>Cảm ơn bạn đã đăng ký nhận bản tin từ <strong>ILaptop</strong>! Chúng tôi rất vui mừng được có bạn là một phần của cộng đồng yêu công nghệ.</p>

                        <h3 style='color: #0056b3;'>Những gì bạn sẽ nhận được:</h3>
                        <ul style='line-height: 1.6;'>
                            <li>Thông tin mới nhất về các sản phẩm laptop chất lượng cao.</li>
                            <li>Những ưu đãi đặc biệt dành riêng cho thành viên đăng ký.</li>
                            <li>Các mẹo và hướng dẫn kỹ thuật để tận dụng tối đa thiết bị của bạn.</li>
                        </ul>

                        <p>Hãy chờ đón email của chúng tôi với nhiều thông tin và khuyến mãi hấp dẫn sắp tới!</p>

                        <!-- Sản phẩm Grid -->
                        <h3 style='color: #0056b3;'>Khám phá các sản phẩm nổi bật:</h3>
                        <div style='display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 20px; margin-top: 20px;'>";

                // Lặp qua các sản phẩm và tạo HTML cho mỗi sản phẩm
                //foreach (SANPHAM product in sp)
                //{
                //    emailBody += $@"
                //<div style='border: 1px solid #ddd; padding: 10px;margin:4px ; text-align: center;'>
                //    <img src='https://via.placeholder.com/200?text={product.TENSP}' alt='{product.TENSP}' style='width: 100%; height: auto; border-radius: 5px;'>
                //    <h4 style='color: #0056b3; font-size: 1.1em;'>{product.TENSP}</h4>
                //    <p style='color: #777;'>{product.MOTA}</p>
                //    <a href='http://localhost:44397/Product/Detail/{product.MASP}' style='padding: 10px 20px; background-color: #0056b3; color: #fff; text-decoration: none; border-radius: 5px; font-size: 0.9em;'>Xem chi tiết</a>
                //</div>";
                //}

                // Đóng phần grid và tiếp tục với phần thân email
                emailBody += @"
                        </div>

                        <p style='text-align: center;'>
                            <a href='http://localhost:44397/' style='padding: 10px 20px; background-color: #0056b3; color: #fff; text-decoration: none; border-radius: 5px;'>Khám phá ILaptop ngay</a>
                        </p>

                        <hr style='margin: 20px 0; border: none; border-top: 1px solid #ddd;' />

                        <p style='font-size: 0.9em; color: #777;'>Nếu bạn có bất kỳ câu hỏi nào, vui lòng liên hệ chúng tôi qua email <a href='mailto:trankieuanh345@gmail.com' style='color: #0056b3;'>trankieuanh345@gmail.com</a>.</p>
                        <p style='font-size: 0.9em; color: #777;'>Trân trọng,<br/><strong>Đội ngũ ILaptop</strong></p>
                    </div>
                </body>
            </html>";

                // Khởi tạo email
                MailMessage mail = new MailMessage();
                mail.From = new MailAddress("trankieuanh345@gmail.com", "Phòng khám Đa khoa");
                mail.To.Add(toEmail);
                mail.Subject = "Cảm ơn bạn đã đăng ký nhận tin tức từ Phòng Khám!";
                mail.Body = emailBody;
                mail.IsBodyHtml = true;

                //// Cấu hình SMTP
                //SmtpClient smtpClient = new SmtpClient();
                //smtpClient.EnableSsl = true;
                //smtpClient.Send(mail);
                SmtpClient smtpClient = new SmtpClient(); // tự đọc cấu hình từ web.config
                smtpClient.DeliveryMethod = SmtpDeliveryMethod.Network;
                smtpClient.Send(mail);

            }
            catch (Exception ex)
            {
                // Log lỗi nếu cần
                Console.WriteLine(ex.Message);
            }
        }

        // ⭐ LƯU ĐÁNH GIÁ
        [HttpPost]
        public JsonResult LuuDanhGia(string mapk, int diemDanhGiaBS, int diemDichVu, string noiDung)
        {
            try
            {
                var email = Session["GoogleUser"] as string;
                if (string.IsNullOrEmpty(email))
                {
                    return Json(new { success = false, message = "Bạn cần đăng nhập để đánh giá." }, JsonRequestBehavior.AllowGet);
                }

                var user = db.TAIKHOAN_BENHNHAN.FirstOrDefault(t => t.EMAIL == email);
                if (user == null || string.IsNullOrEmpty(user.MABN))
                {
                    return Json(new { success = false, message = "Không tìm thấy thông tin bệnh nhân." }, JsonRequestBehavior.AllowGet);
                }

                // Kiểm tra đã đánh giá chưa
                var countExisting = db.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM DANHGIA WHERE MABN = {0} AND MAPK = {1}",
                    user.MABN, mapk).FirstOrDefault();

                if (countExisting > 0)
                {
                    return Json(new { success = false, message = "Bạn đã đánh giá lần khám này rồi." }, JsonRequestBehavior.AllowGet);
                }

                // Lấy MAPCD từ PHIEUKHAMBENH (nếu có)
                var phieuKham = db.PHIEUKHAMBENH.FirstOrDefault(pk => pk.MAPK == mapk);
                string mapcd = null;
                if (phieuKham != null)
                {
                    var phieuChiDinh = db.PHIEUCHIDINH.FirstOrDefault(pcd => pcd.MAPK == mapk);
                    if (phieuChiDinh != null)
                    {
                        mapcd = phieuChiDinh.MAPCD;
                    }
                }

                // Tạo MADG
                var count = db.Database.SqlQuery<int>("SELECT COUNT(*) FROM DANHGIA").FirstOrDefault();
                string madg = "DG" + (count + 1).ToString("D3");

                // Lưu đánh giá
                string sql = @"INSERT INTO DANHGIA (MADG, MABN, MAPK, MAPCD, DIEMDANHGIABS, DIEMDICHVU, NOIDUNG, NGAYDG) 
                              VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, GETDATE())";

                db.Database.ExecuteSqlCommand(sql,
                    madg,
                    user.MABN,
                    mapk,
                    (object)mapcd ?? (object)DBNull.Value,
                    diemDanhGiaBS,
                    diemDichVu,
                    (object)(noiDung ?? ""));

                return Json(new { success = true, message = "Đánh giá đã được lưu thành công!" }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi lưu đánh giá: " + ex.Message);
                return Json(new { success = false, message = "Lỗi: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // API để lấy danh sách bác sĩ theo khoa (cho trang Chuyên khoa)
        [HttpGet]
        public JsonResult GetDoctorsByDepartment(string madonvi)
        {
            try
            {
                var doctors = db.BACSI
                    .Where(b => b.MADONVI == madonvi)
                    .Select(b => new
                    {
                        MABS = b.MABS,
                        TENBS = b.TENBS,
                        GIOITINH = b.GIOITINH,
                        EMAIL = b.EMAIL,
                        MOTA = b.MOTA
                    })
                    .ToList();

                return Json(doctors, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi lấy danh sách bác sĩ: " + ex.Message);
                return Json(new List<object>(), JsonRequestBehavior.AllowGet);
            }
        }

        // Trang chi tiết chuyên khoa
        public ActionResult ChiTietChuyenKhoa(string madonvi)
        {
            if (string.IsNullOrEmpty(madonvi))
            {
                return RedirectToAction("ChuyenKhoa");
            }

            var donvi = db.DONVI.Include("BACSI").FirstOrDefault(d => d.MADONVI == madonvi);
            if (donvi == null)
            {
                return RedirectToAction("ChuyenKhoa");
            }

            return View(donvi);
        }

    }
}
