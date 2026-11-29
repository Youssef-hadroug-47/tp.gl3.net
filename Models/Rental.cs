namespace ASPCoreFirstApp.Models;

public class Rental
{
    public int Id { get; set; }

    // Logical reference to Movie, which lives in the catalog database.
    public int MovieId { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime RentedAt { get; set; } = DateTime.UtcNow;
}
