using LeaveSystem.Models;

namespace LeaveSystem.DTOs
{
    public class ViewAllLeaveRequestEmployee
    {
        public int Id { get; set; }
        public string? EmployeeName { get; set; }
        public DateOnly FromDate { get; set; }
        public DateOnly ToDate { get; set; }
        public int Duration { get; set; }
        public string? Note { get; set; }
        public DateOnly CreatedAt { get; set; }
        public string? Status { get; set; }
    }
}
