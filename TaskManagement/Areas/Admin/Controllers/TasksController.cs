using System;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;

namespace TaskManagement.Areas.Admin.Controllers
{
    public class TasksController : Controller
    {
        private readonly UnitOfWork _uow = new UnitOfWork(new TaskManagementEntities());

        // ---------- Helpers ----------
        private string GenerateNextTaskCode()
        {
            var codes = _uow.Tasks.GetAll()
                .Where(t => t.TaskCode != null && t.TaskCode.StartsWith("#"))
                .Select(t => t.TaskCode)
                .ToList();

            int max = 0;
            foreach (var c in codes)
                if (int.TryParse(c.TrimStart('#'), out var n) && n > max) max = n;

            return "#" + (max + 1).ToString("0000");
        }

        private static bool TryParseTime(string input, out TimeSpan ts)
        {
            ts = default;
            if (string.IsNullOrWhiteSpace(input)) return false;

            var t = input.Trim();

            // فقط عدد = دقیقه
            if (int.TryParse(t, out var minutes))
            {
                ts = TimeSpan.FromMinutes(minutes);
                return true;
            }

            var formats = new[] { @"h\:mm", @"hh\:mm", @"h\:mm\:ss", @"hh\:mm\:ss" };
            return TimeSpan.TryParseExact(t, formats, CultureInfo.InvariantCulture, out ts)
                   || TimeSpan.TryParse(t, CultureInfo.InvariantCulture, out ts);
        }

        private void BindLists(int? projectId = null, int? assignedTo = null, string status = null)
        {
            ViewBag.ProjectId = new SelectList(_uow.Projects.GetAll(), "Id", "Name", projectId);
            ViewBag.AssignedTo = new SelectList(_uow.Users.GetAll(), "Id", "Username", assignedTo);
            ViewBag.StatusList = new SelectList(new[]
            {
                new {Value="باز",             Text="باز"},
                new {Value="درحال انجام",     Text="درحال انجام"},
                new {Value="در انتظار تایید", Text="در انتظار تایید"},
                new {Value="بسته",            Text="بسته"}
            }, "Value", "Text", status ?? "باز");
        }

        // ---------- Index ----------
        public ActionResult Index()
        {
            var tasks = _uow.Tasks.GetAllIncluding(t => t.Projects, t => t.Users).ToList();
            return View(tasks);
        }

        // ---------- Details ----------
        public ActionResult Details(int id)
        {
            var task = _uow.Tasks.GetAllIncluding(t => t.Projects, t => t.Users)
                                 .FirstOrDefault(t => t.Id == id);
            if (task == null)
            {
                TempData["Warning"] = "تسکی با این شناسه پیدا نشد.";
                return RedirectToAction("Index", new { area = "Admin" });
            }
            return View(task);
        }

        // ---------- Create (GET) ----------
        public ActionResult Create()
        {
            BindLists();
            return View();
        }

        // ---------- Create (POST) ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Tasks model, string TimeLimitText)
        {
            // اگر دیتانوتیشن روی مدل Required گذاشته شده، نگذار کلاینت/سرور گیر بدهند
            if (ModelState.ContainsKey("CreatedDate")) ModelState["CreatedDate"].Errors.Clear();
            if (ModelState.ContainsKey("TimeLimitHours")) ModelState["TimeLimitHours"].Errors.Clear();

            // TaskCode
            if (string.IsNullOrWhiteSpace(model.TaskCode))
            {
                model.TaskCode = GenerateNextTaskCode();
            }
            else
            {
                model.TaskCode = model.TaskCode.Trim();
                bool duplicate = _uow.Tasks.GetAll().Any(t => t.TaskCode == model.TaskCode);
                if (duplicate)
                    ModelState.AddModelError("TaskCode", "کد تسک تکراری است.");
            }

            // TimeLimit
            if (!string.IsNullOrWhiteSpace(TimeLimitText))
            {
                if (TryParseTime(TimeLimitText, out var ts)) model.TimeLimitHours = ts;
                else ModelState.AddModelError("TimeLimitText", "فرمت زمان معتبر نیست (مثل 02:30 یا 90).");
            }

            if (!ModelState.IsValid)
            {
                BindLists(model.ProjectId, model.AssignedTo, model.Status);
                ViewBag.TimeLimitText = TimeLimitText;
                return View(model);
            }

            model.CreatedDate = DateTime.Now;
            _uow.Tasks.Insert(model);
            _uow.Complete();

            return RedirectToAction("Index", "Tasks", new { area = "Admin" });
        }

