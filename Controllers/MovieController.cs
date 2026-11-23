using Microsoft.AspNetCore.Mvc;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
public class MovieController : Controller
{
    // GET /Movie and /Movie/Index
    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index()
    {
        return View(SampleData.Movies);
    }

    // GET /Movie/Details/1
    [HttpGet("Details/{id:int}")]
    public IActionResult Details(int id)
    {
        Movie? movie = SampleData.Movies.FirstOrDefault(m => m.Id == id);

        if (movie is null)
        {
            return NotFound();
        }

        return View(movie);
    }

    // GET /Movie/Edit/1
    [HttpGet("Edit/{id:int}")]
    public IActionResult Edit(int id)
    {
        return Content("Test Id " + id);
    }

    // GET /Movie/released/2020/03  (month optional: /Movie/released/2020)
    // Attribute routing with built-in constraints:
    //   year  -> integer with exactly 4 digits
    //   month -> integer between 1 and 12 (optional, defaults to January)
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)}")]
    [HttpGet("released/{year:int:length(4)}")]
    public IActionResult ByRelease(int year, int month = 1)
    {
        return Content($"Released in {year}, month {month:00}");
    }

    // GET /Movie/MovieCustomers/1
    // TP1 exercise 5: one movie + the customers who rented it.
    [HttpGet("MovieCustomers/{id:int}")]
    public IActionResult MovieCustomer(int id)
    {
        Movie? movie = SampleData.Movies.FirstOrDefault(m => m.Id == id);

        if (movie is null)
        {
            return NotFound();
        }

        MovieCustomerViewModel viewModel = new()
        {
            Movie = movie,
            Customers = SampleData.Customers,
        };

        return View(viewModel);
    }
}
