using System.Linq;
using System.Web.Mvc;
using TaskManagement.Data;
using TaskManagement.Data.Enums;
using TaskManagement.Helpers;

namespace TaskManagement.Areas.TechnicalManager.Controllers
{
    [CustomAuthorize(UserRole.TechnicalManager)]
    public class ProjectsController : Controller
    {
        private readonly UnitOfWork _uow;

        public ProjectsController()
        {
            _uow = new UnitOfWork(new TaskManagementEntities());
        }

        // GET: TechnicalManager/Projects
        public ActionResult Index()
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account", new { area = "" });
            }

            int userId = (int)Session["UserId"];

            var projects = _uow.Projects.GetAllIncluding(
                p => p.CreatedByUser,
                p => p.ProjectMembers.Select(pm => pm.Users)
            )
            .Where(p => p.CreatedBy == userId);

            return View(projects.ToList());
        }


        public ActionResult Details(int id)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account", new { area = "" });
            }

            int userId = (int)Session["UserId"];

            var project = _uow.Projects.GetAllIncluding(
                p => p.CreatedByUser,
                p => p.ProjectMembers.Select(pm => pm.Users)
            )
            .FirstOrDefault(p => p.Id == id && p.CreatedBy == userId);

            if (project == null) return HttpNotFound();

            return View(project);
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing) _uow.Dispose();
            base.Dispose(disposing);
        }
    }
}
