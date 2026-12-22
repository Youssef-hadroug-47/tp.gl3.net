using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentalService;
    private readonly ICustomerService _customerService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(
        IRentalService rentalService,
        ICustomerService customerService,
        UserManager<ApplicationUser> userManager)
    {
        _rentalService = rentalService;
        _customerService = customerService;
        _userManager = userManager;
    }

    // POST /Rental/Louer/{movieId}
    [HttpPost("Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        int? customerId = await GetCurrentCustomerIdAsync();
        if (customerId is null)
        {
            return Challenge();
        }

        RentalResult result = await _rentalService.RentAsync(movieId, customerId.Value);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
            TempData["ActiveTab"] = "rental";
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        TempData["Success"] = "Le film a été loué avec succès.";
        return RedirectToAction(nameof(MesLocations));
    }

    // GET /Rental/MesLocations (?last=n : seulement les n dernières)
    [HttpGet("MesLocations")]
    public async Task<IActionResult> MesLocations(int? last)
    {
        int? customerId = await GetCurrentCustomerIdAsync();
        if (customerId is null)
        {
            return Challenge();
        }

        IReadOnlyList<RentalHistoryItemViewModel> history = last is > 0
            ? await _rentalService.GetLastRentalsAsync(customerId.Value, last.Value)
            : await _rentalService.GetRentalHistoryAsync(customerId.Value);
        ViewBag.Last = last;
        return View(history);
    }

    // GET /Rental/Details/{id} — seules les locations du client courant sont visibles
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        int? customerId = await GetCurrentCustomerIdAsync();
        if (customerId is null)
        {
            return Challenge();
        }

        RentalHistoryItemViewModel? rental = await _rentalService.GetRentalForCustomerAsync(id, customerId.Value);
        return rental is null ? NotFound() : View(rental);
    }

    private async Task<int?> GetCurrentCustomerIdAsync()
    {
        string? userId = _userManager.GetUserId(User);
        ApplicationUser? user = userId is null ? null : await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        // Création paresseuse si le Customer n'a pas pu être créé à l'inscription.
        return await _customerService.EnsureCustomerForUserAsync(user);
    }
}
