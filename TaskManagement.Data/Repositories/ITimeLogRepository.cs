using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaskManagement.Data.Repositories
{
    public interface ITimeLogRepository : IGenericRepository<TimeLogs>
    {
        // خاص
        IEnumerable<TimeLogs> GetLogsByTaskId(int taskId);
        IEnumerable<TimeLogs> GetLogsByUserId(int userId);
        IEnumerable<TimeLogs> GetLogsByDateRange(DateTime start, DateTime end);
        int GetTotalHoursByUserId(int userId);
    }
}
