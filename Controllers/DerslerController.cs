using Microsoft.AspNetCore.Mvc;
using DersProgramiMVC.Models;

namespace DersProgramiMVC.Controllers
{
    public class DerslerController : Controller
    {
        private readonly DersProgramiContext _context;

        public DerslerController(DersProgramiContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var dersler = _context.Dersler.ToList();
            return View(dersler);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Ders ders)
        {
            if (ModelState.IsValid)
            {
                _context.Dersler.Add(ders);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(ders);
        }

        public IActionResult Delete(int id)
        {
            var ders = _context.Dersler.Find(id);
            if (ders != null)
            {
                _context.Dersler.Remove(ders);
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }
    }
}
