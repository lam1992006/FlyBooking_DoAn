
using FlyBooking_DoAn.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace FlyBooking_DoAn.Controllers
{
    public class HomeController : Controller
    {
        banvemaybayEntities4 db = new banvemaybayEntities4();
        public ActionResult Index()
        {
            return View();
        }

           
        //public ActionResult ThongBao()
        //{
      
        //    if (Session["NguoiDung"] == null)
        //    {
        //        return RedirectToAction("Login", "Login");
        //    }

        //    var currentUser = Session["NguoiDung"] as NguoiDung;

        //           var listDonHang = db.DonDatVes
        //                        .Where(x => x.MaND == currentUser.MaND)
        //                        .OrderByDescending(x => x.NgayDat) // Sắp xếp ngày mới nhất lên đầu
        //                        .ToList();

        //    return View(listDonHang);
        //}
    }
}