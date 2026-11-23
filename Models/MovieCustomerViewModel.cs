namespace ASPCoreFirstApp.Models;

/// <summary>
/// ViewModel used to display a movie and the customers who rented it on a single page.
/// </summary>
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
