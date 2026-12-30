namespace CyberLabAI.Application.Features.Achievements.DTOs;

public sealed record BadgeDto(
    string Code,
    string Name,
    string Description,
    bool Earned,
    int CurrentProgress,
    int TargetProgress);

public sealed record CertificateDto(
    Guid Id,
    string Title,
    string RecipientName,
    string VerificationCode,
    DateTime IssuedAtUtc,
    Guid? CourseId,
    Guid? PracticeLabId);

public sealed record CertificateVerificationDto(
    bool IsValid,
    string VerificationCode,
    string Title,
    string RecipientName,
    DateTime IssuedAtUtc);

public sealed record LeaderboardEntryDto(
    int Rank,
    string DisplayName,
    int TotalPoints,
    int CompletedLabs,
    int PassedQuizzes,
    int CompletedLessons);

public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Message,
    string Category,
    bool IsRead,
    DateTime CreatedAtUtc);

public sealed record AchievementsSummaryDto(
    int TotalPoints,
    int EarnedBadgesCount,
    int TotalBadgesCount,
    IReadOnlyCollection<BadgeDto> Badges,
    IReadOnlyCollection<CertificateDto> Certificates,
    IReadOnlyCollection<LeaderboardEntryDto> Leaderboard,
    int UnreadNotificationsCount);
