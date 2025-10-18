// Areas/Admin/Controllers/SubTasksController.cs
//
// مدیریت زیرتسک‌ها (لیست/ایجاد/ویرایش/حذف) برای یک تسک.
// نکته امنیتی: اگر نیاز داری محدودیت نقش داشته باشی، اتریبیوت Authorize رو فعال کن.

using System;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;

namespace TaskManagement.Areas.Admin.Controllers
{
    // در صورت نیاز بازش کن:
    // [Authorize(Roles = "Admin,TechnicalManager")]
    public class SubTasksController : Controller
    {
        private readonly UnitOfWork _uow;

        public SubTasksController()
        {
            // UnitOfWork برای دسترسی به ریپازیتوری‌ها (EF6)
            _uow = new UnitOfWork(new TaskManagementEntities());
        }

        // -------------------- Index --------------------
        /// <summary>
        /// لیست زیرتسک‌های مربوط به یک تسک خاص.
        /// </summary>
        public ActionResult Index(int taskId)
        {
            // وجود تسک را چک کنیم تا 404 نخوریم
            var task = _uow.Tasks.GetById(taskId);
            if (task == null) return HttpNotFound();

            // گرفتن زیرتسک‌ها
            var subs = _uow.SubTasks
                           .GetByTask(taskId)  // متد ریپازیتوری SubTasks (فیلتر بر اساس TaskId)
                           .ToList();

            ViewBag.Task = task; // برای نمایش عنوان/اطلاعات تسک در View
            return View(subs);
        }

        // -------------------- Create (GET) --------------------
        /// <summary>
        /// نمایش فرم ایجاد زیرتسک جدید برای تسک مشخص.
        /// </summary>
        public ActionResult Create(int taskId)
        {
            // چک وجود تسک
            var task = _uow.Tasks.GetById(taskId);
            if (task == null) return HttpNotFound();

            ViewBag.Task = task;
            // می‌تونی یک مدل خالی با TaskId ست‌شده هم پاس بدی تا HiddenFor بزنی
            return View(new SubTasks { TaskId = taskId });
        }

        // -------------------- Create (POST) --------------------
        /// <summary>
        /// درج زیرتسک. از Bind برای جلوگیری از overposting استفاده شده.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Title,IsCompleted,TaskId")] SubTasks model)
        {
            // اعتبارسنجی سمت سرور
            if (!ModelState.IsValid)
                return View(model);

            // جلوگیری از ساخت زیرتسک برای تسک ناموجود
            var task = _uow.Tasks.GetById(model.TaskId);
            if (task == null) return HttpNotFound();

            _uow.SubTasks.Insert(model); // درج در دیتابیس
            _uow.Complete();

            TempData["ok"] = "زیرتسک با موفقیت ایجاد شد.";
            return RedirectToAction("Index", new { taskId = model.TaskId });
        }

        // -------------------- Edit (GET) --------------------
        /// <summary>
        /// نمایش فرم ویرایش زیرتسک.
        /// </summary>
        public ActionResult Edit(int id)
        {
            var sub = _uow.SubTasks.GetById(id);
            if (sub == null) return HttpNotFound();

            // برای نمایش عنوان تسک در فرم ویرایش (اختیاری)
            ViewBag.Task = _uow.Tasks.GetById(sub.TaskId);
            return View(sub);
        }

        // -------------------- Edit (POST) --------------------
        /// <summary>
        /// بروزرسانی زیرتسک (فقط فیلدهای مجاز).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Title,IsCompleted")] SubTasks model)
        {
            if (!ModelState.IsValid) return View(model);

            var existing = _uow.SubTasks.GetById(model.Id);
            if (existing == null) return HttpNotFound();

            // فقط فیلدهای قابل تغییر
            existing.Title = model.Title;
            existing.IsCompleted = model.IsCompleted;
            // existing.TaskId تغییر داده نمی‌شود

            _uow.SubTasks.Update(existing);
            _uow.Complete();

            TempData["ok"] = "زیرتسک بروزرسانی شد.";
            return RedirectToAction("Index", new { taskId = existing.TaskId });
        }

        // -------------------- Delete (GET) --------------------
        /// <summary>
        /// صفحه تأیید حذف زیرتسک.
        /// </summary>
        public ActionResult Delete(int id)
        {
            var sub = _uow.SubTasks.GetById(id);
            if (sub == null) return HttpNotFound();

            ViewBag.Task = _uow.Tasks.GetById(sub.TaskId);
            return View(sub);
        }

        // -------------------- Delete (POST) --------------------
        /// <summary>
        /// حذف زیرتسک و بازگشت به لیست زیرتسک‌های همان تسک.
        /// </summary>
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var sub = _uow.SubTasks.GetById(id);
            if (sub == null) return HttpNotFound();

            int taskId = sub.TaskId;       // قبل از حذف نگه می‌داریم برای Redirect
            _uow.SubTasks.Delete(id);
            _uow.Complete();

            TempData["ok"] = "زیرتسک حذف شد.";
            return RedirectToAction("Index", new { taskId });
        }

        // -------------------- Dispose --------------------
        /// <summary>
        /// آزاد کردن منابع UnitOfWork/DbContext.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
