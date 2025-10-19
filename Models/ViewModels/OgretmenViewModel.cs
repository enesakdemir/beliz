using DersProgramiMVC.Models;
using System.ComponentModel.DataAnnotations;

namespace DersProgramiMVC.Models.ViewModels
{
    public class OgretmenViewModel
    {
        [Required]
        public required Ogretmen Ogretmen { get; set; }
        public bool CanEdit { get; set; }
    }
} 