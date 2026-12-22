using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;

namespace ASPCoreFirstApp.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genreRepo;
    private readonly IMovieRepository _movieRepo;
    private readonly IUnitOfWork _unitOfWork;

    public GenreService(IGenericRepository<Genre> genreRepo, IMovieRepository movieRepo, IUnitOfWork unitOfWork)
    {
        _genreRepo = genreRepo;
        _movieRepo = movieRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<Genre>> GetAllAsync()
    {
        return await _genreRepo.Query().OrderBy(g => g.Name).ToListAsync();
    }

    public async Task<Genre?> GetByIdAsync(Guid id)
    {
        return await _genreRepo.Query().FirstOrDefaultAsync(g => g.Id == id);
    }

    public async Task<bool> ExistsAsync(Guid id)
    {
        return await _genreRepo.Query().AnyAsync(g => g.Id == id);
    }

    public async Task CreateAsync(Genre genre)
    {
        genre.Name = genre.Name.Trim();
        await _genreRepo.AddAsync(genre);
        await _unitOfWork.SaveCatalogChangesAsync();
    }

    public async Task<bool> UpdateAsync(Guid id, string name)
    {
        Genre? genre = await _genreRepo.GetByIdAsync(id);
        if (genre is null)
        {
            return false;
        }

        genre.Name = name.Trim();
        await _unitOfWork.SaveCatalogChangesAsync();
        return true;
    }

    // 8. Vrai uniquement si le genre existe et qu'aucun film ne le référence.
    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
    {
        bool genreExists = await _genreRepo.Query().AnyAsync(g => g.Id == genreId);
        return genreExists
            && await _movieRepo.Query().AllAsync(m => m.GenreId != genreId);
    }

    public async Task<GenreDeleteResult> DeleteAsync(Guid id)
    {
        Genre? genre = await _genreRepo.GetByIdAsync(id);
        if (genre is null)
        {
            return GenreDeleteResult.NotFound;
        }

        if (!await CanDeleteGenreAsync(id))
        {
            return GenreDeleteResult.HasMovies;
        }

        await _genreRepo.Remove(genre);
        await _unitOfWork.SaveCatalogChangesAsync();
        return GenreDeleteResult.Deleted;
    }
}
