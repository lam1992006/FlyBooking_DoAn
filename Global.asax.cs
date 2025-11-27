using System;
using System.Globalization;
using System.Threading;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace FlyBooking_DoAn
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        // 👉 Thêm hàm này vào: tự động đọc cookie "lang" và đặt Culture
        protected void Application_AcquireRequestState(object sender, EventArgs e)
        {
            try
            {
                // Lấy cookie lưu ngôn ngữ (nếu có)
                HttpCookie langCookie = HttpContext.Current.Request.Cookies["lang"];
                string lang = langCookie != null ? langCookie.Value : "vi"; // mặc định tiếng Việt

                // Áp dụng ngôn ngữ cho toàn bộ request
                CultureInfo culture = new CultureInfo(lang);
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;
            }
            catch
            {
                // Nếu có lỗi, fallback về tiếng Việt
                CultureInfo fallback = new CultureInfo("vi");
                Thread.CurrentThread.CurrentCulture = fallback;
                Thread.CurrentThread.CurrentUICulture = fallback;
            }
        }
    }
}
