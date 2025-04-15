namespace DersProgramiMVC.Models
{
    public class DersOgretmen
    {
        public int OgretmenID { get; set; }
        public int DersID { get; set; }

        public required Ogretmen Ogretmen { get; set; }
        public required Ders Ders { get; set; }
    }
}
