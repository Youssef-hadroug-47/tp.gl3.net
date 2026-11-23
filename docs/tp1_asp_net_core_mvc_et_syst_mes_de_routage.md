# Frameworks de développement - Travaux Pratiques

## TP1 : ASP.Net Core MVC et systèmes de routage

### Objectifs du TP
- Comprendre les notions de base des applications ASP.Net MVC
- Consolider des notions de routage (conventionnel, par attribut, etc.)
- Manipuler plusieurs modèles via ViewModels

---

## I. Configuration du projet

Cliquez sur **New Project**, puis sélectionnez **Visual C#**, puis **Web** et sélectionnez **ASP.NET Application Web** (*Web App (Model-View-Controller)*). Nommez votre projet « `ASPCoreFirstApp` » et cliquez sur **OK**.

---

## II. Création du modèle

Dans `/Models`, créer une classe `Movie` (`int Id`, `string Name`) :

```csharp
public class Movie
{
    public int Id { get; set; }
    public string? Name { get; set; }
}
```

---

## III. Création du contrôleur

Dans l'Explorateur de solutions, faites un clic droit sur le dossier `Controllers`, puis cliquez sur **Add**, puis **Controller**. Sélectionnez **Controller - Empty**, cliquez sur **Add**, et nommez le nouveau contrôleur `MovieController` (cela crée `MovieController.cs` et le dossier `Views/Movie`) :

```csharp
namespace AspCoreFirstApp2526.Controllers
{
    public class MovieController : Controller
    {
        // GET: /<controller>/
        public IActionResult Index()
        {
            return View();
        }
    }
}
```

Remplacez le contenu de `Index` avec le code suivant :

```csharp
// GET
public IActionResult Index()
{
    Movie movie = new Movie { Id = 1, Name = "Movie 1" };
    List<Movie> movies = new List<Movie>()
    {
        new Movie { Id = 2, Name = "Movie 2" },
        new Movie { Id = 3, Name = "Movie 3" },
        new Movie { Id = 4, Name = "Movie 4" },
    };
    return View(movies);
}
```

---

## IV. Création de la vue

Créer la vue correspondante pour accéder à `http://localhost:xxxx/Movie/Index` :

```razor
@model IEnumerable<AspCoreApplication2025.Models.Movie>

<h2>Test Vue Index</h2>
@foreach (var item in Model)
{
    <h3>@item.Name</h3>
}
```

---

## V. Ajout d'une action avec paramètre

Ajouter une méthode `Edit` dans `MovieController` afin de passer un paramètre `id` via l'URL (par exemple, `/Movie/Edit/1`) :

```csharp
public IActionResult Edit(int id)
{
    return Content("Test Id" + id);
}
```

---

## C'est à vous

### 1. Systèmes de routage

1. Modifiez la route pour inclure l'URL `Movie/released/2020/03` pour une Action `ByRelease` ayant comme arguments `(month, year)` retournant juste un contenu (utiliser *Convention-based Routing* et *Attribute Routing*).
2. Testez avec `/Movie/released/2020/03` puis avec `/Movie/released/2020` (sans le mois). Que se passe-t-il ? Comment rendre le paramètre `month` optionnel ?
3. Modifiez la route précédente pour imposer des contraintes de type sur les paramètres : `year` doit être un entier à 4 chiffres et `month` un entier compris entre 1 et 12. Utilisez les contraintes intégrées : `{year:int:length(4)}` et `{month:int:range(1,12)}`.
4. Reprenez les actions `Index`, `Edit` et `ByRelease` du `MovieController` et réécrivez leur routage en utilisant des attributs plutôt que le routage conventionnel. Vérifiez si vous devez ajouter `app.MapControllers()` dans `Program.cs`, et expliquez son rôle par rapport à `app.MapControllerRoute()`. Comparez : quels sont les avantages et les inconvénients du routage par attributs par rapport au routage conventionnel ? Donnez au moins deux critères (lisibilité, granularité, maintenance, API vs vues...).

### 2. Contrôleurs, modèles et ViewModel

5. On souhaite afficher, sur une seule page, un film ainsi que la liste des clients qui l'ont réservé.
   - Créez un ViewModel `MovieCustomerViewModel` contenant une propriété `Movie` et une propriété `List<Customer>` :

```csharp
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; }
    public List<Customer> Customers { get; set; }
}
```

   - Créez le contrôleur et la vue correspondante avec `@model MovieCustomerViewModel` et affichez le nom du film suivi de la liste des noms de clients.
   - Pourquoi ne peut-on pas utiliser directement `@model Movie` et `@model List<Customer>` en même temps sur la même vue ? Quel problème le ViewModel résout-il ?

### 3. Récupération d'un client par son Id

6. Ajoutez une action `CustomerDetails(int id)` qui recherche un client dans la liste statique par son `Id` et retourne son nom via `Content()`, ou un message « Client introuvable » si l'`Id` ne correspond à aucun client.
7. Reproduisez les interfaces Razor (liste des films avec colonnes *ID*, *Nom*, *Image*, et détails du film affichant *ID* et *Nom*) sur le modèle du domaine `Movie` (utiliser du HTML et CSS dans la vue pour : tableau centré bien espacé, détails bien alignés...).