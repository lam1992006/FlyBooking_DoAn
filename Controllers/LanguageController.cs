using System;
using System.Globalization;
using System.Threading;
using System.Web;
using System.Web.Mvc;

namespace FlyBooking_DoAn.Controllers
{
    public class LanguageController : Controller
    {
        // GET: /Language/Change?lang=en
        public ActionResult Change(string lang, string returnUrl)
        {
            // Nếu lang không hợp lệ thì mặc định là "vi"
            if (string.IsNullOrEmpty(lang))
                lang = "vi";

            // Tạo cookie lưu ngôn ngữ
            HttpCookie langCookie = new HttpCookie("lang", lang)
            {
                Expires = DateTime.Now.AddYears(1)
            };
            Response.Cookies.Add(langCookie);

            // Quay lại trang cũ (nếu có)
            if (!string.IsNullOrEmpty(returnUrl))
                return Redirect(returnUrl);
            else
                return RedirectToAction("Index", "Home");
        }
    }
}
