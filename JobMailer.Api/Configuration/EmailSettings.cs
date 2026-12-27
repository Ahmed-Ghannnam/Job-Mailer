namespace JobMailer.Api.Configuration;

public class EmailSettings
{
    public string DefaultSubject { get; set; } = string.Empty;
    public int DelaySeconds { get; set; } = 5;
}
