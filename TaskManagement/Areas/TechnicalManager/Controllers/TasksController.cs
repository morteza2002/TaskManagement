using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;

namespace TaskManagement.Areas.TechnicalManager.Controllers
{
    [Authorize(Roles = "TechnicalManager")]
    public class TasksController : Controller
    {
        private readonly UnitOfWork _uow;
        public TasksController()
        {
            _uow = new UnitOfWork(new TaskManagementEntities());
        }

        // ---------- Helpers ----------
        private Users CurrentUser()
        {
            return _uow.Users.GetAll().FirstOrDefault(x => x.Username == User.Identity.Name);
        }

        private List<SelectListItem> MembersForProject(int projectId)
        {
            var memberIds = _uow.ProjectMembers.GetAll()
                             .Where(pm => pm.ProjectId == projectId)
                             .Select(pm => pm.UserId)
                             .ToList();

            return _uow.Users.GetAll()
                    .Where(u => memberIds.Contains(u.Id))
                    .OrderBy(u => u.FullName)
                    .Select(u => new SelectListItem { Value = u.Id.ToString(), Text = u.FullName })
                    .ToList();
        }

        private void RebindFormBags(int managerId, int? selectedProjectId, int? selectedAssignedId)
        {
            var myProjects = _uow.Projects.GetAll()
                             .Where(p => p.CreatedBy == managerId)
                             .OrderBy(p => p.Name)
                             .ToList();

            ViewBag.ProjectId = new SelectList(myProjects, "Id", "Name", selectedProjectId);

            var members = (selectedProjectId.HasValue && selectedProjectId.Value > 0)
                            ? MembersForProject(selectedProjectId.Value)
                            : new List<SelectListItem>();

            ViewBag.AssignedTo = new SelectList(
                members, "Value", "Text",
                selectedAssignedId.HasValue ? selectedAssignedId.Value.ToString() : null
            );
        }

        // تولید کد خودکار #0001, #0002, ...
        private string GenerateNextTaskCode()
        {
            var codes = _uow.Tasks.GetAll()
                        .Where(t => t.TaskCode.StartsWith("#"))
                        .Select(t => t.TaskCode)
                        .ToList();

            int maxNum = 0;
            foreach (var c in codes)
                if (int.TryParse(c.TrimStart('#'), out int n) && n > maxNum) maxNum = n;

            return "#" + (maxNum + 1).ToString("0000");
        }

        // Ajax: اعضای پروژه
        [HttpGet]
        public JsonResult MembersOfProject(int projectId)
        {
            var me = CurrentUser();
            if (me == null) return Json(new { ok = false }, JsonRequestBehavior.AllowGet);

            var project = _uow.Projects.GetById(projectId);
            if (project == null || project.CreatedBy != me.Id)
                return Json(new { ok = false }, JsonRequestBehavior.AllowGet);

            var users = _uow.ProjectMembers.GetAll()
                .Where(pm => pm.ProjectId == projectId)
                .Select(pm => new { pm.UserId, FullName = pm.Users.FullName })
                .OrderBy(x => x.FullName)
                .ToList();

            return Json(new { ok = true, users }, JsonRequestBehavior.AllowGet);
        }

        // ---------- Index با فیلتر ----------
        public ActionResult Index(int? projectId, string status, string q)
        {
            var me = CurrentUser();
            if (me == null) return HttpNotFound();

            var query = _uow.Tasks.GetAllIncluding(t => t.Projects, t => t.Users)
                         .Where(t => t.Projects.CreatedBy == me.Id);

            if (projectId.HasValue)
                query = query.Where(t => t.ProjectId == projectId.Value);

            if (!string.IsNullOrWhiteSpace(status))
            {
                var st = status.Trim().ToLower();
                query = query.Where(t => (t.Status ?? "").ToLower() == st);
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                var ql = q.Trim().ToLower();
                query = query.Where(t =>
                    (t.Title ?? "").ToLower().Contains(ql) ||
                    (t.Description ?? "").ToLower().Contains(ql) ||
                    (t.TaskCode ?? "").ToLower().Contains(ql) ||
                    (t.Users.FullName ?? "").ToLower().Contains(ql) ||
                    (t.Projects.Name ?? "").ToLower().Contains(ql));
            }

            var tasks = query.OrderByDescending(t => t.CreatedDate).ToList();

            var myProjects = _uow.Projects.GetAll()
                              .Where(p => p.CreatedBy == me.Id)
                              .OrderBy(p => p.Name)
                              .ToList();

            ViewBag.ProjectId = new SelectList(myProjects, "Id", "Name", projectId);
            ViewBag.Status = status;
            ViewBag.Q = q;

            return View(tasks);
        }

