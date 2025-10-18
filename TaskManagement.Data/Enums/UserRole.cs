using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaskManagement.Data.Enums
{
    public enum UserRole
    {
        [System.ComponentModel.DataAnnotations.Display(Name = "مدیر سیستم")]
        Admin = 1,

        [System.ComponentModel.DataAnnotations.Display(Name = "مدیر فنی")]
        TechnicalManager = 2,

        [System.ComponentModel.DataAnnotations.Display(Name = "کاربر")]
        User = 3
    }
}
