using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Achievements.DTOs;

namespace CyberLabAI.Application.Common.Interfaces;

public interface IAchievementsService
{
    Task<AchievementsSummaryDto> GetSummaryAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<ServiceResult<CertificateVerificationDto>> VerifyCertificateAsync(
        string verificationCode,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<NotificationDto>> GetNotificationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> MarkNotificationReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task<int> MarkAllNotificationsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
