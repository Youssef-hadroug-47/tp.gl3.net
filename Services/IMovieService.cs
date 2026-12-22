namespace ASPCoreFirstApp.Services;

using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;

public interface IMovieService {

  // I.4
  Task<IReadOnlyList<Movie>> GetMoviesByGenreName(string genreName);
  Task<IReadOnlyList<Movie>> GetMoviesOrderedByNameThenGenre();
  Task<IReadOnlyList<Movie>> GetMoviesByGenreId(Guid genreId);
  Task<IReadOnlyList<Movie>> GetAvailableMoviesByGenre(Guid genreId, int page, int pageSize);

  // I.5 — SQL de la requête n°4 (différé) et version avec ToList() trop tôt
  string GetAvailableMoviesByGenreSql(Guid genreId, int page, int pageSize);
  string GetAvailableMoviesByGenreEarlyToListSql(Guid genreId);
  Task<IReadOnlyList<Movie>> GetAvailableMoviesByGenreEarlyToList(Guid genreId, int page, int pageSize);

  // I.5 — requêtes avancées
  Task<IReadOnlyList<MovieListItemViewModel>> GetMovieListAsync();
  Task<IReadOnlyList<MovieCountViewModel>> GetMovieCountByGenreAsync();
  Task<IReadOnlyList<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);

  // Opérations utilisées par MovieController
  Task<MovieIndexViewModel> GetIndexAsync(string? keyword, Guid? genreId, bool onlyAvailable, string sortOrder, int page, int pageSize);
  Task<Movie?> GetWithGenreAsync(int id);
  Task<Movie?> GetForEditAsync(int id);
  Task<bool> ExistsAsync(int id);
  Task CreateAsync(Movie movie);
  Task<MovieUpdateResult> UpdateAsync(Movie input);
  Task<bool> DeleteAsync(int id);
}

public enum MovieUpdateStatus { Updated, NotFound, Conflict }

public sealed record MovieUpdateResult(MovieUpdateStatus Status, Movie? CurrentValues = null);
