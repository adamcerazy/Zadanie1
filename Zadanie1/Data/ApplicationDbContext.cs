using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Zadanie1.Models;

namespace Zadanie1.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Room> Rooms { get; set; }
        public DbSet<LocationPoint> LocationPoints { get; set; }
        public DbSet<RoomImage> RoomImages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Konfiguracja relacji między Room i LocationPoint
            modelBuilder.Entity<Room>()
                .HasMany(r => r.LocationPoints)
                .WithOne(lp => lp.Room)
                .HasForeignKey(lp => lp.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            // Konfiguracja relacji między Room i RoomImage
            modelBuilder.Entity<Room>()
                .HasMany(r => r.Images)
                .WithOne(ri => ri.Room)
                .HasForeignKey(ri => ri.RoomId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
