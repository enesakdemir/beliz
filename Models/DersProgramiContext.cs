using Microsoft.EntityFrameworkCore;

namespace DersProgramiMVC.Models
{
    public class DersProgramiContext : DbContext
    {
        public DersProgramiContext(DbContextOptions<DersProgramiContext> options) : base(options) { }

        public DbSet<Ogretmen> Ogretmenler { get; set; }
        public DbSet<Ders> Dersler { get; set; }
        public DbSet<DersProgrami> DersProgramlari { get; set; }
        public DbSet<Sinif> Siniflar { get; set; }
        public DbSet<DersOgretmen> DersOgretmen { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Ders ve Öğretmenler arasındaki Many-to-Many ilişki için birleşik anahtar (composite key) tanımlıyoruz
            modelBuilder.Entity<DersOgretmen>()
                .HasKey(dersOgretmen => new { dersOgretmen.OgretmenID, dersOgretmen.DersID });

            // Ders ve Öğretmenler arasındaki Many-to-Many ilişkiyi tanımlıyoruz
            modelBuilder.Entity<Ders>()
                .HasMany(d => d.Ogretmenler)
                .WithMany(o => o.Dersler)
                .UsingEntity<DersOgretmen>(
                    j => j.HasOne<Ogretmen>().WithMany().HasForeignKey("OgretmenID").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasOne<Ders>().WithMany().HasForeignKey("DersID").OnDelete(DeleteBehavior.Cascade)
                );

            // DersProgrami ↔ Ders ilişkisini tanımlıyoruz
            modelBuilder.Entity<DersProgrami>()
                .HasOne(dp => dp.Ders)
                .WithMany(d => d.DersProgramlari)
                .HasForeignKey(dp => dp.DersID)
                .OnDelete(DeleteBehavior.Cascade);

            // DersProgrami ↔ Sınıf ilişkisini tanımlıyoruz
            modelBuilder.Entity<DersProgrami>()
                .HasOne(dp => dp.Sinif)
                .WithMany(s => s.DersProgramlari)
                .HasForeignKey(dp => dp.SinifID)
                .OnDelete(DeleteBehavior.Restrict);

            // DersProgrami ↔ Öğretmen ilişkisini tanımlıyoruz
            modelBuilder.Entity<DersProgrami>()
                .HasOne(dp => dp.Ogretmen)
                .WithMany()
                .HasForeignKey(dp => dp.OgretmenID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
