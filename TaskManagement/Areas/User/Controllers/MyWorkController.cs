using System;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;
using TaskManagement.Data.Enums;

namespace TaskManagement.Areas.User.Controllers
{
    /// <summary>
    /// پنل کاربر عادی: پروژه‌ها، تسک‌ها، زیرتسک‌ها و تایم‌لاگ‌ها
    /// </summary>
    [Authorize(Roles = "User")]
    public class MyWorkController : Controller
    {
        private readonly UnitOfWork _uow;
        public MyWorkController() { _uow = new UnitOfWork(new TaskManagementEntities()); }

        #region Helpers (مقاوم در برابر پریدن سشن)
        private int GetCurrentUserId()
        {
            if (Session["UserId"] is int sid && sid > 0) return sid;

            var uname = User?.Identity?.Name;
            if (!string.IsNullOrEmpty(uname))
            {
                var u = _uow.Users.GetAll().FirstOrDefault(x => x.Username == uname);
                if (u != null)
                {
                    Session["UserId"] = u.Id;
                    Session["Role"] = (UserRole)u.Role;
                    return u.Id;
                }
            }
            return 0;
        }

        private UserRole GetCurrentRole()
        {
            var r = Session["Role"];
            if (r is UserRole ur) return ur;
            if (r is int i && Enum.IsDefined(typeof(UserRole), i)) return (UserRole)i;
            if (r is string s && Enum.TryParse<UserRole>(s, true, out var parsed)) return parsed;

            var uname = User?.Identity?.Name;
            if (!string.IsNullOrEmpty(uname))
            {
                var u = _uow.Users.GetAll().FirstOrDefault(x => x.Username == uname);
                if (u != null)
                {
                    var role = (UserRole)u.Role;
                    Session["UserId"] = u.Id;
                    Session["Role"] = role;
                    return role;
                }
            }
            return UserRole.User; // پیش‌فرض امن
        }

        private bool IsPower()
            => GetCurrentRole() == UserRole.Admin || GetCurrentRole() == UserRole.TechnicalManager;

        private static double SumHoursOfTaskTimeLogs(TaskManagement.Data.Tasks t)
            => t?.TimeLogs?.Sum(tl => ((tl.EndTime ?? DateTime.Now) - tl.StartTime).TotalHours) ?? 0;
        #endregion

        // ===================== پروژه‌های من =====================
        public ActionResult Index()
        {
            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var projects = _uow.ProjectMembers.GetAll()
                              .Where(pm => pm.UserId == userId)
                              .Select(pm => pm.Projects)
                              .OrderByDescending(p => p.CreatedAt)
                              .ToList();

            return View(projects);
        }

        // ===================== تسک‌های من (همه پروژه‌ها) =====================
        public ActionResult AllTasks(int? projectId = null, string status = null)
        {
            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var myProjectIds = _uow.ProjectMembers.GetAll()
                                  .Where(pm => pm.UserId == userId)
                                  .Select(pm => pm.ProjectId)
                                  .ToList();

            var q = _uow.Tasks
                .GetAllIncluding(t => t.Projects, t => t.SubTasks, t => t.TimeLogs, t => t.Users)
                .Where(t => myProjectIds.Contains(t.ProjectId) && t.AssignedTo == userId);

            if (projectId.HasValue) q = q.Where(t => t.ProjectId == projectId.Value);

            if (!string.IsNullOrWhiteSpace(status))
            {
                var s = status.Trim().ToLower();
                q = q.Where(t => (t.Status ?? "").ToLower() == s);
            }

            var list = q.ToList()
                        .Select(t => new MyTaskVM
                        {
                            TaskId = t.Id,
                            TaskCode = t.TaskCode,
                            Title = t.Title,
                            ProjectId = t.ProjectId,
                            ProjectName = t.Projects?.Name ?? "—",
                            Status = t.Status,
                            CreatedDate = t.CreatedDate,
                            SubTotal = t.SubTasks?.Count ?? 0,
                            SubDone = t.SubTasks?.Count(st => st.IsCompleted) ?? 0,
                            TotalHours = SumHoursOfTaskTimeLogs(t)
                        })
                        .OrderByDescending(x => x.CreatedDate)
                        .ToList();

            var userProjects = _uow.Projects.GetAll()
                                .Where(p => myProjectIds.Contains(p.Id))
                                .Select(p => new { p.Id, p.Name })
                                .ToList();

            ViewBag.Projects = new SelectList(userProjects, "Id", "Name", projectId);
            ViewBag.ProjectId = projectId;
            ViewBag.Status = status;

            return View(list);
        }

        // ===================== تسک‌های یک پروژه (ویوی موجود شما) =====================
        public ActionResult Tasks(int projectId)
        {
            if (projectId <= 0) return RedirectToAction("Index");

            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            bool onlyMine = (GetCurrentRole() == UserRole.User);

            bool isMember = _uow.ProjectMembers.GetAll()
                             .Any(pm => pm.ProjectId == projectId && pm.UserId == userId);
            if (!isMember && !IsPower()) return new HttpUnauthorizedResult();

            var q = _uow.Tasks
                .GetAllIncluding(t => t.Users, t => t.SubTasks, t => t.TimeLogs, t => t.Projects)
                .Where(t => t.ProjectId == projectId);

            if (onlyMine) q = q.Where(t => t.AssignedTo == userId);

            var tasks = q.OrderByDescending(t => t.CreatedDate).ToList();

            ViewBag.ProjectId = projectId;
            ViewBag.ProjectName = _uow.Projects.GetById(projectId)?.Name ?? "—";
            ViewBag.OnlyMine = onlyMine;

            return View(tasks);
        }

