using Alms.SharedKernel;

namespace Alms.Projects.Domain;

public sealed class Project : Entity
{
    // Required by EF Core.
    private Project() { }

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public DateOnly StartDate { get; private set; }

    public static Project Create(string code, string name, DateOnly startDate)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new DomainException("Code is required.");
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Name is required.");

        return new Project
        {
            Code = code.Trim(),
            Name = name.Trim(),
            StartDate = startDate,
        };
    }
}
