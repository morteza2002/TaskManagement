using System;
using System.Linq;
using TaskManagement.Data.Repositories;
using TaskManagement.Data.Services;

namespace TaskManagement.Data
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly TaskManagementEntities _context;

        public UnitOfWork(TaskManagementEntities context)
        {
            _context = context;
            Projects = new ProjectRepository(_context);
            ProjectMembers = new ProjectMemberRepository(_context);
            Tasks = new TaskRepository(_context);
            SubTasks = new SubTaskRepository(_context);
            Reports = new ReportRepository(_context);
            TimeLogs = new TimeLogRepository(_context);
            Users = new UserRepository(_context);
        }

        public IProjectRepository Projects { get; private set; }
        public IProjectMemberRepository ProjectMembers { get; private set; }
        public ITaskRepository Tasks { get; private set; }
        public ISubTaskRepository SubTasks { get; private set; }
        public IReportRepository Reports { get; private set; }
        public ITimeLogRepository TimeLogs { get; private set; }
        public IUserRepository Users { get; private set; }

        public int Complete()
        {
            try
            {
                return _context.SaveChanges();
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                foreach (var eve in ex.EntityValidationErrors)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Entity of type \"{eve.Entry.Entity.GetType().Name}\" " +
                        $"in state \"{eve.Entry.State}\" has the following validation errors:");

                    foreach (var ve in eve.ValidationErrors)
                    {
                        System.Diagnostics.Debug.WriteLine(
                            $"- Property: \"{ve.PropertyName}\", Error: \"{ve.ErrorMessage}\"");
                    }
                }

                // برای اینکه توی مرورگر هم ببینی:
                throw new Exception(
                    string.Join("; ", ex.EntityValidationErrors
                        .SelectMany(e => e.ValidationErrors)
                        .Select(e => $"{e.PropertyName}: {e.ErrorMessage}")), ex);
            }
        }


        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
