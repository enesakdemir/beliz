using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DersProgramiMVC.Models;
using System.Linq;
using System.Threading.Tasks;

namespace DersProgramiMVC.Controllers
{
    public class DersProgramiController : Controller
    {
        private readonly DersProgramiContext _context;

        public DersProgramiController(DersProgramiContext context)
        {
            _context = context;
        }

        public IActionResult Index(int? sinifID)
        {
            ViewBag.Siniflar = _context.Siniflar.ToList();
            ViewBag.SeciliSinif = sinifID;
            ViewBag.Gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };

            var dersProgrami = _context.DersProgramlari
                .Include(dp => dp.Ders)
                .Include(dp => dp.Ogretmen)
                .Include(dp => dp.Sinif)
                .Where(dp => !sinifID.HasValue || dp.SinifID == sinifID)
                .ToList();

            return View(dersProgrami);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Dersler = _context.Dersler.ToList();
            ViewBag.Ogretmenler = new List<Ogretmen>();
            ViewBag.Siniflar = _context.Siniflar.ToList();
            ViewBag.Gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(DersProgrami dersProgrami)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Dersler = _context.Dersler.ToList();
                ViewBag.Ogretmenler = _context.Ogretmenler.ToList();
                ViewBag.Siniflar = _context.Siniflar.ToList();
                ViewBag.Gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
                return View(dersProgrami);
            }

            // Çakışma kontrolü
            var cakisanDers = _context.DersProgramlari.Any(dp =>
                dp.SinifID == dersProgrami.SinifID &&
                dp.Gun == dersProgrami.Gun &&
                dp.BaslangicSaati == dersProgrami.BaslangicSaati);

            if (cakisanDers)
            {
                ModelState.AddModelError("", "Bu saatte sınıfta başka bir ders bulunmaktadır.");
                ViewBag.Dersler = _context.Dersler.ToList();
                ViewBag.Ogretmenler = _context.Ogretmenler.ToList();
                ViewBag.Siniflar = _context.Siniflar.ToList();
                ViewBag.Gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
                return View(dersProgrami);
            }

            // Öğretmen çakışma kontrolü
            var ogretmenCakisanDers = _context.DersProgramlari.Any(dp =>
                dp.OgretmenID == dersProgrami.OgretmenID &&
                dp.Gun == dersProgrami.Gun &&
                dp.BaslangicSaati == dersProgrami.BaslangicSaati);

            if (ogretmenCakisanDers)
            {
                ModelState.AddModelError("", "Bu saatte öğretmenin başka bir dersi bulunmaktadır.");
                ViewBag.Dersler = _context.Dersler.ToList();
                ViewBag.Ogretmenler = _context.Ogretmenler.ToList();
                ViewBag.Siniflar = _context.Siniflar.ToList();
                ViewBag.Gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
                return View(dersProgrami);
            }

