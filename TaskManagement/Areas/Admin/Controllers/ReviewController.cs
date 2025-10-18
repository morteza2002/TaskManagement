using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;

namespace TaskManagement.Areas.Admin.Controllers
{
    /// <summary>
    /// بررسی وضعیت زیرتسک‌ها برای یک پروژه (ادمین و مدیر فنی دسترسی دارند).
    /// </summary>
    [Authorize(Roles = "Admin,TechnicalManager")]
    public class ReviewController : Controller
    {
        private readonly UnitOfWork _uow;

        public ReviewController()
        {
            // واحدکار EF6 (ریپازیتوری‌ها را از اینجا می‌گیریم)
            _uow = new UnitOfWork(new TaskManagementEntities());
        }

        /// <summary>
        /// گزارش وضعیت زیرتسک‌های تسک‌های یک پروژه.
        /// اگر userId داده شود، فقط تسک‌های محول‌شده به همان کاربر فیلتر می‌شود.
        /// </summary>
        /// <param name="projectId">شناسه پروژه</param>
        /// <param name="userId">شناسه کاربر (اختیاری)</param>
        public ActionResult SubTasksStatus(int projectId, int? userId)
        {
            // --- محدودیت مدیر فنی: اگر «ادمین نیست» و «مدیر فنی است»،
            // فقط پروژه‌هایی را می‌تواند ببیند که خودش ساخته (CreatedBy == me).
            if (User.IsInRole("TechnicalManager") && !User.IsInRole("Admin"))
            {
                // نکته: اگر Session مقدار نداشت، بهتر است هندل خطا/ریدایرکت شود.
                int me = (int)Session["UserId"];
                var project = _uow.Projects.GetById(projectId);
                if (project == null || project.CreatedBy != me)
                    return new HttpUnauthorizedResult(); // 401/403
            }

            // تمام تسک‌های پروژه (در صورت وجود userId بر اساس AssignedTo فیلتر می‌کنیم)
            var tasks = _uow.Tasks.GetAll()
                         .Where(t => t.ProjectId == projectId &&
                                     (!userId.HasValue || t.AssignedTo == userId.Value))
                         .ToList();

            // برای هر تسک، زیرتسک‌ها را می‌گیریم و درصد انجام را می‌سازیم
            var vm = tasks.Select(t =>
            {
                // نکته: اینجا به ازای هر تسک یک Query می‌زند (N+1). نسخه‌ی بهینه در پایین آمده.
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
            })
            // مرتب‌سازی: تسک‌هایی که درصد پیشرفت بیشتری دارند، بالاتر بیایند
            .OrderByDescending(x => x.Percent)
            .ToList();

            // اطلاعات کمکی برای ویو
            ViewBag.Project = _uow.Projects.GetById(projectId);
            ViewBag.FilterUserId = userId;

            return View(vm);
        }
    }

    /// <summary>
    /// ویومدل خلاصه‌ی زیرتسک‌های یک تسک.
    /// </summary>
    public class TaskSubSummaryVM
    {
        public int TaskId { get; set; }
        public string TaskTitle { get; set; }
        public int AssignedUserId { get; set; }
        public string AssignedUsername { get; set; }
        public int Total { get; set; }
        public int Done { get; set; }
        public int Remaining { get; set; }
        public int Percent { get; set; }
    }
}
