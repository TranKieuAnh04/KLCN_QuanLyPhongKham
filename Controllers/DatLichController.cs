using QLPhongKham.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace QLPhongKham.Controllers
{
    public class DatLichController : Controller
    {
        //
        // GET: /DatLich/
        DA_QL_PHONGKHAM_FULLEntities db = new DA_QL_PHONGKHAM_FULLEntities();
        public ActionResult Index()
        {
            return View();
        }
        [HttpPost]
        public ActionResult LuuDatLich(FormCollection form)
        {
            string madonvi = form["madonvi"];
            string mabs = form["mabs"];
            string ngay = form["ngay"];
            string gio = form["gio"];
            string tenbn = form["tenbn"];
            string gioitinh = form["gioitinh"];
            DateTime ngaysinh = DateTime.Parse(form["ngaysinh"]);
            string cccd = form["cccd"];
            string diachi = form["diachi"];
            string thebhyt = form["thebhyt"];
            string sdt = form["sdt"];
            string email = form["email"];
            string trieuchung = form["trieuchung"];

            try
            {
                // Không cần 'using', dùng luôn db đã khai báo
                DateTime ngayGioKham = DateTime.Parse($"{ngay} {gio}");

                // Kiểm tra số phiếu hẹn trong khung giờ đó
                int count = db.PHIEUHENLICHKHAM
                    .Count(p => p.MABS == mabs && p.NGAYGIOKHAM == ngayGioKham);

                if (count >= 3)
                {
                    TempData["Error"] = $"Khung giờ {gio} ngày {ngay} của bác sĩ đã đủ 3 phiếu hẹn!";
                    return RedirectToAction("Index"); // sửa tên view phù hợp
                }

                // Nếu chưa đủ 3 phiếu thì tạo phiếu hẹn
                var phieuHen = new PHIEUHENLICHKHAM
                {
                    MADK = "DK" + DateTime.Now.Ticks,
                    MABN = Guid.NewGuid().ToString(), // hoặc lấy MABN từ form
                    MABS = mabs,
                    MADONVI = madonvi,
                    NGAYGIOKHAM = ngayGioKham,
                    TRIEUCHUNG = trieuchung,
                    TRANGTHAI = "Chưa tiếp nhận"
                };

                db.PHIEUHENLICHKHAM.Add(phieuHen);
                db.SaveChanges();

                TempData["Success"] = "Đặt lịch thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
            }

            return RedirectToAction("Index");
        }


    }
}
