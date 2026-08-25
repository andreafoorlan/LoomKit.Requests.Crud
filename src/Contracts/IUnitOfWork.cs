using LoomKit.Requests.Crud.Abstracts;
using LoomKit.Requests.Crud.Models;

namespace LoomKit.Requests.Crud.Contracts;

public interface IUnitOfWork<TAuditable, TAudit>
    where TAudit : BaseAuditWithNote
{
    Task AddChangesAsync(List<Change> changes, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
    Task CommitAsync(Func<TAudit, Change, TAudit?>? auditBuilder = null, CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}
