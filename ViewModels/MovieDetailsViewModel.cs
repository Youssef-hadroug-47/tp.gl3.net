namespace ASPCoreFirstApp.ViewModels;

using ASPCoreFirstApp.Models;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public List<MovieReview> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }
    public string? ReviewError { get; set; }
    public ReviewInputModel NewReview { get; set; } = new();
}
