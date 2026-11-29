using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
public class MovieController : Controller
{
    private const int DefaultPageSize = 5;
    private const int MaxPageSize = 50;

    private readonly ApplicationDbContext _db;
    private readonly RentalDbContext _rentalDb;
    private readonly ReviewService _reviewService;
    private readonly ILogger<MovieController> _logger;

    public MovieController(
        ApplicationDbContext db,
        RentalDbContext rentalDb,
        ReviewService reviewService,
        ILogger<MovieController> logger)
    {
        _db = db;
        _rentalDb = rentalDb;
        _reviewService = reviewService;
        _logger = logger;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(
        string? sortOrder,
        int page = 1,
        int pageSize = DefaultPageSize)
    {
        page = Math.Max(page, 1);
        if (pageSize is < 1 or > MaxPageSize)
        {
            pageSize = DefaultPageSize;
        }

        sortOrder = string.IsNullOrWhiteSpace(sortOrder) ? "name" : sortOrder;
        IQueryable<Movie> query = _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre);

        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name),
        };

        int totalCount = await query.CountAsync();
        int totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        List<Movie> movies = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return View(new MovieIndexViewModel
        {
            Movies = movies,
            SortOrder = sortOrder,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
        });
    }

    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        MovieDetailsViewModel? viewModel = await BuildDetailsViewModelAsync(id);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet("MovieCustomers/{id:int}")]
    public async Task<IActionResult> MovieCustomers(int id)
    {
        Movie? movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null)
        {
            return NotFound();
        }

        List<Customer> customers = await _rentalDb.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = customers,
        });
    }

    [HttpPost("Details/{id:int}/Review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(
        int id,
        [Bind(Prefix = "NewReview")] ReviewInputModel input)
    {
        if (!await _db.Movies.AnyAsync(m => m.Id == id))
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            MovieDetailsViewModel? invalidViewModel =
                await BuildDetailsViewModelAsync(id, input);
            return invalidViewModel is null
                ? NotFound()
                : View(nameof(Details), invalidViewModel);
        }

        MovieReview review = new()
        {
            MovieId = id,
            AuthorName = input.AuthorName.Trim(),
            Rating = input.Rating,
            Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
            Tags = ParseTags(input.Tags),
            CreatedAt = DateTime.UtcNow,
        };

        try
        {
            await _reviewService.AddAsync(review);
            TempData["ReviewSuccess"] = "Votre avis a bien été enregistré.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "Impossible d'enregistrer l'avis du film {MovieId} dans MongoDB.", id);
            MovieDetailsViewModel? viewModel = await BuildDetailsViewModelAsync(id, input);
            if (viewModel is null)
            {
                return NotFound();
            }

            viewModel.ReviewError = "Impossible d'enregistrer l'avis : la base MongoDB est injoignable.";
            return View(nameof(Details), viewModel);
        }
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await PopulateGenresAsync();
        return View(new Movie());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId,ImageUrl")] Movie movie)
    {
        await ValidateGenreAsync(movie.GenreId);
        if (!ModelState.IsValid)
        {
            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        movie.Name = movie.Name.Trim();
        movie.ImageUrl = string.IsNullOrWhiteSpace(movie.ImageUrl) ? null : movie.ImageUrl.Trim();
        movie.IsAvailable = true;
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Le film « {movie.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        Movie? movie = await _db.Movies.FindAsync(id);
        if (movie is null)
        {
            return NotFound();
        }

        await PopulateGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,GenreId,ImageUrl")] Movie movie)
    {
        if (id != movie.Id)
        {
            return NotFound();
        }

        Movie? existing = await _db.Movies.FindAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        await ValidateGenreAsync(movie.GenreId);
        if (!ModelState.IsValid)
        {
            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        existing.Name = movie.Name.Trim();
        existing.GenreId = movie.GenreId;
        existing.ImageUrl = string.IsNullOrWhiteSpace(movie.ImageUrl) ? null : movie.ImageUrl.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Le film « {existing.Name} » a été modifié.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        Movie? movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        Movie? movie = await _db.Movies.FindAsync(id);
        if (movie is null)
        {
            return NotFound();
        }

        _db.Movies.Remove(movie);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Le film « {movie.Name} » a été supprimé.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)}")]
    [HttpGet("released/{year:int:length(4)}")]
    public IActionResult ByRelease(int year, int month = 1)
    {
        return Content($"Released in {year}, month {month:00}");
    }

    private async Task<MovieDetailsViewModel?> BuildDetailsViewModelAsync(
        int id,
        ReviewInputModel? newReview = null)
    {
        Movie? movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null)
        {
            return null;
        }

        MovieDetailsViewModel viewModel = new()
        {
            Movie = movie,
            NewReview = newReview ?? new ReviewInputModel(),
        };

        try
        {
            List<MovieReview> reviews = await _reviewService.GetForMovieAsync(id);
            viewModel.Reviews = reviews;
            viewModel.AverageRating = reviews.Count == 0
                ? null
                : Math.Round(reviews.Average(r => r.Rating), 1);
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "Impossible de charger les avis du film {MovieId} depuis MongoDB.", id);
            viewModel.ReviewError =
                "Les avis sont momentanément indisponibles : la base MongoDB est injoignable.";
        }

        return viewModel;
    }

    private async Task PopulateGenresAsync(int? selectedGenreId = null)
    {
        List<Genre> genres = await _db.Genres
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .ToListAsync();
        ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedGenreId);
    }

    private async Task ValidateGenreAsync(int genreId)
    {
        if (!await _db.Genres.AnyAsync(g => g.Id == genreId))
        {
            ModelState.AddModelError(nameof(Movie.GenreId), "Le genre sélectionné n'existe pas.");
        }
    }

    private static List<string> ParseTags(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags))
        {
            return new List<string>();
        }

        return tags
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();
    }
}
