using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CyberLabAI.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Automatically stamps CreatedAtUtc/CreatedBy and UpdatedAtUtc/UpdatedBy on auditable entities.
/// </summary>
public sealed class AuditableEntitySaveChangesInterceptor(
    IDateTimeProvider dateTimeProvider,
    ICurrentUserService currentUserService) : SaveChangesInterceptor
{
    private const string SystemActor = "system";

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyAuditMetadata(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditMetadata(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplyAuditMetadata(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var utcNow = dateTimeProvider.UtcNow;
        var actor = string.IsNullOrWhiteSpace(currentUserService.UserId)
            ? SystemActor
            : currentUserService.UserId;

        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = utcNow;
                entry.Entity.CreatedBy ??= actor;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(e => e.CreatedAtUtc).IsModified = false;
                entry.Property(e => e.CreatedBy).IsModified = false;
                entry.Entity.UpdatedAtUtc = utcNow;
                entry.Entity.UpdatedBy = actor;
            }
        }
    }
}
