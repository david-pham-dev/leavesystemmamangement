using Microsoft.AspNetCore.Mvc;

namespace LeaveSystem.Controllers
{
    public class AuthController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
