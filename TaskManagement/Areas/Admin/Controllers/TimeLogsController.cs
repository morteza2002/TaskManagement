// Areas/Admin/Controllers/TimeLogsController.cs
//
// مدیریت تایم‌لاگ‌ها (لیست، شروع/توقف، ویرایش، حذف) برای یک تسک.
// نکته: اگر در Admin Area هستی و می‌خواهی فقط نقش‌های خاص دسترسی داشته باشند، Authorize را تنظیم کن.

using System;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;

namespace TaskManagement.Areas.Admin.Controllers
{
    // در صورت نیاز فعالش کن یا نقش‌ها را محدود کن:
    // [Authorize(Roles = "Admin,TechnicalManager,User")]
    public class TimeLogsController : Controller
    {
        private readonly UnitOfWork _uow;

        public TimeLogsController()
        {
            _uow = new UnitOfWork(new TaskManagementEntities());
        }

        // -------------------- Index --------------------
        /// <summary>
        /// لیست تایم‌لاگ‌های یک تسک + محاسبه مجموع زمان کارکرد و "ستاره منفی"
        /// (ستاره منفی: اگر مجموع از سقف زمان تسک عبور کرده باشد).
        /// </summary>
        public ActionResult Index(int taskId)
        {
            var task = _uow.Tasks.GetById(taskId);
            if (task == null) return HttpNotFound();

            // همه‌ی لاگ‌های این تسک به همراه یوزر/تسک (برای نمایش)
            var logs = _uow.TimeLogs
                           .GetAllIncluding(l => l.Users, l => l.Tasks)
                           .Where(l => l.TaskId == taskId)
                           .OrderByDescending(l => l.StartTime)
                           .ToList();

            // محاسبه‌ی مجموع: اگر EndTime تهی بود، الآن را انتهای بازه بگیر
            var now = DateTime.Now;
            long totalTicks = logs.Sum(l =>
            {
                var end = l.EndTime ?? now;
                var dur = end > l.StartTime ? end - l.StartTime : TimeSpan.Zero;
                return dur.Ticks;
            });
            var totalWorked = TimeSpan.FromTicks(totalTicks);

            // ستاره‌ی منفی: اگر از سقف زمان تسک عبور کند (سقف = TimeLimitHours)
            // در مدل EF6 تسک، TimeLimitHours غیر تهی (TimeSpan) است.
            var limit = task.TimeLimitHours;
            int negativeStars = (limit > TimeSpan.Zero && totalWorked > limit) ? 1 : 0;

            ViewBag.Task = task;
            ViewBag.TotalLogs = logs.Count;
            ViewBag.TotalWorked = totalWorked;
            ViewBag.NegativeStars = negativeStars;

            return View(logs);
        }

        // -------------------- Start --------------------
        /// <summary>
        /// شروع یک تایم‌لاگ برای کاربر جاری روی تسک مشخص.
        /// از لاگ باز هم‌زمان جلوگیری می‌کند.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Start(int taskId)
        {
            // تسک باید موجود باشد
            var task = _uow.Tasks.GetById(taskId);
            if (task == null) return HttpNotFound();

            // کاربر جاری را امن استخراج می‌کنیم
            var userId = GetCurrentUserIdSafe();
            if (userId == 0)
            {
                TempData["Warning"] = "ابتدا وارد حساب کاربری شوید.";
                return RedirectToAction("Index", "Account", new { area = "" });
            }

            // جلوگیری از داشتن یک لاگِ باز روی همین تسک
            var activeOnThisTask = _uow.TimeLogs
                .GetAll()
                .Any(l => l.TaskId == taskId && l.UserId == userId && l.EndTime == null);

            if (activeOnThisTask)
            {
                TempData["Warning"] = "⏳ شما یک تایم‌لاگ باز برای این تسک دارید.";
                return RedirectToAction("Index", new { taskId });
            }

            // (اختیاری اما رایج): جلوگیری از لاگ بازِ هم‌زمان روی هر تسک برای همین کاربر
            var anyActive = _uow.TimeLogs
                .GetAll()
                .Any(l => l.UserId == userId && l.EndTime == null);

            if (anyActive)
            {
                TempData["Warning"] = "⏳ شما یک تایم‌لاگ باز دارید. ابتدا همان را متوقف کنید.";
                return RedirectToAction("Index", new { taskId });
            }

            // ایجاد لاگ جدید
            var now = DateTime.Now;
            var log = new TimeLogs
            {
                TaskId = taskId,
                UserId = userId,
                StartTime = now,
                LogDate = now.Date
            };

            _uow.TimeLogs.Insert(log);
            _uow.Complete();

            TempData["Success"] = "▶️ تایم‌لاگ جدید شروع شد.";
            return RedirectToAction("Index", new { taskId });
        }

