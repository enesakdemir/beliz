namespace DersProgramiMVC.Models
{
    public class DersOgretmen
    {
        public int OgretmenID { get; set; }
        public int DersID { get; set; }

        public Ogretmen? Ogretmen { get; set; }
        public Ders? Ders { get; set; }
    }
}
