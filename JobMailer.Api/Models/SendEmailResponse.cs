namespace JobMailer.Api.Models;

public class SendEmailResponse
{
    public int Total { get; set; }
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public string ExecutionTime { get; set; } = string.Empty;
    public string? ReportFile { get; set; }
}
