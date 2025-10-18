using System;
using TaskManagement.Data.Repositories;

namespace TaskManagement.Data
{
    public interface IUnitOfWork : IDisposable
    {
        IProjectRepository Projects { get; }
        IProjectMemberRepository ProjectMembers { get; }
        ITaskRepository Tasks { get; }
        ISubTaskRepository SubTasks { get; }
        IReportRepository Reports { get; }
        ITimeLogRepository TimeLogs { get; }
        IUserRepository Users { get; }

        int Complete(); // معادل SaveChanges()
    }
}
