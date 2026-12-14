using DotNetApp.Domain.Entities;

namespace DotNetApp.Application.Abstractions;

public interface IPasswordCredentialService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
    bool VerifyUnknownUser(string password);
}
