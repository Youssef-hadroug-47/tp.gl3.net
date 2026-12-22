namespace ASPCoreFirstApp.ViewModels;

using ASPCoreFirstApp.Models;

public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
