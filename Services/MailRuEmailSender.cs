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
        var env = DotEnv.Read();
        var mail = env["MAIL"];
        var mailKey = env["MAILKEY"];

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("TheApp", mail));
        message.To.Add(new MailboxAddress(userName, toEmail));
        message.Subject = "Confirm your email";

        var bodyBuilder = new BodyBuilder
        {
            TextBody = $"Hi {userName},\n\nConfirm your account: {confirmUrl}",
            HtmlBody = $"<p>Hi {userName},</p><p><a href=\"{confirmUrl}\">Confirm your account</a></p>"
        };
        message.Body = bodyBuilder.ToMessageBody();

        using (var client = new SmtpClient())
        {
            await client.ConnectAsync("smtp.mail.ru", 465, SecureSocketOptions.SslOnConnect);
            await client.AuthenticateAsync(mail, mailKey);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        logger.LogInformation("Confirmation email sent to {Email}", toEmail);
    }
}