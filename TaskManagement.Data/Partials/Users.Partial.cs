using System.ComponentModel.DataAnnotations.Schema;
using TaskManagement.Data.Enums;

namespace TaskManagement.Data
{
    public partial class Users
    {
        [NotMapped] // این پراپرتی فقط برای نمایش و استفاده در کد، نه برای دیتابیس
        public UserRole RoleEnum
        {
            get => (UserRole)Role;
            set => Role = (int)value;
        }
    }
}
