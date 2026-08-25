using LoomKit.Requests.Crud.Abstracts;
using LoomKit.Requests.Crud.Contracts;
using LoomKit.Requests.Crud.Models;

namespace LoomKit.Requests.Crud.Tests.Fixtures;

public class TestAuditable;

public record TestAudit : BaseAuditWithNote;

public class FakeUnitOfWork : IUnitOfWork<TestAuditable, TestAudit>
{
    public int SaveChangesCallCount { get; private set; }
    public int CommitCallCount { get; private set; }
    public int RollbackCallCount { get; private set; }
    public List<Change> AddedChanges { get; } = [];
    public Func<TestAudit, Change, TestAudit?>? LastAuditBuilder { get; private set; }

    public Task AddChangesAsync(List<Change> changes, CancellationToken ct = default)
    {
        AddedChanges.AddRange(changes);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCallCount++;
        return Task.CompletedTask;
    }

    public Task CommitAsync(Func<TestAudit, Change, TestAudit?>? auditBuilder = null, CancellationToken ct = default)
    {
        CommitCallCount++;
        LastAuditBuilder = auditBuilder;
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken ct = default)
    {
        RollbackCallCount++;
        return Task.CompletedTask;
    }
}
