namespace TaskManagement.Areas.TechnicalManager.ViewModels
{
    public class TaskSubSummaryVM
    {
        public int TaskId { get; set; }
        public string TaskTitle { get; set; }
        public int AssignedUserId { get; set; }
        public string AssignedUsername { get; set; }
        public int Total { get; set; }
        public int Done { get; set; }
        public int Remaining { get; set; }
        public int Percent { get; set; }
    }
}
