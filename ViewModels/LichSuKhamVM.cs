using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace QLPhongKham.ViewModels
{
    public class DichVuChiTietVM
    {
        public string TenDichVu { get; set; }
        public string MoTa { get; set; }
        public string KetQua { get; set; }
        public string HinhAnh { get; set; }
    }

    public class ThuocChiTietVM
    {
        public string TenThuoc { get; set; }
        public string DVT { get; set; }
        public int Sang { get; set; }
        public int Trua { get; set; }
        public int Toi { get; set; }
        public int Tong { get; set; }
    }

    public class LichSuKhamVM
    {
        public string MaPK { get; set; }
        public DateTime? NgayKham { get; set; }
        public string TenBacSi { get; set; }
        public string ChanDoan { get; set; }
        public string KetLuan { get; set; }

        public List<DichVuChiTietVM> DichVu { get; set; }
        public List<ThuocChiTietVM> ToaThuoc { get; set; }
    }
}
