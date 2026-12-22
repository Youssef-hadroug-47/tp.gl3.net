using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Driver;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Controllers;

[Route("[controller]")]
[Authorize(Roles = "Admin")]
public class MovieController : Controller
{
    private const int DefaultPageSize = 5;
    private const int MaxPageSize = 50;

    private readonly IMovieService _movieService;
    private readonly IGenreService _genreService;
    private readonly ICustomerService _customerService;
    private readonly IRentalService _rentalService;
    private readonly IReviewService _reviewService;
    private readonly ILogger<MovieController> _logger;

    public MovieController(
        IMovieService movieService,
        IGenreService genreService,
        ICustomerService customerService,
        IRentalService rentalService,
        IReviewService reviewService,
        ILogger<MovieController> logger)
    {
        _movieService = movieService;
        _genreService = genreService;
        _customerService = customerService;
        _rentalService = rentalService;
        _reviewService = reviewService;
        _logger = logger;
    }

    // GET /Movie?keyword=...&genreId=...&onlyAvailable=true&sortOrder=name&page=1&pageSize=5
    [HttpGet("")]
    [HttpGet("Index")]
    [AllowAnonymous]
    public async Task<IActionResult> Index(
        string? keyword,
        Guid? genreId,
        bool onlyAvailable = false,
        string? sortOrder = null,
        int page = 1,
        int pageSize = DefaultPageSize)
    {
        page = Math.Max(page, 1);
        if (pageSize is < 1 or > MaxPageSize)
        {
            pageSize = DefaultPageSize;
        }

        sortOrder = string.IsNullOrWhiteSpace(sortOrder) ? "name" : sortOrder;

        MovieIndexViewModel viewModel = await _movieService.GetIndexAsync(
            keyword, genreId, onlyAvailable, sortOrder, page, pageSize);
        return View(viewModel);
    }

    // GET /Movie/Details/1
    [HttpGet("Details/{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        MovieDetailsViewModel? viewModel = await BuildDetailsViewModelAsync(id);
        return viewModel is null ? NotFound() : View(viewModel);
    }

    [HttpGet("MovieCustomers/{id:int}")]
    public async Task<IActionResult> MovieCustomers(int id)
    {
        Movie? movie = await _movieService.GetWithGenreAsync(id);
        if (movie is null)
        {
            return NotFound();
        }

        return View(new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = (await _customerService.GetAllAsync()).ToList(),
        });
    }

    [HttpPost("Details/{id:int}/Review")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(
        int id,
        [Bind(Prefix = "NewReview")] ReviewInputModel input)
    {
        if (!await _movieService.ExistsAsync(id))
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            TempData["ActiveTab"] = "reviews";
            MovieDetailsViewModel? invalidViewModel = await BuildDetailsViewModelAsync(id, input);
            return invalidViewModel is null ? NotFound() : View(nameof(Details), invalidViewModel);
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
            TempData["ActiveTab"] = "reviews";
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
            TempData["ActiveTab"] = "reviews";
            return View(nameof(Details), viewModel);
        }
    }

