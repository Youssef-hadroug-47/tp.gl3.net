namespace ASPCoreFirstApp.Models;

public class MovieIndexViewModel
{
    public IReadOnlyList<Movie> Movies { get; set; } = new List<Movie>();
    public string SortOrder { get; set; } = "name";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 5;
    public int TotalCount { get; set; }

    public int TotalPages => TotalCount == 0
        ? 0
        : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}
