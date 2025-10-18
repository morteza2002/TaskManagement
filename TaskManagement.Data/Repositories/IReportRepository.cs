using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaskManagement.Data.Repositories
{
    public interface IReportRepository : IGenericRepository<Reports>
    {
        IEnumerable<Reports> GetByTask(int taskId);
        IEnumerable<Reports> GetByUser(int userId);
    }

}
