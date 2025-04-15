using Microsoft.AspNetCore.Mvc;

namespace DersProgramiMVC.Controllers
{
    public class AyarlarController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
