using LoomKit.Requests.Crud.Models;

namespace LoomKit.Requests.Crud.Contracts;

public interface IAuditableRepository
{
    IEnumerable<Change> Changes { get; }
}
