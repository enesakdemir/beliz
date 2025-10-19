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

        [Required(ErrorMessage = "Haftalık ders saati zorunludur.")]
        [Display(Name = "Haftalık Ders Saati")]
        [Range(1, 10, ErrorMessage = "Haftalık ders saati 1 ile 10 arasında olmalıdır.")]
        public int HaftalikDersSaati { get; set; }

        public ICollection<DersOgretmen> DersOgretmenler { get; set; } = new List<DersOgretmen>();

        public ICollection<DersProgrami> DersProgramlari { get; set; } = new List<DersProgrami>();
    }
}
