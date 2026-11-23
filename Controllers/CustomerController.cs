using Microsoft.AspNetCore.Mvc;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
public class CustomerController : Controller
{
    // GET /Customer/Details/1
    // TP1 exercise 6: look up a customer in the static list by Id.
    [HttpGet("Details/{id:int}")]
    public IActionResult CustomerDetails(int id)
    {
        Customer? customer = SampleData.Customers.FirstOrDefault(c => c.Id == id);

        if (customer is null)
        {
            return Content("Client introuvable");
        }

        return Content($"Client {customer.Id} : {customer.Name}");
    }
}
