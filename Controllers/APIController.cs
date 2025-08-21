using LeaveSystem.Data;
using LeaveSystem.DTOs;
using LeaveSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
namespace LeaveSystem.Controllers
{
    [ApiController]

    public class LeaveSystemController : ControllerBase  
    {
        private readonly ApplicationDbContext _context;
        private readonly TokenProvider _tokenProvider;
        private readonly DateOnly today = DateOnly.FromDateTime(DateTime.Now);
        public LeaveSystemController(ApplicationDbContext context, TokenProvider tokenProvider)
        {
            _context = context;
            _tokenProvider = tokenProvider;
        }
        private static string HashingInputPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }
        private static bool CheckHashedPassword(string inputPassword, string storedPassword)
        {
            return BCrypt.Net.BCrypt.Verify(inputPassword, storedPassword);
        }
        private async Task<bool> IsDuplicatedEmail(string email)
        {
           return await _context.Users.AnyAsync(u=>u.Email == email);
        }
        private static int CalculateBusinessDay(DateOnly fromDate, DateOnly toDate )
        {
            List<DateOnly> holidays = new List<DateOnly> {
                 new DateOnly(2025, 12, 25), // Christmas
                 new DateOnly(2025, 9, 29),  // King's Birthday
                 new DateOnly(2025, 12, 26),  // Boxing Day 
            };

            int businessDay = 0;
            for (DateOnly date = fromDate; date <= toDate; date = date.AddDays(1)) { 
                if(date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday && !holidays.Contains(date)) businessDay++;
            }
            return businessDay;
        }
        [HttpPost]
        [Route("api/register")]
        public async Task<IActionResult> RegisterNewEmployee([FromBody] RegisterEmployeeDTO registerEmployeeDTO)
        {   
            var checkExistingEmail = await IsDuplicatedEmail(registerEmployeeDTO.Email);
            if (!checkExistingEmail)
            {
                var newEmployee = new User
                {
                    Name = registerEmployeeDTO.Name,
                    Email = registerEmployeeDTO.Email,
                    HashedPassword = HashingInputPassword(registerEmployeeDTO.Password),
                };

                _context.Users.Add(newEmployee);
                await _context.SaveChangesAsync();
                return Created("", new { message = "User registered successfully"});
            }
            else
            {
                return Conflict(new { message = "Email already exists" });
            }
        }

    
        [HttpPost]
        [Route("api/login")]
        public async Task<ActionResult<string>> Login([FromBody] LoginDTO loginCredentials)
        {
            string token = "";
            var foundUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == loginCredentials.Email);
            if (foundUser == null) {
                return BadRequest("No Email Found");
            }
            bool verified = CheckHashedPassword(loginCredentials.Password, foundUser.HashedPassword);
            if (!verified) {
                return BadRequest("Incorrect Credentials");
            }
            else
            {
               token = _tokenProvider.Create(foundUser);
              
            }
            return token;
        }

        [Authorize(Roles = "Manager")]
        [HttpGet]
        [Route("api/manager-test")]
        public async Task<ActionResult<string>> ManagerTest()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userName = User.FindFirst(ClaimTypes.Name)?.Value;
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            return Ok($"Hello Manager! User ID: {userId}, Name: {userName}, Role: {userRole}");
        }

        [HttpPost]
        [Authorize]
        [Route("api/submit-leave-request/{employeeId}")]
        public async Task<IActionResult> SubmitLeaveRequest([FromBody] LeaveRequestDTO request, int employeeId)
        {   // no pastDate submission
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            if (request.FromDate < today)
            {
                return Conflict(new { message = "Can't Choose A Past Date, Try Again" });
            }
            if (request.FromDate > request.ToDate) {
                return Conflict(new { message = "To Date Can't Be Before From Date, Try Again" });
            }
            var duration = CalculateBusinessDay(request.FromDate, request.ToDate);
            bool hasOverLap = await HasOverlappingRequests(employeeId, request.FromDate, request.ToDate);
            var userData = await _context.Users.FindAsync(employeeId);
            var remainingLeaveQuota = userData?.LeaveQuota;
            if (!hasOverLap)
            {
                if (!(remainingLeaveQuota is not null && remainingLeaveQuota >= duration))
                {
                    return Conflict(new { message = $"Duration Is More Than Your Remaining Quota, Which is: {remainingLeaveQuota}, Please Try Again" });
                }
                var leaveRequest = new LeaveData
                {
                    UserId = employeeId,
                    FromDate = request.FromDate,
                    ToDate = request.ToDate,
                    Status = LeaveStatus.Pending,
                    Duration = duration,
                    UpdatedAt = DateOnly.FromDateTime(DateTime.Now),
                    Note = request.Note,
                };
                _context.LeaveData.Add(leaveRequest);
                await _context.SaveChangesAsync();
                var submitNotification = new Notification
                {
                    UserId = 1, // at this stage, there is only one manager, so it's fine, but multiple manager than a different story? 
                    NotificationStatus = NotificationStatus.NewRequest,
                    LeaveRequestId = leaveRequest.Id,
                    Message = $"New leave request from {userData.Name} from {request.FromDate:dd/MM/yyyy} to {request.ToDate:dd/MM/yyyy}",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Notification.Add(submitNotification);
                await _context.SaveChangesAsync();
                return Created("", new { message = "Request Submitted successfully" });
            }
            else
            {
                return Conflict(new { message = "Overlap Date, Please Try Again" });
            }
        }


        [HttpGet]
        [Authorize(Roles = "Manager")]
        [Route("api/view-leave-requests")]
        public async Task<List<ViewAllLeaveRequestFE>> ViewLeaveRequest()
        {   List<ViewAllLeaveRequestFE> allLeaveRequests = new List<ViewAllLeaveRequestFE>();
            var allRequests = await _context.LeaveData.Include(r => r.User).ToListAsync();
            foreach (var request in allRequests) {
                var userName = request?.User?.Name;
                var requestFE = new ViewAllLeaveRequestFE
                {
                    EmployeeName = userName,
                    Id = request.Id,
                    FromDate = request.FromDate,
                    ToDate = request.ToDate,
                    Duration = request.Duration,
                    Note = request.Note,
                    Status = request.Status.ToString(),
                    CreatedAt = request.CreatedAt,
                };
                allLeaveRequests.Add(requestFE);
            }
            return allLeaveRequests;       
        }

        [HttpGet]
        [Authorize(Roles = "Employee")]
        [Route("api/employee-view-leave-requests/{userId}")]
        public async Task<List<ViewAllLeaveRequestFE>> EmployeeViewLeaveRequest(int userId)
        {
            List<ViewAllLeaveRequestFE> allLeaveRequests = new List<ViewAllLeaveRequestFE>();
            var allRequests = await _context.LeaveData.Include(r => r.User).Where(u => u.UserId == userId).ToListAsync();
            foreach (var request in allRequests)
            {
                var userName = request?.User?.Name;
                var leaveQuota = request?.User?.LeaveQuota;
                var requestFE = new ViewAllLeaveRequestFE
                {
                    Id = request.Id,
                    EmployeeName = userName,
                    FromDate = request.FromDate,
                    ToDate = request.ToDate,
                    Duration = request.Duration,
                    Note = request.Note,
                    Status = request.Status.ToString(),
                    CreatedAt = request.CreatedAt,
                    LeaveQuota = leaveQuota
                };
                allLeaveRequests.Add(requestFE);
            }
            return allLeaveRequests;
        }

        [HttpPost]
        [Authorize(Roles = "Manager")]
        [Route("api/handle-leave-request/{leaveRequestId}/approve")]
        public async Task<IActionResult> ManagerActionsApprove(int leaveRequestId)
        {
            var leaveRequest = await _context.LeaveData.FindAsync(leaveRequestId);
            if (leaveRequest is null)
            {
                return BadRequest("Can't Find The Request");
            }
            leaveRequest.Status = LeaveStatus.Approved;
            leaveRequest.UpdatedAt = today;
            var duration = leaveRequest.Duration;
            var userId = leaveRequest.UserId;
            var user = await _context.Users.FindAsync(userId);
            if (user != null) {
                user.LeaveQuota -= duration;
            }
            await SubmitRecordFromManager(userId, leaveRequestId, leaveRequest.FromDate, leaveRequest.ToDate ,LeaveStatus.Approved);
            await _context.SaveChangesAsync();
            return Ok("Status Updated");
        }

        [HttpPost]
        [Authorize(Roles = "Manager")]
        [Route("api/handle-leave-request/{leaveRequestId}/reject")]
        public async Task<IActionResult> ManagerActionsReject(int leaveRequestId)
        {
            var leaveRequest = await _context.LeaveData.FindAsync(leaveRequestId);

            if (leaveRequest is null)
            {
                return BadRequest("Can't Find The Request");
            }
            var userId = leaveRequest.UserId;
            leaveRequest.Status = LeaveStatus.Rejected;
            await SubmitRecordFromManager(userId, leaveRequestId, leaveRequest.FromDate, leaveRequest.ToDate, LeaveStatus.Rejected);
            await _context.SaveChangesAsync();
            return Ok("Status Updated");
        }

        [HttpGet]
        [Authorize(Roles = "Manager")]
        [Route("api/get-all-employees")]
        public async Task<List<User>> GetAllEmployees()
        {
            return await _context.Users.Where(o=> o.Role == "Employee").ToListAsync();
        }

        [HttpGet]
        [Authorize(Roles = "Employee")]
        [Route("api/get-my-details/{myId}")]
        public async Task<User> GetMyDetails(int myId) => await _context.Users.FindAsync(myId);


        private async Task<bool> HasOverlappingRequests(int userId, DateOnly newFromDate, DateOnly newToDate)
        {
            var pendingAndApprovedLeaveRequest = _context.LeaveData.
                Where(o => o.UserId == userId).
                Where(o=> o.Status == LeaveStatus.Approved || o.Status == LeaveStatus.Pending)
                .Select(o=> new
                {
                    o.FromDate, o.ToDate}).ToList();
                ;
            foreach(var pending in pendingAndApprovedLeaveRequest)
            {
                if (!(newToDate < pending.FromDate || newFromDate > pending.ToDate))
                {
                    return true;  // Found overlap
                }
            }
            return false;
        }

        private async Task SubmitRecordFromManager(int userId ,int leaveRequestId, DateOnly fromDate, DateOnly toDate, LeaveStatus status)
        {
            var submitNotification = new Notification
            {
                UserId = userId, 
                NotificationStatus = NotificationStatus.ApprovedRequest,
                LeaveRequestId = leaveRequestId,
                Message = $"Your leave request from {fromDate:dd/MM/yyyy} to {toDate:dd/MM/yyyy} has been {status}.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            _context.Notification.Add(submitNotification);
            await _context.SaveChangesAsync();
        }
        [HttpGet]
        [Route("api/get-all-notifications")]
        public async Task<ActionResult<List<string>>> GetNotifications()
        {
            int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var notification =  _context.Notification.Where(o => o.UserId == userId).Select(o =>o.Message).ToList();
            return notification;  
        }

        [HttpPatch("notifications/mark-viewed")]
        [Authorize]
        public async Task<IActionResult> MarkNotificationsAsViewed()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            // Mark ALL notifications for this user as read
            await _context.Notification
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(n => n.SetProperty(x => x.IsRead, true));

            return Ok(new { message = "All notifications marked as read" });
        }
    }


}
