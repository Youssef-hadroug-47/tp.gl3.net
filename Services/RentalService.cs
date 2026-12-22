using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Services;

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movieRepo;
    private readonly IGenericRepository<Rental> _rentalRepo;
    private readonly IGenericRepository<Customer> _customerRepo;
    private readonly IUnitOfWork _unitOfWork;

    public RentalService(
        IMovieRepository movieRepo,
        IGenericRepository<Rental> rentalRepo,
        IGenericRepository<Customer> customerRepo,
        IUnitOfWork unitOfWork)
    {
        _movieRepo = movieRepo;
        _rentalRepo = rentalRepo;
        _customerRepo = customerRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        // Entité suivie : sa RowVersion sert de jeton de concurrence (Q10).
        Movie? movie = await _movieRepo.GetByIdAsync(movieId);
        if (movie is null)
        {
            return new RentalResult(false, "Le film demandé est introuvable.");
        }

        bool customerExists = await _customerRepo.Query().AnyAsync(c => c.Id == customerId);
        if (!customerExists)
        {
            return new RentalResult(false, "Le client est introuvable.");
        }

        if (!movie.IsAvailable)
        {
            bool alreadyRentedByCustomer = await _rentalRepo.Query()
                .AnyAsync(r => r.MovieId == movieId && r.CustomerId == customerId);
            return new RentalResult(false, alreadyRentedByCustomer
                ? "Vous louez déjà ce film."
                : "Ce film est déjà loué par un autre client.");
        }

        // 1) Catalogue : UPDATE ... WHERE Id = @id AND RowVersion = @lue
        movie.IsAvailable = false;
        try
        {
            await _unitOfWork.SaveCatalogChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Ce film vient d'être loué par un autre client.");
        }

        // 2) Locations : si l'écriture échoue, on compense en rendant le film disponible.
        Rental rental = new()
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow,
        };

        try
        {
            await _rentalRepo.AddAsync(rental);
            await _unitOfWork.SaveRentalChangesAsync();
        }
        catch (Exception)
        {
            movie.IsAvailable = true;
            try {
              await _unitOfWork.SaveCatalogChangesAsync();
            } catch (DbUpdateConcurrencyException) {
              return new RentalResult(false, "Compensation a failli, corrigez là manuellement.");
            }
            return new RentalResult(false, "La location n'a pas pu être enregistrée. La disponibilité du film a été restaurée.");
        }

        return new RentalResult(true, RentalId: rental.Id);
    }

    // Deux requêtes : les locations (RentalDb), puis les titres de tous les films concernés
    // en une seule requête IN (...) sur le catalogue, pour éviter le N+1.
    public async Task<IReadOnlyList<RentalHistoryItemViewModel>> GetRentalHistoryAsync(int customerId)
    {
        List<Rental> rentals = await _rentalRepo.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        return await AttachTitlesAsync(rentals);
    }

    public async Task<RentalHistoryItemViewModel?> GetRentalForCustomerAsync(int rentalId, int customerId)
    {
        Rental? rental = await _rentalRepo.Query()
            .FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);

        if (rental is null)
        {
            return null;
        }

        return (await AttachTitlesAsync(new List<Rental> { rental })).Single();
    }

    // 9. Les n dernières locations d'un client
    public async Task<IReadOnlyList<RentalHistoryItemViewModel>> GetLastRentalsAsync(int customerId, int n)
    {
        List<Rental> rentals = await _rentalRepo.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

        return await AttachTitlesAsync(rentals);
    }

    // 10. Films les plus loués : agrégation côté RentalDb, titres côté catalogue
    public async Task<IReadOnlyList<MovieRentalCountViewModel>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await _rentalRepo.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, RentalCount = g.Count() })
            .OrderByDescending(x => x.RentalCount)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();

        List<int> movieIds = counts.Select(c => c.MovieId).ToList();
        Dictionary<int, string> titles = await _movieRepo.Query()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return counts
            .Select(c => new MovieRentalCountViewModel
            {
                MovieId = c.MovieId,
                Title = titles.GetValueOrDefault(c.MovieId, $"Film #{c.MovieId} (supprimé)"),
                RentalCount = c.RentalCount,
            })
            .ToList();
    }

    // 11. Films jamais loués : identifiants loués (RentalDb), puis NOT IN côté catalogue
    public async Task<IReadOnlyList<Movie>> GetNeverRentedMoviesAsync()
    {
        List<int> rentedIds = await _rentalRepo.Query()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

        return await _movieRepo.Query()
            .Include(m => m.Genre)
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    // 12. Moyenne du nombre de locations par client (clients sans location compris)
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        IQueryable<Customer> customers = _customerRepo.Query();
        if (!await customers.AnyAsync())
        {
            return 0;
        }

        return await customers.AverageAsync(c => (double)c.Rentals.Count());
    }

    private async Task<IReadOnlyList<RentalHistoryItemViewModel>> AttachTitlesAsync(List<Rental> rentals)
    {
        List<int> movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();

        Dictionary<int, string> titles = await _movieRepo.Query()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return rentals
            .Select(r => new RentalHistoryItemViewModel
            {
                RentalId = r.Id,
                MovieId = r.MovieId,
                MovieTitle = titles.GetValueOrDefault(r.MovieId, $"Film #{r.MovieId} (supprimé)"),
                RentedAt = r.RentedAt,
            })
            .ToList();
    }
}
