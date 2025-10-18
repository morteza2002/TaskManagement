using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;
using TaskManagement.Data.Enums;
using TaskManagement.Helpers;

namespace TaskManagement.Areas.Admin.Controllers
{
    [CustomAuthorize(UserRole.Admin)]
    public class DashboardController : Controller
    {
        private readonly UnitOfWork _uow = new UnitOfWork(new TaskManagementEntities());

        public ActionResult Index()
        {
            ViewBag.Title = "داشبورد مدیریت";

            // -------- KPI ها --------
            var allTasks = _uow.Tasks.GetAll().Select(t => new { t.Status }).ToList();
            Func<string, string> Norm = s => string.IsNullOrEmpty(s) ? "" :
                s.Replace(" ", "").Replace("‌", "").Replace("\u200c", "").ToLowerInvariant();

            ViewBag.UsersCount = _uow.Users.GetAll().Count();
            ViewBag.ProjectsCount = _uow.Projects.GetAll().Count();
            ViewBag.DoneTasks = allTasks.Count(t => Norm(t.Status) == "done" || Norm(t.Status) == "انجامشد" || Norm(t.Status) == "انجام‌شده" || Norm(t.Status) == "کامل");
            ViewBag.OpenTasks = allTasks.Count(t =>
            {
                var s = Norm(t.Status);
                return s == "open" || s == "باز" || s == "inprogress" || s == "درحالانجام" || s == "pendingreview" || s == "درانتظارتایید";
            });

            // -------- نمودار: تعداد پروژه‌های هر مدیر فنی --------
            // خواندن کاربران
            var users = _uow.Users.GetAll()
                .Select(u => new { u.Id, u.FullName, u.Username, u.Role, u.JobTitle })
                .ToList();

            // نقش مدیر فنی هم برای رشته و هم برای عدد کار کند
            Func<object, bool> IsTechRole = roleObj =>
            {
                if (roleObj == null) return false;

                // اگر عددی بود
                int num;
                if (int.TryParse(roleObj.ToString(), out num))
                    return num == (int)UserRole.TechnicalManager;

                // اگر متنی بود
                var r = roleObj.ToString().Trim();
                return r.Equals("TechnicalManager", StringComparison.OrdinalIgnoreCase)
                    || r.Equals("TechManager", StringComparison.OrdinalIgnoreCase)
                    || r.Equals("مدیر فنی", StringComparison.OrdinalIgnoreCase)
                    || r.Equals("مدیرفنی", StringComparison.OrdinalIgnoreCase);
            };

            // مدیران فنی (بر اساس Role یا عنوان شغلی)
            var managers = users
                .Where(u => IsTechRole(u.Role) || Norm(u.JobTitle).Contains("مدیرفنی"))
                .ToList();

            // عضویت‌ها (UserId - ProjectId)
            var memberships = _uow.ProjectMembers.GetAll()
                .Select(pm => new { pm.UserId, pm.ProjectId })
                .ToList();

            // اگر هیچ مدیری پیدا نشد، از همهٔ کاربرانی که در هر پروژه‌ای عضو هستند استفاده کن (Fallback)
            if (managers.Count == 0)
            {
                var memberIds = new HashSet<int>(memberships.Select(m => m.UserId));
                managers = users.Where(u => memberIds.Contains(u.Id)).ToList();
            }

            // اگر باز هم کسی نبود (واقعاً دیتایی نداریم)، خروج graceful
            var labels = new List<string>();
            var values = new List<int>();

            if (managers.Count > 0)
            {
                // Lookup شمارش پروژه‌های هر مدیر
                var projectCountByUser = memberships
                    .GroupBy(m => m.UserId)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.ProjectId).Distinct().Count());

                foreach (var m in managers)
                {
                    var name = !string.IsNullOrWhiteSpace(m.FullName) ? m.FullName : m.Username;
                    labels.Add(name);

                    int cnt;
                    values.Add(projectCountByUser.TryGetValue(m.Id, out cnt) ? cnt : 0);
                }
            }

            ViewBag.ChartLabels = labels;
            ViewBag.ChartValues = values;

            return View();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
