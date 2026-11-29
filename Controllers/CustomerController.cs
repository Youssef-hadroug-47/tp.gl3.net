using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db)
    {
        _db = db;
    }

    [HttpGet("Details/{id:int}")]
    public IActionResult CustomerDetails(int id)
    {
        Customer? customer = _db.Customers
            .AsNoTracking()
            .FirstOrDefault(c => c.Id == id);
        return customer is null
            ? Content("Client introuvable")
            : Content($"Client {customer.Id} : {customer.Name}");
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string queryMode = "projection") {
        if (queryMode == "eager") {
            List<Customer> customers = await _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name)
                .ToListAsync();

            List<CustomerListViewModel> model = customers.Select(c => new CustomerListViewModel {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType?.Name ?? "—",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0,
            }).ToList();

            IQueryable<Customer> eagerQuery = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);
            ViewBag.GeneratedSql = eagerQuery.ToQueryString();
            ViewBag.QueryMode = "Chargement eager";
            return View(model);
        }

        List<CustomerListViewModel> projected = await _db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType!.DiscountPercent,
            })
            .ToListAsync();

        IQueryable<CustomerListViewModel> projectionQuery = _db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType!.DiscountPercent,
            });
        ViewBag.GeneratedSql = projectionQuery.ToQueryString();
        ViewBag.QueryMode = "Projection";
        return View(projected);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadMemberships();
        return View(new Customer());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            await LoadMemberships();
            return View(customer);
        }

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Le client a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMemberships()
    {
        List<MembershipType> memberships = await _db.MembershipTypes
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ToListAsync();

        ViewBag.Memberships = memberships
            .Select(m => new SelectListItem(
                $"{m.Name} (-{m.DiscountPercent} %)",
                m.Id.ToString()))
            .ToList();
    }
}
