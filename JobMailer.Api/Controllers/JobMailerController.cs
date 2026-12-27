using System.Diagnostics;
using JobMailer.Api.Configuration;
using JobMailer.Api.Models;
using JobMailer.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JobMailer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobMailerController : ControllerBase
{
    private readonly ExcelService _excelService;
    private readonly BulkEmailService _bulkEmailService;
    private readonly FailureReportService _failureReportService;
    private readonly SmtpSettings _smtpSettings;
    private readonly ILogger<JobMailerController> _logger;

    public JobMailerController(
        ExcelService excelService,
        BulkEmailService bulkEmailService,
        FailureReportService failureReportService,
        IOptions<SmtpSettings> smtpSettings,
        ILogger<JobMailerController> logger)
    {
        _excelService = excelService;
        _bulkEmailService = bulkEmailService;
        _failureReportService = failureReportService;
        _smtpSettings = smtpSettings.Value;
        _logger = logger;
    }

    [HttpGet("validate")]
    public IActionResult Validate()
    {
        var issues = new List<string>();

        if (string.IsNullOrWhiteSpace(_smtpSettings.Host))
            issues.Add("SMTP Host is not configured");
        if (_smtpSettings.Port <= 0 || _smtpSettings.Port > 65535)
            issues.Add("SMTP Port is invalid");
        if (string.IsNullOrWhiteSpace(_smtpSettings.Username))
            issues.Add("SMTP Username is not configured");
        if (string.IsNullOrWhiteSpace(_smtpSettings.Password))
            issues.Add("SMTP Password is not configured");
        if (string.IsNullOrWhiteSpace(_smtpSettings.FromEmail) || !_smtpSettings.FromEmail.Contains('@'))
            issues.Add("SMTP FromEmail is not configured or invalid");
        if (string.IsNullOrWhiteSpace(_smtpSettings.FromName))
            issues.Add("SMTP FromName is not configured");

        return Ok(new
        {
            valid = issues.Count == 0,
            issues
        });
    }

    [HttpPost("send")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Send([FromForm] SendRequest request)
    {
        if (request.ExcelFile == null || request.ExcelFile.Length == 0)
            return BadRequest(new { error = "Excel file is required" });

        if (request.CvFile == null || request.CvFile.Length == 0)
            return BadRequest(new { error = "CV file is required" });

        _logger.LogInformation("Processing send request");

        using var excelStream = new MemoryStream();
        await request.ExcelFile.CopyToAsync(excelStream);
        excelStream.Position = 0;

        var recipients = _excelService.ReadRecipients(excelStream);

        if (recipients.Count == 0)
            return BadRequest(new { error = "No valid email recipients found in the Excel file" });

        _logger.LogInformation("Found {Count} valid recipients", recipients.Count);

        using var cvStream = new MemoryStream();
        await request.CvFile.CopyToAsync(cvStream);

        var stopwatch = Stopwatch.StartNew();

        var (succeeded, failed, failures) = await _bulkEmailService.SendBulkAsync(
            recipients,
            cvStream,
            request.CvFile.FileName,
            request.Subject,
            request.DelaySeconds);

        stopwatch.Stop();

        string? reportFile = null;
        if (failures.Count > 0)
        {
            reportFile = _failureReportService.GenerateReport(failures);
        }

        var response = new SendEmailResponse
        {
            Total = recipients.Count,
            Succeeded = succeeded,
            Failed = failed,
            ExecutionTime = stopwatch.Elapsed.ToString(@"hh\:mm\:ss"),
            ReportFile = reportFile
        };

        _logger.LogInformation(
            "Send request completed: {Total} total, {Succeeded} succeeded, {Failed} failed, Time: {Time}",
            response.Total, response.Succeeded, response.Failed, response.ExecutionTime);

        return Ok(response);
    }
}

public class SendRequest
{
    public IFormFile ExcelFile { get; set; } = null!;
    public IFormFile CvFile { get; set; } = null!;
    public string? Subject { get; set; }
    public int? DelaySeconds { get; set; }
}
