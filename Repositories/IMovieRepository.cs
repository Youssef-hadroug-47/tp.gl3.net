namespace ASPCoreFirstApp.Repositories;
using ASPCoreFirstApp.Models;

public interface IMovieRepository: IGenericRepository<Movie> {
  Task<IReadOnlyList<Movie>> GetByGenreAsync(Guid genreId);
  Task<IReadOnlyList<Movie>> GetAvailableAsync();

  // Contrôle d'accès concurrent optimiste : la version lue par le client devient la valeur originale.
  void SetOriginalRowVersion(Movie movie, byte[] rowVersion);
}
