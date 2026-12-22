using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
[Authorize(Roles = "Admin")]
public class CustomerController : Controller
{
    private readonly ICustomerService _customerService;

    public CustomerController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string queryMode = "projection")
    {
        bool eager = queryMode == "eager";
        (IReadOnlyList<CustomerListViewModel> customers, string sql) = await _customerService.GetListAsync(eager);

        ViewBag.GeneratedSql = sql;
        ViewBag.QueryMode = eager ? "Chargement eager" : "Projection";
        return View(customers.ToList());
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

        await _customerService.CreateAsync(customer);
        TempData["Success"] = "Le client a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMemberships()
    {
        ViewBag.Memberships = (await _customerService.GetMembershipsAsync())
            .Select(m => new SelectListItem($"{m.Name} (-{m.DiscountPercent} %)", m.Id.ToString()))
            .ToList();
    }
}
