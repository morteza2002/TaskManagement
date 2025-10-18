using System.Collections.Generic;
using System.Linq;
using TaskManagement.Data;
using TaskManagement.Data.Repositories;

namespace TaskManagement.Data.Services
{
    public class ReportRepository : GenericRepository<Reports>, IReportRepository
    {
        public ReportRepository(TaskManagementEntities ctx) : base(ctx) { }

        public IEnumerable<Reports> GetByTask(int taskId)
        {
            return _set.Where(r => r.TaskId == taskId).ToList();
        }

        public IEnumerable<Reports> GetByUser(int userId)
        {
            return _set.Where(r => r.UserId == userId).ToList();
        }
    }
}
