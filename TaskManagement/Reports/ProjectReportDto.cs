using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace TaskManagement.Reports
{
    // D:\c#tamrin\TaskManagement\TaskManagement.Core\Reports\ProjectReportDto.cs
    public class ProjectReportDto
    {
        public int ProjectId { get; set; }
        public string ProjectTitle { get; set; }
        public string ProjectCode { get; set; }
        public string TechnicalManagerName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public List<MemberDto> Members { get; set; } = new List<MemberDto>();
        public List<TaskDto> Tasks { get; set; } = new List<TaskDto>();


        public class MemberDto
        {
            public int UserId { get; set; }
            public string FullName { get; set; }
            public string RoleName { get; set; } // مثلا Developer/Tester...
        }

        public class TaskDto
        {
            public int TaskId { get; set; }
            public string TaskCode { get; set; }
            public string Title { get; set; }
            public string AssigneeName { get; set; }
            public string Status { get; set; }
            public DateTime? DueDate { get; set; }
            public List<SubTaskDto> SubTasks { get; set; } = new List<SubTaskDto>();
            public List<TimeLogDto> TimeLogs { get; set; } = new List<TimeLogDto>();

            public double TotalHours => TimeLogs.Sum(t => t.Hours);
        }

        public class SubTaskDto
        {
            public int SubTaskId { get; set; }
            public string Title { get; set; }
            public bool IsDone { get; set; }
        }

        public class TimeLogDto
        {
            public int TimeLogId { get; set; }
            public DateTime LogDate { get; set; }
            public DateTime StartTime { get; set; }
            public DateTime? EndTime { get; set; }
            public string UserName { get; set; }
            public double Hours { get; set; } // (End - Start)
            public int? TaskId { get; set; }
        }
    }

}