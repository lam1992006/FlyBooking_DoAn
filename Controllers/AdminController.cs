using FlyBooking_DoAn.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;


namespace FlyBooking_DoAn.Controllers
{
    public class AdminController : Controller
    {
        banvemaybayEntities4 db = new banvemaybayEntities4();

       
        public ActionResult Dashboard()
        {
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            return View();
        }

        // THỐNG KÊ NHANH
        public PartialViewResult ThongKeNhanh()
        {
            var model = new ThongKeVM();
            DateTime today = DateTime.Today;

            model.TongNguoiDung = db.NguoiDungs.Count();
            model.TongChuyenBay = db.ChuyenBays.Count();
            model.VeHomNay = db.VeMayBays
                .Count(v => DbFunctions.TruncateTime(v.DonDatVe.NgayDat) == today);

            model.DoanhThuHomNay = db.ThanhToans
                .Where(t => DbFunctions.TruncateTime(t.NgayThanhToan) == today
                         && t.TrangThai == "Thành Công")
                .Sum(t => (decimal?)t.SoTien) ?? 0;

            return PartialView("_ThongKeNhanh", model);
        }

        // LOAD ĐƠN GẦN NHẤT
        public ActionResult LoadDonGanNhat()
        {
            var don = db.DonDatVes
                .OrderByDescending(d => d.NgayDat)
                .Take(5)
                .Select(d => new DonGanNhatVM
                {
                    MaDon = d.MaDon.ToString(),
                    TenKhach = d.NguoiDung.HoTen,
                    MaChuyenBay = db.VeMayBays
                        .Where(v => v.MaDon == d.MaDon)
                        .Select(v => v.MaChuyenBay)
                        .FirstOrDefault(),
                    SoLuongVe = db.VeMayBays
                        .Count(v => v.MaDon == d.MaDon),
                    TongTien = d.TongTien ?? 0,
                    NgayDat = d.NgayDat ?? DateTime.Now,
                    TrangThai = d.TrangThai
                })
                .ToList();


            return PartialView("_DonGanNhat", don);
        }

        // LOAD THÔNG BÁO
        public ActionResult LoadThongBaoMoi()
        {
            List<ThongBaoVM> list = new List<ThongBaoVM>();             //Tạo list chèn attribute nhiều bảng vào

            var userMoi = db.NguoiDungs
                .OrderByDescending(u => u.MaND)
                .Take(5)
                .ToList();


            foreach (var u in userMoi)
            {
                list.Add(new ThongBaoVM
                {
                    NoiDung = $"User mới đăng ký: {u.HoTen}",
                    ThoiGian = DateTime.Now
                });

            }

            //var thanhToanMoi = db.ThanhToans
            //    .Where(t => t.TrangThai == "Đã thanh toán")
            //    .OrderByDescending(t => t.NgayThanhToan)
            //    .Take(5)
            //    .ToList();

            //foreach (var t in thanhToanMoi)
            //{
            //    list.Add(new ThongBaoVM
            //    {
            //        NoiDung = $"Đơn {t.MaDon} đã thanh toán ({t.SoTien:N0} đ)",
            //        ThoiGian = t.NgayThanhToan ?? DateTime.Now
            //    });
            //}

            //var donMoi = db.DonDatVes
            //    .OrderByDescending(d => d.NgayDat)
            //    .Take(5)
            //    .ToList();

            //foreach (var d in donMoi)
            //{
            //    list.Add(new ThongBaoVM
            //    {
            //        NoiDung = $"Đơn {d.MaDon} mới đặt bởi {d.NguoiDung.HoTen}",
            //        ThoiGian = d.NgayDat ?? DateTime.Now
            //    });
            //}

            list = list.OrderByDescending(x => x.ThoiGian).Take(5).ToList();

            return PartialView("_ThongBaoMoi", list);
        }
        
        

