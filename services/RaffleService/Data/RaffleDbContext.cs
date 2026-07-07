using Microsoft.EntityFrameworkCore;
using RaffleService.Models;

namespace RaffleService.Data
{
    public class RaffleDbContext : DbContext
    {
        public RaffleDbContext(DbContextOptions<RaffleDbContext> options) : base(options)
        {
        }

        public DbSet<Gift> Gifts => Set<Gift>();
        public DbSet<Purchase> Purchases => Set<Purchase>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Gift>(entity =>
            {
                entity.HasKey(g => g.Id);
                entity.Property(g => g.Name).IsRequired();
                entity.Property(g => g.Price).IsRequired();
                entity.Property(g => g.IsRaffleDone).HasDefaultValue(false);
                entity.HasMany(g => g.Purchases)
                      .WithOne(p => p.Gift)
                      .HasForeignKey(p => p.GiftId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Purchase>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.UserId).IsRequired();
                entity.Property(p => p.GiftId).IsRequired();
                entity.Property(p => p.Quantity).IsRequired();
            });
        }
    }
}
