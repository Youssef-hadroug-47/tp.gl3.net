using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Repositories;

/// <summary>
/// Repository dédié aux avis MongoDB. N'hérite pas d'IGenericRepository&lt;T&gt; :
/// ce contrat-là suppose EF Core (change tracking, SaveChanges, clés composites, IQueryable).
/// Ici, chaque écriture est immédiate et les opérations sont métier.
/// </summary>
public interface IReviewRepository
{
    Task<IReadOnlyList<MovieReview>> GetByMovieIdAsync(int movieId, CancellationToken cancellationToken = default);
    Task<MovieReview?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task AddAsync(MovieReview review, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
    Task<double?> GetAverageRatingAsync(int movieId, CancellationToken cancellationToken = default);
}
