namespace ASPCoreFirstApp.ViewModels;

using ASPCoreFirstApp.Models;

public class MovieListItemViewModel {
  public string Name { get; set; } = null!;
  public string GenreName { get; set; } = null!;
  public bool IsAvailable { get; set; }
}
