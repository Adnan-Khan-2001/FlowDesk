using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowDesk.Api.Controllers;

[ApiController]
[Route("api/agents")]
[Authorize(Roles = AppRoles.Admin)]
public sealed class AgentsController(IUserDirectory users) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<AgentDto>> List([FromQuery] PageQuery page, CancellationToken cancellationToken) =>
        users.ListAgentsAsync(page.ToPage(), cancellationToken);
}
