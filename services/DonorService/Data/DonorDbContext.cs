using DonorService.Models;
using Microsoft.EntityFrameworkCore;

namespace DonorService.Data
{
    public class DonorDbContext : DbContext
    {
        public DonorDbContext(DbContextOptions<DonorDbContext> options) : base(options)
        {
        }

        public DbSet<Donor> Donors => Set<Donor>();
        public DbSet<Gift> Gifts => Set<Gift>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Donor>(entity =>
            {
                entity.HasKey(d => d.Id);
                entity.Property(d => d.Name).IsRequired();
                entity.Property(d => d.Email).IsRequired();
                entity.Property(d => d.Phone).IsRequired();
                entity.HasMany(d => d.Gifts)
                      .WithOne(g => g.Donor)
                      .HasForeignKey(g => g.DonorId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Gift>(entity =>
            {
                entity.HasKey(g => g.Id);
                entity.Property(g => g.Name).IsRequired();
            });
        }
    }
}
