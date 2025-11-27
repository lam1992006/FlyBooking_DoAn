using System;

namespace FlyBooking_DoAn.Models
{
    public class DonGanNhatVM
    {
        public string MaDon { get; set; }
        public string TenKhach { get; set; }
        public string MaChuyenBay { get; set; }
        public int SoLuongVe { get; set; }
        public decimal TongTien { get; set; }
        public DateTime NgayDat { get; set; }
        public string TrangThai { get; set; }
    }
}
