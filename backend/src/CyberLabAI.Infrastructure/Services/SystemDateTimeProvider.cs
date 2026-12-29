using CyberLabAI.Application.Common.Interfaces;

namespace CyberLabAI.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
