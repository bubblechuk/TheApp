using System.ComponentModel.DataAnnotations;

namespace TheApp.ViewModels;

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "E-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    [MaxLength(320, ErrorMessage = "The e-mail address is too long.")]
    public string Email { get; set; } = string.Empty;
}