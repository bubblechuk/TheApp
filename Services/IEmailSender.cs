namespace TheApp.Services;

public interface IEmailSender
{
    Task SendConfirmationEmailAsync(string toEmail, string userName, string confirmUrl);
    Task SendPasswordResetEmailAsync(string toEmail, string userName, string confirmUrl);
}