        // DANH SÁCH CHUYẾN BAY
        public ActionResult FlightList()
        {
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            var flights = db.ChuyenBays
                .Include("HangHangKhong")
                .Include("SanBay")
                .Include("SanBay1")
                .OrderByDescending(cb => cb.MaChuyenBay)
                .Take(20)
                .ToList();

            return View(flights);
        }

        // GET: Tạo chuyến bay
        public ActionResult CreateFlight()
        {
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            ViewBag.HangList = new SelectList(db.HangHangKhongs, "MaHang", "TenHang");
            ViewBag.SanBayList = new SelectList(db.SanBays, "MaSanBay", "TenSanBay");

            return View();
        }

        // TẠO 100 GHẾ CHO CHUYẾN BAY MỚI
        private void TaoGheChoChuyenBay(string maChuyenBay)
        {
            var gheList = new List<GheMayBay>();                           //Tạo list lưu ds 

            for (int i = 1; i <= 100; i++)
            {
                string soGhe = i.ToString("D3"); // 001, 002, ..., 100

                gheList.Add(new GheMayBay
                {
                    MaGhe = maChuyenBay.Trim() + "_" + soGhe,
                    MaChuyenBay = maChuyenBay.Trim(),
                    SoGhe = soGhe,
                    HangGhe = "Phổ thông",
                    TinhTrang = "Còn Trống"
                });
            }

            db.GheMayBays.AddRange(gheList);                            //AddRange: Thêm tất cả đối tượng vào DB trong 1 lần thực thi
            db.SaveChanges();
        }

        // POST: Tạo chuyến bay (CÓ SINH GHẾ)
        [HttpPost]
        public ActionResult CreateFlight(ChuyenBay model)
        {
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            if (string.IsNullOrWhiteSpace(model.MaHang))
                ModelState.AddModelError("MaHang", "Vui lòng chọn hãng hàng không.");                      //Modelstate là 1 phần của controllerbase dùng để lưu trữ 
                                                                                                           //và theo dõi trạng thái của các model khi người dùng gửi dữ liệu
            if (model.SanBayDi == model.SanBayDen)
                ModelState.AddModelError("SanBayDen", "Sân bay đi và đến không được trùng nhau.");

            TimeSpan flightDuration = model.GioDen - model.GioKhoiHanh;
            if (flightDuration.TotalMinutes <= 0)
                ModelState.AddModelError("GioDen", "Giờ đến phải sau giờ khởi hành.");

            if (!ModelState.IsValid)                                        //Nếu có lỗi lưu hiển thị để show lên
            {
                ViewBag.HangList = new SelectList(db.HangHangKhongs, "MaHang", "TenHang", model.MaHang);
                ViewBag.SanBayList = new SelectList(db.SanBays, "MaSanBay", "TenSanBay");
                return View(model);                                         //gửi dữ liệu từ controller tới view
            }
            
            model.MaChuyenBay = GenerateFlightCode(model.MaHang);
            model.ThoiGianBay = (int)flightDuration.TotalMinutes;

            db.ChuyenBays.Add(model);

            try
            {
                db.SaveChanges();

                //Auto tạo ghế
                TaoGheChoChuyenBay(model.MaChuyenBay);

                TempData["Message"] = "Chuyến bay đã được tạo thành công";
                return RedirectToAction("FlightList");
            }
            catch                                                                             //Tạo ex lưu lỗi ngoại lệ
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi khi lưu chuyến bay. Vui lòng thử lại sau hoặc liên admin để được xử lý.");
                return View(model);
            }
        }


