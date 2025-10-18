using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaskManagement.Data.Repositories
{
    public interface ISubTaskRepository : IGenericRepository<SubTasks>
    {
        IEnumerable<SubTasks> GetByTask(int taskId);
        int GetCompletionPercentByTask(int taskId); // درصد انجام ساب‌تسک‌های یک تسک
    }
}
