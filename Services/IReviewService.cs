using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IReviewService
{
    Task<IReadOnlyList<MovieReview>> GetForMovieAsync(int movieId, CancellationToken cancellationToken = default);
    Task AddAsync(MovieReview review, CancellationToken cancellationToken = default);
    Task<double?> GetAverageRatingAsync(int movieId, CancellationToken cancellationToken = default);
}
