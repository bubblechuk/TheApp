namespace TheApp.Services;

public interface IEmailSender
{
    Task SendConfirmationEmailAsync(string toEmail, string userName, string confirmUrl);
}