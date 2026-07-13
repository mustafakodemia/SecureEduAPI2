using SecureEduApi.Application.Abstractions;

namespace SecureEduApi.Infrastructure.Implementations;

/// <summary>Provides the current UTC time from the system clock.</summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
