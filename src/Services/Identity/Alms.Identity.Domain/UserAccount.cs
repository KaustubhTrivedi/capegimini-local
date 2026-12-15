using Alms.SharedKernel;

namespace Alms.Identity.Domain;

public sealed class UserAccount : Entity
{
    // Required by EF Core.
    private UserAccount() { }

    public string UserName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string Role { get; private set; } = null!;

    public static UserAccount Create(string userName, string email, string role)
    {
        if (string.IsNullOrWhiteSpace(userName)) throw new DomainException("UserName is required.");
        if (string.IsNullOrWhiteSpace(email)) throw new DomainException("Email is required.");
        if (string.IsNullOrWhiteSpace(role)) throw new DomainException("Role is required.");

        return new UserAccount
        {
            UserName = userName.Trim(),
            Email = email.Trim(),
            Role = role.Trim(),
        };
    }
}
