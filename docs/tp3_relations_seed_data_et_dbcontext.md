# TP3 Frameworks de développement : Relations, Seed Data, DbContext

### Objectifs du TP

Ce TP est une suite du TP2. Le catalogue (`Movie`, `Genre`) reste dans son `DbContext` ; un second `DbContext` pour la location et une base NoSQL (MongoDB) pour les avis clients ont été ajoutés. L'objectif est de comparer concrètement trois façons de persister des données dans une même application.

* Modéliser et configurer des relations 1-N (convention et API Fluent) et choisir le bon `DeleteBehavior`.
* Alimenter la base avec du seed data (`HasData`) en respectant ses règles et ses limites.
* Gérer deux `DbContext`, deux bases et deux historiques de migrations dans un même projet.
* Comprendre pourquoi une opération touchant deux bases n'est plus atomique, et la sécuriser (concurrence optimiste, compensation).
* Connecter MongoDB, et analyser ce qui change : schéma, relations, transactions, migrations, outillage.

> **Prérequis** : TP2 terminé (`ApplicationDbContext`, `Movie`/`Genre` avec relation 1-N, CRUD `Genre`/`Movie`), SQL Server, et un MongoDB local.

## 1. Finalisation des bases de données

Dans le TP2, `Customer` était déclaré dans le catalogue. Il appartient désormais au contexte de location : supprimer la classe `Customer` et le `DbSet` correspondant de `ApplicationDbContext` (s'il existe dans le contexte Catalogue).

Faites les migrations nécessaires (note : dès qu'il y a deux contextes, l'option `--context` devient obligatoire pour toutes les commandes `dotnet ef`) :

```bash
dotnet ef migrations add CatalogV2 --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef database update --context ApplicationDbContext
```

Dans `RentalDbContext`, ajouter `MembershipType` pour avoir les entités suivantes :

```csharp
public class MembershipType
{
    public int Id { get; set; }
    [Required, StringLength(50)]
    public string Name { get; set; } = "";
    public int DiscountPercent { get; set; }
}

public class Customer
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
    [EmailAddress]
    public string? Email { get; set; }
    public int MembershipTypeId { get; set; }
    public MembershipType? MembershipType { get; set; }
    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}

public class Rental
{
    public int Id { get; set; }
    public int MovieId { get; set; } // référence LOGIQUE vers Movie (autre base) : pas de navigation
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime RentedAt { get; set; }
}
```

## 2. Clients : Affichage et Formulaire d'ajout

Écrire l'action `Index` de `CustomerController` (injecter `RentalDbContext`) qui affiche, pour chaque client : nom, email, nom du type d'abonnement et remise. (Utilisez deux méthodes : `Include` ou `Select` vers un ViewModel qui ne charge que les colonnes utiles).

```csharp
var customers = await _db.Customers
    .AsNoTracking()
    .Include(c => c.MembershipType)
    .OrderBy(c => c.Name)
    .ToListAsync();
```

Affichez le SQL généré (`LogTo(Console.WriteLine)` ou `ToQueryString()`) pour les deux solutions. Que remarquez-vous ? Quel est l'effet de `AsNoTracking()` ?

### Ajouter un nouveau client

**`CustomerController.cs`**

```csharp
public IActionResult Create()
{
    LoadMemberships();
    return View();
}

[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Create(Customer c)
{
    if (!ModelState.IsValid)
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
        return View(c);
    }

    _db.Customers.Add(c);
    _db.SaveChanges();
    return RedirectToAction(nameof(Index));
}

private void LoadMemberships()
{
    ViewBag.Memberships = _db.MembershipTypes
        .AsNoTracking()
        .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
        .ToList();
}
```

**`Views/Customer/Create.cshtml`**

```razor
<div class="form-group">
    <label asp-for="MembershipTypeId" class="control-label">Type d'abonnement</label>
    <select asp-for="MembershipTypeId" class="form-control" asp-items="@ViewBag.Memberships"></select>
    <span asp-validation-for="MembershipTypeId" class="text-danger"></span>
</div>
```

Ajoutez ce code dans la branche `!IsValid`, puis dans la vue, et expliquez ce qu'il produit :

**Contrôleur**

```csharp
ViewBag.Errors = ModelState.Values
    .SelectMany(v => v.Errors)
    .Select(e => e.ErrorMessage)
    .ToList();
```

**Vue**

```razor
@if (ViewBag.Errors != null)
{
    <div class="text-danger">
        <ul>
            @foreach (string error in ViewBag.Errors)
            {
                <li>@error</li>
            }
        </ul>
    </div>
}
```

## 3. SEED Data

Contraintes à respecter pour le seed data :
* Fournir des clés primaires explicites et stables (ne pas utiliser `Guid.NewGuid()`).
* Renseigner uniquement les clés étrangères, jamais les propriétés de navigation (`Genre`, `Movies`).
* Chaque `DbContext` seed uniquement ses propres tables.

### 3.1 Fichier JSON des genres

**`Data/Seed/genres.json`**

```json
[
  { "Id": "84ca0bcd-082c-49cb-aa77-ea2f1f5f8285", "Name": "Action" },
  { "Id": "79e6f638-d7e7-4f63-8365-f172cb925381", "Name": "Drame" },
  { "Id": "3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c", "Name": "Science-fiction" }
]
```

**Fichier `.csproj`** (pour copier le JSON dans `bin/`) :

```xml
<ItemGroup>
  <None Update="Data\Seed\genres.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

### 3.2 `OnModelCreating` du catalogue

**`ApplicationDbContext.OnModelCreating`** (à ajouter après la configuration de la relation) :

```csharp
var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
var genres = JsonSerializer.Deserialize<List<Genre>>(
    File.ReadAllText(path),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
    ?? new List<Genre>();

mb.Entity<Genre>().HasData(genres);

var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

mb.Entity<Movie>().HasData(
    new Movie { Id = 1, Name = "Inception", GenreId = scienceFiction, IsAvailable = true },
    new Movie { Id = 2, Name = "Gladiator", GenreId = action, IsAvailable = true },
    new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true }
);
```

### 3.3 Seed du contexte de location

**`RentalDbContext.OnModelCreating`**

```csharp
mb.Entity<MembershipType>().HasData(
    new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
    new MembershipType { Id = 2, Name = "Premium", DiscountPercent = 10 },
    new MembershipType { Id = 3, Name = "Gold", DiscountPercent = 20 }
);

mb.Entity<Customer>().HasData(
    new Customer { Id = 1, Name = "Amal Ben Salah", Email = "amal@example.com", MembershipTypeId = 1 },
    new Customer { Id = 2, Name = "Youssef Trabelsi", Email = "youssef@example.com", MembershipTypeId = 2 }
);
```

Exécution des migrations et mise à jour des bases de données :

```bash
dotnet ef migrations add SeedCatalog --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef migrations add SeedRental --context RentalDbContext --output-dir Migrations/Rental
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
```

## 4. Gestion d'un film

### 4.1 Ajout d'un film

Écrire `MovieController.Create` (`GET` et `POST`) pour ajouter un film avec les contraintes suivantes :

* Liste déroulante des genres alimentée depuis `ApplicationDbContext` ;
* Attributs de validation sur `Movie` : `[Required]`, `[StringLength(100, MinimumLength = 2)]` ; message d'erreur en français ;
* `IsAvailable` positionné à `true` à la création (le champ n'est pas saisi par l'utilisateur) ;
* `[ValidateAntiForgeryToken]` et redirection vers `Index` après succès ;
* Affichage du nom du genre (et non de son `Guid`) dans la liste des films.

### 4.2 Location d'un film (opération sur deux bases de données)

* Ajouter un service (`RentalService`) de location de film qui modifie deux bases : `Movie.IsAvailable` (catalogue) et une nouvelle ligne `Rental` (location).
* Ajouter l'action `Rent` (`POST`, protégée par un jeton anti-falsification) qui appelle `RentalService`, et afficher dans la vue `Details` d'un film le bouton « Louer » seulement si `IsAvailable` est vrai. Afficher le message d'erreur retourné par le service en cas d'échec.

## 5. MongoDB : Avis des clients

Un film peut recevoir des avis de structure variable (note, commentaire, étiquettes, parfois une mention « spoiler » ou une langue). Ces données sont surtout lues, rarement modifiées, et n'ont pas de relations fortes. Le catalogue reste dans SQL Server. Vous devez :

* Récupérer tous les avis d'un film spécifique ;
* Insérer un avis ;
* Calculer la moyenne des avis (*ratings*) ;
* Dans `MovieController.Details`, charger le film (SQL Server) puis ses avis et sa note moyenne (MongoDB), les transmettre à la vue via un `MovieDetailsViewModel`, et ajouter un formulaire « Donner un avis ».