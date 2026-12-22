namespace ASPCoreFirstApp.Repositories;

using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;


public class MovieRepository : GenericRepository<Movie>, IMovieRepository
{
    public MovieRepository(ApplicationDbContext appContext) : base (appContext) {}

    public async Task<IReadOnlyList<Movie>> GetAvailableAsync()
    {
        return await Query()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable)
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Movie>> GetByGenreAsync(Guid genreId)
    {
      return await Query()
        .Include(m => m.Genre)
        .Where(m => m.GenreId == genreId)
        .OrderBy( m => m.Name)
        .ToListAsync();
    }

    public void SetOriginalRowVersion(Movie movie, byte[] rowVersion)
    {
        _context.Entry(movie).Property(m => m.RowVersion).OriginalValue = rowVersion;
    }
}
