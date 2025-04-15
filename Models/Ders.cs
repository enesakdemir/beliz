using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DersProgramiMVC.Models
{
    public class Ders
    {
        public int DersID { get; set; }

        [Required(ErrorMessage = "Ders adı gereklidir.")]
        public string DersAdi { get; set; } = string.Empty;

        public int Kredi { get; set; }

        [Required(ErrorMessage = "Bölüm bilgisi gereklidir.")]
        public string Bolum { get; set; } = "Genel";

        public ICollection<Ogretmen> Ogretmenler { get; set; } = new List<Ogretmen>();

        public ICollection<DersProgrami> DersProgramlari { get; set; } = new List<DersProgrami>();
    }
}
