using System.Linq.Expressions;

namespace ASPCoreFirstApp.Repositories;


public interface IGenericRepository<T> where T : class {
  Task<IReadOnlyList<T>> GetAllAsync();
  Task<T?> GetByIdAsync(params object[] keyValues);
  Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate);
  Task AddAsync(T model);
  Task Update(T model);
  Task Remove(T model);
  IQueryable<T> Query();
}
