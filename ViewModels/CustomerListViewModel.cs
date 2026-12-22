namespace ASPCoreFirstApp.ViewModels;

using ASPCoreFirstApp.Models;

public class CustomerListViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string MembershipName { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
}
