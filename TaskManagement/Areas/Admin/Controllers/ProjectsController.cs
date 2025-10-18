// Areas/Admin/Controllers/ProjectsController.cs
//
// کنترلر مدیریت پروژه‌ها در ناحیه‌ی ادمین:
// - لیست/جزئیات/ساخت/ویرایش/حذف پروژه
// - مدیریت اعضای پروژه
// - فیلتر دسترسی‌ها بر اساس نقش کاربر جاری
// - استفاده از UnitOfWork/Repository روی EF6
//

using System;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;         // DbContext (TaskManagementEntities) + UnitOfWork/Repositories
using TaskManagement.Data.Enums;   // Enum نقش‌ها (UserRole)

namespace TaskManagement.Areas.Admin.Controllers
{
    /// <summary>
    /// کنترلر پروژه‌ها (Admin Area).
    /// توجه: کنترل دسترسی سطح اکشن در Index انجام شده (بر اساس نقش/عضویت)،
    /// و سایر اکشن‌ها باید با سیاست‌های امنیتی Route/Authorize تکمیل شوند.
    /// </summary>
    public class ProjectsController : Controller
    {
        // واحدکار روی EF6: دسترسی به ریپازیتوری‌های Users/Projects/ProjectMembers/Tasks و ...
        private readonly UnitOfWork _uow = new UnitOfWork(new TaskManagementEntities());

        // -------------------- Index --------------------
        /// <summary>
        /// لیست پروژه‌ها بر اساس نقش کاربر:
        /// - Admin: همه‌ی پروژه‌ها
        /// - TechnicalManager: پروژه‌هایی که ساخته یا عضو آن است
        /// - User (عادی): فقط پروژه‌هایی که عضو است
        /// </summary>
        public ActionResult Index()
        {
            // استخراج امن شناسه و نقش کاربر جاری از Session/User
            var userId = GetCurrentUserIdSafe();
            var role = GetCurrentRoleSafe();

            // اگر احراز هویت نشده → هدایت به لاگین (لایه‌ی بیرون از Area)
            if (userId == 0 || !User.Identity.IsAuthenticated)
                return RedirectToAction("Login", "Account", new { area = "" });

            // گرفتن پروژه‌ها به همراه ناوبری‌های موردنیاز برای نمایش (سازنده‌ی پروژه + اعضا)
            var projects = _uow.Projects.GetAllIncluding(
                p => p.CreatedByUser,
                p => p.ProjectMembers.Select(pm => pm.Users)
            );

            // فیلتر بر اساس نقش
            if (role == UserRole.Admin)
            {
                // ادمین: دسترسی کامل → بدون فیلتر
            }
            else if (role == UserRole.TechnicalManager)
            {
                // مدیر فنی: پروژه‌هایی که خودش ساخته یا عضو آن‌هاست
                projects = projects.Where(p =>
                    p.CreatedBy == userId ||
                    p.ProjectMembers.Any(m => m.UserId == userId)
                );
            }
            else
            {
                // کاربر عادی: فقط پروژه‌هایی که عضو آن‌هاست
                projects = projects.Where(p => p.ProjectMembers.Any(m => m.UserId == userId));
            }

            // رندر لیست
            return View(projects.ToList());
        }

        // -------------------- Details --------------------
        /// <summary>
        /// نمایش جزئیات یک پروژه
        /// </summary>
        public ActionResult Details(int id)
        {
            var project = _uow.Projects.GetById(id);
            if (project == null) return HttpNotFound();
            return View(project);
        }

        // -------------------- Create (GET) --------------------
        /// <summary>
        /// فرم ایجاد پروژه:
        /// - لیست «مدیران فنی» برای فیلد CreatedBy
        /// - لیست همه‌ی کاربران برای انتخاب اعضای پروژه
        /// </summary>
        public ActionResult Create()
        {
            // مدیران فنی
            var managers = _uow.Users.GetAll()
                .Where(u => u.Role == (int)UserRole.TechnicalManager)
                .ToList();

            // همه‌ی کاربران (برای عضویت پروژه)
            var users = _uow.Users.GetAll().ToList();

            // Bind به DropDown/MultiSelect در View
            ViewBag.CreatedBy = new SelectList(managers, "Id", "Username");
            ViewBag.Users = new MultiSelectList(users, "Id", "Username");

            return View();
        }

        // -------------------- Create (POST) --------------------
        /// <summary>
        /// ساخت پروژه + ایجاد رکوردهای عضویت (ProjectMembers)
        /// </summary>
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(TaskManagement.Data.Projects model, int[] SelectedUserIds)
        {
            // اعتبارسنجی مدل؛ در صورت خطا، لیست‌ها را دوباره Bind می‌کنیم
            if (!ModelState.IsValid)
            {
                var managers = _uow.Users.GetAll()
                    .Where(u => u.Role == (int)UserRole.TechnicalManager).ToList();
                var users = _uow.Users.GetAll().ToList();

                ViewBag.CreatedBy = new SelectList(managers, "Id", "Username", model.CreatedBy);
                ViewBag.Users = new MultiSelectList(users, "Id", "Username", SelectedUserIds);

                return View(model);
            }

            // ایجاد پروژه
            model.CreatedAt = DateTime.Now;
            _uow.Projects.Insert(model);
            _uow.Complete(); // برای به‌دست آوردن model.Id

            // ایجاد عضویت اعضای انتخاب‌شده
            if (SelectedUserIds != null && SelectedUserIds.Any())
            {
                foreach (var uid in SelectedUserIds)
                {
                    _uow.ProjectMembers.Insert(new TaskManagement.Data.ProjectMembers
                    {
                        ProjectId = model.Id,
                        UserId = uid
                    });
                }
                _uow.Complete();
            }

            TempData["ok"] = "پروژه با موفقیت ایجاد شد.";
            return RedirectToAction("Index");
        }

