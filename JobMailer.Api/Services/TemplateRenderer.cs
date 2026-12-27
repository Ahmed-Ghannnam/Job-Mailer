namespace JobMailer.Api.Services;

public class TemplateRenderer
{
    private readonly string _templatePath;

    public TemplateRenderer(IWebHostEnvironment environment)
    {
        _templatePath = Path.Combine(environment.ContentRootPath, "Templates", "JobApplication.html");
    }

    public string Render(string senderName)
    {
        var template = File.ReadAllText(_templatePath);
        return template.Replace("{{SenderName}}", senderName);
    }
}
