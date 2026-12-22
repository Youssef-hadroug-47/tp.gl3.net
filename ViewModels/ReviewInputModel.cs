using System.ComponentModel.DataAnnotations;

namespace ASPCoreFirstApp.ViewModels;

using ASPCoreFirstApp.Models;

public class ReviewInputModel
{
    [Required(ErrorMessage = "Votre nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Votre nom ne peut pas dépasser 100 caractères.")]
    public string AuthorName { get; set; } = "Anonyme";

    [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
    public int Rating { get; set; } = 5;

    [StringLength(1000, ErrorMessage = "Le commentaire ne peut pas dépasser 1000 caractères.")]
    public string? Comment { get; set; }

    [StringLength(200, ErrorMessage = "Les étiquettes ne peuvent pas dépasser 200 caractères.")]
    public string? Tags { get; set; }
}
