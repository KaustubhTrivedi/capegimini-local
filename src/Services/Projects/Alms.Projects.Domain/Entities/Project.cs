using Alms.SharedKernel;

namespace Alms.Projects.Domain.Entities;

public sealed class Project : Entity
{
    // Required by EF Core.
    private Project() { }

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public DateOnly StartDate { get; private set; }

    public static Project Create(string code, string name, DateOnly startDate)
    {
        var entity = new Project();
        entity.Update(code, name, startDate);
        return entity;
    }

    public void Update(string code, string name, DateOnly startDate)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new DomainException("Code is required.");
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Name is required.");

        if (code.Trim().Length > 20 || name.Trim().Length > 200)
            throw new DomainException("One or more fields exceed the maximum length.");

        Code = code.Trim();
        Name = name.Trim();
        StartDate = startDate;
    }
}
