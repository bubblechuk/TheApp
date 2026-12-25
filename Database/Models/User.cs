namespace TheApp.Database.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public DateTime? LastLogin { get; set; }
    public int StatusId { get; set; }
    public int? StatusBeforeBlockId { get; set; }
    public Status Status { get; set; }
    public Status? StatusBeforeBlock { get; set; }
}