    // GET /Movie/Create
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await PopulateGenresAsync();
        return View(new Movie());
    }

    // POST /Movie/Create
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

        await _movieService.CreateAsync(movie);

        TempData["Success"] = $"Le film « {movie.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Movie/Edit/1
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        Movie? movie = await _movieService.GetForEditAsync(id);
        if (movie is null)
        {
            return NotFound();
        }

        await PopulateGenresAsync(movie.GenreId);
        return View(movie);
    }

    // POST /Movie/Edit/1
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,GenreId,ImageUrl,RowVersion")] Movie movie)
    {
        if (id != movie.Id)
        {
            return NotFound();
        }

        await ValidateGenreAsync(movie.GenreId);
        if (movie.RowVersion is null || movie.RowVersion.Length == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "La version du film est manquante. Rechargez la page avant de réessayer.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        MovieUpdateResult result = await _movieService.UpdateAsync(movie);
        switch (result.Status)
        {
            case MovieUpdateStatus.NotFound:
                return NotFound();

            case MovieUpdateStatus.Conflict:
                Movie currentMovie = result.CurrentValues!;
                ModelState.Clear();
                ModelState.AddModelError(
                    string.Empty,
                    "Ce film a été modifié par un autre utilisateur. Les valeurs actuelles sont affichées; vérifiez-les avant de réessayer.");
                await PopulateGenresAsync(currentMovie.GenreId);
                return View(currentMovie);
        }

        TempData["Success"] = $"Le film « {result.CurrentValues!.Name} » a été modifié.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Movie/Delete/1
    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        Movie? movie = await _movieService.GetWithGenreAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    // POST /Movie/Delete/1
    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        Movie? movie = await _movieService.GetWithGenreAsync(id);
        if (movie is null || !await _movieService.DeleteAsync(id))
        {
            return NotFound();
        }

        TempData["Success"] = $"Le film « {movie.Name} » a été supprimé.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Movie/Linq?genreId=...&page=1&pageSize=5 — requêtes I.5 et SQL généré
    [HttpGet("Linq")]
    public async Task<IActionResult> Linq(Guid? genreId, int page = 1, int pageSize = DefaultPageSize)
    {
        IReadOnlyList<Genre> genres = await _genreService.GetAllAsync();
        Guid selectedGenre = genreId ?? genres.FirstOrDefault()?.Id ?? Guid.Empty;
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        List<GenreDeletionViewModel> deletion = new();
        foreach (Genre genre in genres)
        {
            deletion.Add(new GenreDeletionViewModel
            {
                GenreName = genre.Name,
                CanDelete = await _genreService.CanDeleteGenreAsync(genre.Id),
            });
        }

        LinqDemoViewModel viewModel = new()
        {
            GenreId = selectedGenre,
            Page = page,
            PageSize = pageSize,
            PaginatedSql = _movieService.GetAvailableMoviesByGenreSql(selectedGenre, page, pageSize),
            EarlyToListSql = _movieService.GetAvailableMoviesByGenreEarlyToListSql(selectedGenre),
            AvailablePage = await _movieService.GetAvailableMoviesByGenre(selectedGenre, page, pageSize),
            AvailableEarlyToList = await _movieService.GetAvailableMoviesByGenreEarlyToList(selectedGenre, page, pageSize),
            MovieList = await _movieService.GetMovieListAsync(),
            CountByGenre = await _movieService.GetMovieCountByGenreAsync(),
            MostRented = await _rentalService.GetMostRentedMoviesAsync(5),
            NeverRented = await _rentalService.GetNeverRentedMoviesAsync(),
            AverageRentalsPerCustomer = await _rentalService.GetAverageRentalsPerCustomerAsync(),
            GenreDeletion = deletion,
        };

        ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedGenre);
        return View(viewModel);
    }

    private async Task<MovieDetailsViewModel?> BuildDetailsViewModelAsync(int id, ReviewInputModel? newReview = null)
    {
        Movie? movie = await _movieService.GetWithGenreAsync(id);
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
            viewModel.Reviews = (await _reviewService.GetForMovieAsync(id)).ToList();
            viewModel.AverageRating = viewModel.Reviews.Count == 0
                ? null
                : Math.Round(viewModel.Reviews.Average(r => r.Rating), 1);
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "Impossible de charger les avis du film {MovieId} depuis MongoDB.", id);
            viewModel.ReviewError = "Les avis sont momentanément indisponibles : la base MongoDB est injoignable.";
        }

        return viewModel;
    }

    private async Task PopulateGenresAsync(Guid? selectedGenreId = null)
    {
        ViewBag.Genres = new SelectList(
            await _genreService.GetAllAsync(),
            nameof(Genre.Id),
            nameof(Genre.Name),
            selectedGenreId);
    }

    private async Task ValidateGenreAsync(Guid genreId)
    {
        if (!await _genreService.ExistsAsync(genreId))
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
