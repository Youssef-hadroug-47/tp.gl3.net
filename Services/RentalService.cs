using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public class RentalService : IRentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rentalDb;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rentalDb)
    {
        _catalog = catalog;
        _rentalDb = rentalDb;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        Movie? movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null)
        {
            return new RentalResult(false, "Le film demandé est introuvable.");
        }
        if (!movie.IsAvailable)
        {
            return new RentalResult(false, "Ce film est déjà loué.");
        }

        bool customerExists = await _rentalDb.Customers
            .AsNoTracking()
            .AnyAsync(c => c.Id == customerId);
        if (!customerExists)
        {
            return new RentalResult(false, "Le client sélectionné est introuvable.");
        }

        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Une autre location vient d'être effectuée pour ce film.");
        }

        Rental rental = new()
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow,
        };

        try
        {
            _rentalDb.Rentals.Add(rental);
            await _rentalDb.SaveChangesAsync();
        }
        catch (Exception)
        {
            movie.IsAvailable = true;
            await _catalog.SaveChangesAsync();
            return new RentalResult(false, "La location n'a pas pu être enregistrée. La disponibilité du film a été restaurée.");
        }

        return new RentalResult(true);
    }
}
