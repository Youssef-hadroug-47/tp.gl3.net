using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Data;

/// <summary>
/// In-memory data used by TP1. It will be replaced by EF Core in TP2.
/// </summary>
public static class SampleData
{
    public static List<Movie> Movies { get; } = new()
    {
        new Movie { Id = 1, Name = "The Lion of the Desert", ImageUrl = "/images/lion-of-the-desert.svg" },
        new Movie { Id = 2, Name = "The Green Mile", ImageUrl = "/images/green-mile.svg" },
        new Movie { Id = 3, Name = "Inception", ImageUrl = "/images/inception.svg" },
        new Movie { Id = 4, Name = "Gladiator", ImageUrl = "/images/gladiator.svg" },
    };

    public static List<Customer> Customers { get; } = new()
    {
        new Customer { Id = 1, Name = "Amal Ben Salah" },
        new Customer { Id = 2, Name = "Youssef Trabelsi" },
        new Customer { Id = 3, Name = "Sami Gharbi" },
    };
}
