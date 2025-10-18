using System.Collections.Generic;
using System.Linq;
using System.Data.Entity; // برای Include
using TaskManagement.Data;
using TaskManagement.Data.Repositories;

namespace TaskManagement.Data.Services
{
    public class TaskRepository : GenericRepository<Tasks>, ITaskRepository
    {
        public TaskRepository(TaskManagementEntities ctx) : base(ctx) { }

        public IEnumerable<Tasks> GetTasksByProjectId(int projectId)
        {
            return _set
                .Where(t => t.ProjectId == projectId)
                    .Include(t => t.Users)     // چون AssignedTo → Users
        .Include(t => t.Projects)  // چون ProjectId → Projects
                .ToList();
        }

        public IEnumerable<Tasks> GetTasksByUserId(int userId)
        {
            return _set
                .Where(t => t.AssignedTo == userId)
      .Include(t => t.Projects) // پروژه رو هم بیاره
        .Include(t => t.Users)    // اطلاعات کاربر هم بیاره
                .ToList();
        }

        public IEnumerable<Tasks> GetCompletedTasks()
        {
            return _set
                .Where(t => t.Status == "بسته") // یا هر مقداری که در DB برای Completed ذخیره کردی
                .ToList();
        }
    }
}
