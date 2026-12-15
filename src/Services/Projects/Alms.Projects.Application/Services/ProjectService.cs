using Alms.SharedKernel;
using Alms.Projects.Application.DTOs;
using Alms.Projects.Application.Interfaces;
using Alms.Projects.Domain.Entities;

namespace Alms.Projects.Application.Services;

public sealed class ProjectService(IRepository<Project> repository) : IProjectService
{
    public async Task<IReadOnlyList<ProjectDto>> ListAsync(CancellationToken ct)
    {
        var items = await repository.ListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<ProjectDto> GetAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(Project), id);
        return ToDto(entity);
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectRequest request, CancellationToken ct)
    {
        var entity = Project.Create(request.Code, request.Name, request.StartDate);
        await repository.AddAsync(entity, ct);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static ProjectDto ToDto(Project entity) => new(entity.Id, entity.Code, entity.Name, entity.StartDate);

    public async Task<ProjectDto> UpdateAsync(Guid id, UpdateProjectRequest request, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Project), id);
        entity.Update(request.Code, request.Name, request.StartDate);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Project), id);
        repository.Remove(entity);
        await repository.SaveChangesAsync(ct);
    }
}
