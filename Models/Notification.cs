namespace LeaveSystem.Models
{
    public class Notification
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int? FromUserId { get; set; }
        public required string Message { get; set; }
        public NotificationStatus NotificationStatus { get; set; }
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public int LeaveRequestId { get; set; }  // Foreign key
        public LeaveData LeaveRequest { get; set; } = null!;
    }
    public enum NotificationStatus
    {
        NewRequest = 0,
        ApprovedRequest = 1,
        RejectedRequest = 2
    }
}
