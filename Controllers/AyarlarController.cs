using Microsoft.AspNetCore.Mvc;

namespace DersProgramiMVC.Controllers
{
    public class AyarlarController : Controller
    {
        // GET: /<controller>/
        public IActionResult Index()
        {
            // Örnek veri
            ViewData["Tema"] = "Açık";
            ViewData["Dil"] = "Türkçe";
            return View();
        }
    }
}
