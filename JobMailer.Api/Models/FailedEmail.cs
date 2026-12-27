namespace JobMailer.Api.Models;

public class FailedEmail
{
    public string Email { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string ExceptionType { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
