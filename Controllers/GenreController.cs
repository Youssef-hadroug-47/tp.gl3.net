using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
[Authorize(Roles = "Admin")]
public class GenreController : Controller
{
    private readonly IGenreService _genreService;

    public GenreController(IGenreService genreService)
    {
        _genreService = genreService;
    }

    // GET /Genre and /Genre/Index
    [HttpGet("")]
    [HttpGet("Index")]
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        return View(await _genreService.GetAllAsync());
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

        await _genreService.CreateAsync(genre);

        TempData["Success"] = $"Le genre « {genre.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Genre/Edit/{id}
    [HttpGet("Edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id)
    {
        Genre? genre = await _genreService.GetByIdAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    // POST /Genre/Edit/{id}
    [HttpPost("Edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
    {
        if (id != genre.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(genre);
        }

        if (!await _genreService.UpdateAsync(id, genre.Name))
        {
            return NotFound();
        }

        TempData["Success"] = $"Le genre « {genre.Name.Trim()} » a été modifié.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Genre/Delete/{id}
    [HttpGet("Delete/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        Genre? genre = await _genreService.GetByIdAsync(id);
        if (genre is null)
        {
            return NotFound();
        }

        ViewBag.CanDelete = await _genreService.CanDeleteGenreAsync(id);
        return View(genre);
    }

    // POST /Genre/Delete/{id}
    [HttpPost("Delete/{id:guid}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        switch (await _genreService.DeleteAsync(id))
        {
            case GenreDeleteResult.NotFound:
                return NotFound();
            case GenreDeleteResult.HasMovies:
                TempData["Error"] = "Ce genre contient encore des films : il ne peut pas être supprimé.";
                return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Le genre a été supprimé.";
        return RedirectToAction(nameof(Index));
    }
}
