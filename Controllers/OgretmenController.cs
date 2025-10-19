using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DersProgramiMVC.Models;
using DersProgramiMVC.Models.ViewModels;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using DersProgramiMVC.Services;
using System;
using Microsoft.AspNetCore.Identity;

namespace DersProgramiMVC.Controllers
{
    [Authorize]
    public class OgretmenController : Controller
    {
        private readonly DersProgramiContext _context;
        private readonly ILogger<OgretmenController> _logger;
        private readonly PdfService _pdfService;
        private readonly UserManager<ApplicationUser> _userManager;

        public OgretmenController(
            DersProgramiContext context, 
            ILogger<OgretmenController> logger,
            PdfService pdfService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _logger = logger;
            _pdfService = pdfService;
            _userManager = userManager;
        }

        // GET: Ogretmen
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var ogretmenler = await _context.Ogretmenler.ToListAsync();

            // Görünüm modelini oluştur
            var viewModel = ogretmenler.Select(o => new OgretmenViewModel
            {
                Ogretmen = o,
                CanEdit = User.IsInRole("Admin") || (User.IsInRole("Ogretmen") && o.Email == currentUser?.Email)
            }).ToList();
            
            return View(viewModel);
        }

        // GET: Ogretmen/Create
        public IActionResult Create()
        {
            ViewBag.Bolumler = _context.Dersler
                .Select(d => d.DersAdi)
                .Distinct()
                .ToList();
            return View();
        }

        // POST: Ogretmen/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("OgretmenID,AdSoyad,Bolum")] Ogretmen ogretmen)
        {
            if (ModelState.IsValid)
            {
                _context.Add(ogretmen);
                await _context.SaveChangesAsync();

                // 🔥 Yeni öğretmenleri derslerle eşleştir
                var ders = await _context.Dersler
                    .FirstOrDefaultAsync(d => d.DersAdi == ogretmen.Bolum);

                if (ders != null)
                {
                    var iliskiVarMi = await _context.DersOgretmenler
                        .AnyAsync(x => x.DersID == ders.DersID && x.OgretmenID == ogretmen.OgretmenID);

                    if (!iliskiVarMi)
                    {
                        _context.DersOgretmenler.Add(new DersOgretmen
                        {
                            DersID = ders.DersID,
                            OgretmenID = ogretmen.OgretmenID,
                            Ders = ders,
                            Ogretmen = ogretmen
                        });
                        await _context.SaveChangesAsync();
                    }
                }

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Bolumler = _context.Dersler
                .Select(d => d.DersAdi)
                .Distinct()
                .ToList();
            return View(ogretmen);
        }

        // GET: Ogretmen/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var ogretmen = await _context.Ogretmenler
                .Include(o => o.DersOgretmenler)
                .FirstOrDefaultAsync(o => o.OgretmenID == id);
                
            if (ogretmen == null) return NotFound();

            // Yetki kontrolü
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();
            
            if (!User.IsInRole("Admin") && ogretmen.Email != currentUser.Email)
            {
                return Forbid();
            }

            // Tüm dersleri ve bölümleri çek
            var tumDersler = await _context.Dersler.ToListAsync();
            var bolumler = tumDersler.Select(d => d.DersAdi).Distinct().ToList();
            var atanmisDersIDs = ogretmen.DersOgretmenler?.Select(do_ => do_.DersID).ToList() ?? new List<int>();

            ViewBag.TumDersler = tumDersler;
            ViewBag.Bolumler = bolumler;
            ViewBag.AtanmisDersIDs = atanmisDersIDs;

            return View(ogretmen);
        }

