using Alms.Projects.Application.Projects;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Projects.Api.Controllers;

[ApiController]
[Route("api/projects")]
public sealed class ProjectsController(ProjectService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ProjectDto>> List(CancellationToken ct) => service.ListAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<ProjectDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<ProjectDto>> Create(CreateProjectRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }
}
