using System.Collections.Generic;
using System.Linq;
using TaskManagement.Data.Enums;
using TaskManagement.Data.Repositories;

namespace TaskManagement.Data.Services
{
    public class UserRepository : GenericRepository<Users>, IUserRepository
    {
        public UserRepository(TaskManagementEntities ctx) : base(ctx) { }

        public Users GetByUsername(string username)
        {
            return _set.FirstOrDefault(u => u.Username == username);
        }

        public IEnumerable<Users> GetUsersByRole(UserRole role)
        {
            return _set.Where(u => u.RoleEnum == role).ToList();
        }

        public IEnumerable<Users> GetAdmins()
        {
            return GetUsersByRole(UserRole.Admin);
        }
    }
}
