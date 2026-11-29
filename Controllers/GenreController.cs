using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;

    public GenreController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Genre and /Genre/Index
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        return View(await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync());
    }

    // GET /Genre/Create
    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View();
    }

    // POST /Genre/Create
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
        {
            return View(genre);
        }

        genre.Name = genre.Name.Trim();
        _db.Genres.Add(genre);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Le genre « {genre.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }
}
