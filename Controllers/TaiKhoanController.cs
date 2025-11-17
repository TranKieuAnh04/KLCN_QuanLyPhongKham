using QLPhongKham.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;

namespace QLPhongKham.Controllers
{
    public class TaiKhoanController : Controller
    {
        //
        // GET: /TaiKhoan/
        DA_QL_PHONGKHAM_FULLEntities db = new DA_QL_PHONGKHAM_FULLEntities();

        public ActionResult Index()
        {
            return View();
        }

        // GET: Form đăng ký
        [HttpGet]
        public ActionResult DangKy()
        {
            return View();
        }

        // POST: Nhận dữ liệu đăng ký
        [HttpPost]
        public ActionResult DangKy(string TENBN, DateTime NGAYSINH, string CCCD, string GIOITINH, string DIACHI, string SDT, string EMAIL, string THEBHYT)
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string maBN = "BN" + DateTime.Now.Ticks.ToString().Substring(10); // sinh mã BN tự động
                    string sql = @"INSERT INTO BENHNHAN (MABN, TENBN, NGAYSINH, CCCD, GIOITINH, DIACHI, SDT, EMAIL, THEBHYT)
                                   VALUES (@MABN, @TENBN, @NGAYSINH, @CCCD, @GIOITINH, @DIACHI, @SDT, @EMAIL, @THEBHYT)";
                    SqlCommand cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@MABN", maBN);
                    cmd.Parameters.AddWithValue("@TENBN", TENBN);
                    cmd.Parameters.AddWithValue("@NGAYSINH", NGAYSINH);
                    cmd.Parameters.AddWithValue("@CCCD", CCCD);
                    cmd.Parameters.AddWithValue("@GIOITINH", GIOITINH);
                    cmd.Parameters.AddWithValue("@DIACHI", DIACHI);
                    cmd.Parameters.AddWithValue("@SDT", SDT);
                    cmd.Parameters.AddWithValue("@EMAIL", EMAIL);
                    cmd.Parameters.AddWithValue("@THEBHYT", (object)THEBHYT ?? DBNull.Value);

                    cmd.ExecuteNonQuery();
                    conn.Close();
                }

