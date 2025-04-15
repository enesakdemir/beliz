using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DersProgramiMVC.Models;
using System.Linq;
using System.Threading.Tasks;

namespace DersProgramiMVC.Controllers
{
    public class OgretmenController : Controller
    {
        private readonly DersProgramiContext _context;

        public OgretmenController(DersProgramiContext context)
        {
            _context = context;
        }

        // GET: Ogretmen
        public async Task<IActionResult> Index()
        {
            return View(await _context.Ogretmenler.ToListAsync());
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
                    var iliskiVarMi = await _context.DersOgretmen
                        .AnyAsync(x => x.DersID == ders.DersID && x.OgretmenID == ogretmen.OgretmenID);

                    if (!iliskiVarMi)
                    {
                        _context.DersOgretmen.Add(new DersOgretmen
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

            var ogretmen = await _context.Ogretmenler.FindAsync(id);
            if (ogretmen == null) return NotFound();

            return View(ogretmen);
        }

        // POST: Ogretmen/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("OgretmenID,AdSoyad,Bolum")] Ogretmen ogretmen)
        {
            if (id != ogretmen.OgretmenID) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(ogretmen);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OgretmenExists(ogretmen.OgretmenID)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(ogretmen);
        }

        // GET: Ogretmen/Delete/5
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
    }
}
    