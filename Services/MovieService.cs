namespace ASPCoreFirstApp.Services;

using ASPCoreFirstApp.Repositories;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;


public class MovieService : IMovieService {

  private readonly IMovieRepository _movieRepo;
  private readonly IGenericRepository<Genre> _genreRepo;
  private readonly IUnitOfWork _unitOfWork;

  public MovieService(IMovieRepository movieRepo, IGenericRepository<Genre> genreRepo, IUnitOfWork unitOfWork) {
    _movieRepo = movieRepo;
    _genreRepo = genreRepo;
    _unitOfWork = unitOfWork;
  }

  // ---------- I.4 ----------

  // 1. Films d'un genre choisi par l'utilisateur (par son nom, insensible à la casse)
  public async Task<IReadOnlyList<Movie>> GetMoviesByGenreName(string genreName)
  {
    string name = genreName.Trim().ToLower();
    return await _movieRepo.Query()
      .Include(m => m.Genre)
      .Where(m => m.Genre!.Name.ToLower() == name)
      .OrderBy(m => m.Name)
      .ToListAsync();
  }

  // 2. Tous les films par nom croissant, puis par genre
  public async Task<IReadOnlyList<Movie>> GetMoviesOrderedByNameThenGenre()
  {
      return await _movieRepo.Query()
        .Include(m => m.Genre)
        .OrderBy(m => m.Name)
        .ThenBy(m => m.Genre!.Name)
        .ToListAsync();
  }

  // 3. Films par GenreId
  public async Task<IReadOnlyList<Movie>> GetMoviesByGenreId(Guid genreId)
  {
    return await _movieRepo.GetByGenreAsync(genreId);
  }

  // 4. Films disponibles d'un genre, triés et paginés
  public async Task<IReadOnlyList<Movie>> GetAvailableMoviesByGenre(Guid genreId, int page = 1, int pageSize = 10)
  {
    return await AvailableByGenreQuery(genreId, page, pageSize).ToListAsync();
  }

  public string GetAvailableMoviesByGenreSql(Guid genreId, int page, int pageSize)
  {
    return AvailableByGenreQuery(genreId, page, pageSize).ToQueryString();
  }

  // Version volontairement fautive : ToList() exécute la requête avant le filtre, le tri et la pagination.
  public async Task<IReadOnlyList<Movie>> GetAvailableMoviesByGenreEarlyToList(Guid genreId, int page = 1, int pageSize = 10)
  {
    List<Movie> all = await _movieRepo.Query()
      .Include(m => m.Genre)
      .ToListAsync();

    return all
      .Where(m => m.GenreId == genreId && m.IsAvailable)
      .OrderBy(m => m.Name)
      .Skip((page - 1) * pageSize)
      .Take(pageSize)
      .ToList();
  }

  public string GetAvailableMoviesByGenreEarlyToListSql(Guid genreId)
  {
    return _movieRepo.Query()
      .Include(m => m.Genre)
      .ToQueryString();
  }

  private IQueryable<Movie> AvailableByGenreQuery(Guid genreId, int page, int pageSize)
  {
    page = Math.Max(page, 1);
    pageSize = Math.Max(pageSize, 1);

    return _movieRepo.Query()
      .Include(m => m.Genre)
      .Where(m => m.GenreId == genreId && m.IsAvailable)
      .OrderBy(m => m.Name)
      .Skip((page - 1) * pageSize)
      .Take(pageSize);
  }

  // ---------- I.5 ----------

  // 5. Projection : l'entité Movie n'est pas exposée
  public async Task<IReadOnlyList<MovieListItemViewModel>> GetMovieListAsync() {
    return await _movieRepo.Query()
      .OrderBy(m => m.Name)
      .Select(m => new MovieListItemViewModel {
          IsAvailable = m.IsAvailable,
          Name = m.Name,
          GenreName = m.Genre!.Name,
        })
      .ToListAsync();
  }

  // 6. Nombre de films par genre, effectif décroissant, genres sans film compris (jointure externe gauche)
  public async Task<IReadOnlyList<MovieCountViewModel>> GetMovieCountByGenreAsync() {
    return await _genreRepo.Query()
      .SelectMany(
          g => g.Movies.DefaultIfEmpty(),
          (g, m) => new { g.Id, g.Name, MovieId = (int?)m!.Id })
      .GroupBy(x => new { x.Id, x.Name })
      .Select(g => new MovieCountViewModel {
          GenreName = g.Key.Name,
          Count = g.Count(x => x.MovieId != null)
          })
      .OrderByDescending(vm => vm.Count)
      .ThenBy(vm => vm.GenreName)
      .ToListAsync();
  }

