using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DersProgramiMVC.Models; // Ders ve DersProgramiContext için
using Microsoft.AspNetCore.Authorization; // Yetkilendirme için

namespace DersProgramiMVC.Controllers
{
    [Authorize]
    public class DerslerController : Controller
    {
        private readonly DersProgramiContext _context;

        public DerslerController(DersProgramiContext context)
        {
            _context = context;
        }

        // GET: Dersler
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var dersler = await _context.Dersler.ToListAsync();
            return View(dersler);
        }

        // GET: Dersler/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Dersler/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("DersAdi,Kredi,Bolum,HaftalikDersSaati")] Ders ders) // Bind attribute helps prevent overposting
        {
            if (ModelState.IsValid)
            {
                _context.Add(ders);
                await _context.SaveChangesAsync();
                TempData["StatusMessage"] = $"'{ders.DersAdi}' dersi başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }
            // If model state is invalid, return the view with the model to show errors
            return View(ders);
        }

        // GET: Dersler/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ders = await _context.Dersler.FindAsync(id);
            if (ders == null)
            {
                return NotFound();
            }
            return View(ders);
        }

        // POST: Dersler/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [Bind("DersID,DersAdi,Kredi,Bolum,HaftalikDersSaati")] Ders ders)
        {
            if (id != ders.DersID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(ders);
                    await _context.SaveChangesAsync();
                     TempData["StatusMessage"] = $"'{ders.DersAdi}' dersi başarıyla güncellendi.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DersExists(ders.DersID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        // Concurrency hatası için loglama veya kullanıcıya mesaj gösterme eklenebilir
                        ModelState.AddModelError(string.Empty, "Bu kayıt başka bir kullanıcı tarafından güncellenmiş. Lütfen tekrar deneyin.");
                         return View(ders); // Show view with error
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            // If model state is invalid, return the view with the model
            return View(ders);
        }

        // GET: Dersler/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ders = await _context.Dersler
                .FirstOrDefaultAsync(m => m.DersID == id);
            if (ders == null)
            {
                return NotFound();
            }

            return View(ders); // Pass the Ders object to the confirmation view
        }

        // POST: Dersler/Delete/5
        [HttpPost, ActionName("Delete")] // Use ActionName to map POST request to DeleteConfirmed
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ders = await _context.Dersler.FindAsync(id);
            if (ders != null)
            {
                try
                {
                    _context.Dersler.Remove(ders);
                    await _context.SaveChangesAsync();
                    TempData["StatusMessage"] = $"'{ders.DersAdi}' dersi başarıyla silindi.";
                }
                catch (DbUpdateException /* ex */)
                {
                     // Log the error (uncomment ex variable name and write a log.)
                    TempData["ErrorMessage"] = $"'{ders.DersAdi}' dersi silinirken bir hata oluştu. Bu ders başka kayıtlarda (örn. ders programı) kullanılıyor olabilir.";
                     return RedirectToAction(nameof(Index)); // Redirect even if error to avoid being stuck
                }

            } else {
                 TempData["ErrorMessage"] = "Silinecek ders bulunamadı.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Helper method to check if Ders exists
        private bool DersExists(int id)
        {
            return _context.Dersler.Any(e => e.DersID == id);
        }
    }
}
