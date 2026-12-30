using System.ComponentModel.DataAnnotations;
using FlowDesk.Api.Security;
using FlowDesk.Application.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace FlowDesk.Api.Controllers;

public sealed class DashboardQuery : IValidatableObject
{
    public DateOnly? CreatedFrom { get; init; }

    public DateOnly? CreatedTo { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        CreatedDates.Validate(CreatedFrom, CreatedTo);
}

[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController(IDashboardQueries dashboard, CurrentActor current) : ControllerBase
{
    [HttpGet]
    public async Task<DashboardDto> Get([FromQuery] DashboardQuery query, CancellationToken cancellationToken) =>
        await dashboard.GetAsync(query.CreatedFrom, query.CreatedTo, await current.GetAsync(cancellationToken), cancellationToken);
}