        // ---------- Create ----------
        [HttpGet]
        public ActionResult Create()
        {
            var me = CurrentUser();
            if (me == null) return HttpNotFound();

            RebindFormBags(me.Id, null, null);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Tasks model, string TimeLimitText)
        {
            var me = CurrentUser();
            if (me == null) return HttpNotFound();

            // امنیت پروژه
            var project = _uow.Projects.GetById(model.ProjectId);
            if (project == null || project.CreatedBy != me.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            // TimeLimit: اگر TimeLimitText داری از اون؛ وگرنه EditorFor(TimeLimitHours) هم قابل استفاده است
            if (!string.IsNullOrWhiteSpace(TimeLimitText))
            {
                if (TimeSpan.TryParse(TimeLimitText, out var ts)) model.TimeLimitHours = ts;
                else ModelState.AddModelError("TimeLimitText", "فرمت زمان معتبر نیست (مثلاً 02:30).");
            }

            // مسئول باید عضو پروژه باشد
            bool isMember = _uow.ProjectMembers.GetAll()
                              .Any(pm => pm.ProjectId == model.ProjectId && pm.UserId == model.AssignedTo);
            if (!isMember)
                ModelState.AddModelError("AssignedTo", "کاربر انتخابی عضو این پروژه نیست.");

            // یکتایی TaskCode (اگر کاربر پر کرد)
            if (!string.IsNullOrWhiteSpace(model.TaskCode))
            {
                var code = model.TaskCode.Trim();
                bool exists = _uow.Tasks.GetAll().Any(t => t.TaskCode == code);
                if (exists) ModelState.AddModelError("TaskCode", "این کد تسک قبلاً ثبت شده است.");
            }
            else
            {
                // اگر خالی بود خودکار بساز
                model.TaskCode = GenerateNextTaskCode();
            }

            if (!ModelState.IsValid)
            {
                RebindFormBags(me.Id, model.ProjectId, model.AssignedTo);
                return View(model);
            }

            model.CreatedDate = DateTime.Now;
            model.Status = string.IsNullOrWhiteSpace(model.Status) ? "Open" : model.Status.Trim();

            try
            {
                _uow.Tasks.Insert(model);
                _uow.Complete();
            }
            catch (DbUpdateException ex)
            {
                var sql = ex.InnerException?.InnerException as SqlException;
                if (sql != null && (sql.Number == 2627 || sql.Number == 2601)) // unique violation
                {
                    ModelState.AddModelError("TaskCode", "کد تسک تکراری است. لطفاً کد دیگری انتخاب کنید.");
                    RebindFormBags(me.Id, model.ProjectId, model.AssignedTo);
                    return View(model);
                }
                throw;
            }

            TempData["Success"] = "✅ تسک با موفقیت ایجاد شد.";
            return RedirectToAction("Index");
        }

        // ---------- Edit ----------
        [HttpGet]
        public ActionResult Edit(int id)
        {
            var me = CurrentUser();
            if (me == null) return new HttpUnauthorizedResult();

            var task = _uow.Tasks
                           .GetAllIncluding(t => t.Projects, t => t.Users)
                           .FirstOrDefault(t => t.Id == id);
            if (task == null) return HttpNotFound();

            if (task.Projects == null || task.Projects.CreatedBy != me.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            RebindFormBags(me.Id, task.ProjectId, task.AssignedTo);
            ViewBag.StatusList = new SelectList(new[] { "Open", "InProgress", "PendingReview", "Done" }, task.Status);

            return View(task);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, string TimeLimitText, string Status)
        {
            var me = CurrentUser();
            if (me == null) return new HttpUnauthorizedResult();

            var existing = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                     .FirstOrDefault(t => t.Id == id);
            if (existing == null) return HttpNotFound();

            // امنیت: فقط صاحب پروژه
            if (existing.Projects == null || existing.Projects.CreatedBy != me.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            // زمان مجاز (اختیاری، ولی اگر آمده باید valid باشد)
            if (!string.IsNullOrWhiteSpace(TimeLimitText))
            {
                TimeSpan ts;
                if (TimeSpan.TryParse(TimeLimitText, out ts))
                    existing.TimeLimitHours = ts;
                else
                {
                    ModelState.AddModelError("TimeLimitText", "فرمت زمان معتبر نیست (مثلاً 02:30).");
                }
            }

            // وضعیت با رعایت ورک‌فلو
            var allowed = new[] { "Open", "InProgress", "PendingReview", "Done" };
            if (!string.IsNullOrWhiteSpace(Status))
            {
                var s = Status.Trim();
                if (!allowed.Contains(s))
                {
                    ModelState.AddModelError("Status", "وضعیت انتخابی معتبر نیست.");
                }
                else
                {
                    if (s.Equals("Done", StringComparison.OrdinalIgnoreCase))
                    {
                        var subs = _uow.SubTasks.GetByTask(existing.Id).ToList();
                        if (subs.Any() && subs.Any(x => !x.IsCompleted))
                            ModelState.AddModelError("Status", "تا وقتی همهٔ زیرتسک‌ها کامل نشوند، وضعیت Done مجاز نیست.");
                    }
                    if (ModelState.IsValid)
                        existing.Status = s;
                }
            }

            if (!ModelState.IsValid)
            {
                // برای نمایش دوباره‌ی فرم
                ViewBag.StatusList = new SelectList(allowed, existing.Status);
                return View(existing);
            }

            _uow.Tasks.Update(existing);
            _uow.Complete();

            TempData["Success"] = "✅ تغییرات ذخیره شد.";
            return RedirectToAction("Index");
        }


        // ---------- Review ----------
        [HttpGet]
        public ActionResult Review(int id)
        {
            var me = CurrentUser();
            if (me == null) return HttpNotFound();

            var task = _uow.Tasks.GetAllIncluding(t => t.Projects, t => t.Users)
                                 .FirstOrDefault(t => t.Id == id);
            if (task == null) return HttpNotFound();

            if (task.Projects == null || task.Projects.CreatedBy != me.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            var subs = _uow.SubTasks.GetByTask(id).ToList();
            ViewBag.Subs = subs;
            ViewBag.AllDone = subs.Count == 0 || subs.All(s => s.IsCompleted);

            return View(task);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(int id)
        {
            var me = CurrentUser();
            if (me == null) return HttpNotFound();

            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == id);
            if (task == null) return HttpNotFound();

            if (task.Projects == null || task.Projects.CreatedBy != me.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            var subs = _uow.SubTasks.GetByTask(id).ToList();
            if (subs.Any() && subs.Any(s => !s.IsCompleted))
            {
                TempData["Warning"] = "⚠️ هنوز برخی زیرتسک‌ها کامل نشده‌اند. امکان تأیید نیست.";
                return RedirectToAction("Review", new { id });
            }

            task.Status = "Done";
            _uow.Tasks.Update(task);
            _uow.Complete();

            TempData["Success"] = "🎉 تسک تأیید شد و به حالت Done رفت.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reject(int id, string reason)
        {
            var me = CurrentUser();
            if (me == null) return HttpNotFound();

            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == id);
            if (task == null) return HttpNotFound();

            if (task.Projects == null || task.Projects.CreatedBy != me.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            task.Status = "InProgress"; // یا "Open"
            _uow.Tasks.Update(task);
            _uow.Complete();

            TempData["Warning"] = $"⛔ تسک رد شد. {(string.IsNullOrWhiteSpace(reason) ? "" : "دلیل: " + reason)}";
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
