using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using FlyBooking_DoAn.Models;

namespace FlyBooking_DoAn.Controllers
{
    public class NotificationController : Controller
    {
        private banvemaybayEntities4 db = new banvemaybayEntities4();

        [ChildActionOnly]
        public ActionResult UserNotifications()
        {
            // Nếu chưa đăng nhập thì trả về danh sách rỗng
            if (Session["TenDangNhap"] == null)
            {
                return PartialView("_UserNotifications", new List<ThanhToan>());
            }

            string username = Session["TenDangNhap"].ToString();

            // Tìm người dùng theo TenDangNhap
            var user = db.NguoiDungs.FirstOrDefault(u => u.TenDangNhap == username);
            if (user == null)
            {
                return PartialView("_UserNotifications", new List<ThanhToan>());
            }

            // MaND là string
            string maNd = user.MaND;

            // Lấy các thanh toán thuộc các đơn đặt vé của user này
            var thanhToans = (from tt in db.ThanhToans
                              join ddv in db.DonDatVes on tt.MaDon equals ddv.MaDon
                              where ddv.MaND == maNd
                              orderby tt.NgayThanhToan descending
                              select tt)
                             .Take(20)
                             .ToList();

            // Trả thẳng List<ThanhToan> cho view
            return PartialView("_UserNotifications", thanhToans);
        }
    }
}
