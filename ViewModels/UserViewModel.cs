namespace TheApp.ViewModels;

public class UserViewModel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string Status { get; set; }
    public DateTime? LastLogin { get; set; }
    public bool IsSelected { get; set; }
}