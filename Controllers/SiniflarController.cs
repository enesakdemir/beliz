using Microsoft.AspNetCore.Mvc;
using DersProgramiMVC.Models;
using System.Linq;

namespace DersProgramiMVC.Controllers
{
    public class SiniflarController : Controller
    {
        private readonly DersProgramiContext _context;

        public SiniflarController(DersProgramiContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var siniflar = _context.Siniflar.ToList();
            return View(siniflar);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Sinif sinif)
        {
            if (ModelState.IsValid)
            {
                _context.Siniflar.Add(sinif);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            return View(sinif);
        }

        public IActionResult Edit(int id)
        {
            var sinif = _context.Siniflar.FirstOrDefault(s => s.SinifID == id);
            if (sinif == null)
            {
                return NotFound();
            }
            return View(sinif);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Sinif sinif)
        {
            if (id != sinif.SinifID)
            {
                return BadRequest();
            }

            if (ModelState.IsValid)
            {
                var existingSinif = _context.Siniflar.FirstOrDefault(s => s.SinifID == id);
                if (existingSinif == null)
                {
                    return NotFound();
                }

                // Güncellenen değerleri atayarak veriyi güvenli şekilde güncelle
                existingSinif.SinifAdi = sinif.SinifAdi;
                existingSinif.OgrenciSayisi = sinif.OgrenciSayisi;

                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            return View(sinif);
        }

        public IActionResult Delete(int id)
        {
            var sinif = _context.Siniflar.FirstOrDefault(s => s.SinifID == id);
            if (sinif == null)
            {
                return NotFound();
            }

            _context.Siniflar.Remove(sinif);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }
    }
}
