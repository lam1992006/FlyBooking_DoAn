using FlyBooking_DoAn.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;

namespace FlyBooking_DoAn.Controllers
{
    public class BookingController : Controller
    {
        private banvemaybayEntities4 db = new banvemaybayEntities4();

        public ActionResult History()
        {
            var recentOrders = db.DonDatVes.OrderByDescending(d => d.NgayDat).Take(10).ToList();
            ViewBag.RecentOrders = recentOrders;
            var allOrders = db.DonDatVes.OrderByDescending(d => d.NgayDat).ToList();
            return View(allOrders);
        }

        public ActionResult CheckinGuide()
        {
            string lang = System.Threading.Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;
            if (lang == "en")
                return View("CheckinGuide_en");
            else
                return View("CheckinGuide_vn");
        }

        public ActionResult Search(string from, string to, DateTime date, bool? coTreEm)
        {
            var start = date.Date;
            var end = start.AddDays(1);

            if (start < DateTime.Now.Date)
            {
                TempData["NoFlight"] = "Không có chuyến bay phù hợp.";
                TempData["Flights"] = new List<ChuyenBay>();
            }
            else
            {
                var flights = db.ChuyenBays
                    .Where(cb => cb.SanBayDi == from
                              && cb.SanBayDen == to
                              && cb.GioKhoiHanh >= start
                              && cb.GioKhoiHanh < end)
                    .OrderBy(cb => cb.GioKhoiHanh)
                    .ToList();

                if (coTreEm == true)
                {
                    flights = flights.Where(f => !(f.GioKhoiHanh.Hour >= 22 || f.GioKhoiHanh.Hour < 5)).ToList();
                }

                if (flights.Count == 0)
                {
                    TempData["NoFlight"] = "Không có chuyến bay phù hợp.";
                }

                TempData["Flights"] = flights;
            }

            return RedirectToAction("SearchResult", new
            {
                from = from,
                to = to,
                date = date.ToString("yyyy-MM-dd"),
                coTreEm = coTreEm
            });
        }

        public ActionResult SearchResult(string from, string to, string date, bool? coTreEm)
        {
            var flights = TempData["Flights"] as List<ChuyenBay>;
            if (flights == null)
            {
                DateTime d;
                if (!DateTime.TryParse(date, out d))
                {
                    return RedirectToAction("Index", "Home");
                }

                var start = d.Date;
                var end = start.AddDays(1);

                if (start < DateTime.Now.Date)
                {
                    TempData["NoFlight"] = "Không có chuyến bay phù hợp.";
                    flights = new List<ChuyenBay>();
                }
                else
                {
                    flights = db.ChuyenBays
                        .Where(cb => cb.SanBayDi == from
                                  && cb.SanBayDen == to
                                  && cb.GioKhoiHanh >= start
                                  && cb.GioKhoiHanh < end)
                        .OrderBy(cb => cb.GioKhoiHanh)
                        .ToList();

                    if (coTreEm == true)
                    {
                        flights = flights
                            .Where(f => !(f.GioKhoiHanh.Hour >= 22 || f.GioKhoiHanh.Hour < 5))
                            .ToList();
                    }

                    if (flights.Count == 0)
                        TempData["NoFlight"] = "Không có chuyến bay phù hợp.";
                }
            }

            // Truy vấn tên sân bay từ bảng SanBays để hiển thị
            foreach (var item in flights)
            {
                var sanBayDi = db.SanBays.FirstOrDefault(s => s.MaSanBay == item.SanBayDi);
                var sanBayDen = db.SanBays.FirstOrDefault(s => s.MaSanBay == item.SanBayDen);

                if (sanBayDi != null) item.SanBay.TenSanBay = sanBayDi.TenSanBay;
                if (sanBayDen != null) item.SanBay1.TenSanBay = sanBayDen.TenSanBay;
            }

            switch (Request["sort"])
            {
                case "gia":
                    flights = flights.OrderBy(f => f.GiaVeCoBan).ToList();
                    break;
                case "gia_desc":
                    flights = flights.OrderByDescending(f => f.GiaVeCoBan).ToList();
                    break;
                case "khoihanh":
                    flights = flights.OrderBy(f => f.GioKhoiHanh).ToList();
                    break;
                case "tg":
                    flights = flights.OrderBy(f => f.ThoiGianBay).ToList();
                    break;
            }

            return View(flights);
        }


