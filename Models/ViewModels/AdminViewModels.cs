using System.ComponentModel.DataAnnotations;
using DersProgramiMVC.Models;

namespace DersProgramiMVC.Models.ViewModels
{
    public class EditUserViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta alanı zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Display(Name = "Bölüm")]
        public string Bolum { get; set; } = string.Empty;

        [Display(Name = "Öğrenci Numarası")]
        public string StudentNumber { get; set; } = string.Empty;

        [Display(Name = "Kullanıcı Tipi")]
        public UserType UserType { get; set; }

        [Display(Name = "Roller")]
        public List<string> SelectedRoles { get; set; } = new List<string>();

        public List<string> AllRoles { get; set; } = new List<string>();
    }
} 