        private string GenerateFlightCode(string airlineCode)
        {
            if (string.IsNullOrWhiteSpace(airlineCode))
                throw new Exception("Vui lòng chọn hãng máy bay.");

            airlineCode = airlineCode.Trim().ToUpper();

            var prefixMap = new Dictionary<string, string>
            {
                { "VJ",  "VJ" },
                { "VNA", "VN" },
                { "BBA", "BB" }
            };

            if (!prefixMap.ContainsKey(airlineCode))
                throw new Exception("Hãng không được hỗ trợ trong đây, vui lòng chọn hãng phù hợp.");

            string prefix = prefixMap[airlineCode];

            var existingCodes = db.ChuyenBays
                .Where(c => c.MaHang.Trim() == airlineCode)
                .Select(c => c.MaChuyenBay.Trim())
                .ToList();

            for (int i = 1; i <= 9999; i++) 
            {
                string code = prefix + i.ToString("D3");
                if (!existingCodes.Contains(code)) return code;




            }

            throw new Exception("Không còn mã trống.");
        }
        // GET: Sửa chuyến bay
        public ActionResult EditFlight(string id)
        {
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            if (string.IsNullOrWhiteSpace(id))  
            {
                TempData["Error"] = "Mã chuyến bay không hợp lệ.";
                return RedirectToAction("FlightList");
            }

            id = id.Trim();

            var cb = db.ChuyenBays
                       .FirstOrDefault(x => x.MaChuyenBay.Trim() == id);

            if (cb == null)
            {
                TempData["Error"] = "Không tìm thấy chuyến bay có mã: " + id;
                return RedirectToAction("FlightList");
            }

            ViewBag.HangList = new SelectList(db.HangHangKhongs, "MaHang", "TenHang", cb.MaHang);
            ViewBag.SanBayList = new SelectList(db.SanBays, "MaSanBay", "TenSanBay");

            return View(cb);
        }

        // POST: Sửa chuyến bay
        [HttpPost]
        public ActionResult EditFlight(ChuyenBay model)
        {
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            model.MaChuyenBay = model.MaChuyenBay?.Trim();

            if (model.SanBayDi == model.SanBayDen)
                ModelState.AddModelError("", "Sân bay đi và đến không được trùng nhau.");

            if (model.GioDen <= model.GioKhoiHanh)
                ModelState.AddModelError("", "Giờ đến phải sau giờ khởi hành.");


            if (!ModelState.IsValid)
            {
                ViewBag.HangList = new SelectList(db.HangHangKhongs, "MaHang", "TenHang", model.MaHang);
                ViewBag.SanBayList = new SelectList(db.SanBays, "MaSanBay", "TenSanBay");
                return View(model);
            }

            var cb = db.ChuyenBays
                       .FirstOrDefault(x => x.MaChuyenBay.Trim() == model.MaChuyenBay);                     //Query chuyến bay trong sql == model

            if (cb == null)
            {
                TempData["Error"] = "Không tìm thấy chuyến bay để cập nhật.";
                return RedirectToAction("FlightList");
            }

            cb.MaHang = model.MaHang;
            cb.SanBayDi = model.SanBayDi;
            cb.SanBayDen = model.SanBayDen;
            cb.GioKhoiHanh = model.GioKhoiHanh;
            cb.GioDen = model.GioDen;
            cb.GiaVeCoBan = model.GiaVeCoBan;
            cb.ThoiGianBay = (int)(cb.GioDen - cb.GioKhoiHanh).TotalMinutes;

            db.SaveChanges();
            TempData["Message"] = "Cập nhật chuyến bay thành công!";
            return RedirectToAction("FlightList");
        }

        // XÓA CHUYẾN BAY
        [HttpPost]
        public ActionResult DeleteFlight(string id)
        {
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            id = id?.Trim();

            bool hasSuccessTickets = db.VeMayBays.Any(v =>
                v.MaChuyenBay.Trim() == id &&
                v.TinhTrang == "Thành công"
            );

            if (hasSuccessTickets)
            {
                TempData["Error"] = "Không thể xóa chuyến bay vì đã có vé thanh toán thành công.";
                return RedirectToAction("FlightList");
            }

            var ves = db.VeMayBays.Where(v => v.MaChuyenBay.Trim() == id).ToList();
            if (ves.Any())
                db.VeMayBays.RemoveRange(ves);

            var seats = db.GheMayBays.Where(g => g.MaChuyenBay.Trim() == id).ToList();
            if (seats.Any())
                db.GheMayBays.RemoveRange(seats);

            var cb = db.ChuyenBays.FirstOrDefault(x => x.MaChuyenBay.Trim() == id);
            if (cb != null)
                db.ChuyenBays.Remove(cb);

            db.SaveChanges();
            TempData["Message"] = "Xóa chuyến bay thành công!";
            return RedirectToAction("FlightList");
        }




