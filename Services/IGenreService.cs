using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IGenreService
{
    Task<IReadOnlyList<Genre>> GetAllAsync();
    Task<Genre?> GetByIdAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
    Task CreateAsync(Genre genre);
    Task<bool> UpdateAsync(Guid id, string name);
    Task<bool> CanDeleteGenreAsync(Guid genreId);
    Task<GenreDeleteResult> DeleteAsync(Guid id);
}

public enum GenreDeleteResult { Deleted, NotFound, HasMovies }