        // ===================== زیرتسک‌ها =====================
        public ActionResult SubTasks(int? taskId, int? id)
        {
            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var tid = taskId ?? id;
            if (!tid.HasValue) return HttpNotFound();

            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == tid.Value);
            if (task == null) return HttpNotFound();

            var subs = _uow.SubTasks.GetByTask(tid.Value).ToList();

            ViewBag.TaskId = task.Id;
            ViewBag.TaskTitle = task.Title;
            ViewBag.ProjectId = task.ProjectId;
            ViewBag.ProjectName = task.Projects?.Name;

            return View(subs);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ToggleSubTask(int subTaskId)
        {
            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var sub = _uow.SubTasks.GetById(subTaskId);
            if (sub == null) return HttpNotFound();

            var parentTask = _uow.Tasks.GetById(sub.TaskId);
            if (parentTask == null) return HttpNotFound();

            bool isOwnerAssignee = (parentTask.AssignedTo == userId);
            if (!isOwnerAssignee && !IsPower()) return new HttpUnauthorizedResult();

            sub.IsCompleted = !sub.IsCompleted;
            _uow.SubTasks.Update(sub);
            _uow.Complete();

            TempData["Success"] = sub.IsCompleted ? "✅ زیرتسک تیک شد." : "↩️ تیک زیرتسک برداشته شد.";
            return RedirectToAction("SubTasks", new { taskId = sub.TaskId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult MarkTaskDone(int taskId)
        {
            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var task = _uow.Tasks.GetById(taskId);
            if (task == null) return HttpNotFound();

            bool isOwnerAssignee = (task.AssignedTo == userId);
            if (!isOwnerAssignee && !IsPower())
            {
                TempData["Warning"] = "این تسک متعلق به شما نیست.";
                return RedirectToAction("SubTasks", new { taskId });
            }

            var allSubs = _uow.SubTasks.GetByTask(taskId).ToList();
            int total = allSubs.Count;
            int remaining = total - allSubs.Count(s => s.IsCompleted);

            if (total > 0 && remaining > 0)
            {
                TempData["Warning"] = $"⚠️ هنوز {remaining} از {total} زیرتسک تیک نشده است.";
                return RedirectToAction("SubTasks", new { taskId });
            }

            task.Status = "PendingReview";
            _uow.Tasks.Update(task);
            _uow.Complete();

            TempData["Success"] = "✅ درخواست تأیید مدیر ثبت شد (PendingReview).";
            return RedirectToAction("Tasks", new { projectId = task.ProjectId });
        }

        // ===================== تایم‌لاگ‌ها =====================
        public ActionResult TimeLogs(int taskId)
        {
            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == taskId);
            if (task == null) return HttpNotFound();

            var logs = _uow.TimeLogs.GetAllIncluding(l => l.Users, l => l.Tasks)
                                    .Where(l => l.TaskId == taskId && l.UserId == userId)
                                    .OrderByDescending(l => l.StartTime)
                                    .ToList();

            ViewBag.TaskId = task.Id;
            ViewBag.TaskTitle = task.Title;
            ViewBag.ProjectId = task.ProjectId;
            ViewBag.ProjectName = task.Projects?.Name;

            return View(logs);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Start(int taskId)
        {
            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var task = _uow.Tasks.GetById(taskId);
            if (task == null) return HttpNotFound();

            if (task.AssignedTo != userId && !IsPower())
            {
                TempData["Warning"] = "این تسک به شما تخصیص داده نشده است.";
                return RedirectToAction("TimeLogs", new { taskId });
            }

            var activeLog = _uow.TimeLogs.GetAll()
                              .FirstOrDefault(l => l.TaskId == taskId &&
                                                   l.UserId == userId &&
                                                   l.EndTime == null);
            if (activeLog != null)
            {
                TempData["Warning"] = "⏳ شما یک تایم‌لاگ باز دارید.";
                return RedirectToAction("TimeLogs", new { taskId });
            }

            var log = new TimeLogs
            {
                TaskId = taskId,
                UserId = userId,
                StartTime = DateTime.Now,
                LogDate = DateTime.Now
            };

            _uow.TimeLogs.Insert(log);
            _uow.Complete();

            TempData["Success"] = "▶️ تایم‌لاگ شروع شد.";
            return RedirectToAction("TimeLogs", new { taskId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Stop(int id)
        {
            int userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account", new { area = "" });

            var log = _uow.TimeLogs.GetById(id);
            if (log == null || log.UserId != userId) return HttpNotFound();

            log.EndTime = DateTime.Now;
            _uow.TimeLogs.Update(log);
            _uow.Complete();

            TempData["Success"] = "⏹ تایم‌لاگ متوقف شد.";
            return RedirectToAction("TimeLogs", new { taskId = log.TaskId });
        }

        // ===================== Dispose =====================
        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }

        // ===================== View Models =====================
        public class MyTaskVM
        {
            public int TaskId { get; set; }
            public string TaskCode { get; set; }
            public string Title { get; set; }
            public int ProjectId { get; set; }
            public string ProjectName { get; set; }
            public string Status { get; set; }
            public DateTime CreatedDate { get; set; }
            public int SubTotal { get; set; }
            public int SubDone { get; set; }
            public double TotalHours { get; set; }
        }
    }
}