        // POST: Ogretmen/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("OgretmenID,AdSoyad,Bolum,Email")] Ogretmen ogretmen, List<int> secilenDersler)
        {
            if (id != ogretmen.OgretmenID) return NotFound();

            // Yetki kontrolü
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();
            
            var existingOgretmen = await _context.Ogretmenler.FindAsync(id);
            
            if (existingOgretmen == null) return NotFound();
            
            if (!User.IsInRole("Admin") && existingOgretmen.Email != currentUser.Email)
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var ogretmenToUpdate = await _context.Ogretmenler
                        .Include(o => o.DersOgretmenler)
                        .FirstOrDefaultAsync(o => o.OgretmenID == id);

                    if (ogretmenToUpdate == null) return NotFound();

                    // Email değişikliğini engelle (sadece admin değiştirebilir)
                    if (!User.IsInRole("Admin"))
                    {
                        ogretmen.Email = ogretmenToUpdate.Email;
                    }

                    _context.Entry(ogretmenToUpdate).CurrentValues.SetValues(ogretmen);

                    if (User.IsInRole("Admin"))
                    {
                        // Sadece admin ders atamalarını değiştirebilir
                        UpdateOgretmenDersler(ogretmenToUpdate, secilenDersler ?? new List<int>());
                    }
                    
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OgretmenExists(ogretmen.OgretmenID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            
            ViewBag.TumDersler = await _context.Dersler.ToListAsync();
            ViewBag.AtanmisDersIDs = secilenDersler ?? new List<int>();
            return View(ogretmen);
        }

        // Yardımcı metod: Öğretmenin DersOgretmenler ilişkisini güncellemek için
        private void UpdateOgretmenDersler(Ogretmen ogretmenToUpdate, List<int> secilenDersler)
        {
            // Mevcut ders atamalarını al
            var mevcutDersIDs = ogretmenToUpdate.DersOgretmenler.Select(do_ => do_.DersID).ToList();

            // Silinecek dersler: Mevcutta olan ama yeni seçilmeyenler
            foreach (var dersId in mevcutDersIDs)
            {
                if (!secilenDersler.Contains(dersId))
                {
                    var dersOgretmenToRemove = ogretmenToUpdate.DersOgretmenler
                                                .FirstOrDefault(do_ => do_.DersID == dersId);
                    if (dersOgretmenToRemove != null)
                    {
                         _context.DersOgretmenler.Remove(dersOgretmenToRemove);
                    }
                }
            }

            // Eklenecek dersler: Yeni seçilen ama mevcutta olmayanlar
            foreach (var dersId in secilenDersler)
            {
                if (!mevcutDersIDs.Contains(dersId))
                {
                    _context.DersOgretmenler.Add(new DersOgretmen 
                    { 
                        OgretmenID = ogretmenToUpdate.OgretmenID, 
                        DersID = dersId 
                    });
                }
            }
        }

        // GET: Ogretmen/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var ogretmen = await _context.Ogretmenler
                .FirstOrDefaultAsync(m => m.OgretmenID == id);
                
            if (ogretmen == null) return NotFound();

            return View(ogretmen);
        }

