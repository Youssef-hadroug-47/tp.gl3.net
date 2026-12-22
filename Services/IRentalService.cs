using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;

namespace ASPCoreFirstApp.Services;

public interface IRentalService
{
    Task<RentalResult> RentAsync(int movieId, int customerId);

    // I.6 — traverse RentalDbContext et le catalogue
    Task<IReadOnlyList<RentalHistoryItemViewModel>> GetRentalHistoryAsync(int customerId);

    // Q11 — une location n'est renvoyée que si elle appartient au client
    Task<RentalHistoryItemViewModel?> GetRentalForCustomerAsync(int rentalId, int customerId);

    // I.5
    Task<IReadOnlyList<RentalHistoryItemViewModel>> GetLastRentalsAsync(int customerId, int n);
    Task<IReadOnlyList<MovieRentalCountViewModel>> GetMostRentedMoviesAsync(int top);
    Task<IReadOnlyList<Movie>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
}

public sealed record RentalResult(bool Success, string? ErrorMessage = null, int? RentalId = null);
