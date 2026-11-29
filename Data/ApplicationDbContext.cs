using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Genre>()
            .HasMany(g => g.Movies)
            .WithOne(m => m.Genre)
            .HasForeignKey(m => m.GenreId);

        modelBuilder.Entity<Movie>()
            .Property(m => m.Name)
            .HasMaxLength(100)
            .IsRequired();

        modelBuilder.Entity<Genre>().HasData(
            new Genre { Id = 1, Name = "Action" },
            new Genre { Id = 2, Name = "Drame" },
            new Genre { Id = 3, Name = "Comédie" });
    }
}
