using LeaveSystem.Models;

namespace LeaveSystem.DTOs
{
    public class LeaveRequestResponseDTO
    {
        public DateOnly FromDate { get; set; }
        public DateOnly ToDate { get; set; }
        public int Duration { get; set; }
        public string? Note { get; set; }
        public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public LeaveStatus Status { get; set; }
    }
}
