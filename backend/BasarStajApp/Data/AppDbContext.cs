using BasarStajApp.Entity;
using Microsoft.EntityFrameworkCore;

namespace BasarStajApp.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Point> Points { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Point>().ToTable("Point");

            // Geometry tipi PostGIS ile eşleşiyor
            modelBuilder.Entity<Point>()
                .Property(p => p.Geom)
                .HasColumnType("geometry");
        }
    }
}
