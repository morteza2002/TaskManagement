using System;
using System.Linq;

namespace TaskManagement.Data
{
    public partial class Tasks
    {
        public int Progress
        {
            get
            {
                if (SubTasks == null || !SubTasks.Any()) return 0;

                int total = SubTasks.Count;
                int completed = SubTasks.Count(s => s.IsCompleted);

                return (int)((completed / (double)total) * 100);
            }
        }

        // مجموع ساعت‌های کارکرد این تسک
        public double TotalWorkedHours
        {
            get
            {
                if (TimeLogs == null) return 0;
                return TimeLogs.Sum(t => t.WorkedHours);
            }
        }

        // تعداد ستاره منفی بر اساس تجاوز از TimeLimit
        public int NegativeStars
        {
            get
            {
                if (TimeLimitHours == TimeSpan.Zero) return 0; // اگه محدودیت نداره
                double limitHours = TimeLimitHours.TotalHours; // 👈 تبدیل به double

                if (TotalWorkedHours <= limitHours) return 0;

                double overtime = TotalWorkedHours - limitHours;
                return (int)Math.Ceiling(overtime * 2);
            }
        }


        // توضیحات تایم‌لاگ
        public string TimeLogsDescription
        {
            get
            {
                if (TimeLogs == null || !TimeLogs.Any()) return "-";
                return string.Join("<br/>", TimeLogs.Select(l =>
                {
                    string start = $"کاربر {l.Users?.FullName ?? "-"} شروع کرد: {l.StartTime:g}";
                    string stop = l.EndTime != null ? $"توقف: {l.EndTime:g}" : "";
                    return start + " " + stop;
                }));
            }
        }
    }
}
