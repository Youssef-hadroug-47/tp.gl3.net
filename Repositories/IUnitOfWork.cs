namespace ASPCoreFirstApp.Repositories;

/// <summary>
/// Valide les modifications suivies par les repositories. Une méthode par base :
/// les deux contextes ne partagent pas de transaction.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveCatalogChangesAsync(CancellationToken cancellationToken = default);
    Task<int> SaveRentalChangesAsync(CancellationToken cancellationToken = default);
}
