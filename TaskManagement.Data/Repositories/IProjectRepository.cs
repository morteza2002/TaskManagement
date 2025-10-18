using System.Collections.Generic;
using TaskManagement.Data;  // برای Projects
                            
namespace TaskManagement.Data.Repositories
{
    public interface IProjectRepository : IGenericRepository<Projects>
    {
        // ویژگی‌های خاص پروژه
    
        IEnumerable<Projects> GetProjectsByUserId(int userId);
        Projects GetProjectWithMembers(int projectId);
    }
}
