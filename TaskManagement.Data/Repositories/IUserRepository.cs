using System.Collections.Generic;
using TaskManagement.Data.Enums;

namespace TaskManagement.Data.Repositories
{
    public interface IUserRepository : IGenericRepository<Users>
    {
        Users GetByUsername(string username);
        IEnumerable<Users> GetUsersByRole(UserRole role);
        IEnumerable<Users> GetAdmins(); // متد اختصاصی برای مدیرها
    }
}
