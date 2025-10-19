using Microsoft.EntityFrameworkCore;

namespace DersProgramiMVC.Models
{
    public class DersProgramiContext : DbContext
    {
        public DersProgramiContext(DbContextOptions<DersProgramiContext> options)
            : base(options)
        {
        }

        // Ders programı ile ilgili DbSet'ler
        public DbSet<Ders> Dersler { get; set; }
        public DbSet<DersProgrami> DersProgramlari { get; set; }
        public DbSet<Sinif> Siniflar { get; set; }
        public DbSet<Ogretmen> Ogretmenler { get; set; }
        public DbSet<DersOgretmen> DersOgretmenler { get; set; }
        public DbSet<OgretmenMusaitlik> OgretmenMusaitlikler { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // İlişkileri ve konfigürasyonları burada tanımlayabiliriz
            modelBuilder.Entity<DersProgrami>()
                .HasOne(dp => dp.Ders)
                .WithMany(d => d.DersProgramlari)
                .HasForeignKey(dp => dp.DersID);

            modelBuilder.Entity<DersProgrami>()
                .HasOne(dp => dp.Sinif)
                .WithMany(s => s.DersProgramlari)
                .HasForeignKey(dp => dp.SinifID);

            modelBuilder.Entity<DersProgrami>()
                .HasOne(dp => dp.Ogretmen)
                .WithMany()
                .HasForeignKey(dp => dp.OgretmenID);

            // DersOgretmen ara tablosu için anahtar tanımı
            modelBuilder.Entity<DersOgretmen>()
                .HasKey(do_ => new { do_.DersID, do_.OgretmenID });

            modelBuilder.Entity<DersOgretmen>()
                .HasOne(do_ => do_.Ders)
                .WithMany(d => d.DersOgretmenler)
                .HasForeignKey(do_ => do_.DersID);

            modelBuilder.Entity<DersOgretmen>()
                .HasOne(do_ => do_.Ogretmen)
                .WithMany(o => o.DersOgretmenler)
                .HasForeignKey(do_ => do_.OgretmenID);
        }
    }
}
