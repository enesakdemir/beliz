using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DersProgramiMVC.Models;

namespace DersProgramiMVC
{
    [Route("api/[controller]")]
    [ApiController]
    public class DersController : Controller
    {
        private readonly DersProgramiContext _context;

        public DersController(DersProgramiContext context)
        {
            _context = context;
        }

        // GET: api/Ders
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Ders>>> GetDersler()
        {
            return await _context.Dersler
                .Include(d => d.DersOgretmenler)
                    .ThenInclude(item => item.Ogretmen)
                .ToListAsync();
        }

        // GET: api/Ders/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Ders>> GetDers(int id)
        {
            var ders = await _context.Dersler
                .Include(d => d.DersOgretmenler)
                    .ThenInclude(item => item.Ogretmen)
                .FirstOrDefaultAsync(d => d.DersID == id);

            if (ders == null)
            {
                return NotFound();
            }

            return ders;
        }

        // PUT: api/Ders/5 (Ders Güncelleme)
        [HttpPut("{id}")]
        public async Task<IActionResult> PutDers(int id, [FromBody] Ders ders, [FromQuery] List<int> ogretmenIDs)
        {
            if (id != ders.DersID)
            {
                return BadRequest();
            }

            var mevcutDers = await _context.Dersler
                .Include(d => d.DersOgretmenler)
                .FirstOrDefaultAsync(d => d.DersID == id);

            if (mevcutDers == null)
            {
                return NotFound();
            }

            mevcutDers.DersAdi = ders.DersAdi;
            mevcutDers.Kredi = ders.Kredi;
            mevcutDers.Bolum = ders.Bolum;

            // Mevcut öğretmen ilişkilerini kaldır
            _context.DersOgretmenler.RemoveRange(mevcutDers.DersOgretmenler);

            // Yeni öğretmen ilişkilerini ekle
            foreach (var ogretmenID in ogretmenIDs)
            {
                var ogretmen = await _context.Ogretmenler.FindAsync(ogretmenID);
                if (ogretmen != null)
                {
                    var dersOgretmen = new DersOgretmen
                    {
                        DersID = id,
                        OgretmenID = ogretmenID,
                        Ders = mevcutDers,
                        Ogretmen = ogretmen
                    };
                    _context.DersOgretmenler.Add(dersOgretmen);
                }
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DersExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/Ders (Yeni Ders Ekleme)
        [HttpPost]
        public async Task<ActionResult<Ders>> PostDers([FromBody] Ders ders, [FromQuery] List<int> ogretmenIDs)
        {
            _context.Dersler.Add(ders);
            await _context.SaveChangesAsync();

            // Öğretmen ilişkilerini ekle
            foreach (var ogretmenID in ogretmenIDs)
            {
                var ogretmen = await _context.Ogretmenler.FindAsync(ogretmenID);
                if (ogretmen != null)
                {
                    var dersOgretmen = new DersOgretmen
                    {
                        DersID = ders.DersID,
                        OgretmenID = ogretmenID,
                        Ders = ders,
                        Ogretmen = ogretmen
                    };
                    _context.DersOgretmenler.Add(dersOgretmen);
                }
            }

            await _context.SaveChangesAsync();

            return CreatedAtAction("GetDers", new { id = ders.DersID }, ders);
        }

        private bool DersExists(int id)
        {
            return _context.Dersler.Any(e => e.DersID == id);
        }

        // Yeni Ders Ekleme Sayfasını Açan GET Metodu
        [HttpGet]
        [Route("Create")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Ogretmenler = await _context.Ogretmenler.ToListAsync();
            return View();
        }

        // Formdan Gelen POST İşlemini Yapan Metot
        [HttpPost]
        [Route("Create")]
        public async Task<IActionResult> Create(Ders ders, [FromForm] List<int> ogretmenIDs)
        {
            if (ModelState.IsValid)
            {
                _context.Dersler.Add(ders);
                await _context.SaveChangesAsync();

                foreach (var ogretmenID in ogretmenIDs)
                {
                    var ogretmen = await _context.Ogretmenler.FindAsync(ogretmenID);
                    if (ogretmen != null)
                    {
                        var dersOgretmen = new DersOgretmen
                        {
                            DersID = ders.DersID,
                            OgretmenID = ogretmenID,
                            Ders = ders,
                            Ogretmen = ogretmen
                        };
                        _context.DersOgretmenler.Add(dersOgretmen);
                    }
                }

                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }

            ViewBag.Ogretmenler = await _context.Ogretmenler.ToListAsync();
            return View(ders);
        }
    }
}
