using Microsoft.AspNetCore.Identity;

namespace ASPCoreFirstApp.Models;

public class ApplicationUser : IdentityUser
{
    [PersonalData]
    public string? City { get; set; }

    // Référence logique vers Customer (RentalDb) : aucune clé étrangère entre bases.
    public int? CustomerId { get; set; }
}
