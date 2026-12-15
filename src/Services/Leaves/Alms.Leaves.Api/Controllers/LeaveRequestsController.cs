using Alms.Leaves.Application.DTOs;
using Alms.Leaves.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Leaves.Api.Controllers;

[ApiController]
[Route("api/leaves")]
public sealed class LeaveRequestsController(ILeaveRequestService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<LeaveRequestDto>> List(CancellationToken ct) => service.ListAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<LeaveRequestDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<LeaveRequestDto>> Create(CreateLeaveRequestRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }
}
