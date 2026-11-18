namespace Gasflaschen.Core.Models;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? CustomerNumber { get; set; }
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
}
