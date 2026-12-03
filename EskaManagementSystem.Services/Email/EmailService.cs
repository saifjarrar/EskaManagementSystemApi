using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace EskaManagementSystem.Services.Email;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendEmailAsync(
        string toEmail,
        string subject,
        string body)
    {
        var senderEmail = _configuration["EmailSettings:SenderEmail"];
        var senderName = _configuration["EmailSettings:SenderName"];
        var smtpServer = _configuration["EmailSettings:SmtpServer"];
        var smtpPort = _configuration.GetValue<int>("EmailSettings:SmtpPort");
        var appPassword = _configuration["EmailSettings:AppPassword"];

        if (string.IsNullOrWhiteSpace(senderEmail) ||
            string.IsNullOrWhiteSpace(appPassword) ||
            string.IsNullOrWhiteSpace(smtpServer))
        {
            throw new InvalidOperationException(
                "Email settings are not configured.");
        }

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            senderName ?? "Eska Management",
            senderEmail));

        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;

        message.Body = new TextPart("plain")
        {
            Text = body
        };

        using var client = new SmtpClient();

        await client.ConnectAsync(
            smtpServer,
            smtpPort,
            SecureSocketOptions.StartTls);

        await client.AuthenticateAsync(senderEmail, appPassword);

        await client.SendAsync(
            message,
            CancellationToken.None);

        await client.DisconnectAsync(true);
    }
}