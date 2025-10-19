using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using DersProgramiMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace DersProgramiMVC.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly DersProgramiContext _context;

    public HomeController(ILogger<HomeController> logger, DersProgramiContext context)
    {
        _logger = logger;
        _context = context;
    }

    public IActionResult Index()
    {
        // İstatistikleri hesapla
        ViewBag.OgretmenSayisi = _context.Ogretmenler.Count();
        ViewBag.SinifSayisi = _context.Siniflar.Count();
        ViewBag.DersSayisi = _context.Dersler.Count();
        ViewBag.ToplamDersSaati = 40; // Haftalık maksimum ders saati

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
