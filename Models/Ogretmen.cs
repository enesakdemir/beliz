using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DersProgramiMVC.Models
{
    public class Ogretmen
    {
        public int OgretmenID { get; set; }

        [Required]
        public string AdSoyad { get; set; } = string.Empty;

        [Required]
        public string Bolum { get; set; } = string.Empty;

        public ICollection<Ders> Dersler { get; set; } = new List<Ders>();
    }
}
