using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace DersProgramiMVC.Models
{
    public enum UserType
    {
        Admin,
        Ogretmen,
        Ogrenci
    }

    public class ApplicationUser : IdentityUser
    {
        public string AdSoyad { get; set; } = string.Empty;
        public UserType UserType { get; set; }
        public string Bolum { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string? Department { get; set; }
        public string? StudentNumber { get; set; }
        public string? ProfilePicture { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public bool IsApproved { get; set; } = false;
    }
} 