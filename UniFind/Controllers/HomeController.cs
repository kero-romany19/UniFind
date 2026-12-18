using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using UniFind.Models;

namespace UniFind.Controllers
{
    public class HomeController : Controller
    {
        // Public landing page. Logged-in users go straight to their role-based dashboard.
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
            => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
