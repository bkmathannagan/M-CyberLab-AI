namespace CyberLabAI.Application.Common.Interfaces;

/// <summary>
/// Foundation abstraction for outbound identity emails (email verification & password reset).
/// </summary>
public interface IEmailNotificationService
{
    Task SendEmailVerificationAsync(
        Guid userId,
        string email,
        string verificationToken,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetAsync(
        string email,
        string resetToken,
        CancellationToken cancellationToken = default);
}