                ViewBag.Message = "Đăng ký thành công!";
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Message = "Lỗi: " + ex.Message;
                return View();
            }
        }



        // --- XỬ LÝ ĐĂNG NHẬP ---
        [HttpGet]
        public ActionResult DangNhap()
        {
            return View();
        }

        [HttpPost]
        public ActionResult DangNhap(string email, string password)
        {
            // Tìm tài khoản trong DB
            var user = db.TAIKHOAN.FirstOrDefault(t => t.TENDN == email && t.MATKHAU == password);

            if (user != null)
            {
                // Lưu thông tin tài khoản vào Session
                Session["TaiKhoan"] = user.TENDN;
                Session["MaQuyen"] = user.MAQUYEN;

                // Điều hướng về trang chủ
                return RedirectToAction("TrangChu");
            }
            else
            {
                ViewBag.ErrorMessage = "Tên đăng nhập hoặc mật khẩu không chính xác!";
                return View("Index");
            }
        }

        // --- ĐĂNG XUẤT ---
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Index");
        }

        // --- XỬ LÝ ĐĂNG NHẬP GOOGLE ---
        // Callback từ Google OAuth
        [HttpPost]
        [AllowAnonymous] // Cho phép truy cập không cần đăng nhập
        public ActionResult GoogleLoginCallback(string googleId, string email, string fullName, string avatarLink)
        {
            try
            {
                // Validate input
                if (string.IsNullOrEmpty(email))
                {
                    return Json(new { success = false, message = "Email không được để trống." });
                }

                if (string.IsNullOrEmpty(googleId))
                {
                    return Json(new { success = false, message = "Google ID không hợp lệ." });
                }

                // Kiểm tra xem user đã tồn tại chưa
                var existingUser = db.TAIKHOAN_BENHNHAN.FirstOrDefault(t => t.EMAIL == email);

                if (existingUser != null)
                {
                    // User đã tồn tại - cập nhật thông tin nếu cần
                    if (string.IsNullOrEmpty(existingUser.GOOGLE_ID))
                    {
                        existingUser.GOOGLE_ID = googleId;
                    }
                    if (string.IsNullOrEmpty(existingUser.HOTEN))
                    {
                        existingUser.HOTEN = fullName;
                    }
                    if (string.IsNullOrEmpty(existingUser.HINHANH))
                    {
                        existingUser.HINHANH = avatarLink;
                    }
                    db.SaveChanges();

                    // Lưu thông tin vào Session
                    Session["GoogleUser"] = existingUser.EMAIL;
                    Session["GoogleId"] = existingUser.GOOGLE_ID;
                    Session["MABN"] = existingUser.MABN; // Có thể NULL
                    Session["HoTen"] = existingUser.HOTEN;
                    Session["HINHANH"] = existingUser.HINHANH;

                    return Json(new { success = true, hasMABN = !string.IsNullOrEmpty(existingUser.MABN), message = "Đăng nhập thành công!" });
                }
                else
                {
                    // User mới - chỉ tạo TAIKHOAN_BENHNHAN với MABN = NULL
                    var newUser = new TAIKHOAN_BENHNHAN
                    {
                        GOOGLE_ID = googleId,
                        EMAIL = email,
                        HOTEN = fullName,
                        HINHANH = avatarLink,
                        MABN = null // ⭐ QUAN TRỌNG: MABN = NULL khi mới đăng nhập
                    };

                    db.TAIKHOAN_BENHNHAN.Add(newUser);
                    db.SaveChanges();

                    // Lưu thông tin vào Session
                    Session["GoogleUser"] = email;
                    Session["GoogleId"] = googleId;
                    Session["MABN"] = null; // Chưa có MABN
                    Session["HoTen"] = fullName;
                    Session["HINHANH"] = avatarLink;

                    return Json(new { success = true, hasMABN = false, message = "Đăng nhập thành công! Vui lòng bổ sung thông tin khi đặt lịch." });
                }
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
            {
                var errorMessages = dbEx.EntityValidationErrors
                    .SelectMany(x => x.ValidationErrors)
                    .Select(x => x.ErrorMessage);
                var fullErrorMessage = string.Join("; ", errorMessages);
                return Json(new { success = false, message = "Lỗi validation: " + fullErrorMessage });
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                // Lỗi SQL Server
                System.Diagnostics.Debug.WriteLine("SQL Error: " + sqlEx.Message);
                System.Diagnostics.Debug.WriteLine("SQL Number: " + sqlEx.Number);
                
                string errorMsg = "Lỗi kết nối database. ";
                if (sqlEx.Number == -1 || sqlEx.Number == 2)
                {
                    errorMsg += "Không thể kết nối đến server. Vui lòng kiểm tra SQL Server có đang chạy không.";
                }
                else
                {
                    errorMsg += sqlEx.Message;
                }
                
                return Json(new { success = false, message = errorMsg });
            }
            catch (Exception ex)
            {
                // Log lỗi chi tiết
                System.Diagnostics.Debug.WriteLine("Google Login Error: " + ex.Message);
                System.Diagnostics.Debug.WriteLine("Stack Trace: " + ex.StackTrace);
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine("Inner Exception: " + ex.InnerException.Message);
                    System.Diagnostics.Debug.WriteLine("Inner Stack Trace: " + ex.InnerException.StackTrace);
                }
                
                // Trả về message ngắn gọn hơn cho user
                string userMessage = "Lỗi hệ thống: " + ex.Message;
                if (ex.InnerException != null)
                {
                    userMessage += " (" + ex.InnerException.Message + ")";
                }
                
                return Json(new { success = false, message = userMessage });
            }
        }

        // GET: Kiểm tra trạng thái đăng nhập
        [HttpGet]
        public JsonResult CheckLoginStatus()
        {
            var email = Session["GoogleUser"] as string;
            var mabn = Session["MABN"] as string;

            if (string.IsNullOrEmpty(email))
            {
                return Json(new { isLoggedIn = false }, JsonRequestBehavior.AllowGet);
            }

            // Lấy thông tin từ DB để đảm bảo chính xác
            var user = db.TAIKHOAN_BENHNHAN.FirstOrDefault(t => t.EMAIL == email);
            if (user != null)
            {
                return Json(new 
                { 
                    isLoggedIn = true, 
                    email = email,
                    hasMABN = !string.IsNullOrEmpty(user.MABN),
                    mabn = user.MABN,
                    hoTen = user.HOTEN
                }, JsonRequestBehavior.AllowGet);
            }

            return Json(new { isLoggedIn = false }, JsonRequestBehavior.AllowGet);
        }

        // Đăng xuất Google user
        public ActionResult GoogleLogout()
        {
            Session.Remove("GoogleUser");
            Session.Remove("GoogleId");
            Session.Remove("MABN");
            Session.Remove("HoTen");
            Session.Remove("HINHANH");
            return RedirectToAction("TrangChu", "Home");
        }

        // Test database connection
        public ActionResult TestDB()
        {
            try
            {
                var count = db.TAIKHOAN_BENHNHAN.Count();
                return Content("Database OK! TAIKHOAN_BENHNHAN count: " + count);
            }
            catch (Exception ex)
            {
                return Content("Database Error: " + ex.Message + "\n\n" + ex.StackTrace);
            }
        }

        // Test endpoint để kiểm tra server có nhận được request không
        [HttpGet]
        [AllowAnonymous]
        public ActionResult TestConnection()
        {
            return Json(new { success = true, message = "Server is running!", timestamp = DateTime.Now }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult TestPost()
        {
            return Json(new { success = true, message = "POST request received!", timestamp = DateTime.Now });
        }

        // ⭐ THÔNG TIN CÁ NHÂN - GET
        [HttpGet]
        public ActionResult ThongTinCaNhan()
        {
            // Kiểm tra đăng nhập
            var email = Session["GoogleUser"] as string;
            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Bạn cần đăng nhập để xem thông tin cá nhân.";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/TaiKhoan/ThongTinCaNhan" });
            }

            // Lấy thông tin user từ TAIKHOAN_BENHNHAN
            var user = db.TAIKHOAN_BENHNHAN.FirstOrDefault(t => t.EMAIL == email);
            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản. Vui lòng đăng nhập lại.";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            // Lấy thông tin bệnh nhân nếu có MABN
            BENHNHAN benhNhan = null;
            if (!string.IsNullOrEmpty(user.MABN))
            {
                benhNhan = db.BENHNHAN.FirstOrDefault(b => b.MABN == user.MABN);
            }

            ViewBag.User = user;
            ViewBag.BenhNhan = benhNhan;
            ViewBag.HasMABN = benhNhan != null;

            return View();
        }

        // ⭐ THÔNG TIN CÁ NHÂN - POST (Cập nhật)
        [HttpPost]
        public ActionResult ThongTinCaNhan(string tenbn, string gioitinh, DateTime? ngaysinh,
            string cccd, string diachi, string thebhyt, string sdt, string email)
        {
            try
            {
                // Kiểm tra đăng nhập
                var sessionEmail = Session["GoogleUser"] as string;
                if (string.IsNullOrEmpty(sessionEmail))
                {
                    TempData["Error"] = "Bạn cần đăng nhập để cập nhật thông tin.";
                    return RedirectToAction("DangNhap", "TaiKhoan");
                }

                // Lấy thông tin user từ TAIKHOAN_BENHNHAN
                var user = db.TAIKHOAN_BENHNHAN.FirstOrDefault(t => t.EMAIL == sessionEmail);
                if (user == null)
                {
                    TempData["Error"] = "Không tìm thấy tài khoản.";
                    return RedirectToAction("DangNhap", "TaiKhoan");
                }

                // Kiểm tra MABN
                if (string.IsNullOrEmpty(user.MABN))
                {
                    // Chưa có MABN → Tạo mới BENHNHAN
                    int count = db.BENHNHAN.Count();
                    string maBN = "BN" + (count + 1).ToString("D3");

                    var newBenhNhan = new BENHNHAN
                    {
                        MABN = maBN,
                        TENBN = tenbn,
                        GIOITINH = gioitinh,
                        NGAYSINH = ngaysinh,
                        CCCD = cccd,
                        DIACHI = diachi,
                        THEBHYT = thebhyt,
                        SDT = sdt,
                        EMAIL = email ?? sessionEmail
                    };

                    db.BENHNHAN.Add(newBenhNhan);
                    
                    // Gán MABN vào TAIKHOAN_BENHNHAN
                    user.MABN = maBN;
                }
                else
                {
                    // Đã có MABN → Cập nhật thông tin BENHNHAN
                    var benhNhan = db.BENHNHAN.FirstOrDefault(b => b.MABN == user.MABN);
                    if (benhNhan != null)
                    {
                        benhNhan.TENBN = tenbn;
                        benhNhan.GIOITINH = gioitinh;
                        benhNhan.NGAYSINH = ngaysinh;
                        benhNhan.CCCD = cccd;
                        benhNhan.DIACHI = diachi;
                        benhNhan.THEBHYT = thebhyt;
                        benhNhan.SDT = sdt;
                        benhNhan.EMAIL = email ?? sessionEmail;
                    }
                }

                db.SaveChanges();

                TempData["Success"] = "Cập nhật thông tin cá nhân thành công!";
                return RedirectToAction("ThongTinCaNhan");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi cập nhật thông tin: " + ex.Message;
                return RedirectToAction("ThongTinCaNhan");
            }
        }
    }
}

