using Microsoft.AspNetCore.Mvc;

namespace PSP.WEB.Controllers
{
    public class AuthController : Controller
    {
        public IActionResult SignIn()
        {
            return View();
        }
    }
}
