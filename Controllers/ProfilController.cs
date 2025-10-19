using Microsoft.AspNetCore.Mvc;

namespace DersProgramiMVC.Controllers
{
    public class ProfilController : Controller
    {
        public IActionResult Index()
        {
            // Örnek veri (gerçek uygulamada kullanıcı bilgileri veritabanından alınır)
            ViewData["KullaniciAdi"] = "Admin";
            ViewData["Email"] = "admin@example.com";
            ViewData["Rol"] = "Yönetici";
            return View();
        }
    }
} 