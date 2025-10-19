using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DersProgramiMVC.Models
{
    public class Ogretmen
    {
        public int OgretmenID { get; set; }

        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Bölüm alanı zorunludur.")]
        [Display(Name = "Bölüm")]
        public string Bolum { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta alanı zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "Bekleyen E-posta Değişikliği")]
        public string? PendingEmail { get; set; }

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        public virtual ICollection<DersOgretmen> DersOgretmenler { get; set; } = new List<DersOgretmen>();
        public virtual ICollection<DersProgrami> DersProgramlari { get; set; } = new List<DersProgrami>();
        public virtual ICollection<OgretmenMusaitlik> Musaitlikler { get; set; } = new List<OgretmenMusaitlik>();

        public Ogretmen()
        {
            DersOgretmenler = new HashSet<DersOgretmen>();
            DersProgramlari = new HashSet<DersProgrami>();
            Musaitlikler = new HashSet<OgretmenMusaitlik>();
        }
    }
}
