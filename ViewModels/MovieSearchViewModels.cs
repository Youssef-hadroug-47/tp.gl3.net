namespace ASPCoreFirstApp.ViewModels;

public class MovieRentalCountViewModel
{
    public int MovieId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int RentalCount { get; set; }
}

public class RentalHistoryItemViewModel
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public DateTime RentedAt { get; set; }
}

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? City { get; set; }
    public int? CustomerId { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
}

public class LinqDemoViewModel
{
    public Guid? GenreId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 5;
    public string PaginatedSql { get; set; } = string.Empty;
    public string EarlyToListSql { get; set; } = string.Empty;
    public IReadOnlyList<ASPCoreFirstApp.Models.Movie> AvailablePage { get; set; } = new List<ASPCoreFirstApp.Models.Movie>();
    public IReadOnlyList<ASPCoreFirstApp.Models.Movie> AvailableEarlyToList { get; set; } = new List<ASPCoreFirstApp.Models.Movie>();
    public IReadOnlyList<MovieListItemViewModel> MovieList { get; set; } = new List<MovieListItemViewModel>();
    public IReadOnlyList<MovieCountViewModel> CountByGenre { get; set; } = new List<MovieCountViewModel>();
    public IReadOnlyList<MovieRentalCountViewModel> MostRented { get; set; } = new List<MovieRentalCountViewModel>();
    public IReadOnlyList<ASPCoreFirstApp.Models.Movie> NeverRented { get; set; } = new List<ASPCoreFirstApp.Models.Movie>();
    public double AverageRentalsPerCustomer { get; set; }
    public IReadOnlyList<GenreDeletionViewModel> GenreDeletion { get; set; } = new List<GenreDeletionViewModel>();
}

public class GenreDeletionViewModel
{
    public string GenreName { get; set; } = string.Empty;
    public bool CanDelete { get; set; }
}
