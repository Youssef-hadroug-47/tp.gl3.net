using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Services;

public class CustomerService : ICustomerService
{
    private const int DefaultMembershipTypeId = 1; // Standard

    private readonly IGenericRepository<Customer> _customerRepo;
    private readonly IGenericRepository<MembershipType> _membershipRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;

    public CustomerService(
        IGenericRepository<Customer> customerRepo,
        IGenericRepository<MembershipType> membershipRepo,
        IUnitOfWork unitOfWork,
        UserManager<ApplicationUser> userManager)
    {
        _customerRepo = customerRepo;
        _membershipRepo = membershipRepo;
        _unitOfWork = unitOfWork;
        _userManager = userManager;
    }

    public async Task<(IReadOnlyList<CustomerListViewModel> Customers, string Sql)> GetListAsync(bool eager)
    {
        if (eager)
        {
            IQueryable<Customer> eagerQuery = _customerRepo.Query()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            List<Customer> customers = await eagerQuery.ToListAsync();
            List<CustomerListViewModel> model = customers.Select(c => new CustomerListViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType?.Name ?? "—",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0,
            }).ToList();

            return (model, eagerQuery.ToQueryString());
        }

        IQueryable<CustomerListViewModel> projectionQuery = _customerRepo.Query()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType!.DiscountPercent,
            });

        return (await projectionQuery.ToListAsync(), projectionQuery.ToQueryString());
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync()
    {
        return await _customerRepo.Query().OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<IReadOnlyList<MembershipType>> GetMembershipsAsync()
    {
        return await _membershipRepo.Query().OrderBy(m => m.Name).ToListAsync();
    }

    public async Task CreateAsync(Customer customer)
    {
        await _customerRepo.AddAsync(customer);
        await _unitOfWork.SaveRentalChangesAsync();
    }

    public async Task<int> EnsureCustomerForUserAsync(ApplicationUser user, string? name = null)
    {
        if (user.CustomerId is int existingId
            && await _customerRepo.Query().AnyAsync(c => c.Id == existingId))
        {
            return existingId;
        }

        Customer customer = new()
        {
            Name = string.IsNullOrWhiteSpace(name) ? user.Email ?? user.UserName ?? "Client" : name.Trim(),
            Email = user.Email,
            MembershipTypeId = DefaultMembershipTypeId,
        };

        await _customerRepo.AddAsync(customer);
        await _unitOfWork.SaveRentalChangesAsync();

        user.CustomerId = customer.Id;
        IdentityResult result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            // Compensation : on retire le client orphelin ; il sera recréé à la prochaine tentative.
            await _customerRepo.Remove(customer);
            await _unitOfWork.SaveRentalChangesAsync();
            throw new InvalidOperationException(
                "Impossible de lier le client au compte : " +
                string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        return customer.Id;
    }
}
