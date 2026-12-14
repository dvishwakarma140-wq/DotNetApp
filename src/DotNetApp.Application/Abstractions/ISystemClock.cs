namespace DotNetApp.Application.Abstractions;

public interface ISystemClock
{
    DateTimeOffset UtcNow { get; }
}
