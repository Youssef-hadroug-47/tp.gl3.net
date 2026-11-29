using Microsoft.AspNetCore.Mvc;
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
    public async Task<IActionResult> CustomerDetails(int id)
    {
        Customer? customer = await _db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
        return customer is null
            ? Content("Client introuvable")
            : Content($"Client {customer.Id} : {customer.Name}");
    }
}
