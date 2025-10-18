// Controllers/AccountController.cs
//
// ورود/خروج کاربران با FormsAuthentication + Session
// نکات امنیتی اعمال‌شده:
//  - نرمال‌سازی نام کاربری (Trim) و جستجوی Case-Insensitive
//  - فلگ‌های امنیتی کوکی: HttpOnly, Secure, SameSite=Lax
//  - بررسی Local بودن ReturnUrl
//  - گزینهٔ RememberMe (اختیاری)
//
// توجه: فرض بر این است که PasswordHelper.HashPassword همان الگوریتم هشِ ذخیره‌شده در DB را تولید می‌کند.

using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using TaskManagement.Data;
using TaskManagement.Data.Enums;
using TaskManagement.Helpers;

namespace TaskManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly UnitOfWork _uow = new UnitOfWork(new TaskManagementEntities());

        // کلیدهای Session برای یکدست بودن
        private const string SK_UserId = "UserId";
        private const string SK_Username = "Username";
        private const string SK_Role = "Role";

        // ===================== GET: /Account/Login =====================
        /// <summary>
        /// نمایش فرم لاگین. اگر قبلاً لاگین شده باشد، بر حسب نقش ریدایرکت می‌شود.
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            if (Session[SK_UserId] != null && Session[SK_Role] != null)
                return RedirectByRole((UserRole)Session[SK_Role]);

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // ===================== POST: /Account/Login =====================
        /// <summary>
        /// پردازش ورود کاربر. در صورت موفقیت:
        /// - فرم آتنتیکیشن ست می‌شود
        /// - Session پر می‌شود
        /// - به ReturnUrl امن یا داشبورد نقش هدایت می‌گردد
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string username, string password, string returnUrl, bool rememberMe = false)
        {
            // 1) نرمال‌سازی ورودی‌ها
            var uname = (username ?? string.Empty).Trim();
            var pass = password ?? string.Empty;

            // 2) هش پسورد ورودی
            string hashed = PasswordHelper.HashPassword(pass);

            // 3) جستجو: نام کاربری بدون حساسیت به حروف + تطابق هش
            var unameLower = uname.ToLower();
            var user = _uow.Users.GetAll()
                        .Where(u => u.Username.ToLower() == unameLower && u.PasswordHash == hashed)
                        .FirstOrDefault();

            if (user == null)
            {
                ModelState.AddModelError("", "نام کاربری یا رمز عبور اشتباه است.");
                return View();
            }

            // 4) تعیین نقش و صدور تیکت
            var role = (UserRole)user.Role;

            // مدت اعتبار کوکی: ۶۰ دقیقه (غیرپایدار) یا ۳۰ روز (پایدار)
            var issueDate = DateTime.Now;
            var expire = rememberMe ? issueDate.AddDays(30) : issueDate.AddMinutes(60);

            var ticket = new FormsAuthenticationTicket(
                version: 1,
                name: user.Username,             // نام کاربری
                issueDate: issueDate,
                expiration: expire,
                isPersistent: rememberMe,        // کوکی پایدار؟
                userData: role.ToString()        // نقش داخل تیکت
            );

            string encTicket = FormsAuthentication.Encrypt(ticket);
            var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, encTicket)
            {
                HttpOnly = true,                                     // جلوگیری از دسترسی JS
                Secure = Request.IsSecureConnection,               // فقط روی HTTPS
                Expires = rememberMe ? expire : DateTime.MinValue,  // در غیر اینصورت Session Cookie
            };

            // SameSite در .NET Framework جدید موجود است؛ اگر نبود، این خط را می‌توان حذف کرد
            try { authCookie.SameSite = SameSiteMode.Lax; } catch { /* ignore for older frameworks */ }

            Response.Cookies.Add(authCookie);

            // 5) مقداردهی Session
            Session[SK_UserId] = user.Id;
            Session[SK_Username] = user.Username;
            Session[SK_Role] = role;

            // 6) اگر ReturnUrl معتبر و محلی است، همان را برگرد
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            // 7) در غیر این صورت، بر حسب نقش هدایت کن
            return RedirectByRole(role);
        }

        // ===================== GET: /Account/Logout =====================
        /// <summary>
        /// خروج: پاک کردن کوکی و Session و بازگشت به خانه.
        /// </summary>
        [AllowAnonymous]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();

            // پاک‌کردن کوکی احراز هویت (ایمن‌تر)
            if (Request.Cookies[FormsAuthentication.FormsCookieName] != null)
            {
                var c = new HttpCookie(FormsAuthentication.FormsCookieName)
                {
                    Expires = DateTime.Now.AddDays(-1),
                    HttpOnly = true,
                    Secure = Request.IsSecureConnection
                };
                try { c.SameSite = SameSiteMode.Lax; } catch { }
                Response.Cookies.Add(c);
            }

            Session.Clear();
            Session.Abandon();

            return RedirectToAction("Index", "Home", new { area = "" });
        }

        // ===================== Helpers =====================
        /// <summary>
        /// ریدایرکت مناسب بر اساس نقش کاربر.
        /// </summary>
        private ActionResult RedirectByRole(UserRole role)
        {
            if (role == UserRole.Admin)
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

            if (role == UserRole.TechnicalManager)
                return RedirectToAction("Index", "Dashboard", new { area = "TechnicalManager" });

            return RedirectToAction("Index", "MyWork", new { area = "User" });
        }
    }
}
