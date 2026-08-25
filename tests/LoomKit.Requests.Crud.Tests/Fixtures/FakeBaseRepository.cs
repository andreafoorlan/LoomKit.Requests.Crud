using LoomKit.Requests.Crud.Contracts;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public class FakeBaseRepository : IBaseRepository<TestEntity, int>
{
    public List<TestEntity> Entities { get; } = [];

    public int CreateAsyncCallCount { get; private set; }
    public int DeleteAsyncCallCount { get; private set; }
    public TestEntity? LastCreated { get; private set; }
    public TestEntity? LastDeleted { get; private set; }

    public Task<IEnumerable<TOut>> ListAsync<TOut>(Func<IQueryable<TestEntity>, IQueryable<TOut>> queryBuilder, bool isReadOnly, params string[] includes)
        where TOut : class
    {
        var result = queryBuilder(Entities.AsQueryable()).ToList();
        return Task.FromResult<IEnumerable<TOut>>(result);
    }

    public Task<TestEntity?> GetByIdAsync(int id, bool isReadOnly, params string[] includes)
    {
        return Task.FromResult(Entities.FirstOrDefault(e => e.Id == id));
    }

    public Task<TOut?> GetByIdAsync<TOut>(int id, Func<IQueryable<TestEntity>, IQueryable<TOut>> queryBuilder, bool isReadOnly, params string[] includes)
        where TOut : class
    {
        var result = queryBuilder(Entities.Where(e => e.Id == id).AsQueryable()).FirstOrDefault();
        return Task.FromResult(result);
    }

    public Task<TestEntity> CreateAsync(TestEntity entity)
    {
        CreateAsyncCallCount++;
        LastCreated = entity;
        Entities.Add(entity);
        return Task.FromResult(entity);
    }

    public Task<TestEntity> DeleteAsync(TestEntity entity)
    {
        DeleteAsyncCallCount++;
        LastDeleted = entity;
        Entities.Remove(entity);
        return Task.FromResult(entity);
    }
}