        [HttpGet]
        public ActionResult OrderList()
        {
            var orders = db.DonDatVes
                .Include(d => d.NguoiDung)
                .Where(d => d.TrangThai == "Đang xử lý")
                .OrderByDescending(d => d.NgayDat)
                .ToList()

                .Select(d => new OrderVM          //OrderManagementVM class
                {
                    MaDon = d.MaDon,
                    TenKhachHang = d.NguoiDung.HoTen,                          //Nguoidung la 1 object voi attr: hoten
                    NgayDat = d.NgayDat ?? DateTime.Now,
                    TongTien = d.TongTien ?? 0,
                    SoLuongVe = db.VeMayBays.Count(v => v.MaDon == d.MaDon)
                }).ToList();

            ViewBag.Title = "Quản lý Đơn đặt vé";
            return View(orders);
        }

        // CHI TIẾT ĐƠN HÀNG
        [HttpGet]
        public ActionResult OrderDetails(string id)
        {
            if (string.IsNullOrEmpty(id)) 
                return RedirectToAction("OrderList");

            var don = db.DonDatVes.Find(id);
            if (don == null)
            {
                TempData["Error"] = "Chuyến bay đang được cập nhật, vui lòng thử lại sau";
                return RedirectToAction("OrderList");
            }
            var listVe = db.VeMayBays.Where(v => v.MaDon == id).ToList();
            var model = new OrderDetailVM
            {
                ThongTinDon = new OrderVM                                                       //1 User có thể đặt được nhiều vé
                {
                    MaDon = don.MaDon,
                    TenKhachHang = don.NguoiDung.HoTen,
                    NgayDat = don.NgayDat ?? DateTime.Now,
                    TongTien = don.TongTien ?? 0,
                    TrangThai = don.TrangThai
                },
                DanhSachVe = listVe.Select(v => new TicketDetailVM
                {
                    MaVe = v.MaVe,
                    MaChuyenBay = v.MaChuyenBay,
                    TenSanBayDi = v.ChuyenBay.SanBay.TenSanBay,
                    TenSanBayDen = v.ChuyenBay.SanBay1.TenSanBay,
                    MaGhe = v.MaGhe,
                    GiaVe = v.GiaBan ?? 0
                }).ToList()
            };

            return View(model);
        }

        // DUYỆT ĐƠN
        public ActionResult ApproveOrder(string id)
        {
            var order = db.DonDatVes.Find(id);
            if (order == null || order.TrangThai == "Đã hủy")
            {
                TempData["Error"] = "Đơn hàng không tồn tại hoặc đã bị hủy.";
                return RedirectToAction("OrderList");
            }

            // Cập nhật trạng thái đơn
            order.TrangThai = "Thành công";

            // Cập nhật trạng thái THANH TOÁN
            var thanhToan = db.ThanhToans.FirstOrDefault(t => t.MaDon == id);
            if (thanhToan != null)
            {
                thanhToan.TrangThai = "Thành công";
                thanhToan.NgayThanhToan = DateTime.Now;
            }

            // Cập nhật ghế
            var veList = db.VeMayBays.Where(v => v.MaDon == id).ToList();
            foreach (var ve in veList)
            {
                var ghe = db.GheMayBays.Find(ve.MaGhe);
                if (ghe != null && ghe.TinhTrang == "Còn trống")
                {
                    ghe.TinhTrang = "Hết ghế";
                }
            }

            db.SaveChanges();

            TempData["Message"] = $"Đơn {id} đã được DUYỆT thành công.";
            return RedirectToAction("OrderList");
        }


