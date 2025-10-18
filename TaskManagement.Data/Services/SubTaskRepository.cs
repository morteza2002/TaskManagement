using System.Collections.Generic;
using System.Linq;
using TaskManagement.Data;
using TaskManagement.Data.Repositories;

namespace TaskManagement.Data.Services
{
    public class SubTaskRepository : GenericRepository<SubTasks>, ISubTaskRepository
    {
        public SubTaskRepository(TaskManagementEntities ctx) : base(ctx) { }

        public IEnumerable<SubTasks> GetByTask(int taskId)
        {
            return _set.Where(st => st.TaskId == taskId).ToList();
        }

        public int GetCompletionPercentByTask(int taskId)
        {
            var subTasks = _set.Where(st => st.TaskId == taskId).ToList();
            if (!subTasks.Any())
                return 0;

            int completed = subTasks.Count(st => st.IsCompleted);
            return (int)((completed * 100.0) / subTasks.Count);
        }
    }
}
