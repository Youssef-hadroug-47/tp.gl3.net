using System.ComponentModel.DataAnnotations;

namespace ASPCoreFirstApp.Models;

public class Genre
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du genre est obligatoire.")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}
