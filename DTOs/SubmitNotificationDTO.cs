using LeaveSystem.Models;

namespace LeaveSystem.DTOs
{
    public class SubmitNotificationDTO
    {
        public int UserId { get; set; }
        public string Message { get; set; }
        public NotificationStatus NotificationStatus { get; set; }
        public bool IsRead { get; set; } = false;
        public int LeaveRequestId { get; set; } 
    }
}
