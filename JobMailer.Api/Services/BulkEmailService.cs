using System.Diagnostics;
using JobMailer.Api.Configuration;
using JobMailer.Api.Models;
using Microsoft.Extensions.Options;

namespace JobMailer.Api.Services;

public class BulkEmailService
{
    private readonly EmailService _emailService;
    private readonly TemplateRenderer _templateRenderer;
    private readonly EmailSettings _emailSettings;
    private readonly SmtpSettings _smtpSettings;
    private readonly ILogger<BulkEmailService> _logger;

    public BulkEmailService(
        EmailService emailService,
        TemplateRenderer templateRenderer,
        IOptions<EmailSettings> emailSettings,
        IOptions<SmtpSettings> smtpSettings,
        ILogger<BulkEmailService> logger)
    {
        _emailService = emailService;
        _templateRenderer = templateRenderer;
        _emailSettings = emailSettings.Value;
        _smtpSettings = smtpSettings.Value;
        _logger = logger;
    }

    public async Task<(int succeeded, int failed, List<FailedEmail> failures)> SendBulkAsync(
        List<JobRecipient> recipients,
        Stream cvStream,
        string cvFileName,
        string? subject = null,
        int? delaySeconds = null)
    {
        var delay = delaySeconds ?? _emailSettings.DelaySeconds;
        var emailSubject = subject ?? _emailSettings.DefaultSubject;
        var senderName = _smtpSettings.FromName;
        var stopwatch = Stopwatch.StartNew();

        int succeeded = 0;
        int failed = 0;
        var failures = new List<FailedEmail>();

        _logger.LogInformation("Starting bulk email send to {Count} recipients with {Delay}s delay",
            recipients.Count, delay);

        for (int i = 0; i < recipients.Count; i++)
        {
            var recipient = recipients[i];

            _logger.LogInformation("Sending email {Current}/{Total} to {Email} ({Company})",
                i + 1, recipients.Count, recipient.Email, recipient.CompanyName);

            try
            {
                var htmlBody = _templateRenderer.Render(senderName);

                cvStream.Position = 0;

                await _emailService.SendJobApplicationEmailAsync(
                    recipient.Email,
                    htmlBody,
                    cvStream,
                    cvFileName,
                    emailSubject);

                succeeded++;
                _logger.LogInformation("Email sent successfully to {Email}", recipient.Email);
            }
            catch (Exception ex)
            {
                failed++;
                _logger.LogError(ex, "Failed to send email to {Email}", recipient.Email);

                failures.Add(new FailedEmail
                {
                    Email = recipient.Email,
                    Company = recipient.CompanyName,
                    Recipient = recipient.RecipientName,
                    Position = recipient.Position,
                    ErrorMessage = ex.Message,
                    ExceptionType = ex.GetType().Name,
                    Timestamp = DateTime.UtcNow
                });
            }

            if (i < recipients.Count - 1)
            {
                await Task.Delay(TimeSpan.FromSeconds(delay));
            }
        }

        stopwatch.Stop();

        _logger.LogInformation(
            "Bulk email completed: {Succeeded} succeeded, {Failed} failed, Elapsed: {Elapsed}",
            succeeded, failed, stopwatch.Elapsed);

        return (succeeded, failed, failures);
    }
}
