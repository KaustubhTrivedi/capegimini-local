using Alms.Auth;
using Alms.Identity.Application.DTOs;
using Alms.Identity.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Identity.Api.Controllers;

[Authorize(Roles = Roles.Admin)]
[ApiController]
[Route("api/auth/users")]
public sealed class UserAccountsController(IUserAccountService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<UserAccountDto>> List(CancellationToken ct) => service.ListAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<UserAccountDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<UserAccountDto>> Create(CreateUserAccountRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public Task<UserAccountDto> Update(Guid id, UpdateUserAccountRequest request, CancellationToken ct)
        => service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
