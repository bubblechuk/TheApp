using MailKit.Net.Smtp;
using dotenv.net;
using MailKit.Security;
using MimeKit;
using TheApp.Services;

public class MailRuEmailSender(ILogger<MailRuEmailSender> logger) : IEmailSender
{
    public async Task SendConfirmationEmailAsync(
        string toEmail,
        string userName,
        string confirmUrl)
    {
        await SendEmailAsync(
            toEmail,
            userName,
            "Confirm your email",
            $"Hi {userName},\n\nConfirm your account: {confirmUrl}",
            $"<p>Hi {userName},</p><p><a href=\"{confirmUrl}\">Confirm your account</a></p>",
            "Confirmation");
    }

    public async Task SendPasswordResetEmailAsync(
        string toEmail,
        string userName,
        string resetUrl)
    {
        await SendEmailAsync(
            toEmail,
            userName,
            "Reset your password",
            $"Hi {userName},\n\nReset your password: {resetUrl}",
            $"<p>Hi {userName},</p><p><a href=\"{resetUrl}\">Reset your password</a></p>",
            "Password reset");
    }
    private async Task SendEmailAsync(
        string toEmail,
        string userName,
        string subject,
        string textBody,
        string htmlBody,
        string emailType)
    {
        var env = DotEnv.Read();
        var mail = env["MAIL"];
        var mailKey = env["MAILKEY"];

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("TheApp", mail));
        message.To.Add(new MailboxAddress(userName, toEmail));
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder
        {
            TextBody = textBody,
            HtmlBody = htmlBody
        };
        message.Body = bodyBuilder.ToMessageBody();

        using (var client = new SmtpClient())
        {
            await client.ConnectAsync("smtp.mail.ru", 465, SecureSocketOptions.SslOnConnect);
            await client.AuthenticateAsync(mail, mailKey);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        logger.LogInformation("{EmailType} email sent to {Email}", emailType, toEmail);
    }
}