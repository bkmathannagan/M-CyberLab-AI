using System.ComponentModel.DataAnnotations;

namespace CyberLabAI.Application.Features.Users.DTOs;

public sealed record UserProfileResponse(
    Guid UserId,
    string Email,
    bool EmailConfirmed,
    bool IsActive,
    IReadOnlyCollection<string> Roles,
    string FirstName,
    string LastName,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    string? Organization,
    string? JobTitle,
    string? CountryCode,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed class UpdateUserProfileRequest
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; init; } = string.Empty;

    [MaxLength(150)]
    public string? DisplayName { get; init; }

    [MaxLength(1000)]
    public string? Bio { get; init; }

    [Url]
    [MaxLength(512)]
    public string? AvatarUrl { get; init; }

    [MaxLength(200)]
    public string? Organization { get; init; }

    [MaxLength(150)]
    public string? JobTitle { get; init; }

    [StringLength(2, MinimumLength = 2)]
    public string? CountryCode { get; init; }
}
