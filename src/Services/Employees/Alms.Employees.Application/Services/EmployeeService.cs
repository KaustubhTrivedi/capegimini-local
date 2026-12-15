using Alms.Employees.Application.DTOs;
using Alms.Employees.Application.Interfaces;
using Alms.Employees.Domain.Entities;
using Alms.SharedKernel;

namespace Alms.Employees.Application.Services;

public sealed class EmployeeService(IRepository<Employee> repository) : IEmployeeService
{
    public async Task<IReadOnlyList<EmployeeDto>> ListAsync(CancellationToken ct)
    {
        var items = await repository.ListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<EmployeeDto>> ListReportsAsync(Guid managerId, CancellationToken ct)
    {
        var items = await repository.ListAsync(e => e.ManagerId == managerId, ct);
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
        await RequireManager(request.ManagerId, ct);
        var entity = Employee.Create(request.EmployeeCode, request.FirstName, request.LastName, request.Email, request.Grade, request.ManagerId);
        await repository.AddAsync(entity, ct);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Employee), id);
        await RequireManager(request.ManagerId, ct);
        entity.Update(request.EmployeeCode, request.FirstName, request.LastName, request.Email, request.Grade, request.ManagerId);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Employee), id);
        repository.Remove(entity);
        await repository.SaveChangesAsync(ct);
    }

    private async Task RequireManager(Guid? managerId, CancellationToken ct)
    {
        if (managerId is { } id && !await repository.ExistsAsync(id, ct))
            throw new DomainException("Choose an existing employee as manager.");
    }

    private static EmployeeDto ToDto(Employee entity) => new(entity.Id, entity.EmployeeCode, entity.FirstName, entity.LastName, entity.Email, entity.Grade, entity.ManagerId);
}
