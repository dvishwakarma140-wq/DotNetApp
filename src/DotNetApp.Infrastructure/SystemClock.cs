using DotNetApp.Application.Abstractions;

namespace DotNetApp.Infrastructure;

public sealed class SystemClock : ISystemClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
