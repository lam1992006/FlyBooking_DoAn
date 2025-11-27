using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace FlyBooking_DoAn.Models
{
    // Class dùng cho Danh sách đơn hàng
    public class OrderVM
    {
        public string MaDon { get; set; }
        public string TenKhachHang { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; }
        public int SoLuongVe { get; set; }
    }

    // Class dùng cho Chi tiết đơn hàng (OrderDetail)
    public class OrderDetailVM
    {
        public OrderVM ThongTinDon { get; set; }
        public List<TicketDetailVM> DanhSachVe { get; set; }
    }

    // Class dùng cho thông tin từng Vé trong đơn
    public class TicketDetailVM
    {
        public string MaVe { get; set; }
        public string MaChuyenBay { get; set; }
        public string TenSanBayDi { get; set; }
        public string TenSanBayDen { get; set; }
        public string MaGhe { get; set; }
        public decimal GiaVe { get; set; }
    }
}