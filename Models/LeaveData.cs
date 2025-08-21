using System.ComponentModel.DataAnnotations.Schema;

namespace LeaveSystem.Models
{
    public class LeaveData
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public DateOnly FromDate { get; set; }
        public DateOnly ToDate { get; set; }
        public int Duration { get; set; }
        public string? Note { get; set; } 
        public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public LeaveStatus Status { get; set; }
        public DateOnly UpdatedAt { get; set; }

        public User User { get; set; } = null!;
    }
    public enum LeaveStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }
}
