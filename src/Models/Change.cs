namespace LoomKit.Requests.Crud.Models;

public class Change
{
    public string ChangeType { get; set; } = "-";
    public string EntityType { get; set; } = "-";

    public object? Before { get; set; }
    public object? After { get; set; }
}
