namespace JobMailer.Api.Models;

public class JobRecipient
{
    public string Email { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
}
