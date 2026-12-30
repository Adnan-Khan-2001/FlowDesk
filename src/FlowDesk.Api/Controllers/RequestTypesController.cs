using System.ComponentModel.DataAnnotations;
using FlowDesk.Api.Security;
using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Application.Templates;
using FlowDesk.Domain.Templates;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowDesk.Api.Controllers;

public record PublishVersionBody(int DueHours, FormSchema FormSchema, IReadOnlyList<StepDefinition> Steps)
{
    internal TemplateDefinition ToDefinition() => new(FormSchema, DueHours, Steps);
}

public sealed record CreateRequestTypeBody(string Name, int DueHours, FormSchema FormSchema, IReadOnlyList<StepDefinition> Steps)
    : PublishVersionBody(DueHours, FormSchema, Steps);

public sealed record SetActiveBody([Required] bool? Active);

[ApiController]
[Route("api/request-types")]
public sealed class RequestTypesController(RequestTypeService types, IRequestTypeQueries queries, CurrentActor current) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<RequestTypeDto>> List([FromQuery] PageQuery page, CancellationToken cancellationToken)
    {
        var actor = await current.GetAsync(cancellationToken);
        return await queries.ListAsync(includeInactive: actor.IsAdmin, page.ToPage(), cancellationToken);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType<RequestTypeDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateRequestTypeBody body, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await types.CreateAsync(body.Name, body.ToDefinition(), cancellationToken));

    [HttpPost("{id:guid}/versions")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType<RequestTypeDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Publish(Guid id, PublishVersionBody body, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await types.PublishAsync(id, body.ToDefinition(), cancellationToken));

    [HttpPatch("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public Task<RequestTypeDto> SetActive(Guid id, SetActiveBody body, CancellationToken cancellationToken) =>
        types.SetActiveAsync(id, body.Active!.Value, cancellationToken);
}
