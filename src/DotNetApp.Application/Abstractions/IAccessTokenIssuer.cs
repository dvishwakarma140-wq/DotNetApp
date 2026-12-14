using DotNetApp.Domain.Entities;

namespace DotNetApp.Application.Abstractions;

public interface IAccessTokenIssuer
{
    IssuedAccessToken Issue(User user);
}

public sealed record IssuedAccessToken(string Value, DateTimeOffset ExpiresAtUtc);
