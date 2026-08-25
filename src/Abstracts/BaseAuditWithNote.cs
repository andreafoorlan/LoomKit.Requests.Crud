namespace LoomKit.Requests.Crud.Abstracts;

public abstract record BaseAuditWithNote
{
    public string? Note { get; set; }
}
