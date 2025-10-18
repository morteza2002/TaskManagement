using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;
using TaskManagement.Data.Enums;

namespace TaskManagement.Areas.TechnicalManager.Controllers
{
    [Authorize(Roles = nameof(UserRole.TechnicalManager) + "," + nameof(UserRole.Admin))]
    public class DashboardController : Controller
    {
        private readonly UnitOfWork _uow = new UnitOfWork(new TaskManagementEntities());

        public ActionResult Index()
        {
            var uid = GetUserId();

            // پروژه‌هایی که مدیر فنی ایجاد کرده یا عضو آنهاست
            var myProjectIds = _uow.Projects.GetAllIncluding(p => p.ProjectMembers)
                                .Where(p => p.CreatedBy == uid || p.ProjectMembers.Any(m => m.UserId == uid))
                                .Select(p => p.Id)
                                .ToList();

            // تسک‌های داخل پروژه‌های من یا تسک‌هایی که به خودم Assign شده
            var myTasks = _uow.Tasks.GetAllIncluding(t => t.Users, t => t.Projects)
                           .Where(t => t.AssignedTo == uid || myProjectIds.Contains(t.ProjectId));

            // KPI ها
            ViewBag.ProjectCount = myProjectIds.Count;
            ViewBag.TaskCount = myTasks.Count();

            // وضعیت‌ها (فارسی/انگلیسی هر دو پوشش داده شود)
            var openStatuses = new[] { "باز", "درحال انجام", "در انتظار تایید", "Open", "InProgress", "PendingReview" };
            var doneStatuses = new[] { "بسته", "Done", "انجام‌شده", "انجام شده" };

            ViewBag.OpenTasks = myTasks.Count(t => openStatuses.Contains((t.Status ?? "").Trim()));
            ViewBag.DoneTasks = myTasks.Count(t => doneStatuses.Contains((t.Status ?? "").Trim()));

            // --------- داده‌های نمودار (فقط کاربران عادی) ----------
            // کاربران عادی که در محدوده‌ی پروژه/تسک‌های من کار دارند
            var normalUsers = _uow.Users.GetAll()
                .Where(u => u.Role == (int)UserRole.User)
                .Select(u => new { u.Id, Name = (u.FullName ?? u.Username) })
                .ToList();

            // Snapshot از تسک‌های محدوده برای محاسبات (N+1 نداشته باشیم)
            var tasksSnapshot = myTasks
                .Select(t => new { t.AssignedTo, Status = (t.Status ?? "").Trim() })
                .ToList();

            // فقط کاربرانی که حداقل ۱ تسک در این محدوده دارند
            normalUsers = normalUsers
                .Where(u => tasksSnapshot.Any(t => t.AssignedTo == u.Id))
                .ToList();

            var labels = new List<string>();
            var values = new List<int>();

            foreach (var u in normalUsers)
            {
                var userTasks = tasksSnapshot.Where(t => t.AssignedTo == u.Id);
                int total = userTasks.Count();
                int done = userTasks.Count(t => doneStatuses.Contains(t.Status));

                int percent = total == 0 ? 0 : (int)Math.Round(100.0 * done / total);
                if (percent < 0) percent = 0;
                if (percent > 100) percent = 100;

                labels.Add(u.Name);
                values.Add(percent);
            }

            ViewBag.ChartLabels = labels;
            ViewBag.ChartValues = values;

            return View();
        }

        private int GetUserId()
        {
            if (Session["UserId"] is int i) return i;
            int.TryParse(User.Identity.Name, out i);
            return i;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
