namespace LoomKit.Requests.Crud.Contracts;

public interface IBaseRepository<TEntity, TEntityId>
    where TEntity : class
{
    public Task<IEnumerable<TOut>> ListAsync<TOut>(Func<IQueryable<TEntity>, IQueryable<TOut>> queryBuilder, bool isReadOnly, params string[] includes)
        where TOut : class;

    public Task<TEntity?> GetByIdAsync(TEntityId id, bool isReadOnly, params string[] includes);

    public Task<TOut?> GetByIdAsync<TOut>(TEntityId id, Func<IQueryable<TEntity>, IQueryable<TOut>> queryBuilder, bool isReadOnly, params string[] includes)
        where TOut : class;

    public Task<TEntity> CreateAsync(TEntity entity);

    public Task<TEntity> DeleteAsync(TEntity entity);
}
