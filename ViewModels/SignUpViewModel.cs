using System.ComponentModel.DataAnnotations;

namespace TheApp.ViewModels;

public class SignUpViewModel
{
    [Required(ErrorMessage = "You must enter your name.")]
    [MaxLength(200, ErrorMessage = "The name is too long.")]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "You must enter an e-mail address.")]
    [EmailAddress(ErrorMessage = "Invalid e-mail address.")]
    [MaxLength(320, ErrorMessage = "The e-mail address is too long.")]
    public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "You must enter a password.")]
    public string Password { get; set; } = string.Empty;
}