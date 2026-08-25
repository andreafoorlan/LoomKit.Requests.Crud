namespace LoomKit.Requests.Crud.Abstracts;

public abstract record BaseDtoWithId<TEntityId>
{
    public abstract TEntityId EntityId { get; }
}
