using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public class ReviewService
{
    private readonly IMongoCollection<MovieReview> _reviews;

    public ReviewService(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        MongoDbSettings settings = options.Value;
        _reviews = client
            .GetDatabase(settings.DatabaseName)
            .GetCollection<MovieReview>(settings.ReviewsCollectionName);
    }

    public async Task<List<MovieReview>> GetForMovieAsync (
        int movieId,
        CancellationToken cancellationToken = default)
    {
        FilterDefinition<MovieReview> filter =
            Builders<MovieReview>.Filter.Eq(r => r.MovieId, movieId);

        return await _reviews
            .Find(filter)
            .SortByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        MovieReview review,
        CancellationToken cancellationToken = default)
    {
        await _reviews.InsertOneAsync(review, cancellationToken: cancellationToken);
    }

    // public async Task<double?> GetAverageRatingAsync(
    //     int movieId,
    //     CancellationToken cancellationToken = default)
    // {
    //     FilterDefinition<MovieReview> filter =
    //         Builders<MovieReview>.Filter.Eq(r => r.MovieId, movieId);
    //
    //     List<int> ratings = await _reviews
    //         .Find(filter)
    //         .Project(r => r.Rating)
    //         .ToListAsync(cancellationToken);
    //
    //     return ratings.Count == 0 ? null : ratings.Average();
    // }
}
