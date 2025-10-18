// Areas/Admin/Controllers/UsersController.cs
//
// مدیریت کاربران (فهرست، جزئیات، ایجاد، ویرایش، حذف)
// نکات کلیدی اعمال‌شده:
//  - کامنت‌گذاری کامل فارسی
//  - نرمال‌سازی نام کاربری (Trim + ToLower برای مقایسه؛ ذخیره با فرمتی که خودت می‌خواهی)
//  - DRY برای پر کردن DropDown نقش‌ها
//  - جلوگیری از overposting در Create/Edit با Bind (اختیاری و پیشنهادی)
//  - اعتبارسنجی یکتایی نام کاربری (Case-Insensitive)
//  - هش کردن پسورد با PasswordHelper
//  - جلوگیری از حذف کاربر دارای وابستگی
//  - پیشنهاد: محدود کردن دسترسی با Authorize

using System;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;
using TaskManagement.Data.Enums;
using TaskManagement.Helpers;

namespace TaskManagement.Areas.Admin.Controllers
{
    // اگر پنل ادمین است، نقش را محدود کن (پیشنهادی)
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly UnitOfWork _uow;

        public UsersController()
        {
            _uow = new UnitOfWork(new TaskManagementEntities());
        }

        // ===== ابزار کمکی داخلی برای کم‌کردن تکرار کد (DRY) =====

        /// <summary>
        /// لیست نقش‌ها برای DropDown.
        /// </summary>
        private SelectList BuildRolesSelectList(object selected = null)
        {
            var roles = Enum.GetValues(typeof(UserRole))
                            .Cast<UserRole>()
                            .Select(r => new { Id = (int)r, Name = r.ToString() });
            return new SelectList(roles, "Id", "Name", selected);
        }

        /// <summary>
        /// نرمال‌سازی نام کاربری (برای مقایسه یکتا).
        /// </summary>
        private static string NormalizeUsername(string username)
            => (username ?? string.Empty).Trim();

        /// <summary>
        /// بررسی وجود نام کاربری (Case-Insensitive) با امکان مستثنی کردن یک Id.
        /// </summary>
        private bool UsernameExists(string username, int? exceptUserId = null)
        {
            var u = NormalizeUsername(username).ToLower();
            return _uow.Users.GetAll().Any(x =>
                x.Username.ToLower() == u && (!exceptUserId.HasValue || x.Id != exceptUserId.Value));
        }

        // -------------------- Index --------------------
        /// <summary>
        /// فهرست همه‌ی کاربران.
        /// </summary>
        public ActionResult Index()
        {
            var users = _uow.Users.GetAll().ToList();
            return View(users);
        }

        // -------------------- Details --------------------
        /// <summary>
        /// جزئیات یک کاربر.
        /// </summary>
        public ActionResult Details(int id)
        {
            var user = _uow.Users.GetById(id);
            if (user == null) return HttpNotFound();

            user.RoleEnum = (UserRole)user.Role;
            return View(user);
        }

        // -------------------- Create (GET) --------------------
        /// <summary>
        /// فرم ایجاد کاربر.
        /// </summary>
        public ActionResult Create()
        {
            ViewBag.Roles = BuildRolesSelectList();
            return View();
        }

        // -------------------- Create (POST) --------------------
        /// <summary>
        /// ایجاد کاربر جدید با اعتبارسنجی‌ها:
        /// - یکتایی نام کاربری (Case-Insensitive)
        /// - اجباری بودن پسورد
        /// - هش کردن پسورد
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        // پیشنهاد امنیتی (در صورت تمایل): محدود کردن فیلدهای قابل‌دریافت
        // public ActionResult Create([Bind(Include = "FullName,Username,PasswordHash,JobTitle,RoleEnum")] Users model)
        public ActionResult Create(Users model)
        {
            // نرمال‌سازی نام کاربری
            var username = NormalizeUsername(model.Username);

            // یکتا بودن نام کاربری (بدون حساسیت به حروف)
            if (UsernameExists(username))
                ModelState.AddModelError("Username", "این نام کاربری قبلاً ثبت شده است.");

            // پسورد اجباری
            if (string.IsNullOrWhiteSpace(model.PasswordHash))
                ModelState.AddModelError("PasswordHash", "پسورد الزامی است.");

            if (!ModelState.IsValid)
            {
                ViewBag.Roles = BuildRolesSelectList(model.RoleEnum);
                return View(model);
            }

            // ذخیره: نام کاربری طبق نرمال‌سازی
            model.Username = username;
            model.PasswordHash = PasswordHelper.HashPassword(model.PasswordHash); // هش
            model.Role = (int)model.RoleEnum;

            _uow.Users.Insert(model);
            _uow.Complete();

            TempData["ok"] = "کاربر با موفقیت ایجاد شد.";
            return RedirectToAction("Index");
        }

