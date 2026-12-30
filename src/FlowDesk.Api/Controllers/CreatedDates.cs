using System.ComponentModel.DataAnnotations;

namespace FlowDesk.Api.Controllers;

/// <summary>Checks the createdFrom and createdTo filters, which the list and the dashboard share.</summary>
internal static class CreatedDates
{
    public static IEnumerable<ValidationResult> Validate(DateOnly? createdFrom, DateOnly? createdTo)
    {
        if (createdFrom > createdTo)
        {
            yield return new ValidationResult("The start date cannot be after the end date.", ["CreatedFrom"]);
        }

        if (createdTo == DateOnly.MaxValue)
        {
            yield return new ValidationResult("Enter an earlier end date.", ["CreatedTo"]);
        }
    }
}
