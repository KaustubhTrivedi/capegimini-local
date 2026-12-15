using Alms.SharedKernel;

namespace Alms.Identity.Domain.Entities;

public sealed class UserAccount : Entity
{
    // Required by EF Core.
    private UserAccount() { }

    public string UserName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string Role { get; private set; } = null!;

    public Guid? EmployeeId { get; private set; }
    public string? PasswordHash { get; private set; }

    public static UserAccount Create(string userName, string email, string role, Guid? employeeId)
    {
        if (string.IsNullOrWhiteSpace(userName) || userName.Trim().Length > 100)
            throw new DomainException("Enter a username of up to 100 characters.");
        var account = new UserAccount { UserName = userName.Trim() };
        account.Update(email, role, employeeId);
        return account;
    }

    public void Update(string email, string role, Guid? employeeId)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 256)
            throw new DomainException("Enter an email of up to 256 characters.");
        if (role is not ("Admin" or "Manager" or "Employee"))
            throw new DomainException("Choose Admin, Manager or Employee.");
        Email = email.Trim();
        Role = role;
        EmployeeId = employeeId;
    }

    public void SetPasswordHash(string hash) => PasswordHash = hash;
}
