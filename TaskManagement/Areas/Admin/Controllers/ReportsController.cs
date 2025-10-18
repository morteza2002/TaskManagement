// Areas/Admin/Controllers/ReportsController.cs

using System.Configuration;
using System.Data.Entity.Core.EntityClient; // EF6
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;

using Stimulsoft.Report;
using Stimulsoft.Report.Dictionary;
// توجه: عمداً از Stimulsoft.Report.Mvc استفاده نمی‌کنیم تا ارورهای Viewer حذف شوند.

using TaskManagement.Data;
using TaskManagement.Services.Reports;

namespace TaskManagement.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly IProjectReportService _reportService;
        private readonly bool _ownsService;

        // بدون DI
        public ReportsController()
        {
            var db = new TaskManagementEntities();
            _reportService = new ProjectReportService(db);
            _ownsService = true;
        }

        // با DI
        public ReportsController(IProjectReportService reportService)
        {
            _reportService = reportService;
            _ownsService = false;
        }

        // ---------- گزارش Razor قدیمی (برای سازگاری) ----------
        public async Task<ActionResult> Project(int id)
        {
            var model = await _reportService.BuildAsync(id);
            if (model == null) return HttpNotFound();
            return View(model);
        }

        public async Task<ActionResult> ProjectPdf(int id)
        {
            var model = await _reportService.BuildAsync(id);
            if (model == null) return HttpNotFound();

            var html = RenderRazorViewToString("Project", model);
            var bytes = Encoding.UTF8.GetBytes(html);
            return File(bytes, "text/html; charset=utf-8", $"Project-{model.ProjectId}.html");
        }

        private string RenderRazorViewToString(string viewName, object model)
        {
            ViewData.Model = model;
            using (var sw = new StringWriter())
            {
                var viewResult = ViewEngines.Engines.FindView(ControllerContext, viewName, null);
                var viewContext = new ViewContext(ControllerContext, viewResult.View, ViewData, TempData, sw);
                viewResult.View.Render(viewContext, sw);
                viewResult.ViewEngine.ReleaseView(ControllerContext, viewResult.View);
                return sw.GetStringBuilder().ToString();
            }
        }

        // ---------- گزارش Stimulsoft از فایل .mrt (بدون MVC Viewer) ----------
        // صفحهٔ ساده برای نمایش گزارش در iframe
        public ActionResult ProjectSummary(int id)
        {
            ViewBag.ProjectId = id;
            return View(); // Areas/Admin/Views/Reports/ProjectSummary.cshtml
        }

        // خروجی PDF (پیشنهادی برای Preview داخل iframe)
        public ActionResult ProjectSummaryPdf(int id)
        {
            var report = SetupAndRenderReport(id);

            using (var ms = new MemoryStream())
            {
                report.ExportDocument(Stimulsoft.Report.StiExportFormat.Pdf, ms);
                ms.Position = 0;
                return File(ms.ToArray(), "application/pdf", $"Project-{id}.pdf");
            }
        }

        // خروجی HTML (ساده؛ بدون تنظیمات خاص نسخه‌های جدید)
        public ActionResult ProjectSummaryHtml(int id)
        {
            var report = SetupAndRenderReport(id);

            using (var ms = new MemoryStream())
            {
                // در نسخه‌های قدیمی همین کافی است؛ از تنظیمات جدید استفاده نمی‌کنیم
                report.ExportDocument(Stimulsoft.Report.StiExportFormat.Html, ms);
                ms.Position = 0;
                var html = Encoding.UTF8.GetString(ms.ToArray());
                return Content(html, "text/html; charset=utf-8");
            }
        }

        // Helper: لود .mrt، ست کردن کانکشن و ProjectId و Render
        private StiReport SetupAndRenderReport(int projectId)
        {
            var report = new StiReport();
            report.Load(Server.MapPath("~/Reports/ProjectSummary.mrt"));

            // اگر نام Database در دیکشنری چیز دیگری است، همین‌جا عوضش کن
            var sqlConn = GetSqlConnectionString();
            var db = report.Dictionary.Databases["Connection1"] as StiSqlDatabase;
            if (db != null && !string.IsNullOrWhiteSpace(sqlConn))
                db.ConnectionString = sqlConn;

            // متغیر ProjectId (امضای سازگار با نسخه قدیمی)
            if (report.Dictionary.Variables.Contains("ProjectId"))
            {
                report.Dictionary.Variables["ProjectId"].ValueObject = projectId;
            }
            else
            {
                // ⚠️ دقت کن: در نسخه‌های قدیمی سازندهٔ StiVariable این شکلی است
                var v = new StiVariable("ProjectId", typeof(int)) { ValueObject = projectId };
                report.Dictionary.Variables.Add(v);
            }

            // Render گزارش (false یعنی بدون show progress)
            report.Render(false);
            return report;
        }

        // استخراج Provider ConnectionString از EF6
        private static string GetSqlConnectionString()
        {
            var cs = ConfigurationManager.ConnectionStrings["TaskManagementEntities"];
            if (cs == null) return null;

            try
            {
                var e = new EntityConnectionStringBuilder(cs.ConnectionString);
                return e.ProviderConnectionString; // Data Source=...;Initial Catalog=...
            }
            catch
            {
                return cs.ConnectionString;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _ownsService && _reportService is System.IDisposable d)
                d.Dispose();
            base.Dispose(disposing);
        }
    }
}
