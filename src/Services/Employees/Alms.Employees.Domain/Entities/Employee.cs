using Alms.SharedKernel;

namespace Alms.Employees.Domain.Entities;

public sealed class Employee : Entity
{
    // Required by EF Core.
    private Employee() { }

    public string EmployeeCode { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string Grade { get; private set; } = null!;
    public Guid? ManagerId { get; private set; }

    public static Employee Create(string employeeCode, string firstName, string lastName, string email, string grade, Guid? managerId)
    {
        var entity = new Employee();
        entity.Update(employeeCode, firstName, lastName, email, grade, managerId);
        return entity;
    }

    public void Update(string employeeCode, string firstName, string lastName, string email, string grade, Guid? managerId)
    {
        if (string.IsNullOrWhiteSpace(employeeCode)) throw new DomainException("EmployeeCode is required.");
        if (string.IsNullOrWhiteSpace(firstName)) throw new DomainException("FirstName is required.");
        if (string.IsNullOrWhiteSpace(lastName)) throw new DomainException("LastName is required.");
        if (string.IsNullOrWhiteSpace(email)) throw new DomainException("Email is required.");
        if (string.IsNullOrWhiteSpace(grade)) throw new DomainException("Grade is required.");
        if (managerId == Id) throw new DomainException("An employee cannot be their own manager.");

        if (employeeCode.Trim().Length > 20 || firstName.Trim().Length > 100 || lastName.Trim().Length > 100 || email.Trim().Length > 256 || grade.Trim().Length > 10)
            throw new DomainException("One or more fields exceed the maximum length.");

        EmployeeCode = employeeCode.Trim();
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email.Trim();
        Grade = grade.Trim();
        ManagerId = managerId;
    }
}
