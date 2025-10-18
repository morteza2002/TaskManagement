using System;

namespace TaskManagement.Data
{
    public partial class TimeLogs
    {
        // محاسبه ساعت‌های کارکرد فقط بر اساس داده‌های ذخیره‌شده
        public double WorkedHours
        {
            get
            {
                if (EndTime == null) return 0; // فقط وقتی EndTime ثبت شده محاسبه می‌کنیم
                return (EndTime.Value - StartTime).TotalHours;
            }
        }

        // آیا از تایم لیمیت عبور کرده؟
        public bool IsOverTimeLimit
        {
            get
            {
                if (Tasks == null) return false;
                return WorkedHours > Tasks.TimeLimitHours.TotalHours; // 👈 تبدیل به double
            }
        }

        public int CalculateNegativeStars()
        {
            if (!IsOverTimeLimit) return 0;

            double overtime = WorkedHours - Tasks.TimeLimitHours.TotalHours; // 👈 تبدیل به double
            return (int)Math.Ceiling(overtime * 2);
        }


        // توضیح مختصر برای نمایش
        public string GetDescription()
        {
            string userName = Users?.FullName ?? "-";
            string start = $"کاربر {userName} شروع کرد: {StartTime:g}";
            string stop = EndTime != null ? $"توقف: {EndTime:g}" : "";
            return start + " " + stop;
        }
    }
}
