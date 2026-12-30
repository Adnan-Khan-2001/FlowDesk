using System.ComponentModel.DataAnnotations;
using FlowDesk.Application.Common;

namespace FlowDesk.Api.Controllers;

public class PageQuery
{
    [Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    internal PageRequest ToPage() => new(Page, PageSize);
}
