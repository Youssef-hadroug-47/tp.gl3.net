# TP1 — Réponses et notes de mise en œuvre

Ce document complète le TP1 (`tp1_asp_net_core_mvc_et_syst_mes_de_routage.md`).
Le code correspondant se trouve dans `MovieController`, `CustomerController`,
`MovieCustomerViewModel` et les vues `Views/Movie`.

## 1. Systèmes de routage

### 1.1 Routage conventionnel

Une route conventionnelle se déclare dans `Program.cs` et s'applique à tous les
contrôleurs qui n'ont pas de routage par attributs :

```csharp
app.MapControllerRoute(
    name: "released",
    pattern: "Movie/released/{year:int:length(4)}/{month:int:range(1,12)}",
    defaults: new { controller = "Movie", action = "ByRelease" });
```

L'URL `/Movie/released/2020/03` alimente alors les paramètres `year` et `month`
de l'action `ByRelease`.

### 1.2 Routage par attributs (implémentation retenue)

```csharp
[HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)}")]
[HttpGet("released/{year:int:length(4)}")]
public IActionResult ByRelease(int year, int month = 1)
    => Content($"Released in {year}, month {month:00}");
```

Le binding se fait **par nom** : l'ordre des paramètres de la méthode n'a pas
d'importance, seuls les noms de segments de route comptent.

### 1.3 Mois optionnel

Avec une seule route `released/{year}/{month}`, l'URL `/Movie/released/2020`
ne correspond à aucun template (il manque un segment) : le résultat est **404**.
Pour rendre `month` optionnel :

- soit ajouter un second template sans le mois, avec une valeur par défaut
  (`int month = 1`) — c'est la solution utilisée ici, car elle reste compatible
  avec les contraintes ;
- soit écrire `{month?}` dans le template conventionnel et fournir une valeur
  par défaut dans `defaults`.

### 1.4 Contraintes intégrées

- `{year:int:length(4)}` : entier de 4 chiffres (`20` ou `abcd` → 404).
- `{month:int:range(1,12)}` : entier entre 1 et 12 (`13` → 404).

Une contrainte non respectée est traitée comme **route non trouvée (404)** :
le filtre s'applique avant le model binding, donc l'action n'est jamais appelée.

### 1.5 `MapControllers()` vs `MapControllerRoute()`

- `MapControllerRoute()` enregistre un **template conventionnel** unique
  (ex. `{controller=Home}/{action=Index}/{id?}`) appliqué aux actions qui
  n'ont pas de route explicite. Il gère `HomeController`.
- `MapControllers()` enregistre les **routes déclarées par attributs**
  (`[Route]`, `[HttpGet]`, …). Sans lui, `Index`, `Details`, `ByRelease`,
  etc. de `MovieController` ne sont pas exposées, même si les attributs sont
  présents.

Les deux peuvent coexister : c'est le cas ici (`HomeController` en
conventionnel, `MovieController`/`CustomerController` en attributs).

### 1.6 Avantages / inconvénients

| Routage par attributs | Routage conventionnel |
|---|---|
| Route visible à côté de l'action (lisibilité locale) | Routes centralisées dans `Program.cs` |
| Granularité fine : verbe HTTP, contraintes, plusieurs URLs par action | Règles uniformes, peu de code pour un CRUD classique |
| Idéal pour les APIs et les URLs métier (`/released/2020/03`) | Adapté aux applications MVC à vues et aux conventions stables |
| Routes dispersées : maintenance plus difficile sur un gros projet | Effet « magique » : difficile de savoir quelle route mène où |
| Risque de duplication/incohérence entre contrôleurs | Conflits globaux plus délicats à diagnostiquer |

## 2. ViewModel : un film + ses clients

`MovieCustomerViewModel` regroupe les deux données :

```csharp
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
```

L'action `MovieController.MovieCustomer(int id)` construit ce ViewModel et la vue
`Views/Movie/MovieCustomer.cshtml` le reçoit avec `@model MovieCustomerViewModel`.

**Pourquoi pas `@model Movie` et `@model List<Customer>` ?**
Une vue Razor n'accepte qu'**une seule** directive `@model` : elle est fortement
typée vers un unique type. Le ViewModel résout ce problème en créant un type
composite adapté à l'écran. Il évite aussi `ViewBag`/`dynamic` (non typé, sans
IntelliSense) et garde le contrôleur et la vue découplés des entités brutes.

## 3. Client par Id

`CustomerController.CustomerDetails(int id)` cherche le client dans la liste
statique `SampleData.Customers` :

```csharp
Customer? customer = SampleData.Customers.FirstOrDefault(c => c.Id == id);
return customer is null
    ? Content("Client introuvable")
    : Content($"Client {customer.Id} : {customer.Name}");
```

Test : `/Customer/Details/1` → `Client 1 : Amal Ben Salah`,
`/Customer/Details/99` → `Client introuvable`.

## 4. Interfaces Razor

- `Views/Movie/Index.cshtml` : tableau centré avec les colonnes **ID**, **Nom**,
  **Image** et des liens vers les détails et les clients du film.
- `Views/Movie/Details.cshtml` : fiche alignée avec l'**ID** et le **Nom**.
- Styles dans `wwwroot/css/site.css` (tableau, cartes, responsive).
- Affiches SVG locales dans `wwwroot/images/` pour ne pas dépendre d'un site
  externe.
