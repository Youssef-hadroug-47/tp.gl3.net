using System.Linq.Expressions;
using ASPCoreFirstApp.Data;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Repositories;


public class GenericRepository<T> : IGenericRepository<T> where T : class
{

    protected readonly DbContext _context;
    protected readonly DbSet<T> _db;

    protected GenericRepository(DbContext context) {
      _context = context;
      _db = _context.Set<T>();
    }

    public GenericRepository(ApplicationDbContext appContext, RentalDbContext rentalContext)
    {
      _context = (appContext.Model.FindEntityType(typeof(T)) is not null) ? appContext : rentalContext;
      _db = _context.Set<T>();
    }

    public IQueryable<T> Query()
    {
        return _db.AsNoTracking();
    }

    public async Task AddAsync(T model)
    {
        await _db.AddAsync(model);
    }

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate)
    {
        return await _db.AsNoTracking().Where(predicate).ToListAsync();
    }

    public async Task<IReadOnlyList<T>> GetAllAsync()
    {
        return await _db.AsNoTracking().ToListAsync();
    }

    public async Task<T?> GetByIdAsync(params object[] keyValues)
    {
        return await _db.FindAsync(keyValues);
    }

    public async Task Remove(T model)
    {
       _db.Remove(model);
    }

    public async Task Update(T model)
    {
      _db.Update(model);
    }
}
