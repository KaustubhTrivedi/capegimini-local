using Alms.Attendance.Application.AttendanceEntries;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Attendance.Api.Controllers;

[ApiController]
[Route("api/attendance")]
public sealed class AttendanceEntriesController(AttendanceEntryService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<AttendanceEntryDto>> List(CancellationToken ct) => service.ListAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<AttendanceEntryDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<AttendanceEntryDto>> Create(CreateAttendanceEntryRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }
}
