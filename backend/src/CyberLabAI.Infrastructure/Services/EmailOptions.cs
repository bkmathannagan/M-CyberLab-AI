namespace CyberLabAI.Infrastructure.Services;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string SmtpUser { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
    public string FromAddress { get; set; } = "no-reply@cyberlab.ai";
    public string FromName { get; set; } = "CyberLab AI";
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
}