        // HỦY ĐƠN
        [HttpPost]
        public ActionResult CancelOrder(string maDon)
        {
            var order = db.DonDatVes.Find(maDon);

            if (order != null && order.TrangThai != "Đã hủy")
            {
                order.TrangThai = "Đã hủy";

                var tickets = db.VeMayBays.Where(v => v.MaDon == maDon).ToList();

                foreach (var ticket in tickets)
                {
                    ticket.TinhTrang = "Đã hủy";

                    var seat = db.GheMayBays.Find(ticket.MaGhe);

                    if (seat != null)
                    {
                        seat.TinhTrang = "Còn trống";
                    }
                }

                db.SaveChanges();

                TempData["Message"] = $"Đơn {maDon} đã được hủy thành công! Các ghế đã được mở lại.";
            }
            else
            {
                TempData["Error"] = "Không tìm thấy đơn hàng hoặc đơn đã bị hủy.";
            }

            return RedirectToAction("OrderList");
        }

        
        // __________________QUẢN LÝ USER________________

        public ActionResult UserList()
        {
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            var users = db.NguoiDungs.ToList();
            return View(users);
        }

        // GET: Admin/EditUser/NDxxxx
        public ActionResult EditUser(string id)
        {
            if (string.IsNullOrEmpty(id))
                return View("Lỗi không tìm thấy id, vui lòng thử lại");

            var user = db.NguoiDungs.Find(id);
            if (user == null)
                return View("Lỗi không tìm thấy id, vui lòng thử lại");

            return View(user);
        }

        // POST: Admin/EditUser

        [HttpPost]
   
        public ActionResult EditUser(NguoiDung model)
        {
            // Validate: Ngày sinh không được lớn hơn hôm nay
            if (model.NgaySinh.HasValue && model.NgaySinh.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError("NgaySinh", "Ngày sinh không được lớn hơn ngày hôm nay.");
            }

            // Validate: Số điện thoại phải đúng 10 chữ số
            if (!string.IsNullOrWhiteSpace(model.SoDienThoai) &&
                !Regex.IsMatch(model.SoDienThoai, @"^\d{10}$"))                                                                  //Regex.IsMatch để kiểm tra chuỗi có hợp lệ với yêu cầu không?             
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại phải gồm đúng 10 chữ số.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            db.Entry(model).State = EntityState.Modified;                                   //Entry: lấy đối tượng trong db; state: xác định cách thức lưu trữ, cập nhật hoặc xóa đối tượng khi gọi SaveChanges()
            db.SaveChanges();                                                               //EntityState.Modified: update thông tin ở mvc, chưa sql

            TempData["EditUserSuccess"] = "Cập nhật người dùng thành công.";
            return RedirectToAction("UserList");
        }


    // GET: Admin/DeleteUser/NDxxxx
    public ActionResult DeleteUser(string id)
        {
            if (string.IsNullOrEmpty(id))
                return View("Error");

            var user = db.NguoiDungs
                         .Include(u => u.DonDatVes)
                         .FirstOrDefault(u => u.MaND == id);

            if (user == null)
                return View("Lỗi không tìm thấy người dùng, vui lòng thử lại sau");

            bool hasNonFailedOrders = user.DonDatVes.Any(d => d.TrangThai != "Thất bại");

            if (hasNonFailedOrders)
            {
                TempData["DeleteUserError"] = "Không thể xóa user này vì còn đơn đặt vé chưa thất bại.";
                return RedirectToAction("UserList");
            }

            return View(user);
        }

        // POST: Admin/DeleteUser/NDxxxx
        [HttpPost, ActionName("DeleteUser")]



