using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaskManagement.Data.Repositories
{
    public interface ITaskRepository : IGenericRepository<Tasks>
    {
        // خاص
        IEnumerable<Tasks> GetTasksByProjectId(int projectId);
        IEnumerable<Tasks> GetTasksByUserId(int userId);
        IEnumerable<Tasks> GetCompletedTasks();
    }
}
