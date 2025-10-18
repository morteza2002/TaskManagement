using System;
using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;

namespace TaskManagement.Areas.Manager.Controllers
{
    [Authorize(Roles = "TechnicalManager")]
    public class ManagerSubTasksController : Controller
    {
        private readonly UnitOfWork _uow;

        public ManagerSubTasksController()
        {
            _uow = new UnitOfWork(new TaskManagementEntities());
        }

        // لیست زیرتسک‌ها
        public ActionResult Index(int taskId)
        {
            var currentUser = _uow.Users.GetAll().FirstOrDefault(u => u.Username == User.Identity.Name);
            if (currentUser == null) return HttpNotFound();

            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == taskId);

            if (task == null || task.Projects.CreatedBy != currentUser.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            var subs = _uow.SubTasks.GetByTask(taskId).ToList();

            ViewBag.Task = task; // برای نمایش عنوان تسک
            return View(subs);
        }

        // ساخت زیرتسک
        public ActionResult Create(int taskId)
        {
            var currentUser = _uow.Users.GetAll().FirstOrDefault(u => u.Username == User.Identity.Name);
            if (currentUser == null) return HttpNotFound();

            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == taskId);

            if (task == null || task.Projects.CreatedBy != currentUser.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            ViewBag.TaskId = taskId;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(SubTasks model)
        {
            var currentUser = _uow.Users.GetAll().FirstOrDefault(u => u.Username == User.Identity.Name);
            if (currentUser == null) return HttpNotFound();

            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == model.TaskId);

            if (task == null || task.Projects.CreatedBy != currentUser.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            if (!ModelState.IsValid)
                return View(model);

            _uow.SubTasks.Insert(model);
            _uow.Complete();

            return RedirectToAction("Index", new { taskId = model.TaskId });
        }

        // ویرایش
        public ActionResult Edit(int id)
        {
            var sub = _uow.SubTasks.GetById(id);
            if (sub == null) return HttpNotFound();

            var currentUser = _uow.Users.GetAll().FirstOrDefault(u => u.Username == User.Identity.Name);
            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == sub.TaskId);

            if (task == null || task.Projects.CreatedBy != currentUser.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            return View(sub);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(SubTasks model)
        {
            var existing = _uow.SubTasks.GetById(model.Id);
            if (existing == null) return HttpNotFound();

            var currentUser = _uow.Users.GetAll().FirstOrDefault(u => u.Username == User.Identity.Name);
            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == existing.TaskId);

            if (task == null || task.Projects.CreatedBy != currentUser.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            if (!ModelState.IsValid) return View(model);

            existing.Title = model.Title;
            existing.IsCompleted = model.IsCompleted;

            _uow.SubTasks.Update(existing);
            _uow.Complete();

            return RedirectToAction("Index", new { taskId = existing.TaskId });
        }

        // حذف
        public ActionResult Delete(int id)
        {
            var sub = _uow.SubTasks.GetById(id);
            if (sub == null) return HttpNotFound();

            var currentUser = _uow.Users.GetAll().FirstOrDefault(u => u.Username == User.Identity.Name);
            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == sub.TaskId);

            if (task == null || task.Projects.CreatedBy != currentUser.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            return View(sub);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var sub = _uow.SubTasks.GetById(id);
            if (sub == null) return HttpNotFound();

            var currentUser = _uow.Users.GetAll().FirstOrDefault(u => u.Username == User.Identity.Name);
            var task = _uow.Tasks.GetAllIncluding(t => t.Projects)
                                 .FirstOrDefault(t => t.Id == sub.TaskId);

            if (task == null || task.Projects.CreatedBy != currentUser.Id)
                return new HttpUnauthorizedResult("⛔ دسترسی غیرمجاز");

            int taskId = sub.TaskId;
            _uow.SubTasks.Delete(id);
            _uow.Complete();

            return RedirectToAction("Index", new { taskId });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
