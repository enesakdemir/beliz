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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var sinif = _context.Siniflar.FirstOrDefault(s => s.SinifID == id);
            if (sinif == null)
            {
                return NotFound();
            }

            try
            {
                _context.Siniflar.Remove(sinif);
                _context.SaveChanges();
                // Başarılı yanıt için JSON döndür
                return Json(new { success = true, message = "Sınıf başarıyla silindi." });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sqlEx && (sqlEx.Number == 547)) // Foreign Key Constraint
            {
                // İlişkili kayıtlar varsa hata mesajı döndür
                return Json(new { success = false, message = "Bu sınıf, ders programında kullanıldığı için silinemez." });
            }
            catch (Exception ex)
            {
                // Diğer beklenmedik hatalar için genel hata mesajı
                return Json(new { success = false, message = "Sınıf silinirken beklenmeyen bir hata oluştu: " + ex.Message });
            }
        }
    }
}
