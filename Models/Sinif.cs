using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DersProgramiMVC.Models
{
    public class Sinif
    {
        public int SinifID { get; set; }

        [Required]
        public string SinifAdi { get; set; } = ""; // Hata düzeltilmiş

        public int OgrenciSayisi { get; set; }
        public List<DersProgrami> DersProgramlari { get; set; } = new();
    }
}
