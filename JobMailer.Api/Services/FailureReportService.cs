using ClosedXML.Excel;
using JobMailer.Api.Models;

namespace JobMailer.Api.Services;

public class FailureReportService
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FailureReportService> _logger;

    public FailureReportService(IWebHostEnvironment environment, ILogger<FailureReportService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public string GenerateReport(List<FailedEmail> failedEmails)
    {
        var reportsDir = Path.Combine(_environment.ContentRootPath, "Reports");
        Directory.CreateDirectory(reportsDir);

        var fileName = $"FailedEmails_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var filePath = Path.Combine(reportsDir, fileName);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Failed Emails");

        worksheet.Cell(1, 1).Value = "Email";
        worksheet.Cell(1, 2).Value = "Company";
        worksheet.Cell(1, 3).Value = "Recipient";
        worksheet.Cell(1, 4).Value = "Position";
        worksheet.Cell(1, 5).Value = "Error Message";
        worksheet.Cell(1, 6).Value = "Exception Type";
        worksheet.Cell(1, 7).Value = "Timestamp";

        var headerRange = worksheet.Range(1, 1, 1, 7);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

        for (int i = 0; i < failedEmails.Count; i++)
        {
            var row = i + 2;
            var failure = failedEmails[i];

            worksheet.Cell(row, 1).Value = failure.Email;
            worksheet.Cell(row, 2).Value = failure.Company;
            worksheet.Cell(row, 3).Value = failure.Recipient;
            worksheet.Cell(row, 4).Value = failure.Position;
            worksheet.Cell(row, 5).Value = failure.ErrorMessage;
            worksheet.Cell(row, 6).Value = failure.ExceptionType;
            worksheet.Cell(row, 7).Value = failure.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
        }

        worksheet.Columns().AdjustToContents();

        workbook.SaveAs(filePath);

        _logger.LogInformation("Failure report generated at {Path}", filePath);

        return $"Reports/{fileName}";
    }
}
