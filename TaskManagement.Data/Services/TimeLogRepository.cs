using System;
using System.Collections.Generic;
using System.Linq;
using TaskManagement.Data;
using TaskManagement.Data.Repositories;

namespace TaskManagement.Data.Services
{
    public class TimeLogRepository : GenericRepository<TimeLogs>, ITimeLogRepository
    {
        public TimeLogRepository(TaskManagementEntities ctx) : base(ctx) { }

        public IEnumerable<TimeLogs> GetLogsByTaskId(int taskId)
        {
            return _set.Where(l => l.TaskId == taskId).ToList();
        }

        public IEnumerable<TimeLogs> GetLogsByUserId(int userId)
        {
            return _set.Where(l => l.UserId == userId).ToList();
        }

        public IEnumerable<TimeLogs> GetLogsByDateRange(DateTime start, DateTime end)
        {
            return _set.Where(l => l.StartTime >= start && l.StartTime <= end).ToList();
        }

        public int GetTotalHoursByUserId(int userId)
        {
            return _set
                .Where(l => l.UserId == userId && l.EndTime != null)
                .ToList() // چون EF مستقیم Duration رو ساپورت نمیکنه، میاریم تو مموری
                .Sum(l => (int)(l.EndTime.Value - l.StartTime).TotalHours);
        }
    }
}