        // POST: Ogretmen/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ogretmen = await _context.Ogretmenler.FindAsync(id);
            if (ogretmen != null)
            {
                _context.Ogretmenler.Remove(ogretmen);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool OgretmenExists(int id)
        {
            return _context.Ogretmenler.Any(e => e.OgretmenID == id);
        }

        public class MusaitlikUpdateModel
        {
            public string Gun { get; set; } = "";
            public string Saat { get; set; } = "";
        }

        // GET: Ogretmen/DersProgrami/5
        public async Task<IActionResult> DersProgrami(int? id)
        {
            _logger.LogInformation("DersProgrami action çağrıldı. Öğretmen ID: {OgretmenId}", id);

            if (id == null)
            {
                _logger.LogWarning("Öğretmen ID'si null geldi.");
                return NotFound();
            }

            var ogretmen = await _context.Ogretmenler
                .Include(o => o.DersOgretmenler)
                    .ThenInclude(do_ => do_.Ders)
                .FirstOrDefaultAsync(o => o.OgretmenID == id);

            if (ogretmen == null)
            {
                _logger.LogWarning("Öğretmen bulunamadı. ID: {OgretmenId}", id);
                return NotFound();
            }

            // Öğretmenin müsaitlik durumlarını al
            var musaitlikler = await _context.OgretmenMusaitlikler
                .Where(m => m.OgretmenID == id)
                .ToListAsync();

            // Öğretmenin ders programını çek
            var dersProgrami = await _context.DersProgramlari
                .Include(dp => dp.Ders)
                .Include(dp => dp.Sinif)
                .Include(dp => dp.Ogretmen)
                .Where(dp => dp.OgretmenID == id)
                .OrderBy(dp => dp.BaslangicSaati)
                .ThenBy(dp => dp.Gun)
                .ToListAsync();

            ViewBag.Ogretmen = ogretmen;
            ViewBag.Musaitlikler = musaitlikler;
            ViewBag.Siniflar = await _context.DersProgramlari
                .Where(dp => dp.OgretmenID == id)
                .Select(dp => dp.Sinif)
                .Distinct()
                .Where(s => s != null)
                .OrderBy(s => s.SinifAdi)
                .ToListAsync();
            ViewBag.Gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
            ViewBag.Saatler = new[] { "08:30", "09:30", "10:30", "11:30", "12:30", "13:30", "14:30" };

            return View(dersProgrami);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateMusaitlik(int id, [FromBody] List<MusaitlikUpdateModel> musaitlikler)
        {
            var ogretmen = await _context.Ogretmenler.FindAsync(id);
            if (ogretmen == null)
            {
                return Json(new { success = false, message = "Öğretmen bulunamadı." });
            }

            // Öğretmenin mevcut müsaitlik kayıtlarını sil
            var mevcutMusaitlikler = await _context.OgretmenMusaitlikler
                .Where(m => m.OgretmenID == id)
                .ToListAsync();
            _context.OgretmenMusaitlikler.RemoveRange(mevcutMusaitlikler);

            // Yeni müsaitlik kayıtlarını ekle
            foreach (var m in musaitlikler)
            {
                _context.OgretmenMusaitlikler.Add(new OgretmenMusaitlik
                {
                    OgretmenID = id,
                    Gun = m.Gun,
                    BaslangicSaati = TimeSpan.Parse(m.Saat),
                    Aciklama = "Müsait Değil"
                });
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadDersProgramiPdf(int id)
        {
            var ogretmen = await _context.Ogretmenler.FindAsync(id);
            if (ogretmen == null)
            {
                return NotFound();
            }

            var dersProgrami = await _context.DersProgramlari
                .Include(dp => dp.Ders)
                .Include(dp => dp.Sinif)
                .Include(dp => dp.Ogretmen)
                .Where(dp => dp.OgretmenID == id)
                .OrderBy(dp => dp.BaslangicSaati)
                .ThenBy(dp => dp.Gun)
                .ToListAsync();

            var pdfBytes = _pdfService.GenerateDersProgramiPdf(dersProgrami, ogretmen.AdSoyad, ogretmen.Bolum);
            
            return File(pdfBytes, "application/pdf", $"DersProgrami_{ogretmen.AdSoyad.Replace(" ", "_")}.pdf");
        }

        // GET: Ogretmen/PendingEmails
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PendingEmails()
        {
            var ogretmenler = await _context.Ogretmenler
                .Where(o => !string.IsNullOrEmpty(o.PendingEmail))
                .ToListAsync();
            return View(ogretmenler);
        }

        // POST: Ogretmen/ApproveEmailChange
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveEmailChange(int id)
        {
            var ogretmen = await _context.Ogretmenler.FindAsync(id);
            if (ogretmen == null || string.IsNullOrEmpty(ogretmen.PendingEmail))
            {
                return NotFound();
            }

            // ApplicationUser'ı güncelle
            var user = await _userManager.FindByEmailAsync(ogretmen.Email);
            if (user != null)
            {
                user.Email = ogretmen.PendingEmail;
                user.UserName = ogretmen.PendingEmail;
                var result = await _userManager.UpdateAsync(user);
                
                if (result.Succeeded)
                {
                    // Öğretmen tablosunu güncelle
                    ogretmen.Email = ogretmen.PendingEmail;
                    ogretmen.PendingEmail = null;
                    await _context.SaveChangesAsync();

                    TempData["StatusMessage"] = "E-posta değişikliği onaylandı.";
                }
                else
                {
                    TempData["ErrorMessage"] = "E-posta değişikliği yapılırken bir hata oluştu.";
                }
            }

            return RedirectToAction(nameof(PendingEmails));
        }

        // POST: Ogretmen/RejectEmailChange
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectEmailChange(int id)
        {
            var ogretmen = await _context.Ogretmenler.FindAsync(id);
            if (ogretmen == null)
            {
                return NotFound();
            }

            ogretmen.PendingEmail = null;
            await _context.SaveChangesAsync();

            TempData["StatusMessage"] = "E-posta değişikliği reddedildi.";
            return RedirectToAction(nameof(PendingEmails));
        }
    }
}
    