            _context.DersProgramlari.Add(dersProgrami);
            _context.SaveChanges();
            TempData["Basarili"] = "Ders başarıyla eklendi.";
            return RedirectToAction("Index", new { sinifID = dersProgrami.SinifID });
        }

        [HttpGet]
        public JsonResult GetOgretmenlerByDers(int dersId)
        {
            var ders = _context.Dersler
                .Include(d => d.Ogretmenler)
                .FirstOrDefault(d => d.DersID == dersId);

            if (ders == null)
                return Json(new List<object>());

            var ogretmenler = ders.Ogretmenler
                .Select(o => new { ogretmenID = o.OgretmenID, adSoyad = o.AdSoyad })
                .ToList();

            return Json(ogretmenler);
        }

        [HttpPost]
        public async Task<IActionResult> OtomatikDersDagit(int sinifId)
        {
            var sinif = _context.Siniflar.FirstOrDefault(s => s.SinifID == sinifId);
            if (sinif == null)
            {
                TempData["Hata"] = "Sınıf bulunamadı.";
                return RedirectToAction("Index");
            }

            // Mevcut programı temizle
            var mevcutProgram = _context.DersProgramlari.Where(dp => dp.SinifID == sinifId).ToList();
            _context.DersProgramlari.RemoveRange(mevcutProgram);
            await _context.SaveChangesAsync();

            var dersler = _context.Dersler
                .Include(d => d.Ogretmenler)
                .Where(d => d.Ogretmenler.Any())
                .ToList();

            if (!dersler.Any())
            {
                TempData["Hata"] = "Öğretmen atanmış ders bulunamadı.";
                return RedirectToAction("Index", new { sinifID = sinifId });
            }

            var gunler = new[] { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma" };
            var saatler = new[] { 
                new TimeSpan(8, 30, 0), new TimeSpan(9, 30, 0), 
                new TimeSpan(10, 30, 0), new TimeSpan(11, 30, 0),
                new TimeSpan(12, 30, 0), new TimeSpan(13, 30, 0),
                new TimeSpan(14, 30, 0), new TimeSpan(15, 30, 0)
            };

            var dersSuresi = new TimeSpan(1, 0, 0); // 1 saat
            var rnd = new Random();

            // Her ders için günlük ders sayısını belirle
            var dersSaatSayilari = new Dictionary<string, int>();
            foreach (var ders in dersler)
            {
                dersSaatSayilari[ders.DersAdi] = Math.Min(5, Math.Max(2, rnd.Next(2, 6)));
            }

            // Dersleri öncelik sırasına göre sırala
            dersler = dersler.OrderByDescending(d => dersSaatSayilari[d.DersAdi]).ToList();

            foreach (var ders in dersler)
            {
                var ogretmenler = ders.Ogretmenler.ToList();
                if (!ogretmenler.Any()) continue;

                int hedefSaat = dersSaatSayilari[ders.DersAdi];
                int eklenen = 0;
                int denemeSayisi = 0;
                const int maxDeneme = 100;

                while (eklenen < hedefSaat && denemeSayisi < maxDeneme)
                {
                    denemeSayisi++;
                    var gun = gunler[rnd.Next(gunler.Length)];
                    var saat = saatler[rnd.Next(saatler.Length)];

                    // Öğretmenleri rastgele sırala
                    ogretmenler = ogretmenler.OrderBy(x => rnd.Next()).ToList();

                    foreach (var ogretmen in ogretmenler)
                    {
                        // Çakışma kontrolleri
                        bool sinifCakisiyor = _context.DersProgramlari.Any(dp =>
                            dp.SinifID == sinifId && 
                            dp.Gun == gun && 
                            dp.BaslangicSaati == saat);

                        bool ogretmenCakisiyor = _context.DersProgramlari.Any(dp =>
                            dp.OgretmenID == ogretmen.OgretmenID && 
                            dp.Gun == gun && 
                            dp.BaslangicSaati == saat);

                        bool ayniGunOgretmen2SaattenFazla = _context.DersProgramlari.Count(dp =>
                            dp.OgretmenID == ogretmen.OgretmenID && 
                            dp.Gun == gun) >= 2;

                        bool arkaArdArdaAyniDers = _context.DersProgramlari.Any(dp =>
                            dp.SinifID == sinifId && 
                            dp.Gun == gun &&
                            (dp.BaslangicSaati == saat - dersSuresi || 
                             dp.BaslangicSaati == saat + dersSuresi) &&
                            dp.DersID == ders.DersID);

                        if (!sinifCakisiyor && !ogretmenCakisiyor && 
                            !ayniGunOgretmen2SaattenFazla && !arkaArdArdaAyniDers)
                        {
                            var yeni = new DersProgrami
                            {
                                SinifID = sinifId,
                                DersID = ders.DersID,
                                OgretmenID = ogretmen.OgretmenID,
                                Gun = gun,
                                BaslangicSaati = saat,
                                Sure = dersSuresi
                            };

                            _context.DersProgramlari.Add(yeni);
                            await _context.SaveChangesAsync();
                            eklenen++;
                            break;
                        }
                    }
                }

                if (eklenen < hedefSaat)
                {
                    TempData["Uyari"] = $"{ders.DersAdi} dersi için hedeflenen {hedefSaat} saat yerine {eklenen} saat eklenebildi.";
                }
            }

            TempData["Basarili"] = "Dersler akıllı kurallarla başarıyla dağıtıldı.";
            return RedirectToAction("Index", new { sinifID = sinifId });
        }

        [HttpGet]
        public IActionResult Delete(int sinifID)
        {
            var silinecekDersler = _context.DersProgramlari
                .Where(d => d.SinifID == sinifID)
                .ToList();

            if (silinecekDersler.Any())
            {
                _context.DersProgramlari.RemoveRange(silinecekDersler);
                _context.SaveChanges();
                TempData["Basarili"] = "Ders programı başarıyla silindi.";
            }
            else
            {
                TempData["Hata"] = "Silinecek ders bulunamadı.";
            }

            return RedirectToAction("Index", new { sinifID });
        }
    }
}