        // -------------------- Edit (GET) --------------------
        /// <summary>
        /// فرم ویرایش پروژه + پر کردن لیست اعضای فعلی
        /// </summary>
        public ActionResult Edit(int id)
        {
            var project = _uow.Projects.GetById(id);
            if (project == null) return HttpNotFound();

            var managers = _uow.Users.GetAll()
                .Where(u => u.Role == (int)UserRole.TechnicalManager).ToList();
            var users = _uow.Users.GetAll().ToList();

            // اعضای فعلی پروژه برای انتخاب‌شدن در MultiSelect
            var selectedUserIds = project.ProjectMembers?.Select(pm => pm.UserId).ToArray() ?? new int[0];

            ViewBag.CreatedBy = new SelectList(managers, "Id", "Username", project.CreatedBy);
            ViewBag.Users = new MultiSelectList(users, "Id", "Username", selectedUserIds);

            return View(project);
        }

        // -------------------- Edit (POST) --------------------
        /// <summary>
        /// ویرایش اطلاعات پروژه + جایگزینی کامل لیست اعضا
        /// </summary>
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(TaskManagement.Data.Projects model, int[] SelectedUserIds)
        {
            // در صورت خطا، مجدداً منابع فرم را Bind کن
            if (!ModelState.IsValid)
            {
                var managers = _uow.Users.GetAll()
                    .Where(u => u.Role == (int)UserRole.TechnicalManager).ToList();
                var users = _uow.Users.GetAll().ToList();

                ViewBag.CreatedBy = new SelectList(managers, "Id", "Username", model.CreatedBy);
                ViewBag.Users = new MultiSelectList(users, "Id", "Username", SelectedUserIds);

                return View(model);
            }

            // پروژه‌ی موجود
            var existing = _uow.Projects.GetById(model.Id);
            if (existing == null) return HttpNotFound();

            // بروزرسانی فیلدهای قابل ویرایش
            existing.Name = model.Name;
            existing.Description = model.Description;
            _uow.Projects.Update(existing);

            // جایگزینی کامل اعضا:
            // 1) حذف اعضای قبلی
            var oldMembers = _uow.ProjectMembers.Find(pm => pm.ProjectId == model.Id).ToList();
            foreach (var m in oldMembers) _uow.ProjectMembers.Delete(m.Id);

            // 2) درج اعضای جدید
            if (SelectedUserIds != null && SelectedUserIds.Any())
            {
                foreach (var uid in SelectedUserIds)
                {
                    _uow.ProjectMembers.Insert(new TaskManagement.Data.ProjectMembers
                    {
                        ProjectId = model.Id,
                        UserId = uid
                    });
                }
            }

            _uow.Complete();
            TempData["ok"] = "پروژه بروزرسانی شد.";
            return RedirectToAction("Index");
        }

        // -------------------- Delete (GET) --------------------
        /// <summary>
        /// نمایش صفحه‌ی تأیید حذف
        /// </summary>
        public ActionResult Delete(int id)
        {
            var project = _uow.Projects.GetById(id);
            if (project == null) return HttpNotFound();
            return View(project);
        }

        // -------------------- Delete (POST) --------------------
        /// <summary>
        /// حذف پروژه + پاک‌سازی وابستگی‌ها (اعضا/تسک‌ها)
        /// </summary>
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var project = _uow.Projects.GetById(id);
            if (project == null) return HttpNotFound();

            // پاک کردن اعضای پروژه
            var members = _uow.ProjectMembers.Find(pm => pm.ProjectId == id).ToList();
            foreach (var m in members) _uow.ProjectMembers.Delete(m.Id);

            // پاک کردن تسک‌های پروژه
            var tasks = _uow.Tasks.Find(t => t.ProjectId == id).ToList();
            foreach (var t in tasks) _uow.Tasks.Delete(t.Id);

            // حذف خود پروژه
            _uow.Projects.Delete(id);
            _uow.Complete();

            TempData["ok"] = "پروژه حذف شد.";
            return RedirectToAction("Index");
        }

        // -------------------- Helpers --------------------
        /// <summary>
        /// استخراج امن شناسه‌ی کاربر جاری:
        /// 1) از Session["UserId"] اگر موجود بود
        /// 2) تلاش برای پارس User.Identity.Name به int
        /// 3) جستجو با Username در دیتابیس
        /// </summary>
        private int GetCurrentUserIdSafe()
        {
            if (Session["UserId"] is int sid) return sid;

            if (int.TryParse(User.Identity?.Name, out var idFromName))
                return idFromName;

            var u = _uow.Users.GetAll().FirstOrDefault(x => x.Username == User.Identity.Name);
            return u?.Id ?? 0;
        }

        /// <summary>
        /// استخراج امن نقش کاربر:
        /// 1) از نقش‌های Claims/Principal (IsInRole)
        /// 2) از Session["Role"] (int یا string قابل Parse)
        /// 3) پیش‌فرض: User (عادی)
        /// </summary>
        private UserRole GetCurrentRoleSafe()
        {
            if (User.IsInRole(UserRole.Admin.ToString())) return UserRole.Admin;
            if (User.IsInRole(UserRole.TechnicalManager.ToString())) return UserRole.TechnicalManager;

            if (Session["Role"] is int rInt) return (UserRole)rInt;
            if (Session["Role"] is string rStr && Enum.TryParse<UserRole>(rStr, out var rParsed))
                return rParsed;

            return UserRole.User;
        }

        /// <summary>
        /// آزادسازی منابع UnitOfWork/DbContext هنگام Dispose کنترلر
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
