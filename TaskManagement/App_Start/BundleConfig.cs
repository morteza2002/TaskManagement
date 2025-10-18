using System.Web.Optimization;

namespace TaskManagement
{
    public class BundleConfig
    {
        public static void RegisterBundles(BundleCollection bundles)
        {
            // =========================
            //  1) باندل‌های عمومی سایت
            // =========================

            // یک jQuery واحد (از AdminLTE) — از دوبله‌شدن جلوگیری می‌کند
            var jquery = new Bundle("~/bundles/jquery")
                .Include("~/Content/adminlte/plugins/jquery/jquery.min.js");
            jquery.Transforms.Clear(); // دور زدن Minify در توسعه
            bundles.Add(jquery);

            // Bootstrap (نسخه‌ی داخل AdminLTE که Popper را هم دارد)
            var bootstrap = new Bundle("~/bundles/bootstrap")
                .Include("~/Content/adminlte/plugins/bootstrap/js/bootstrap.bundle.min.js");
            bootstrap.Transforms.Clear();
            bundles.Add(bootstrap);

            // jQuery Validate (در صورت نیاز فرم‌ها)
            var jqueryval = new Bundle("~/bundles/jqueryval")
                .Include(
                    "~/Scripts/jquery.validate.min.js",
                    "~/Scripts/jquery.validate.unobtrusive.min.js"
                );
            jqueryval.Transforms.Clear();
            bundles.Add(jqueryval);

            // Modernizr (اختیاری، اگر صفحه‌های قدیمی داری)
            var modernizr = new Bundle("~/bundles/modernizr")
                .Include("~/Scripts/modernizr-2.8.3.js");
            modernizr.Transforms.Clear();
            bundles.Add(modernizr);

            // استایل‌های عمومی (برای صفحات غیرادمین)
            bundles.Add(new StyleBundle("~/Content/css").Include(
                // اگر bootstrap.rtl.min.css نداری، خط زیر را به bootstrap.min.css تغییر بده
                "~/Content/bootstrap.rtl.min.css",
                "~/Content/site.css"
            ));


            // =========================
            //  2) باندل‌های AdminLTE
            // =========================

            // CSS (ترتیب مهم است)
            bundles.Add(new StyleBundle("~/content/adminlte/css").Include(
                // Font Awesome
                "~/Content/adminlte/plugins/fontawesome-free/css/all.min.css",
                // OverlayScrollbars
                "~/Content/adminlte/plugins/overlayScrollbars/css/OverlayScrollbars.min.css",
                // AdminLTE Core
                "~/Content/adminlte/dist/css/adminlte.min.css",
                // RTL (اگر فایل داری؛ اگر نه، این خط را حذف کن)
                "~/Content/adminlte/dist/css/rtl.css"
            ));

            // JS افزونه‌ها و هسته AdminLTE
            var adminlteCore = new Bundle("~/bundles/adminlte/core").Include(
                // OverlayScrollbars
                "~/Content/adminlte/plugins/overlayScrollbars/js/jquery.overlayScrollbars.min.js",
                // AdminLTE
                "~/Content/adminlte/dist/js/adminlte.min.js"
            );
            adminlteCore.Transforms.Clear();
            bundles.Add(adminlteCore);

            // Chart.js (برای چارت داشبورد)
            var charts = new ScriptBundle("~/bundles/adminlte/chart")
                .Include("~/Content/adminlte/plugins/chart.js/Chart.min.js");
            charts.Transforms.Clear();
            bundles.Add(charts);

            // در حالت توسعه، کمینه‌سازی/ترکیب را خاموش نگه دار
            BundleTable.EnableOptimizations = false;

            // (اختیاری) رفتار IgnoreList پیش‌فرض بعضی فایل‌ها را پنهان می‌کند؛ این خط کمک می‌کند .min همواره لحاظ شود
            bundles.IgnoreList.Clear();
        }
    }
}
