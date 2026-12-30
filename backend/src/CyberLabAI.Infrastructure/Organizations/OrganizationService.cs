using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Organizations.DTOs;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Organizations;

public sealed partial class OrganizationService(
    CyberLabDbContext dbContext,
    IDateTimeProvider dateTime) : IOrganizationService
{
    public async Task<IReadOnlyCollection<OrganizationListItemDto>> GetMyOrganizationsAsync(
        Guid userId,
        bool isPlatformAdmin,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Organizations
            .AsNoTracking()
            .Include(o => o.Members)
            .AsQueryable();

        if (!isPlatformAdmin)
        {
            query = query.Where(o => o.Members.Any(m => m.UserId == userId));
        }

        var orgs = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return orgs.Select(o =>
        {
            var myRole = o.Members.FirstOrDefault(m => m.UserId == userId)?.OrgRole
                ?? (isPlatformAdmin ? "PlatformAdmin" : "Member");

            return new OrganizationListItemDto(
                o.Id,
                o.Name,
                o.Slug,
                o.Domain,
                o.PlanTier,
                o.MaxSeats,
                o.Members.Count,
                myRole,
                o.IsActive,
                o.CreatedAtUtc);
        }).ToList();
    }

    public async Task<ServiceResult<OrganizationDetailDto>> GetOrganizationByIdAsync(
        Guid organizationId,
        Guid userId,
        bool isPlatformAdmin,
        CancellationToken cancellationToken = default)
    {
        var org = await dbContext.Organizations
            .AsNoTracking()
            .Include(o => o.Members)
            .FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken);

        if (org is null)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(404, "org.not_found", "Organization not found.");
        }

        var member = org.Members.FirstOrDefault(m => m.UserId == userId);
        if (member is null && !isPlatformAdmin)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(403, "org.forbidden", "You do not belong to this organization.");
        }

        var detail = await BuildDetailDtoAsync(org, member?.OrgRole ?? "PlatformAdmin", cancellationToken);
        return ServiceResult<OrganizationDetailDto>.Success(detail);
    }

    public async Task<ServiceResult<OrganizationDetailDto>> CreateOrganizationAsync(
        Guid userId,
        CreateOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = dateTime.UtcNow;
        var name = request.Name.Trim();
        var slug = await GenerateUniqueSlugAsync(name, cancellationToken);

        var org = new Organization
        {
            Name = name,
            Slug = slug,
            Domain = string.IsNullOrWhiteSpace(request.Domain) ? null : request.Domain.Trim().ToLowerInvariant(),
            PlanTier = "Free",
            MaxSeats = GetSeatsForPlan("Free"),
            IsActive = true,
            OwnerUserId = userId
        };

        org.Members.Add(new OrganizationMember
        {
            OrganizationId = org.Id,
            UserId = userId,
            OrgRole = "Owner",
            JoinedAtUtc = now
        });

        dbContext.Organizations.Add(org);
        await dbContext.SaveChangesAsync(cancellationToken);

        var detail = await BuildDetailDtoAsync(org, "Owner", cancellationToken);
        return ServiceResult<OrganizationDetailDto>.Success(detail, 201);
    }

    public async Task<ServiceResult<OrganizationDetailDto>> AddMemberAsync(
        Guid organizationId,
        Guid actorUserId,
        bool isPlatformAdmin,
        AddOrganizationMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        var org = await dbContext.Organizations
            .Include(o => o.Members)
            .FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken);

        if (org is null)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(404, "org.not_found", "Organization not found.");
        }

        var actorMember = org.Members.FirstOrDefault(m => m.UserId == actorUserId);
        var canManage = isPlatformAdmin || actorMember?.OrgRole is "Owner" or "Manager";
        if (!canManage)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(403, "org.forbidden", "Only Organization Owners or Managers can add members.");
        }

        if (org.Members.Count >= org.MaxSeats)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(
                400,
                "org.seat_limit_reached",
                $"Seat limit reached ({org.MaxSeats} seats on {org.PlanTier} plan). Upgrade your plan to add more members.");
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var targetUser = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (targetUser is null)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(404, "org.user_not_found", "No registered CyberLab AI user found with that email.");
        }

        if (org.Members.Any(m => m.UserId == targetUser.Id))
        {
            return ServiceResult<OrganizationDetailDto>.Failure(409, "org.already_member", "User is already a member of this organization.");
        }

        var now = dateTime.UtcNow;
        dbContext.OrganizationMembers.Add(new OrganizationMember
        {
            OrganizationId = org.Id,
            UserId = targetUser.Id,
            OrgRole = request.OrgRole,
            JoinedAtUtc = now
        });

        dbContext.UserNotifications.Add(new UserNotification
        {
            UserId = targetUser.Id,
            Title = $"Added to {org.Name}",
            Message = $"You were added to the {org.Name} workspace as {request.OrgRole}.",
            Category = "Organization",
            IsRead = false
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        var reloaded = await dbContext.Organizations
            .AsNoTracking()
            .Include(o => o.Members)
            .FirstAsync(o => o.Id == organizationId, cancellationToken);

        var detail = await BuildDetailDtoAsync(reloaded, actorMember?.OrgRole ?? "PlatformAdmin", cancellationToken);
        return ServiceResult<OrganizationDetailDto>.Success(detail);
    }

    public async Task<ServiceResult<OrganizationDetailDto>> RemoveMemberAsync(
        Guid organizationId,
        Guid actorUserId,
        bool isPlatformAdmin,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        var org = await dbContext.Organizations
            .Include(o => o.Members)
            .FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken);

        if (org is null)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(404, "org.not_found", "Organization not found.");
        }

        var actorMember = org.Members.FirstOrDefault(m => m.UserId == actorUserId);
        var canManage = isPlatformAdmin || actorMember?.OrgRole is "Owner" or "Manager";
        if (!canManage)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(403, "org.forbidden", "Only Organization Owners or Managers can remove members.");
        }

        var targetMember = org.Members.FirstOrDefault(m => m.UserId == targetUserId);
        if (targetMember is null)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(404, "org.member_not_found", "Member not found in this organization.");
        }

        if (targetMember.OrgRole == "Owner")
        {
            return ServiceResult<OrganizationDetailDto>.Failure(400, "org.cannot_remove_owner", "Cannot remove the organization Owner.");
        }

        dbContext.OrganizationMembers.Remove(targetMember);
        await dbContext.SaveChangesAsync(cancellationToken);

        var reloaded = await dbContext.Organizations
            .AsNoTracking()
            .Include(o => o.Members)
            .FirstAsync(o => o.Id == organizationId, cancellationToken);

        var detail = await BuildDetailDtoAsync(reloaded, actorMember?.OrgRole ?? "PlatformAdmin", cancellationToken);
        return ServiceResult<OrganizationDetailDto>.Success(detail);
    }

    public async Task<ServiceResult<OrganizationDetailDto>> UpdatePlanAsync(
        Guid organizationId,
        Guid actorUserId,
        bool isPlatformAdmin,
        UpdateOrganizationPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var org = await dbContext.Organizations
            .Include(o => o.Members)
            .FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken);

        if (org is null)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(404, "org.not_found", "Organization not found.");
        }

        var actorMember = org.Members.FirstOrDefault(m => m.UserId == actorUserId);
        var canChangePlan = isPlatformAdmin || actorMember?.OrgRole == "Owner";
        if (!canChangePlan)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(403, "org.forbidden", "Only the Organization Owner or Platform Admin can change the subscription plan.");
        }

        var newSeats = GetSeatsForPlan(request.PlanTier);
        if (org.Members.Count > newSeats)
        {
            return ServiceResult<OrganizationDetailDto>.Failure(
                400,
                "org.downgrade_exceeds_seats",
                $"Cannot switch to {request.PlanTier} ({newSeats} seats) while {org.Members.Count} members are active.");
        }

        org.PlanTier = request.PlanTier;
        org.MaxSeats = newSeats;
        await dbContext.SaveChangesAsync(cancellationToken);

        var detail = await BuildDetailDtoAsync(org, actorMember?.OrgRole ?? "PlatformAdmin", cancellationToken);
        return ServiceResult<OrganizationDetailDto>.Success(detail);
    }

    private async Task<OrganizationDetailDto> BuildDetailDtoAsync(
        Organization org,
        string currentUserOrgRole,
        CancellationToken cancellationToken)
    {
        var memberIds = org.Members.Select(m => m.UserId).ToList();

        var users = await dbContext.Users
            .AsNoTracking()
            .Include(u => u.Profile)
            .Where(u => memberIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var lessonCounts = await dbContext.LessonProgresses
            .AsNoTracking()
            .Where(lp => memberIds.Contains(lp.UserId) && lp.IsCompleted)
            .GroupBy(lp => lp.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var passedQuizPairs = await dbContext.QuizAttempts
            .AsNoTracking()
            .Where(a => memberIds.Contains(a.UserId) && a.Passed)
            .Select(a => new { a.UserId, a.QuizId })
            .Distinct()
            .ToListAsync(cancellationToken);

        var quizCounts = passedQuizPairs
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Count());

        var labStats = await dbContext.LabSessions
            .AsNoTracking()
            .Where(s => memberIds.Contains(s.UserId) && s.CompletedAtUtc != null)
            .GroupBy(s => s.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count(), Points = g.Sum(x => x.EarnedPoints) })
            .ToDictionaryAsync(x => x.UserId, x => (x.Count, x.Points), cancellationToken);

        var memberDtos = org.Members
            .Select(m =>
            {
                users.TryGetValue(m.UserId, out var u);
                var displayName = u?.Profile is not null
                    ? (!string.IsNullOrWhiteSpace(u.Profile.DisplayName)
                        ? u.Profile.DisplayName
                        : $"{u.Profile.FirstName} {u.Profile.LastName}".Trim())
                    : (u?.Email ?? "Member");

                var lessons = lessonCounts.GetValueOrDefault(m.UserId, 0);
                var quizzes = quizCounts.GetValueOrDefault(m.UserId, 0);
                var (labs, labPts) = labStats.GetValueOrDefault(m.UserId, (0, 0));
                var totalPoints = (lessons * 20) + (quizzes * 50) + labPts;

                return new OrganizationMemberDto(
                    m.UserId,
                    u?.Email ?? string.Empty,
                    displayName,
                    m.OrgRole,
                    m.JoinedAtUtc,
                    totalPoints,
                    labs,
                    quizzes,
                    lessons);
            })
            .OrderByDescending(m => m.TotalPoints)
            .ThenBy(m => m.DisplayName)
            .ToList();

        return new OrganizationDetailDto(
            org.Id,
            org.Name,
            org.Slug,
            org.Domain,
            org.PlanTier,
            org.MaxSeats,
            memberDtos.Count,
            currentUserOrgRole,
            org.IsActive,
            memberDtos.Sum(m => m.TotalPoints),
            memberDtos.Sum(m => m.CompletedLabs),
            memberDtos.Sum(m => m.PassedQuizzes),
            org.CreatedAtUtc,
            memberDtos);
    }

    private async Task<string> GenerateUniqueSlugAsync(string name, CancellationToken cancellationToken)
    {
        var baseSlug = NonSlugRegex().Replace(name.ToLowerInvariant(), "-").Trim('-');
        if (string.IsNullOrWhiteSpace(baseSlug))
        {
            baseSlug = "org";
        }
        if (baseSlug.Length > 180)
        {
            baseSlug = baseSlug[..180];
        }

        if (!await dbContext.Organizations.AnyAsync(o => o.Slug == baseSlug, cancellationToken))
        {
            return baseSlug;
        }

        Span<byte> bytes = stackalloc byte[3];
        RandomNumberGenerator.Fill(bytes);
        var suffix = Convert.ToHexString(bytes).ToLower(CultureInfo.InvariantCulture);
        return $"{baseSlug}-{suffix}";
    }

    private static int GetSeatsForPlan(string planTier) => planTier switch
    {
        "Pro" => 25,
        "Enterprise" => 250,
        _ => 5
    };

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugRegex();
}
