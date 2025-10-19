using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DersProgramiMVC.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text;
using DinkToPdf;
using DinkToPdf.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authorization;

namespace DersProgramiMVC.Controllers
{
    public class DersProgramiController : Controller
    {
        private readonly DersProgramiContext _context;
        private readonly IConverter _converter;
        private readonly ILogger<DersProgramiController> _logger;

        public DersProgramiController(DersProgramiContext context, IConverter converter, ILogger<DersProgramiController> logger)
        {
            _context = context;
            _converter = converter;
            _logger = logger;
        }

        [AllowAnonymous]
        public IActionResult Index(int? sinifID)
        {
            ViewBag.Siniflar = _context.Siniflar.ToList();
            ViewBag.SeciliSinif = sinifID.HasValue ? sinifID : null;
            ViewBag.Gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
            ViewBag.Dersler = _context.Dersler.ToList();

            // Sınıf seçilmediyse boş liste döndür
            if (!sinifID.HasValue)
            {
                return View(new List<DersProgrami>());
            }

            var dersProgrami = _context.DersProgramlari
                .Include(dp => dp.Ders)
                .Include(dp => dp.Ogretmen)
                .Include(dp => dp.Sinif)
                .Where(dp => dp.SinifID == sinifID)
                .ToList();

            return View(dersProgrami);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> OtomatikDersDagit(int sinifId)
        {
            try
            {
                var sinif = await _context.Siniflar.FindAsync(sinifId);
                if (sinif == null)
                {
                    TempData["Error"] = "Sınıf bulunamadı.";
                    return RedirectToAction(nameof(Index));
                }

                // Mevcut programı temizle
                var mevcutProgram = await _context.DersProgramlari
                    .Where(dp => dp.SinifID == sinifId)
                    .ToListAsync();
                
                _context.DersProgramlari.RemoveRange(mevcutProgram);
                await _context.SaveChangesAsync();

                // Dersleri ve öğretmenleri getir
                var dersler = await _context.Dersler
                    .Include(d => d.DersOgretmenler)
                        .ThenInclude(do_ => do_.Ogretmen)
                    .ToListAsync();

                var gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
                var saatler = new[]
                {
                    new TimeSpan(8, 30, 0),
                    new TimeSpan(9, 30, 0),
                    new TimeSpan(10, 30, 0),
                    new TimeSpan(11, 30, 0),
                    new TimeSpan(12, 30, 0),
                    new TimeSpan(13, 30, 0),
                    new TimeSpan(14, 30, 0)
                };

                var random = new Random();
                var yeniProgram = new List<DersProgrami>();

                // Otomatik dağıtımda da aynı dersin aynı öğretmen kontrolü
                foreach (var ders in dersler)
                {
                    var eklenenDersSayisi = 0;
                    var denemeSayisi = 0;
                    const int maxDeneme = 100;

                    // Bu ders için mevcut ders sayısını ve öğretmenini kontrol et
                    var mevcutDers = await _context.DersProgramlari
                        .Where(dp => dp.DersID == ders.DersID && 
                                    dp.SinifID == sinifId)
                        .Select(dp => new { dp.OgretmenID })
                        .FirstOrDefaultAsync();

                    var secilenOgretmenID = mevcutDers?.OgretmenID;

                    // Eğer bu ders için daha önce bir öğretmen atanmışsa, aynı öğretmeni kullan
                    List<Ogretmen> kullanilacakOgretmenler;
                    if (secilenOgretmenID.HasValue)
                    {
                        kullanilacakOgretmenler = ders.DersOgretmenler
                            .Where(do_ => do_.OgretmenID == secilenOgretmenID.Value)
                            .Select(do_ => do_.Ogretmen)
                            .Where(o => o != null)
                            .ToList();
                    }
                    else
                    {
                        // İlk kez öğretmen seçilecekse tüm uygun öğretmenlerden seç
                        kullanilacakOgretmenler = ders.DersOgretmenler
                            .Select(do_ => do_.Ogretmen)
                            .Where(o => o != null)
                            .OrderBy(x => random.Next())
                            .ToList();
                    }

                    // Bu ders için mevcut ders sayısını kontrol et
                    var mevcutDersSayisi = await _context.DersProgramlari
                        .CountAsync(dp => dp.DersID == ders.DersID && 
                                        dp.SinifID == sinifId);

                    // Eğer haftalık ders saati dolmuşsa, bu dersi atla
                    if (mevcutDersSayisi >= ders.HaftalikDersSaati)
                    {
                        continue;
                    }

                    // Eklenecek ders sayısı = Haftalık ders saati - Mevcut ders sayısı
                    var eklenecekDersSayisi = ders.HaftalikDersSaati - mevcutDersSayisi;

                    // Dersleri günlere dengeli dağıtmak için, önce en az dersi olan günleri seç
                    var gunlukDersSayilari = gunler.ToDictionary(
                        g => g,
                        g => yeniProgram.Count(dp => dp.Gun == g)
                    );

                    while (eklenenDersSayisi < eklenecekDersSayisi && denemeSayisi < maxDeneme)
                    {
                        denemeSayisi++;

                        // En az dersi olan günü seç
                        var enAzDersliGun = gunlukDersSayilari
                            .OrderBy(kvp => kvp.Value)
                            .First().Key;

                        // O gün için uygun bir saat bul
                        foreach (var saat in saatler.OrderBy(x => random.Next()))
                        {
                            foreach (var ogretmen in kullanilacakOgretmenler)
                            {
                                // Çakışma kontrolleri
                                var sinifCakismasi = yeniProgram.Any(dp =>
                                    dp.Gun == enAzDersliGun && dp.BaslangicSaati == saat);

                                var ogretmenCakismasi = yeniProgram.Any(dp =>
                                    dp.OgretmenID == ogretmen.OgretmenID &&
                                    dp.Gun == enAzDersliGun && dp.BaslangicSaati == saat);

                                var gunlukDersSayisi = yeniProgram.Count(dp =>
                                    dp.Gun == enAzDersliGun && dp.DersID == ders.DersID);

                                var ogretmeninGunlukDersSayisi = yeniProgram.Count(dp =>
                                    dp.OgretmenID == ogretmen.OgretmenID && dp.Gun == enAzDersliGun);

                                if (!sinifCakismasi && !ogretmenCakismasi && 
                                    gunlukDersSayisi < 2 && ogretmeninGunlukDersSayisi < 6)
                                {
                                    yeniProgram.Add(new DersProgrami
                                    {
                                        SinifID = sinifId,
                                        DersID = ders.DersID,
                                        OgretmenID = ogretmen.OgretmenID,
                                        Gun = enAzDersliGun,
                                        BaslangicSaati = saat,
                                        Sure = 40
                                    });

                                    // Günlük ders sayısını güncelle
                                    gunlukDersSayilari[enAzDersliGun]++;
                                    eklenenDersSayisi++;
                                    break;
                                }
                            }

                            if (eklenenDersSayisi == eklenecekDersSayisi)
                                break;
                        }
                    }

                    if (eklenenDersSayisi < eklenecekDersSayisi)
                    {
                        TempData["Warning"] = $"{ders.DersAdi} dersi için haftalık {eklenecekDersSayisi} saat ders eklenemedi. Sadece {eklenenDersSayisi} saat eklenebildi.";
                    }
                }

                // Yeni programı kaydet
                await _context.DersProgramlari.AddRangeAsync(yeniProgram);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Ders programı başarıyla oluşturuldu.";
                return RedirectToAction(nameof(Index), new { sinifID = sinifId });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ders programı oluşturulurken bir hata oluştu.";
                return RedirectToAction(nameof(Index), new { sinifID = sinifId });
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Teacher")]
        public IActionResult Create()
        {
            ViewBag.Dersler = new SelectList(_context.Dersler.ToList(), "DersID", "DersAdi");
            ViewBag.Ogretmenler = new List<Ogretmen>();
            ViewBag.Siniflar = new SelectList(_context.Siniflar.ToList(), "SinifID", "SinifAdi");
            ViewBag.Gunler = new SelectList(new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" });

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Create(DersProgrami dersProgrami)
        {
            // Süre bilgisini formdan gelmediği için burada manuel olarak ata
            dersProgrami.Sure = 40;

            // Model binding'den gelen 'Sure' hatasını temizle (eğer varsa)
            ModelState.Remove(nameof(DersProgrami.Sure)); 

            // Modeli manuel olarak tekrar validate et (artık Sure = 40 olduğu için geçerli olmalı)
            TryValidateModel(dersProgrami); 

            // Hata durumunda Index view'ını yeniden doldurmak için yardımcı metot
            async Task<IActionResult> ReRenderIndexView()
            {
                ViewBag.Siniflar = await _context.Siniflar.ToListAsync();
                ViewBag.SeciliSinif = dersProgrami.SinifID;
                ViewBag.Gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
                ViewBag.Dersler = await _context.Dersler.ToListAsync();
                // ViewBag.Ogretmenler'i de doldurmak gerekebilir, ancak bu ders seçimine bağlı.
                // Şimdilik boş bırakabilir veya seçili derse göre doldurabiliriz.
                ViewBag.Ogretmenler = new SelectList(await _context.DersOgretmenler
                                                    .Include(do_ => do_.Ogretmen)
                                                    .Where(do_ => do_.DersID == dersProgrami.DersID)
                                                    .Select(do_ => do_.Ogretmen)
                                                    .ToListAsync(), "OgretmenID", "AdSoyad", dersProgrami.OgretmenID);

                var dersProgramiList = await _context.DersProgramlari
                    .Include(dp => dp.Ders)
                    .Include(dp => dp.Ogretmen)
                    .Include(dp => dp.Sinif)
                    .Where(dp => dp.SinifID == dersProgrami.SinifID)
                    .ToListAsync();
                return View("Index", dersProgramiList);
            }

            if (!ModelState.IsValid)
            {
                // Model geçerli değilse gerekli ViewBag'leri doldurup Index view'ını döndür
                return await ReRenderIndexView();
            }

            // Çakışma kontrolü
            var cakisanDers = await _context.DersProgramlari.AnyAsync(dp =>
                dp.SinifID == dersProgrami.SinifID &&
                dp.Gun == dersProgrami.Gun &&
                dp.BaslangicSaati == dersProgrami.BaslangicSaati);

            if (cakisanDers)
            {
                ModelState.AddModelError("", "Bu saatte sınıfta başka bir ders bulunmaktadır.");
                return await ReRenderIndexView();
            }

            // Aynı dersin farklı öğretmen kontrolü
            var mevcutDersOgretmen = await _context.DersProgramlari
                .Where(dp => dp.DersID == dersProgrami.DersID && 
                           dp.SinifID == dersProgrami.SinifID)
                .Select(dp => dp.OgretmenID)
                .FirstOrDefaultAsync();

            if (mevcutDersOgretmen != 0 && mevcutDersOgretmen != dersProgrami.OgretmenID)
            {
                var ogretmen = await _context.Ogretmenler.FindAsync(mevcutDersOgretmen);
                ModelState.AddModelError("", $"Bu sınıfta bu dersi {ogretmen?.AdSoyad} vermektedir. Aynı dersi farklı öğretmenler veremez.");
                return await ReRenderIndexView();
            }

            // Sınıfın o gün için toplam ders sayısı kontrolü
            var sinifGunlukDersSayisi = await _context.DersProgramlari
                .CountAsync(dp => dp.SinifID == dersProgrami.SinifID && 
                                dp.Gun == dersProgrami.Gun);

            if (sinifGunlukDersSayisi >= 7)
            {
                ModelState.AddModelError("", "Bir günde en fazla 7 ders olabilir.");
                return await ReRenderIndexView();
            }

            // Öğretmen çakışma kontrolü
            var ogretmenCakismasi = await _context.DersProgramlari.AnyAsync(dp =>
                dp.OgretmenID == dersProgrami.OgretmenID &&
                dp.Gun == dersProgrami.Gun && dp.BaslangicSaati == dersProgrami.BaslangicSaati);

            if (ogretmenCakismasi)
            {
                ModelState.AddModelError("", "Bu saatte öğretmenin başka bir dersi bulunmaktadır.");
                return await ReRenderIndexView();
            }

            // Öğretmenin günlük ders sayısı kontrolü
            var ogretmeninGunlukDersSayisi = await _context.DersProgramlari
                .CountAsync(dp => dp.OgretmenID == dersProgrami.OgretmenID && 
                                dp.Gun == dersProgrami.Gun);

            if (ogretmeninGunlukDersSayisi >= 6)
            {
                ModelState.AddModelError("", "Bir öğretmen günde en fazla 6 ders verebilir.");
                return await ReRenderIndexView();
            }

            // Haftalık ders saati kontrolü
            var ders = await _context.Dersler.FindAsync(dersProgrami.DersID);
            if (ders != null)
            {
                var mevcutDersSayisi = await _context.DersProgramlari
                    .CountAsync(dp => dp.DersID == dersProgrami.DersID && 
                                    dp.SinifID == dersProgrami.SinifID);

                if (mevcutDersSayisi >= ders.HaftalikDersSaati)
                {
                    ModelState.AddModelError("", $"Bu dersin haftalık ders saati sınırına ({ders.HaftalikDersSaati}) ulaşılmıştır.");
                    return await ReRenderIndexView();
                }
            }

            _context.Add(dersProgrami);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Ders başarıyla eklendi.";
            return RedirectToAction(nameof(Index), new { sinifID = dersProgrami.SinifID });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Delete(int id)
        {
            var dersProgrami = await _context.DersProgramlari.FindAsync(id);
            if (dersProgrami == null)
            {
                TempData["Error"] = "Ders bulunamadı.";
                return RedirectToAction(nameof(Index));
            }

            var sinifId = dersProgrami.SinifID;
            _context.DersProgramlari.Remove(dersProgrami);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Ders başarıyla silindi.";
            return RedirectToAction(nameof(Index), new { sinifID = sinifId });
        }

        [HttpGet]
        [Authorize]
        public JsonResult GetOgretmenlerByDers(int dersId)
        {
            var ogretmenler = _context.DersOgretmenler
                .Include(do_ => do_.Ogretmen)
                .Where(do_ => do_.DersID == dersId)
                .Select(do_ => new
                {
                    ogretmenID = do_.OgretmenID,
                    adSoyad = do_.Ogretmen == null ? null : do_.Ogretmen.AdSoyad 
                })
                .ToList();

            return Json(ogretmenler);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> TumDersleriSil(int sinifID)
        {
            try
            {
                var dersProgramlari = await _context.DersProgramlari
                    .Where(dp => dp.SinifID == sinifID)
                    .ToListAsync();

                if (dersProgramlari.Any())
                {
                    _context.DersProgramlari.RemoveRange(dersProgramlari);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Seçili sınıfa ait tüm dersler başarıyla silindi.";
                }
                else
                {
                    TempData["Info"] = "Seçili sınıfa ait silinecek ders bulunamadı.";
                }
            }
            catch (Exception)
            {
                // Loglama yapılabilir
                TempData["Error"] = "Dersler silinirken bir hata oluştu.";
            }

            return RedirectToAction(nameof(Index), new { sinifID = sinifID });
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> IndirilecekProgramPDF(int? sinifID)
        {
            if (!sinifID.HasValue)
            {
                return BadRequest("Sınıf ID gereklidir.");
            }

            var sinif = await _context.Siniflar.FindAsync(sinifID);
            if (sinif == null)
            {
                return NotFound("Sınıf bulunamadı.");
            }

            var dersProgrami = await _context.DersProgramlari
                .Include(dp => dp.Ders)
                .Include(dp => dp.Ogretmen)
                .Include(dp => dp.Sinif)
                .Where(dp => dp.SinifID == sinifID)
                .OrderBy(dp => dp.Gun)
                .ThenBy(dp => dp.BaslangicSaati)
                .ToListAsync();

            var gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
            var saatler = new[] { "08:30", "09:30", "10:30", "11:30", "12:30", "13:30", "14:30" };

            var sb = new StringBuilder();
            sb.AppendLine($"<html><head>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: Arial, sans-serif; }");
            sb.AppendLine("table { width: 100%; border-collapse: collapse; margin-top: 20px; }");
            sb.AppendLine("th, td { border: 1px solid #ddd; padding: 8px; text-align: center; }");
            sb.AppendLine("th { background-color: #f2f2f2; }");
            sb.AppendLine("h1 { text-align: center; color: #333; }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head><body>");
            sb.AppendLine($"<h1>{sinif.SinifAdi} Sınıfı Ders Programı</h1>");
            
            sb.AppendLine("<table>");
            
            // Başlık satırı
            sb.AppendLine("<tr><th>Saat</th>");
            foreach (var gun in gunler)
            {
                sb.AppendLine($"<th>{gun}</th>");
            }
            sb.AppendLine("</tr>");

            // Her saat için
            foreach (var saat in saatler)
            {
                sb.AppendLine("<tr>");
                sb.AppendLine($"<td>{saat}</td>");
                
                // Her gün için
                foreach (var gun in gunler)
                {
                    var ders = dersProgrami.FirstOrDefault(d => 
                        d.Gun == gun && 
                        d.BaslangicSaati.ToString(@"hh\:mm") == saat);

                    if (ders != null)
                    {
                        sb.AppendLine($"<td>{ders.Ders?.DersAdi}<br>{ders.Ogretmen?.AdSoyad}</td>");
                    }
                    else
                    {
                        sb.AppendLine("<td>-</td>");
                    }
                }
                
                sb.AppendLine("</tr>");
            }
            
            sb.AppendLine("</table>");
            sb.AppendLine("</body></html>");

            var doc = new HtmlToPdfDocument()
            {
                GlobalSettings = {
                    ColorMode = ColorMode.Color,
                    Orientation = Orientation.Landscape,
                    PaperSize = PaperKind.A4,
                },
                Objects = {
                    new ObjectSettings() {
                        HtmlContent = sb.ToString(),
                        WebSettings = { DefaultEncoding = "utf-8" }
                    }
                }
            };

            var pdfBytes = _converter.Convert(doc);
            return File(pdfBytes, "application/pdf", $"{sinif.SinifAdi}_DersProgrami.pdf");
        }

        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> ExportToPdf()
        {
            try
            {
                var dersProgrami = await _context.DersProgramlari
                    .Include(d => d.Ders)
                    .Include(d => d.Ogretmen)
                    .Include(d => d.Sinif)
                    .ToListAsync();

                var doc = new HtmlToPdfDocument()
                {
                    GlobalSettings = {
                        ColorMode = ColorMode.Color,
                        Orientation = Orientation.Landscape,
                        PaperSize = PaperKind.A4,
                    },
                    Objects = {
                        new ObjectSettings() {
                            HtmlContent = "Ders programı için PDF oluşturuluyor...",
                            WebSettings = { DefaultEncoding = "utf-8" }
                        }
                    }
                };

                var pdfBytes = _converter.Convert(doc);
                return File(pdfBytes, "application/pdf", "DersProgrami.pdf");
            }
            catch (Exception)
            {
                // Log the error
                return RedirectToAction("Index", new { error = "PDF oluşturulurken bir hata oluştu." });
            }
        }

        public async Task<IActionResult> GeneratePdf()
        {
            try
            {
                var dersProgrami = await _context.DersProgramlari
                    .Include(d => d.Ders)
                    .Include(d => d.Ogretmen)
                    .Include(d => d.Sinif)
                    .ToListAsync();

                var doc = new HtmlToPdfDocument()
                {
                    GlobalSettings = {
                        ColorMode = ColorMode.Color,
                        Orientation = Orientation.Landscape,
                        PaperSize = PaperKind.A4,
                    },
                    Objects = {
                        new ObjectSettings() {
                            HtmlContent = "Ders programı için PDF oluşturuluyor...",
                            WebSettings = { DefaultEncoding = "utf-8" }
                        }
                    }
                };

                var pdfBytes = _converter.Convert(doc);
                return File(pdfBytes, "application/pdf", "DersProgrami.pdf");
            }
            catch (Exception)
            {
                // Log the error
                return RedirectToAction("Index", new { error = "PDF oluşturulurken bir hata oluştu." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken] // AJAX için de token kontrolü önemli
        public async Task<IActionResult> CreateJson([Bind("DersID,SinifID,OgretmenID,Gun,BaslangicSaati")] DersProgrami dersProgrami)
        {
            // Süre bilgisini manuel olarak ata (varsayılan 40dk)
            dersProgrami.Sure = 40;

            // --- Başlangıç: Çakışma ve Kural Kontrolleri (Mevcut Create metodundan alındı) ---
            
            // Sınıf zaman çakışması
            var cakisanDers = await _context.DersProgramlari.AnyAsync(dp =>
                dp.SinifID == dersProgrami.SinifID &&
                dp.Gun == dersProgrami.Gun &&
                dp.BaslangicSaati == dersProgrami.BaslangicSaati);
            if (cakisanDers)
            {
                return Json(new { success = false, message = "Bu saatte sınıfta başka bir ders bulunmaktadır." });
            }

            // Aynı dersin farklı öğretmen kontrolü
            var mevcutDersOgretmen = await _context.DersProgramlari
                .Where(dp => dp.DersID == dersProgrami.DersID && dp.SinifID == dersProgrami.SinifID)
                .Select(dp => dp.OgretmenID)
                .FirstOrDefaultAsync();
            if (mevcutDersOgretmen != 0 && mevcutDersOgretmen != dersProgrami.OgretmenID)
            {
                var ogretmen = await _context.Ogretmenler.FindAsync(mevcutDersOgretmen);
                return Json(new { success = false, message = $"Bu sınıfta bu dersi {ogretmen?.AdSoyad} vermektedir. Aynı dersi farklı öğretmenler veremez." });
            }

            // Sınıfın o gün için toplam ders sayısı kontrolü
            var sinifGunlukDersSayisi = await _context.DersProgramlari
                .CountAsync(dp => dp.SinifID == dersProgrami.SinifID && dp.Gun == dersProgrami.Gun);
            if (sinifGunlukDersSayisi >= 7)
            {
                return Json(new { success = false, message = "Bir günde en fazla 7 ders olabilir." });
            }

            // Öğretmen çakışma kontrolü
            var ogretmenCakismasi = await _context.DersProgramlari.AnyAsync(dp =>
                dp.OgretmenID == dersProgrami.OgretmenID &&
                dp.Gun == dersProgrami.Gun && dp.BaslangicSaati == dersProgrami.BaslangicSaati);
            if (ogretmenCakismasi)
            {
                return Json(new { success = false, message = "Bu saatte öğretmenin başka bir dersi bulunmaktadır." });
            }

            // Öğretmenin günlük ders sayısı kontrolü
            var ogretmeninGunlukDersSayisi = await _context.DersProgramlari
                .CountAsync(dp => dp.OgretmenID == dersProgrami.OgretmenID && dp.Gun == dersProgrami.Gun);
            if (ogretmeninGunlukDersSayisi >= 6)
            {
                return Json(new { success = false, message = "Bir öğretmen günde en fazla 6 ders verebilir." });
            }

            // Haftalık ders saati kontrolü
            var ders = await _context.Dersler.FindAsync(dersProgrami.DersID);
            if (ders != null)
            {
                var mevcutDersSayisi = await _context.DersProgramlari
                    .CountAsync(dp => dp.DersID == dersProgrami.DersID && dp.SinifID == dersProgrami.SinifID);
                if (mevcutDersSayisi >= ders.HaftalikDersSaati)
                {
                     return Json(new { success = false, message = $"Bu dersin haftalık ders saati sınırına ({ders.HaftalikDersSaati}) ulaşılmıştır." });
                }
            }
            // --- Bitiş: Çakışma ve Kural Kontrolleri ---
            
            try
            {
                // Null check eklendi
                if(ders == null)
                {
                    return Json(new { success = false, message = "Ders bulunamadı." });
                }
                var ogretmen = await _context.Ogretmenler.FindAsync(dersProgrami.OgretmenID);
                if(ogretmen == null)
                {
                    return Json(new { success = false, message = "Öğretmen bulunamadı." });
                }

                _context.DersProgramlari.Add(dersProgrami);
                await _context.SaveChangesAsync();

                // Başarı durumunda eklenen dersin bilgilerini döndür (JS ile tabloya eklemek için)
                return Json(new 
                {
                    success = true,
                    message = "Ders başarıyla eklendi.",
                    dersProgrami = new // Sadece gerekli bilgileri gönderelim
                    {
                        dersProgramiID = dersProgrami.DersProgramiID,
                        gun = dersProgrami.Gun,
                        baslangicSaati = dersProgrami.BaslangicSaati.ToString(@"hh\:mm"), // Formatlı saat
                        dersAdi = ders.DersAdi, // İlişkili dersin adı
                        ogretmenAdi = ogretmen.AdSoyad // İlişkili öğretmenin adı
                    }
                });
            }
            catch (Exception)
            {
                // Hatayı detaylı logla
                _logger.LogError("CreateJson action hata verdi. Gelen Veri: DersID={DersID}, SinifID={SinifID}, OgretmenID={OgretmenID}, Gun={Gun}, BaslangicSaati={BaslangicSaati}", 
                                 dersProgrami.DersID, dersProgrami.SinifID, dersProgrami.OgretmenID, dersProgrami.Gun, dersProgrami.BaslangicSaati);
                
                // Genel hata mesajını döndür
                return Json(new { success = false, message = "Ders eklenirken sunucu tarafında bir hata oluştu. Detaylar loglandı." });
            }
        }
    }
}
