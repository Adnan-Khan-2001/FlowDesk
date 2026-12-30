namespace FlowDesk.Domain.Common;

/// <summary>A business rule refused the operation. <see cref="Code"/> is stable and safe to show to API clients.</summary>
public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>The operation does not fit the current state.</summary>
public sealed class ConflictException(string code, string message) : DomainException(code, message)
{
    public static ConflictException Stale() =>
        new("stale-request", "This item has changed since you opened it. Reload it and try again.");
}

/// <summary>The user may see the item but may not do this to it.</summary>
public sealed class ForbiddenException(string message) : DomainException("forbidden", message);

public sealed class InvalidInputException(IReadOnlyDictionary<string, string[]> errors)
    : DomainException("invalid-input", "One or more fields are invalid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

/// <summary>Collects every problem, so the user can fix them all at once.</summary>
public sealed class ValidationErrors
{
    private readonly Dictionary<string, List<string>> _errors = [];

    public bool Any => _errors.Count > 0;

    public IReadOnlyCollection<string> Fields => _errors.Keys;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            _errors[field] = messages = [];
        }

        messages.Add(message);
    }

    public void ThrowIfAny()
    {
        if (Any)
        {
            throw new InvalidInputException(_errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
        }
    }
}
