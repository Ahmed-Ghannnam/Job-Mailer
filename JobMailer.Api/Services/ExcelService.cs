using System.Text.RegularExpressions;
using ClosedXML.Excel;
using JobMailer.Api.Models;

namespace JobMailer.Api.Services;

public class ExcelService
{
    public List<JobRecipient> ReadRecipients(Stream excelStream)
    {
        var recipients = new List<JobRecipient>();

        using var workbook = new XLWorkbook(excelStream);
        var worksheet = workbook.Worksheets.First();

        var headerRow = worksheet.Row(1);
        var columnMap = new Dictionary<string, int>();

        foreach (var cell in headerRow.Cells())
        {
            var header = cell.GetString().Trim().ToLower();
            columnMap[header] = cell.Address.ColumnNumber;
        }

        if (!columnMap.ContainsKey("email"))
            throw new InvalidOperationException("Excel file must contain an 'Email' column");

        for (int row = 2; row <= worksheet.LastRowUsed()?.RowNumber(); row++)
        {
            var emailCell = worksheet.Cell(row, columnMap["email"]);
            if (emailCell.IsEmpty()) continue;

            var email = emailCell.GetString().Trim();
            if (!IsValidEmail(email)) continue;

            var recipient = new JobRecipient
            {
                Email = email,
                CompanyName = GetColumnValue(worksheet, row, columnMap, "companyname"),
                RecipientName = GetColumnValue(worksheet, row, columnMap, "recipientname"),
                Position = GetColumnValue(worksheet, row, columnMap, "position")
            };

            recipients.Add(recipient);
        }

        return recipients;
    }

    private static string GetColumnValue(IXLWorksheet worksheet, int row,
        Dictionary<string, int> columnMap, string columnName)
    {
        if (columnMap.TryGetValue(columnName, out var col))
            return worksheet.Cell(row, col).GetString().Trim();
        return string.Empty;
    }

    private static bool IsValidEmail(string email)
    {
        return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    }
}
