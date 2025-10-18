using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaskManagement.Data.Repositories
{
    public interface IProjectMemberRepository : IGenericRepository<ProjectMembers>
    {
        // خاص
        IEnumerable<ProjectMembers> GetMembersByProjectId(int projectId);
        IEnumerable<ProjectMembers> GetProjectsByUserId(int userId);

        bool IsUserInProject(int userId, int projectId);
    }
}
