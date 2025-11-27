using FlyBooking_DoAn.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;

namespace FlyBooking_DoAn.Controllers
{
    public class LoginController : Controller
    {
        banvemaybayEntities4 db = new banvemaybayEntities4();

        // ⭐ LOGIN (GET)
        [HttpGet]
        public ActionResult Login()
        {
            // Nếu đã đăng nhập → không cho vào trang Login nữa
            if (Session["MaND"] != null)
            {
                // Check quyền
                if (Session["IsAdmin"] != null && (bool)Session["IsAdmin"] == true)
                {
                    return RedirectToAction("Dashboard", "Admin");
                }
                else
                {
                    return RedirectToAction("Index", "Home");
                }
            }

            return View();
        }

        // ⭐ LOGIN (POST)
        [HttpPost]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = db.NguoiDungs
                         .FirstOrDefault(u => u.TenDangNhap == model.TenDangNhap
                                           && u.MatKhau == model.MatKhau);

            if (user != null)
            {
                // Lưu session
                Session["MaND"] = user.MaND;
                Session["TenDangNhap"] = user.TenDangNhap;
                Session["IsAdmin"] = user.IsAdmin;
                Session["User"] = user;

                // Điều hướng theo quyền
                if (user.IsAdmin == true)
                    return RedirectToAction("Dashboard", "Admin");
                else
                    return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", Resources.Messages.Login_ErrorAccPass);
            return View(model);
        }

        // ⭐ LOGOUT
        
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login", "Login");
        }

