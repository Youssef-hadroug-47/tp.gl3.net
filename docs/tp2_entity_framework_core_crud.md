# TP2 Frameworks de développement : Entity Framework Core & CRUD

### Objectifs du TP
- Configurer la connexion à une base relationnelle avec EF Core (`DbContext`, `DbSet`, injection de dépendances).
- Générer et faire évoluer le schéma en approche Code First (migrations).
- Implémenter un CRUD complet dans ASP.NET Core MVC et comprendre ce qu'EF Core envoie réellement à la base.
- **Avancé** : Observer le comportement de deux `DbContext` dans une même application, puis comparer avec une base NoSQL.

---

## Création des modèles

Définir les classes d'entités suivantes sans relations pour l'instant : `Movie`, `Genre` & `Customer`. Les types référence nullables doivent être activés (`<Nullable>enable</Nullable>` dans le `.csproj`).

Chaque classe a deux propriétés (`Id` & `Name`) :

```csharp
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class Genre
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class Movie
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
```

---

## I. Code First : Configuration et migration

### 1. Packages NuGet

Installer les packages suivants via `PM>` (`Install-Package nom-package`), `CLI>` (`dotnet add package nom-package`) ou l'interface NuGet Packages :
- `Microsoft.EntityFrameworkCore`
- `Microsoft.EntityFrameworkCore.Design`
- `Microsoft.EntityFrameworkCore.SqlServer`
- `Microsoft.EntityFrameworkCore.Tools`

### 2. Chaîne de connexion

Configurer la chaîne de connexion dans `appsettings.json` :

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb; Database=CinemaDb; Trusted_Connection=True; TrustServerCertificate=True"
}
```

### 3. Classe de contexte

Rajouter la classe « `ApplicationDbContext.cs` » sous le dossier `Data` (ou `Models`) en utilisant la version générique `DbContextOptions<ApplicationDbContext>` :

```csharp
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();
}
```

### 4. Enregistrement du service (`Program.cs`)

Activer le service relatif au `DbContext` dans le fichier `Program.cs` :

```csharp
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));
```

### 5. Migrations

Ajouter la migration initiale et mettre à jour la base de données (via CLI ou console du gestionnaire de packages avec `Add-Migration InitialCreate` / `Update-Database`) :

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 6. Données initiales (SEED)

Ajouter les données initiales dans `ApplicationDbContext`, puis créer et appliquer la migration `SeedGenres` :

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Genre>().HasData(
        new Genre { Id = 1, Name = "Action" },
        new Genre { Id = 2, Name = "Drame" },
        new Genre { Id = 3, Name = "Comédie" });
}
```

---

## II. Contrôleurs et vues

- Adapter `Index` et `Details` de `MovieController` (TP1) pour lire les films depuis la base via `ApplicationDbContext` injecté.
- Créer `GenreController` en injectant explicitement le contexte, puis générer par scaffolding les vues `Index` (modèle List) et `Create` (modèle Create) :

```csharp
public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;

    public GenreController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.Genres.AsNoTracking().ToListAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);
        _db.Genres.Add(genre);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
```

---

## C'est à vous

### 1. La relation Genre - Movie (Code First)

Chaque film appartient à un genre ; un genre peut contenir plusieurs films :

```csharp
public class Genre
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}

public class Movie
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int GenreId { get; set; }
    public Genre? Genre { get; set; }
}
```

- Créer la migration `AddGenreToMovie` et l'appliquer.

### 2. CRUD complet de Movie

- `Index` : afficher le nom du genre de chaque film (voir `Include`).
- `Create` : le formulaire propose la liste des genres (`SelectList` ou `asp-items`).
- `Edit` (`GET` + `POST`) : mettre à jour un film.
- `Delete` : page de confirmation (`GET`) puis suppression (`POST`).
- Générer par scaffolding les vues `Edit` et `Delete`.

### 3. Tri dynamique et pagination

Ajouter à `Index` les paramètres `sortOrder`, `page` et `pageSize` (par exemple 5 films par page) avec des liens de tri sur les colonnes et une navigation précédent/suivant.

---

## Partie avancée

### 1. Un deuxième DbContext

`ApplicationDbContext` reste le contexte du catalogue (`Movie`, `Genre`). Ajouter un `RentalDbContext` pour la location, avec `Customer` et une entité `Rental` (`Id`, `MovieId`, `CustomerId`, `RentedAt`). Ajouter aussi `public bool IsAvailable { get; set; } = true;` à `Movie` (nouvelle migration du catalogue). Le `RentalDbContext` doit pointer sur une nouvelle base de données.

```csharp
public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.HasDefaultSchema("rental");
}
```

Dans `Program.cs` :

```csharp
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection2")));
```

### 2. Une base NoSQL (MongoDB) pour les avis clients

Les avis d'un film ont une structure variable (note, commentaire, étiquettes...) et sont surtout lus : ils sont stockés dans MongoDB, le catalogue restant dans SQL Server.

- Faites la connexion avec MongoDB. Quels changements avez-vous notés (schéma, transactions, outils de migration, etc.) ?