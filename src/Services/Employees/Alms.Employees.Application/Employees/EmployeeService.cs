using Alms.SharedKernel;
using Alms.Employees.Domain;

namespace Alms.Employees.Application.Employees;

public sealed class EmployeeService(IRepository<Employee> repository)
{
    public async Task<IReadOnlyList<EmployeeDto>> ListAsync(CancellationToken ct)
    {
        var items = await repository.ListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<EmployeeDto> GetAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);
        return ToDto(entity);
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken ct)
    {
        var entity = Employee.Create(request.EmployeeCode, request.FirstName, request.LastName, request.Email, request.Grade, request.ManagerId);
        await repository.AddAsync(entity, ct);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static EmployeeDto ToDto(Employee entity) => new(entity.Id, entity.EmployeeCode, entity.FirstName, entity.LastName, entity.Email, entity.Grade, entity.ManagerId);
}
