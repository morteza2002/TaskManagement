using System.Collections.Generic;
using System.Linq;
using TaskManagement.Data.Repositories;

namespace TaskManagement.Data.Services
{
    public class ProjectMemberRepository : GenericRepository<ProjectMembers>, IProjectMemberRepository
    {
        public ProjectMemberRepository(TaskManagementEntities ctx) : base(ctx) { }

        public IEnumerable<ProjectMembers> GetMembersByProjectId(int projectId)
        {
            return _set.Where(pm => pm.ProjectId == projectId).ToList();
        }

        public IEnumerable<ProjectMembers> GetProjectsByUserId(int userId)
        {
            return _set.Where(pm => pm.UserId == userId).ToList();
        }

        public bool IsUserInProject(int userId, int projectId)
        {
            return _set.Any(pm => pm.UserId == userId && pm.ProjectId == projectId);
        }
    }
}