        public ActionResult DeleteUserConfirmed(string id)
        {
            if (string.IsNullOrEmpty(id))
                return View("Error");

            var user = db.NguoiDungs
                         .Include(u => u.DonDatVes.Select(d => d.ThanhToans))
                         .FirstOrDefault(u => u.MaND == id);

            if (user == null)
                return View("Error");

            bool hasNonFailedOrders = user.DonDatVes.Any(d => d.TrangThai != "Thất bại");

            if (hasNonFailedOrders)
            {
                TempData["DeleteUserError"] = "Không thể xóa user này vì còn đơn đặt vé chưa thất bại.";
                return RedirectToAction("UserList");
            }

            foreach (var don in user.DonDatVes.ToList())
            {
                foreach (var tt in don.ThanhToans.ToList())
                {
                    db.ThanhToans.Remove(tt);
                }

                db.DonDatVes.Remove(don);
            }

            db.NguoiDungs.Remove(user);
            db.SaveChanges();

            TempData["DeleteUserSuccess"] = "Đã xóa user và các đơn đặt vé thất bại liên quan.";
            return RedirectToAction("UserList");
        }

        [HttpGet]
        public ActionResult Revenue()
        {
            // Chặn không cho user thường vào
            if (Session["IsAdmin"] == null || !(bool)Session["IsAdmin"])
                return RedirectToAction("Login", "Login");

            // Danh sách kết quả dùng cho View + Chart
            var resultList = new List<RevenueDetailVM>();

            var today = DateTime.Today;

            // Lấy từ ngày 1 của tháng hiện tại lùi lại 5 tháng
            // => tổng cộng 6 tháng (bao gồm tháng hiện tại)
            var startMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-5);

            // Lấy dữ liệu thực tế từ bảng ThanhToan
            var dbData = db.ThanhToans
                .Where(t =>
                    t.NgayThanhToan.HasValue &&
                    t.NgayThanhToan.Value >= startMonth &&
                    t.TrangThai == "Thành công") // CHỈ lấy các thanh toán Thành công
                .GroupBy(t => new
                {
                    Year = t.NgayThanhToan.Value.Year,
                    Month = t.NgayThanhToan.Value.Month
                })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Total = g.Sum(t => (decimal?)t.SoTien) ?? 0,
                    Count = g.Count()
                })
                .ToList();

            // Tạo đủ 6 tháng (kể cả tháng không có doanh thu)
            for (int i = 5; i >= 0; i--)
            {
                var date = today.AddMonths(-i);

                var existingData = dbData
                    .FirstOrDefault(x => x.Year == date.Year && x.Month == date.Month);

                decimal total = existingData?.Total ?? 0;
                int count = existingData?.Count ?? 0;

                resultList.Add(new RevenueDetailVM
                {
                    ThangNam = "Tháng " + date.ToString("MM/yyyy"),
                    TongDoanhThu = total,
                    TongSoDon = count,
                    DoanhThuTrungBinh = count > 0 ? total / count : 0
                });
            }

            ViewBag.Title = "Thống kê doanh thu";
            return View(resultList);
        }


        [HttpGet]
        public ActionResult LoadRevenueDetail()
        {
            var today = DateTime.Today;
            var startMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-5);

            // Lấy dữ liệu 6 tháng gần nhất từ ThanhToan với trạng thái "Thành công"
            var revenueData = db.ThanhToans
                .Where(t =>
                    t.NgayThanhToan.HasValue &&
                    t.NgayThanhToan.Value >= startMonth &&
                    t.TrangThai == "Thành công")
                .GroupBy(t => new
                {
                    Year = t.NgayThanhToan.Value.Year,
                    Month = t.NgayThanhToan.Value.Month
                })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Total = g.Sum(t => (decimal?)t.SoTien) ?? 0,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Year)
                .ThenByDescending(x => x.Month) // Tháng mới nhất lên đầu
                .ToList()
                .Select(x => new RevenueDetailVM
                {
                    ThangNam = $"Tháng {x.Month:D2}/{x.Year}",
                    TongDoanhThu = x.Total,
                    TongSoDon = x.Count,
                    DoanhThuTrungBinh = x.Count > 0 ? x.Total / x.Count : 0
                })
                .ToList();

            return PartialView("_RevenueDetailPartial", revenueData);
        }

    }
}