        // ---------- Edit (GET) ----------
        public ActionResult Edit(int id)
        {
            var task = _uow.Tasks.GetAllIncluding(t => t.Projects, t => t.Users)
                                 .FirstOrDefault(t => t.Id == id);
            if (task == null)
            {
                TempData["Warning"] = "تسکی با این شناسه پیدا نشد یا حذف شده است.";
                return RedirectToAction("Index", new { area = "Admin" });
            }

            BindLists(task.ProjectId, task.AssignedTo, task.Status);
            ViewBag.TimeLimitText = task.TimeLimitHours.ToString(@"hh\:mm");


            return View(task);
        }

        // ---------- Edit (POST) ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Tasks model, string TimeLimitText)
        {
            if (ModelState.ContainsKey("TimeLimitHours")) ModelState["TimeLimitHours"].Errors.Clear();

            var existing = _uow.Tasks.GetById(model.Id);
            if (existing == null)
            {
                TempData["Warning"] = "تسک مورد نظر یافت نشد.";
                return RedirectToAction("Index", new { area = "Admin" });
            }

            // TaskCode (unique)
            var newCode = (model.TaskCode ?? "").Trim();
            if (!string.Equals(existing.TaskCode, newCode, StringComparison.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(newCode))
                    newCode = GenerateNextTaskCode();
                else if (_uow.Tasks.GetAll().Any(t => t.TaskCode == newCode && t.Id != model.Id))
                    ModelState.AddModelError("TaskCode", "کد تسک تکراری است.");

                existing.TaskCode = newCode;
            }

            // TimeLimit
            if (!string.IsNullOrWhiteSpace(TimeLimitText))
            {
                if (TryParseTime(TimeLimitText, out var ts)) existing.TimeLimitHours = ts;
                else ModelState.AddModelError("TimeLimitText", "فرمت زمان معتبر نیست (مثل 02:30 یا 90).");
            }

            if (!ModelState.IsValid)
            {
                BindLists(model.ProjectId, model.AssignedTo, model.Status);
                ViewBag.TimeLimitText = TimeLimitText;
                // نیاز داریم با ناوبری‌ها رندر کنیم
                var taskWithNav = _uow.Tasks.GetAllIncluding(t => t.Projects, t => t.Users)
                                            .FirstOrDefault(t => t.Id == model.Id);
                // فیلدهای ویرایشی را که کاربر داده روی آبجکت گذاشته برگردانیم
                if (taskWithNav != null)
                {
                    taskWithNav.Title = model.Title;
                    taskWithNav.Description = model.Description;
                    taskWithNav.Status = model.Status;
                    taskWithNav.ProjectId = model.ProjectId;
                    taskWithNav.AssignedTo = model.AssignedTo;
                    taskWithNav.TaskCode = model.TaskCode;
                }
                return View(taskWithNav ?? existing);
            }

            // سایر فیلدها
            existing.Title = model.Title;
            existing.Description = model.Description;
            existing.Status = model.Status;
            existing.ProjectId = model.ProjectId;
            existing.AssignedTo = model.AssignedTo;

            _uow.Tasks.Update(existing);
            _uow.Complete();

            return RedirectToAction("Index", "Tasks", new { area = "Admin" });
        }

        // ---------- Delete ----------
        public ActionResult Delete(int id)
        {
            var task = _uow.Tasks.GetById(id);
            if (task == null)
            {
                TempData["Warning"] = "تسک مورد نظر یافت نشد.";
                return RedirectToAction("Index", new { area = "Admin" });
            }
            return View(task);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var task = _uow.Tasks.GetById(id);
            if (task == null)
            {
                TempData["Warning"] = "تسک مورد نظر یافت نشد.";
                return RedirectToAction("Index", new { area = "Admin" });
            }

            // اگر SubTask/TimeLog دارید و Cascade ندارید، اینجا پاک‌سازی کنید
            var subs = _uow.SubTasks.Find(s => s.TaskId == id).ToList();
            foreach (var s in subs) _uow.SubTasks.Delete(s.Id);

            _uow.Tasks.Delete(id);
            _uow.Complete();
            return RedirectToAction("Index", "Tasks", new { area = "Admin" });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
