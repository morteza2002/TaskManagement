using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Data.Entity;
using TaskManagement.Data;
using TaskManagement.Reports;

namespace TaskManagement.Services.Reports
{
    public interface IProjectReportService
    {
        Task<ProjectReportDto> BuildAsync(int projectId, CancellationToken ct = default(CancellationToken));
    }

    public class ProjectReportService : IProjectReportService
    {
        private readonly TaskManagementEntities _db;

        public ProjectReportService(TaskManagementEntities db)
        {
            _db = db;
        }

        public async Task<ProjectReportDto> BuildAsync(int projectId, CancellationToken ct = default(CancellationToken))
        {
            var project = await _db.Projects
                .Include(p => p.ProjectMembers.Select(pm => pm.Users))
                .Include(p => p.Tasks.Select(t => t.SubTasks))
                .Include(p => p.Tasks.Select(t => t.Users)) // مسئول هر تسک
                .FirstOrDefaultAsync(p => p.Id == projectId, ct);

            if (project == null) return null;

            var dto = new ProjectReportDto
            {
                ProjectId = project.Id,
                ProjectTitle = project.Name,
                ProjectCode = "-", // چون نداری، می‌تونی خالی بذاری یا بعداً بسازی
                TechnicalManagerName = project.CreatedByUser?.FullName, // سازنده پروژه
                StartDate = project.CreatedAt, // فقط تاریخ ایجاد داری
                EndDate = null // نداری، می‌تونی بعداً اضافه کنی
            };

            // اعضای پروژه
            dto.Members = project.ProjectMembers.Select(pm => new ProjectReportDto.MemberDto
            {
                UserId = pm.UserId,
                FullName = pm.Users?.FullName,
                RoleName = pm.Users?.JobTitle // چون RoleTitle نداری
            }).ToList();

            // همهٔ تسک‌ها
            var taskIds = project.Tasks.Select(t => t.Id).ToList();

            // تایم‌لاگ‌ها
            var timeLogs = await _db.TimeLogs
                .Where(tl => taskIds.Contains(tl.TaskId))
                .Include(tl => tl.Users)
                .ToListAsync(ct);

            // پر کردن تسک‌ها
            dto.Tasks = project.Tasks.Select(t => new ProjectReportDto.TaskDto
            {
                TaskId = t.Id,
                TaskCode = t.TaskCode,
                Title = t.Title,
                AssigneeName = t.Users?.FullName,
                Status = t.Status,
                DueDate = null, // نداری
                SubTasks = t.SubTasks.Select(st => new ProjectReportDto.SubTaskDto
                {
                    SubTaskId = st.Id,
                    Title = st.Title,
                    IsDone = st.IsCompleted
                }).ToList(),
                TimeLogs = timeLogs
                    .Where(tl => tl.TaskId == t.Id)
                    .Select(tl => new ProjectReportDto.TimeLogDto
                    {
                        TimeLogId = tl.Id,
                        LogDate = tl.LogDate,
                        StartTime = tl.StartTime,
                        EndTime = tl.EndTime,
                        UserName = tl.Users?.FullName,
                        Hours = tl.EndTime.HasValue
                            ? (tl.EndTime.Value - tl.StartTime).TotalHours
                            : 0,
                        TaskId = tl.TaskId
                    }).ToList()
            }).ToList();

            return dto;
        }
    }
}
