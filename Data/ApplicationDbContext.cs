using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Models;
using System.Text.Json;

namespace ASPCoreFirstApp.Data;

public class ApplicationDbContext : DbContext {
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) {}

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Genre>(entity => {
            entity.HasKey(g => g.Id);
            entity.Property(g => g.Name).IsRequired();
            entity.HasMany(g => g.Movies)
                .WithOne(m => m.Genre)
                .HasForeignKey(m => m.GenreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Movie>(entity => {
            entity.Property(m => m.RowVersion).IsRowVersion();
            entity.Property(m => m.Name).IsRequired().HasMaxLength(100);
        });

        string seedPath = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        if (!File.Exists(seedPath)) {
            throw new InvalidOperationException(
                $"Le fichier de données des genres est introuvable : {seedPath}");
        }

        List<Genre> genres = JsonSerializer.Deserialize<List<Genre>>(
            File.ReadAllText(seedPath),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        ) ?? new List<Genre>();

        modelBuilder.Entity<Genre>().HasData(genres);
        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", GenreId = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"), IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator", GenreId = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"), IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", GenreId = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"), IsAvailable = true }
        );
    }
}
