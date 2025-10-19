using System;
using System.ComponentModel.DataAnnotations;

namespace DersProgramiMVC.Models
{
    public class OgretmenMusaitlik
    {
        public int OgretmenMusaitlikID { get; set; }
        
        public int OgretmenID { get; set; }
        public Ogretmen? Ogretmen { get; set; }
        
        [Required]
        public string Gun { get; set; } = "";
        
        [Required]
        public TimeSpan BaslangicSaati { get; set; }
        
        public string Aciklama { get; set; } = "Müsait Değil";
        
        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
    }
} 