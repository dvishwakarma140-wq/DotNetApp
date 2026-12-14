using Microsoft.AspNetCore.Identity;

namespace MyApp.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public bool IsActive { get; set; } = true;
}
