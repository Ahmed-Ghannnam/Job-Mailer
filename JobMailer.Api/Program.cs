using JobMailer.Api.Configuration;
using JobMailer.Api.Services;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("Logs/jobmailer-.log", rollingInterval: RollingInterval.Day)
    .Enrich.FromLogContext()
    .CreateLogger();

try
{
    Log.Information("Starting JobMailer API");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "JobMailer API", Version = "v1" });
    });

    builder.Services.Configure<SmtpSettings>(
        builder.Configuration.GetSection("Smtp"));
    builder.Services.Configure<EmailSettings>(
        builder.Configuration.GetSection("Email"));

    builder.Services.AddSingleton<ExcelService>();
    builder.Services.AddSingleton<TemplateRenderer>();
    builder.Services.AddSingleton<EmailService>();
    builder.Services.AddTransient<BulkEmailService>();
    builder.Services.AddSingleton<FailureReportService>();

    ValidateConfiguration(builder.Configuration);

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseAuthorization();
    app.MapControllers();

    Log.Information("JobMailer API started successfully");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

static void ValidateConfiguration(ConfigurationManager configuration)
{
    var smtpSection = configuration.GetSection("Smtp");

    var requiredFields = new[] { "Host", "Port", "Username", "Password", "FromEmail", "FromName" };

    foreach (var field in requiredFields)
    {
        var value = smtpSection[field];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"SMTP configuration error: '{field}' is missing or empty in appsettings.json");
        }
    }

    if (!int.TryParse(smtpSection["Port"], out var port) || port <= 0 || port > 65535)
    {
        throw new InvalidOperationException(
            "SMTP configuration error: 'Port' must be a valid port number (1-65535)");
    }

    var fromEmail = smtpSection["FromEmail"];
    if (!string.IsNullOrWhiteSpace(fromEmail) && !fromEmail.Contains('@'))
    {
        throw new InvalidOperationException(
            "SMTP configuration error: 'FromEmail' must be a valid email address");
    }

    Log.Information("SMTP configuration validated successfully");
}
