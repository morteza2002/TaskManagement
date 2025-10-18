using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using TaskManagement.Data;

namespace TaskManagement.Areas.TechnicalManager.Controllers
{
    [Authorize(Roles = "TechnicalManager,Admin")]
    public class ReviewController : Controller
    {
        private readonly UnitOfWork _uow;
        public ReviewController()
        {
            _uow = new UnitOfWork(new TaskManagementEntities());
        }

        // وضعیت زیرتسک‌ها در یک پروژه، قابل فیلتر به یک کاربر خاص
        public ActionResult SubTasksStatus(int projectId, int? userId)
        {
            // فقط پروژه‌هایی که مدیر فنی ساخته را ببیند (اگر ادمین نیست)
            if ((string)Session["Role"] == "TechnicalManager")
            {
                int me = (int)Session["UserId"];
                var project = _uow.Projects.GetById(projectId);
                if (project == null || project.CreatedBy != me) return new HttpUnauthorizedResult();
            }

            var tasks = _uow.Tasks.GetAll()
                          .Where(t => t.ProjectId == projectId &&
                                      (!userId.HasValue || t.AssignedTo == userId.Value))
                          .ToList();

            var vm = tasks.Select(t =>
            {
                var subs = _uow.SubTasks.GetByTask(t.Id).ToList();
                int total = subs.Count;
                int done = subs.Count(s => s.IsCompleted);
                int remaining = total - done;
                int percent = total == 0 ? 100 : (int)System.Math.Round((done * 100.0) / total);

                return new TaskSubSummaryVM
                {
                    TaskId = t.Id,
                    TaskTitle = t.Title,
                    AssignedUserId = t.AssignedTo,
                    AssignedUsername = _uow.Users.GetById(t.AssignedTo)?.Username ?? "-",

                    Total = total,
                    Done = done,
                    Remaining = remaining,
                    Percent = percent
                };
            }).OrderByDescending(x => x.Percent).ToList();

            ViewBag.Project = _uow.Projects.GetById(projectId);
            ViewBag.FilterUserId = userId;
            return View(vm);
        }
    }

    public class TaskSubSummaryVM
    {
        public int TaskId { get; set; }
        public string TaskTitle { get; set; }
        public int? AssignedUserId { get; set; }
        public string AssignedUsername { get; set; }
        public int Total { get; set; }
        public int Done { get; set; }
        public int Remaining { get; set; }
        public int Percent { get; set; }
    }
}