        // -------------------- Stop --------------------
        /// <summary>
        /// توقف یک تایم‌لاگ (تنها اگر باز باشد).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Stop(int id)
        {
            var log = _uow.TimeLogs.GetById(id);
            if (log == null) return HttpNotFound();

            if (log.EndTime != null)
            {
                TempData["Info"] = "این تایم‌لاگ قبلاً متوقف شده است.";
                return RedirectToAction("Index", new { taskId = log.TaskId });
            }

            log.EndTime = DateTime.Now;
            _uow.TimeLogs.Update(log);
            _uow.Complete();

            TempData["Success"] = "⏹ تایم‌لاگ متوقف شد.";
            return RedirectToAction("Index", new { taskId = log.TaskId });
        }

        // -------------------- Edit --------------------
        /// <summary>
        /// نمایش فرم ویرایش یک لاگ (برای اصلاح ساعت‌ها).
        /// </summary>
        public ActionResult Edit(int id)
        {
            var log = _uow.TimeLogs.GetById(id);
            if (log == null) return HttpNotFound();
            return View(log);
        }

        /// <summary>
        /// ذخیره‌ی تغییرات لاگ با اعتبارسنجی: EndTime نباید قبل از StartTime باشد.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(TimeLogs model)
        {
            if (!ModelState.IsValid) return View(model);

            var existing = _uow.TimeLogs.GetById(model.Id);
            if (existing == null) return HttpNotFound();

            // اعتبارسنجی زمان‌ها
            if (model.EndTime.HasValue && model.EndTime.Value < model.StartTime)
            {
                ModelState.AddModelError("", "زمان پایان نمی‌تواند قبل از زمان شروع باشد.");
                return View(model);
            }

            existing.StartTime = model.StartTime;
            existing.EndTime = model.EndTime;

            _uow.TimeLogs.Update(existing);
            _uow.Complete();

            TempData["Success"] = "✏️ تایم‌لاگ بروزرسانی شد.";
            return RedirectToAction("Index", new { taskId = existing.TaskId });
        }

        // -------------------- Delete --------------------
        /// <summary>
        /// صفحه‌ی تأیید حذف لاگ.
        /// </summary>
        public ActionResult Delete(int id)
        {
            var log = _uow.TimeLogs.GetById(id);
            if (log == null) return HttpNotFound();
            return View(log);
        }

        /// <summary>
        /// حذف لاگ و برگشت به لیست لاگ‌های همان تسک.
        /// </summary>
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var log = _uow.TimeLogs.GetById(id);
            if (log == null) return HttpNotFound();

            int taskId = log.TaskId;
            _uow.TimeLogs.Delete(id);
            _uow.Complete();

            TempData["Success"] = "❌ تایم‌لاگ حذف شد.";
            return RedirectToAction("Index", new { taskId });
        }

        // -------------------- Helpers --------------------
        /// <summary>
        /// استخراج امن شناسه‌ی کاربر جاری از Session یا Identity.
        /// </summary>
        private int GetCurrentUserIdSafe()
        {
            if (Session["UserId"] is int sid) return sid;

            var name = User?.Identity?.Name;
            if (!string.IsNullOrWhiteSpace(name) && int.TryParse(name, out var idFromName))
                return idFromName;

            var u = _uow.Users.GetAll().FirstOrDefault(x => x.Username == name);
            return u?.Id ?? 0;
        }

        // -------------------- Dispose --------------------
        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
