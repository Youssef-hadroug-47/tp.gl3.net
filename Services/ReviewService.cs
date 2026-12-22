using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;

namespace ASPCoreFirstApp.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;

    public ReviewService(IReviewRepository reviews)
    {
        _reviews = reviews;
    }

    public Task<IReadOnlyList<MovieReview>> GetForMovieAsync(int movieId, CancellationToken cancellationToken = default)
        => _reviews.GetByMovieIdAsync(movieId, cancellationToken);

    public Task AddAsync(MovieReview review, CancellationToken cancellationToken = default)
        => _reviews.AddAsync(review, cancellationToken);

    public Task<double?> GetAverageRatingAsync(int movieId, CancellationToken cancellationToken = default)
        => _reviews.GetAverageRatingAsync(movieId, cancellationToken);
}
