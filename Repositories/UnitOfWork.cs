using ASPCoreFirstApp.Data;

namespace ASPCoreFirstApp.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    // Contextes scoped : ce sont les mêmes instances que celles des repositories de la requête.
    public UnitOfWork(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public Task<int> SaveCatalogChangesAsync(CancellationToken cancellationToken = default)
        => _catalog.SaveChangesAsync(cancellationToken);

    public Task<int> SaveRentalChangesAsync(CancellationToken cancellationToken = default)
        => _rental.SaveChangesAsync(cancellationToken);
}
