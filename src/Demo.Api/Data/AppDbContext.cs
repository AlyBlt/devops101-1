using Demo.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Demo.Api.Data
{
    public class AppDbContext (DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<ItemEntity> Items => Set<ItemEntity>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            var itemEntityConfiguration = modelBuilder.Entity<ItemEntity>();
                itemEntityConfiguration.HasKey(i => i.Id);
                itemEntityConfiguration.Property(i => i.Name).IsRequired().HasMaxLength(100);
        }
    }
   
}
