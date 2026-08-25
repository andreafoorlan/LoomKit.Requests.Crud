namespace LoomKit.Requests.Crud.Contracts;

public interface IBulkRepository<TEntity, TEntityId>
    where TEntity : class
{
    public Task<long> BulkCreateAsync(List<TEntity> entities);

    public Task<long> BulkDeleteAsync(Func<IQueryable<TEntity>, IQueryable<TEntity>> queryBuilder);
}
