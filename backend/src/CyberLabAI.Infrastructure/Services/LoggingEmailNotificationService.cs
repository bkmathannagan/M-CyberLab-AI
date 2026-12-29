using CyberLabAI.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace CyberLabAI.Infrastructure.Services;

/// <summary>
/// Foundation email notification service. Logs dispatch events without exposing raw tokens.
/// Replace with an SMTP/SendGrid/SES provider when outbound mail infrastructure is configured.
/// </summary>
public sealed partial class LoggingEmailNotificationService(
    ILogger<LoggingEmailNotificationService> logger) : IEmailNotificationService
{
    public Task SendEmailVerificationAsync(
        Guid userId,
        string email,
        string verificationToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(verificationToken);
        LogVerificationDispatched(logger, userId);
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(
        string email,
        string resetToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(resetToken);
        LogPasswordResetDispatched(logger);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email verification notification queued for user {UserId}.")]
    private static partial void LogVerificationDispatched(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Password reset notification queued.")]
    private static partial void LogPasswordResetDispatched(ILogger logger);
}
