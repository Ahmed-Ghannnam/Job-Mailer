using JobMailer.Api.Configuration;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace JobMailer.Api.Services;

public class EmailService
{
    private readonly SmtpSettings _smtpSettings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<SmtpSettings> smtpSettings, ILogger<EmailService> logger)
    {
        _smtpSettings = smtpSettings.Value;
        _logger = logger;
    }

    public async Task SendJobApplicationEmailAsync(
        string toEmail,
        string htmlBody,
        Stream cvStream,
        string cvFileName,
        string? subject = null)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_smtpSettings.FromName, _smtpSettings.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject ?? "Job Application";

        var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };

        if (cvStream != null && cvStream.Length > 0)
        {
            cvStream.Position = 0;
            var attachment = new MimePart("application", "pdf")
            {
                Content = new MimeContent(cvStream),
                ContentDisposition = new ContentDisposition(ContentDisposition.Attachment),
                ContentTransferEncoding = ContentEncoding.Base64,
                FileName = cvFileName
            };
            bodyBuilder.Attachments.Add(attachment);
        }

        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();

        _logger.LogInformation("Connecting to SMTP server {Host}:{Port}",
            _smtpSettings.Host, _smtpSettings.Port);

        await client.ConnectAsync(
            _smtpSettings.Host,
            _smtpSettings.Port,
            _smtpSettings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls);

        await client.AuthenticateAsync(_smtpSettings.Username, _smtpSettings.Password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);

        _logger.LogInformation("Email sent successfully to {Email}", toEmail);
    }
}
