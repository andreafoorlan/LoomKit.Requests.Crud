namespace LoomKit.Requests.Crud.Abstracts;

public abstract class BaseAudit
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? CorrelationId { get; set; } = string.Empty;

    public string? ChangeType { get; set; } = string.Empty;
    public string? EntityType { get; set; } = string.Empty;
    public string? DataBefore { get; set; } = string.Empty;
    public string? DataAfter { get; set; } = string.Empty;

    public string? Note { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; } = string.Empty;
}
