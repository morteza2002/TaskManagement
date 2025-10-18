using System.Collections.Generic;
using System.Linq;
using System.Data.Entity; // برای Include
using TaskManagement.Data;
using TaskManagement.Data.Repositories;

namespace TaskManagement.Data.Services
{
    public class ProjectRepository : GenericRepository<Projects>, IProjectRepository
    {
        public ProjectRepository(TaskManagementEntities ctx) : base(ctx) { }

        public IEnumerable<Projects> GetProjectsByUserId(int userId)
        {
            return _set
                .Where(p => p.ProjectMembers.Any(m => m.UserId == userId))
                .ToList();
        }

        public Projects GetProjectWithMembers(int projectId)
        {
            return _set
                .Include(p => p.ProjectMembers)
                .FirstOrDefault(p => p.Id == projectId);
        }
    }
}