        // ⭐ REGISTER (GET)
        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        // ⭐ REGISTER (POST)
        [HttpPost]
        public ActionResult Register(RegisterViewModel model)
        {
            // 1. Validate theo DataAnnotations trước
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 2. Validate thêm bằng code

            // Ngày sinh không được lớn hơn hôm nay
            if (model.NgaySinh.HasValue && model.NgaySinh.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError("NgaySinh", Resources.Messages.DobError);
            }

            // Số điện thoại phải gồm đúng 10 chữ số (nếu có nhập)
            if (!string.IsNullOrWhiteSpace(model.SoDienThoai) &&
                !Regex.IsMatch(model.SoDienThoai, @"^\d{10}$"))
            {
                ModelState.AddModelError("SoDienThoai", Resources.Messages.Register_Phone10Digits);
            }

            // Địa chỉ bắt buộc chọn
            if (string.IsNullOrWhiteSpace(model.DiaChi))
            {
                ModelState.AddModelError("DiaChi", Resources.Messages.Register_AddressRequired);
            }

            // Giới tính bắt buộc chọn
            if (string.IsNullOrWhiteSpace(model.GioiTinh))
            {
                ModelState.AddModelError("GioiTinh", Resources.Messages.Register_GenderRequired);
            }

            // Nếu sau các bước trên ModelState có lỗi → trả lại view
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 3. Kiểm tra trùng tên đăng nhập
            if (db.NguoiDungs.Any(u => u.TenDangNhap == model.TenDangNhap))
            {
                ModelState.AddModelError("TenDangNhap", Resources.Messages.Register_UsernameExists);
                return View(model);
            }

            // 4. Kiểm tra trùng email
            if (db.NguoiDungs.Any(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", Resources.Messages.Register_EmailExists);
                return View(model);
            }

            // 5. Tạo user mới
            var newUser = new NguoiDung
            {
                MaND = GenerateNewUserId(),
                HoTen = model.HoTen,
                Email = model.Email,
                TenDangNhap = model.TenDangNhap,
                MatKhau = model.MatKhau,
                GioiTinh = model.GioiTinh,
                NgaySinh = model.NgaySinh,           // cho phép null nếu viewmodel cho phép
                SoDienThoai = model.SoDienThoai,
                DiaChi = model.DiaChi,
                IsAdmin = false                      // user đăng ký từ form luôn là user thường
            };

            db.NguoiDungs.Add(newUser);
            db.SaveChanges();

            TempData["SuccessMessage"] = Resources.Messages.Register_SuccessMessage;
            return RedirectToAction("Login");
        }

        // ⭐ HÀM TẠO MÃ USER
        private string GenerateNewUserId()
        {
            var lastUser = db.NguoiDungs.OrderByDescending(u => u.MaND).FirstOrDefault();
            int nextNumber = 1;

            if (lastUser != null && !string.IsNullOrEmpty(lastUser.MaND) && lastUser.MaND.Length > 2)
            {
                string lastId = lastUser.MaND.Substring(2);
                if (int.TryParse(lastId, out int number))
                {
                    nextNumber = number + 1;
                }
            }

            return "ND" + nextNumber.ToString("D4");
        }

        // ⭐ VIEW INFO
       
        [HttpGet]
        public ActionResult ViewInfo()
        {
            if (Session["MaND"] == null)
            {
                return RedirectToAction("Login", "Login");
            }

            string maND = Session["MaND"].ToString();
            var user = db.NguoiDungs.FirstOrDefault(u => u.MaND == maND);

            if (user == null)
            {
                Session.Clear();
                return RedirectToAction("Login", "Login");
            }

            var model = new ProfileViewModel
            {
                MaND = user.MaND,
                HoTen = user.HoTen,
                TenDangNhap = user.TenDangNhap,
                GioiTinh = user.GioiTinh,
                NgaySinh = user.NgaySinh,
                Email = user.Email,
                SoDienThoai = user.SoDienThoai,
                DiaChi = user.DiaChi
            };

            return View(model);
        }

        // EDIT INFO
        [HttpGet]
        public ActionResult EditInfo()
        {
            if (Session["MaND"] == null)
            {
                return RedirectToAction("Login", "Login");
            }

            string maND = Session["MaND"].ToString();
            var user = db.NguoiDungs.FirstOrDefault(u => u.MaND == maND);

            if (user == null)
            {
                Session.Clear();
                return RedirectToAction("Login", "Login");
            }

            var model = new ProfileViewModel
            {
                MaND = user.MaND,
                HoTen = user.HoTen,
                TenDangNhap = user.TenDangNhap,
                GioiTinh = user.GioiTinh,
                NgaySinh = user.NgaySinh,
                Email = user.Email,
                SoDienThoai = user.SoDienThoai,
                DiaChi = user.DiaChi
            };

            return View(model);
        }

        // EDIT INFO (POST)
      
        [HttpPost]
        public ActionResult EditInfo(ProfileViewModel model)
        {
            if (Session["MaND"] == null)
            {
                return RedirectToAction("Login", "Login");
            }

            string maND = Session["MaND"].ToString();
            var user = db.NguoiDungs.Find(maND);

            if (user == null)
            {
                Session.Clear();
                return RedirectToAction("Login", "Login");
            }

            // Ngày sinh không được lớn hơn hôm nay
            if (model.NgaySinh.HasValue && model.NgaySinh.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError("NgaySinh", Resources.Messages.DobError);
            }

            // Số điện thoại phải đúng 10 số
            if (!string.IsNullOrWhiteSpace(model.SoDienThoai) &&
                !System.Text.RegularExpressions.Regex.IsMatch(model.SoDienThoai, @"^\d{10}$"))
            {
                ModelState.AddModelError("SoDienThoai", Resources.Messages.Profile_Phone10Digits);
            }

            // Giới tính bắt buộc
            if (string.IsNullOrWhiteSpace(model.GioiTinh))
            {
                ModelState.AddModelError("GioiTinh", Resources.Messages.Profile_GenderRequired);
            }

            // Địa chỉ ( bắt buộc)
            if (string.IsNullOrWhiteSpace(model.DiaChi))
            {
                ModelState.AddModelError("DiaChi", Resources.Messages.Profile_AddressRequired);
            }

            // Kiểm tra trùng email người khác
            bool emailExists = db.NguoiDungs.Any(u => u.Email == model.Email && u.MaND != maND);
            if (emailExists)
            {
                ModelState.AddModelError("Email", Resources.Messages.Profile_EmailExists);
            }


            var unvalidated = Request.Unvalidated;

            string currentPass = unvalidated["MatKhauHienTai"];
            string newPass = unvalidated["MatKhauMoi"];
            string confirmNew = unvalidated["XacNhanMatKhauMoi"];


            bool wantChangePassword =
                !string.IsNullOrWhiteSpace(currentPass) ||
                !string.IsNullOrWhiteSpace(newPass) ||
                !string.IsNullOrWhiteSpace(confirmNew);

            if (wantChangePassword)
            {
                // Phải nhập đủ 3 ô
                if (string.IsNullOrWhiteSpace(currentPass))
                {
                    ModelState.AddModelError("", Resources.Messages.Profile_CurrentPasswordRequired);
                }
                else if (currentPass != user.MatKhau)
                {
                    ModelState.AddModelError("", Resources.Messages.Profile_CurrentPasswordWrong);
                }

                if (string.IsNullOrWhiteSpace(newPass))
                {
                    ModelState.AddModelError("", Resources.Messages.Profile_NewPasswordRequired);
                }
                else if (newPass.Length < 6)
                {
                    ModelState.AddModelError("", Resources.Messages.Profile_NewPasswordMinLength);
                }

                if (newPass != confirmNew)
                {
                    ModelState.AddModelError("", Resources.Messages.Profile_NewPasswordConfirmNotMatch);
                }
            }

            // Nếu có lỗi → quay lại view, hiển thị thông báo
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            //  CẬP NHẬT THÔNG TIN CƠ BẢN
            user.HoTen = model.HoTen;
            user.GioiTinh = model.GioiTinh;
            user.NgaySinh = model.NgaySinh;
            user.Email = model.Email;
            user.SoDienThoai = model.SoDienThoai;
            user.DiaChi = model.DiaChi;

            // Đổi mật khẩu nếu user thực sự yêu cầu và pass qua validate
            if (wantChangePassword)
            {
                user.MatKhau = newPass;
            }

            db.Entry(user).State = EntityState.Modified;
            db.SaveChanges();

            TempData["SuccessMessage"] = Resources.Messages.Profile_UpdateSuccessMessage;
            return RedirectToAction("ViewInfo", "Login");
        }

    }
}
