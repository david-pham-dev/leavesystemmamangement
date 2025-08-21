namespace LeaveSystem.DTOs
{
    public class LeaveRequestDTO
    {
        public DateOnly FromDate { get; set; }
        public DateOnly ToDate { get; set; }
        public string? Note { get; set; }
    }
}