  // 7. Filtres optionnels composés dynamiquement
  public async Task<IReadOnlyList<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
  {
    return await BuildSearchQuery(keyword, genreId, onlyAvailable)
      .OrderBy(m => m.Name)
      .ToListAsync();
  }

  private IQueryable<Movie> BuildSearchQuery(string? keyword, Guid? genreId, bool onlyAvailable)
  {
    IQueryable<Movie> query = _movieRepo.Query().Include(m => m.Genre);

    if (!string.IsNullOrWhiteSpace(keyword))
    {
      string term = keyword.Trim().ToLower();
      query = query.Where(m => m.Name.ToLower().Contains(term));
    }

    if (genreId is Guid id)
    {
      query = query.Where(m => m.GenreId == id);
    }

    if (onlyAvailable)
    {
      query = query.Where(m => m.IsAvailable);
    }

    return query;
  }

  // ---------- CRUD ----------

  public async Task<MovieIndexViewModel> GetIndexAsync(
    string? keyword, Guid? genreId, bool onlyAvailable, string sortOrder, int page, int pageSize)
  {
    IQueryable<Movie> query = BuildSearchQuery(keyword, genreId, onlyAvailable);

    query = sortOrder switch
    {
      "name_desc" => query.OrderByDescending(m => m.Name),
      "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
      "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
      _ => query.OrderBy(m => m.Name),
    };

    int totalCount = await query.CountAsync();
    int totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
    if (totalPages > 0 && page > totalPages)
    {
      page = totalPages;
    }

    List<Movie> movies = await query
      .Skip((page - 1) * pageSize)
      .Take(pageSize)
      .ToListAsync();

    List<Genre> genres = await _genreRepo.Query().OrderBy(g => g.Name).ToListAsync();

    return new MovieIndexViewModel
    {
      Movies = movies,
      SortOrder = sortOrder,
      Page = page,
      PageSize = pageSize,
      TotalCount = totalCount,
      Keyword = keyword,
      GenreId = genreId,
      OnlyAvailable = onlyAvailable,
      Genres = genres,
    };
  }

  public async Task<Movie?> GetWithGenreAsync(int id)
  {
    return await _movieRepo.Query()
      .Include(m => m.Genre)
      .FirstOrDefaultAsync(m => m.Id == id);
  }

  public async Task<Movie?> GetForEditAsync(int id)
  {
    return await _movieRepo.Query().FirstOrDefaultAsync(m => m.Id == id);
  }

  public async Task<bool> ExistsAsync(int id)
  {
    return await _movieRepo.Query().AnyAsync(m => m.Id == id);
  }

  public async Task CreateAsync(Movie movie)
  {
    movie.Name = movie.Name.Trim();
    movie.ImageUrl = string.IsNullOrWhiteSpace(movie.ImageUrl) ? null : movie.ImageUrl.Trim();
    movie.IsAvailable = true;

    await _movieRepo.AddAsync(movie);
    await _unitOfWork.SaveCatalogChangesAsync();
  }

  public async Task<MovieUpdateResult> UpdateAsync(Movie input)
  {
    Movie? existing = await _movieRepo.GetByIdAsync(input.Id);
    if (existing is null)
    {
      return new MovieUpdateResult(MovieUpdateStatus.NotFound);
    }

    existing.Name = input.Name.Trim();
    existing.GenreId = input.GenreId;
    existing.ImageUrl = string.IsNullOrWhiteSpace(input.ImageUrl) ? null : input.ImageUrl.Trim();
    _movieRepo.SetOriginalRowVersion(existing, input.RowVersion!);

    try
    {
      await _unitOfWork.SaveCatalogChangesAsync();
      return new MovieUpdateResult(MovieUpdateStatus.Updated, existing);
    }
    catch (DbUpdateConcurrencyException exception)
    {
      var entry = exception.Entries.SingleOrDefault();
      var databaseValues = entry is null ? null : await entry.GetDatabaseValuesAsync();
      if (databaseValues is null)
      {
        return new MovieUpdateResult(MovieUpdateStatus.NotFound);
      }

      return new MovieUpdateResult(MovieUpdateStatus.Conflict, (Movie)databaseValues.ToObject());
    }
  }

  public async Task<bool> DeleteAsync(int id)
  {
    Movie? movie = await _movieRepo.GetByIdAsync(id);
    if (movie is null)
    {
      return false;
    }

    await _movieRepo.Remove(movie);
    try
    {
      await _unitOfWork.SaveCatalogChangesAsync();
    }
    catch (DbUpdateConcurrencyException)
    {
      if (!await ExistsAsync(id))
      {
        return false;
      }
      throw;
    }
    return true;
  }
}
