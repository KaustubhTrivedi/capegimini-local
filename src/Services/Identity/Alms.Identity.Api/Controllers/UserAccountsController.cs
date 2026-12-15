using Alms.Identity.Application.UserAccounts;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Identity.Api.Controllers;

[ApiController]
[Route("api/auth/users")]
public sealed class UserAccountsController(UserAccountService service) : ControllerBase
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
}
