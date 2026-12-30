using System.Net;
using System.Net.Mail;
using CyberLabAI.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberLabAI.Infrastructure.Services;

/// <summary>
/// Sends real SMTP emails when Email:SmtpHost is configured; otherwise safely logs
/// without exposing raw verification/reset tokens.
/// </summary>
public sealed partial class SmtpEmailNotificationService(
    IOptions<EmailOptions> options,
    ILogger<SmtpEmailNotificationService> logger) : IEmailNotificationService
{
    public async Task SendEmailVerificationAsync(
        Guid userId,
        string email,
        string verificationToken,
        CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.SmtpHost))
        {
            LogVerificationQueued(userId);
            return;
        }

        var verifyUrl =
            $"{opts.FrontendBaseUrl.TrimEnd('/')}/verify-email?userId={Uri.EscapeDataString(userId.ToString())}&token={Uri.EscapeDataString(verificationToken)}";

        var body =
            $"Welcome to CyberLab AI!\n\nPlease verify your email address by opening the link below:\n{verifyUrl}\n\n" +
            "If you did not create a CyberLab AI account, you can safely ignore this email.";

        await SendSmtpAsync(opts, email, "Verify your CyberLab AI email", body, cancellationToken);
        LogVerificationSent(userId);
    }

    public async Task SendPasswordResetAsync(
        string email,
        string resetToken,
        CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.SmtpHost))
        {
            LogPasswordResetQueued();
            return;
        }

        var resetUrl =
            $"{opts.FrontendBaseUrl.TrimEnd('/')}/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(resetToken)}";

        var body =
            $"A password reset was requested for your CyberLab AI account.\n\nReset your password here:\n{resetUrl}\n\n" +
            "If you did not request this, you can safely ignore this email.";

        await SendSmtpAsync(opts, email, "Reset your CyberLab AI password", body, cancellationToken);
        LogPasswordResetSent();
    }

    private static async Task SendSmtpAsync(
        EmailOptions opts,
        string toEmail,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        using var message = new MailMessage
        {
            From = new MailAddress(opts.FromAddress, opts.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(toEmail);

        using var client = new SmtpClient(opts.SmtpHost, opts.SmtpPort)
        {
            EnableSsl = opts.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(opts.SmtpUser))
        {
            client.Credentials = new NetworkCredential(opts.SmtpUser, opts.SmtpPassword);
        }

        await client.SendMailAsync(message, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email verification notification queued (SMTP not configured) for user {UserId}.")]
    private partial void LogVerificationQueued(Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email verification sent via SMTP for user {UserId}.")]
    private partial void LogVerificationSent(Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Password reset notification queued (SMTP not configured).")]
    private partial void LogPasswordResetQueued();

    [LoggerMessage(Level = LogLevel.Information, Message = "Password reset email sent via SMTP.")]
    private partial void LogPasswordResetSent();
}
