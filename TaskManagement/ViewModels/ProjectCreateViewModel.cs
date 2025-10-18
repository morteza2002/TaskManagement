using System.Collections.Generic;
using System.Web.Mvc;

namespace TaskManagement.ViewModels
{
    public class ProjectCreateViewModel
    {
        public string Name { get; set; }
        public string Description { get; set; }

        // اعضای انتخاب شده
        public List<int> SelectedUserIds { get; set; }

        // لیست یوزرها برای نمایش
        public IEnumerable<SelectListItem> Users { get; set; }
    }
}