        // -------------------- Edit (GET) --------------------
        /// <summary>
        /// فرم ویرایش کاربر.
        /// </summary>
        public ActionResult Edit(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);

            var user = _uow.Users.GetById(id.Value);
            if (user == null) return HttpNotFound();

            user.RoleEnum = (UserRole)user.Role;
            ViewBag.Roles = BuildRolesSelectList(user.RoleEnum);

            return View(user);
        }

        // -------------------- Edit (POST) --------------------
        /// <summary>
        /// ویرایش اطلاعات کاربر:
        /// - یکتایی نام کاربری (بدون حساسیت به حروف)
        /// - در صورت پر شدن پسورد، هش و ذخیره شود
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        // پیشنهاد امنیتی (در صورت تمایل): محدود کردن فیلدها
        // public ActionResult Edit([Bind(Include = "Id,FullName,Username,JobTitle,RoleEnum,PasswordHash")] Users model)
        public ActionResult Edit(Users model)
        {
            var userInDb = _uow.Users.GetById(model.Id);
            if (userInDb == null) return HttpNotFound();

            var username = NormalizeUsername(model.Username);

            // یکتایی نام کاربری (غیر از خودِ رکورد)
            if (UsernameExists(username, exceptUserId: model.Id))
                ModelState.AddModelError("Username", "این نام کاربری قبلاً ثبت شده است.");

            if (!ModelState.IsValid)
            {
                ViewBag.Roles = BuildRolesSelectList(model.RoleEnum);
                return View(model);
            }

            // بروزرسانی فیلدها
            userInDb.FullName = model.FullName;
            userInDb.Username = username;
            userInDb.JobTitle = model.JobTitle;
            userInDb.Role = (int)model.RoleEnum;

            // اگر پسورد جدید داده شده بود → هش و ذخیره شود
            if (!string.IsNullOrWhiteSpace(model.PasswordHash))
                userInDb.PasswordHash = PasswordHelper.HashPassword(model.PasswordHash);

            _uow.Users.Update(userInDb);
            _uow.Complete();

            TempData["ok"] = "تغییرات کاربر ذخیره شد.";
            return RedirectToAction("Index");
        }

        // -------------------- Delete (GET) --------------------
        /// <summary>
        /// صفحه‌ی تأیید حذف کاربر.
        /// </summary>
        public ActionResult Delete(int id)
        {
            var user = _uow.Users.GetById(id);
            if (user == null) return HttpNotFound();

            user.RoleEnum = (UserRole)user.Role;
            return View(user);
        }

        // -------------------- Delete (POST) --------------------
        /// <summary>
        /// حذف کاربر: اگر در پروژه/تسک/گزارش/تایم‌لاگ وابستگی دارد، حذف ممنوع.
        /// </summary>
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var user = _uow.Users.GetById(id);
            if (user == null) return HttpNotFound();

            // (پیشنهادی) جلوگیری از حذفِ خودِ ادمین لاگین‌شده:
            // if (Session["UserId"] is int me && me == id) { ... }

            // اگر LazyLoading غیرفعال است، بهتر است این وابستگی‌ها با Query چک شود.
            bool hasProjects = user.ProjectMembers.Any() || user.Projects.Any();
            bool hasTasks = user.Tasks.Any();
            bool hasLogs = user.TimeLogs.Any();
            bool hasReports = user.Reports.Any();

            if (hasProjects || hasTasks || hasLogs || hasReports)
            {
                ModelState.AddModelError("", "امکان حذف این کاربر وجود ندارد، زیرا در پروژه‌ها یا تسک‌ها/گزارش‌ها حضور دارد.");
                user.RoleEnum = (UserRole)user.Role;
                return View("Delete", user);
            }

            _uow.Users.Delete(id);
            _uow.Complete();

            TempData["ok"] = "کاربر حذف شد.";
            return RedirectToAction("Index");
        }

        // -------------------- Dispose --------------------
        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