        public ActionResult Detail(string flightId)
        {
            if (!IsUserLogin())
            {
                TempData["Alert"] = "Hãy đăng nhập để sử dụng chức năng này";
                return RedirectToAction("Login", "Login");
            }

            var cb = db.ChuyenBays
                       .Include("HangHangKhong")
                       .Include("SanBay")
                       .Include("SanBay1")
                       .Include("GheMayBays")
                       .FirstOrDefault(x => x.MaChuyenBay == flightId);

            if (cb == null) return HttpNotFound();

            int gheTrong = cb.GheMayBays.Count(g =>
                string.IsNullOrEmpty(g.TinhTrang) ||
                g.TinhTrang.Trim().ToLower() == "còn trống"
            );
            ViewBag.GheTrong = gheTrong;

            return View(cb);
        }

        public ActionResult Confirm(string flightId, int count)
        {
            if (!IsUserLogin())
            {
                TempData["Alert"] = "Bạn chưa đăng nhập, vui lòng đăng nhập để đặt vé!";
                return RedirectToAction("Login", "Login");
            }

            var cb = db.ChuyenBays
                       .Include("GheMayBays")
                       .FirstOrDefault(x => x.MaChuyenBay == flightId);

            if (cb == null) return HttpNotFound();

            // Lấy danh sách ghế trống (coi null là còn trống luôn)
            var gheTrong = cb.GheMayBays
                .Where(g =>
                    string.IsNullOrEmpty(g.TinhTrang) ||
                    g.TinhTrang.Trim().ToLower() == "còn trống"
                )
                .Select(g => g.MaGhe)
                .Take(count)
                .ToList();

            if (gheTrong.Count < count)
            {
                TempData["Alert"] = "Không đủ số ghế trống!";
                return RedirectToAction("Detail", new { flightId = flightId });
            }

            ViewBag.GheChon = gheTrong;
            ViewBag.Count = count;
            ViewBag.GiaVe = cb.GiaVeCoBan ?? 0;

            return View(cb);
        }

        [HttpPost]
        public ActionResult XacNhanThanhToan(string flightId, List<string> gheChon)
        {
            if (!IsUserLogin())
            {
                TempData["Alert"] = "Hãy đăng nhập để đặt vé!";
                return RedirectToAction("Login", "Login");
            }

            var user = Session["User"] as NguoiDung;
            if (user == null) return HttpNotFound();

            var today = DateTime.Today; // sử dụng DbFunctions
            int sttDon = db.DonDatVes
                .Count(d => DbFunctions.TruncateTime(d.NgayDat) == today) + 1;
            string madon = today.ToString("yyyyMMdd") + sttDon.ToString("D3");

            var don = new DonDatVe
            {
                MaDon = madon,
                MaND = user.MaND,
                NgayDat = DateTime.Now,
                TongTien = 0,
                TrangThai = "Đang xử lý"
            };
            db.DonDatVes.Add(don);

            var cb = db.ChuyenBays.FirstOrDefault(x => x.MaChuyenBay == flightId);
            decimal giaBan = cb != null ? cb.GiaVeCoBan ?? 0 : 0;

            decimal tongTien = 0;
            for (int i = 0; i < gheChon.Count; i++)
            {
                string mave = madon + i.ToString("D2");

                var ve = new VeMayBay
                {
                    MaVe = mave,
                    MaChuyenBay = flightId,
                    MaGhe = gheChon[i],
                    GiaBan = giaBan,
                    TinhTrang = "Đang xử lý",
                    MaDon = madon
                };
                db.VeMayBays.Add(ve);
                tongTien += giaBan;
            }

            don.TongTien = tongTien;
            db.SaveChanges();

            int sttTT = db.ThanhToans
                .Count(t => DbFunctions.TruncateTime(t.NgayThanhToan) == today) + 1;
            string maTT = today.ToString("yyyyMMdd") + sttTT.ToString("D3");

            db.ThanhToans.Add(new ThanhToan
            {
                MaThanhToan = maTT,
                MaDon = madon,
                NgayThanhToan = DateTime.Now,
                SoTien = tongTien,
                TrangThai = "Chờ xác nhận"
            });

            db.SaveChanges();

            TempData["SuccessAlert"] = Resources.Messages.BookingSucces;
            return RedirectToAction("Index", "Home");
        }


        private bool IsUserLogin()
        {
            return Session["User"] != null && Session["User"] is NguoiDung;
        }

        // Hàm cập nhật trạng thái ghế sau khi đặt vé
        public void UpdateSeatStatus(List<string> gheChon)
        {
            foreach (var maGhe in gheChon)
            {
                var ghe = db.GheMayBays.FirstOrDefault(g => g.MaGhe == maGhe);
                if (ghe != null)
                {
                    ghe.TinhTrang = "Hết ghế";
                }
            }
            db.SaveChanges();
        }
    }
}
