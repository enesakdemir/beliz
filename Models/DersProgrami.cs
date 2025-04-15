using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DersProgramiMVC.Models
{
    public class DersProgrami
    {
        [Key]
        public int DersProgramiID { get; set; }

        [Required]
        [ForeignKey(nameof(Ders))] // ForeignKey tanımlandı
        public int DersID { get; set; }

        [Required]
        [ForeignKey(nameof(Sinif))]
        public int SinifID { get; set; }

        [Required]
        [ForeignKey(nameof(Ogretmen))]
        public int OgretmenID { get; set; }

        [Required]
        [StringLength(20)]
        public string Gun { get; set; } = "Pazartesi";

        [Required]
        public TimeSpan BaslangicSaati { get; set; } = new TimeSpan(8, 30, 0);

        [Required]
      public TimeSpan Sure { get; set; }


        // **ForeignKey bağlantıları**
        public Ders? Ders { get; set; }  // Nullable '?' ekledim
        public Sinif? Sinif { get; set; }
        public Ogretmen? Ogretmen { get; set; }
    }
}
