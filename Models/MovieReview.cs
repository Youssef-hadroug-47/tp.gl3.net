using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ASPCoreFirstApp.Models;

/// <summary>
/// MongoDB document: reviews have a flexible shape and are read far more often than written.
/// </summary>
public class MovieReview
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }

    public string AuthorName { get; set; } = "Anonyme";

    [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
    public int Rating { get; set; }

    [StringLength(1000, ErrorMessage = "Le commentaire ne peut pas dépasser 1000 caractères.")]
    public string? Comment { get; set; }

    public List<string> Tags { get; set; } = new();

    public bool? IsSpoiler { get; set; }

    public string? Language { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
