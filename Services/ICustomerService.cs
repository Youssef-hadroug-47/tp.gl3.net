using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Services;

public interface ICustomerService
{
    Task<(IReadOnlyList<CustomerListViewModel> Customers, string Sql)> GetListAsync(bool eager);
    Task<IReadOnlyList<Customer>> GetAllAsync();
    Task<IReadOnlyList<MembershipType>> GetMembershipsAsync();
    Task CreateAsync(Customer customer);

    /// <summary>
    /// Renvoie le Customer lié à l'utilisateur, en le créant s'il n'existe pas encore
    /// (création à l'inscription, ou paresseuse à la première location si elle avait échoué).
    /// </summary>
    Task<int> EnsureCustomerForUserAsync(ApplicationUser user, string? name = null);
}
