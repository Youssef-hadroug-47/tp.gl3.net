using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<MovieReview> _reviews;

    public ReviewRepository(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        MongoDbSettings settings = options.Value;
        _reviews = client
            .GetDatabase(settings.DatabaseName)
            .GetCollection<MovieReview>(settings.ReviewsCollectionName);
    }

    public async Task<IReadOnlyList<MovieReview>> GetByMovieIdAsync(
        int movieId, CancellationToken cancellationToken = default)
    {
        return await _reviews
            .Find(r => r.MovieId == movieId)
            .SortByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<MovieReview?> GetByIdAsync(
        string id, CancellationToken cancellationToken = default)
    {
        return await _reviews
            .Find(r => r.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Écriture immédiate : pas de SaveChanges côté MongoDB.
    public async Task AddAsync(
        MovieReview review, CancellationToken cancellationToken = default)
    {
        await _reviews.InsertOneAsync(review, cancellationToken: cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        string id, CancellationToken cancellationToken = default)
    {
        DeleteResult result = await _reviews.DeleteOneAsync(r => r.Id == id, cancellationToken);
        return result.DeletedCount > 0;
    }

    // Moyenne calculée côté serveur par le pipeline d'agrégation ($match + $group).
    public async Task<double?> GetAverageRatingAsync(
        int movieId, CancellationToken cancellationToken = default)
    {
        var result = await _reviews
            .Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync(cancellationToken);

        return result?.Average;
    }
}
