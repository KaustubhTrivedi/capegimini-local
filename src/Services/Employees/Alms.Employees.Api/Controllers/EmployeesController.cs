using Alms.Auth;
using Alms.Employees.Application.DTOs;
using Alms.Employees.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Employees.Api.Controllers;

[ApiController]
[Route("api/employees")]
public sealed class EmployeesController(IEmployeeService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<EmployeeDto>> List(CancellationToken ct) => service.ListAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<EmployeeDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    /// <summary>The caller's own employee record, from the employeeId claim. 404 when the login has none.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<EmployeeDto>> Me(CancellationToken ct)
    {
        if (User.GetEmployeeId() is not { } employeeId)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found",
                detail: "Your login is not linked to an employee.");
        return await service.GetAsync(employeeId, ct);
    }

    /// <summary>
    /// Direct reports (employees whose ManagerId is <paramref name="id"/>). Any signed-in user may ask for
    /// their own id; Admin and System may ask for any id.
    /// </summary>
    [HttpGet("{id:guid}/reports")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> Reports(Guid id, CancellationToken ct)
    {
        if (User.GetEmployeeId() != id && !User.IsAdminOrSystem())
            return Forbid();
        return Ok(await service.ListReportsAsync(id, ct));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create(CreateEmployeeRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:guid}")]
    public Task<EmployeeDto> Update(Guid id, UpdateEmployeeRequest request, CancellationToken ct)
        => service.UpdateAsync(id, request, ct);

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
