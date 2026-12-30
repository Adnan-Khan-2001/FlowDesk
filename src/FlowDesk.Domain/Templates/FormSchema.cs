using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using FlowDesk.Domain.Common;

namespace FlowDesk.Domain.Templates;

[JsonConverter(typeof(JsonStringEnumConverter<FieldType>))]
public enum FieldType
{
    [JsonStringEnumMemberName("text")] Text,
    [JsonStringEnumMemberName("textarea")] TextArea,
    [JsonStringEnumMemberName("number")] Number,
    [JsonStringEnumMemberName("date")] Date,
    [JsonStringEnumMemberName("select")] Select,
    [JsonStringEnumMemberName("checkbox")] Checkbox,
}

public sealed record FormField(
    string Key,
    string Label,
    FieldType Type,
    bool Required = false,
    int? MaxLength = null,
    decimal? Min = null,
    decimal? Max = null,
    IReadOnlyList<string>? Options = null);

/// <summary>The questions a request type asks, and the rules for answering them.</summary>
public sealed partial record FormSchema(IReadOnlyList<FormField> Fields)
{
    public const int MaxFields = 50;
    public const int MaxTextLength = 4000;
    private const int DefaultTextLength = 2000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static FormSchema Parse(string json) => JsonSerializer.Deserialize<FormSchema>(json, Json)!;

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Checks the form definition itself.</summary>
    public void CheckDefinition(ValidationErrors errors)
    {
        if (Fields.Count is 0 or > MaxFields)
        {
            errors.Add("formSchema.fields", $"Add between 1 and {MaxFields} fields.");
        }

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < Fields.Count; i++)
        {
            var field = Fields[i];
            var path = $"formSchema.fields[{i}]";

            if (field.Key is null || !KeyPattern().IsMatch(field.Key))
            {
                errors.Add($"{path}.key", "Use a letter followed by up to 49 letters, digits or underscores.");
            }
            else if (!keys.Add(field.Key))
            {
                errors.Add($"{path}.key", "Each key must be unique.");
            }

            if (string.IsNullOrWhiteSpace(field.Label) || field.Label.Length > 100)
            {
                errors.Add($"{path}.label", "Enter a label of up to 100 characters.");
            }

            CheckLimits(field, path, errors);
        }
    }

    /// <summary>Checks answers. A draft may leave out required answers but may not contain wrong ones.</summary>
    public void CheckAnswers(IReadOnlyDictionary<string, JsonElement> answers, bool isDraft, ValidationErrors errors)
    {
        foreach (var key in answers.Keys.Where(key => Fields.All(f => f.Key != key)))
        {
            errors.Add($"payload.{key}", "This field is not part of the form.");
        }

        foreach (var field in Fields)
        {
            var path = $"payload.{field.Key}";
            if (!answers.TryGetValue(field.Key, out var answer) || IsBlank(answer))
            {
                if (field.Required && !isDraft)
                {
                    errors.Add(path, $"{field.Label} is required.");
                }
            }
            else if (FindProblem(field, answer, isDraft) is { } problem)
            {
                errors.Add(path, problem);
            }
        }
    }

    private static void CheckLimits(FormField field, string path, ValidationErrors errors)
    {
        var isText = field.Type is FieldType.Text or FieldType.TextArea;
        if (field.MaxLength is { } length && (!isText || length is < 1 or > MaxTextLength))
        {
            errors.Add($"{path}.maxLength", $"Use 1 to {MaxTextLength}, on text fields only.");
        }

        if ((field.Min is not null || field.Max is not null) && field.Type != FieldType.Number)
        {
            errors.Add($"{path}.min", "Only number fields can have a minimum or maximum.");
        }
        else if (field.Min > field.Max)
        {
            errors.Add($"{path}.min", "The minimum cannot be greater than the maximum.");
        }

        var options = field.Options ?? [];
        if (field.Type == FieldType.Select)
        {
            if (options.Count == 0 || options.Any(string.IsNullOrWhiteSpace) || options.Distinct().Count() != options.Count)
            {
                errors.Add($"{path}.options", "Add at least one option. Options must be unique and not blank.");
            }
        }
        else if (options.Count > 0)
        {
            errors.Add($"{path}.options", "Only select fields can have options.");
        }
    }

    private static bool IsBlank(JsonElement answer) =>
        answer.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
        || (answer.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(answer.GetString()));

    private static string? FindProblem(FormField field, JsonElement answer, bool isDraft)
    {
        switch (field.Type)
        {
            case FieldType.Text or FieldType.TextArea:
                var maxLength = field.MaxLength ?? DefaultTextLength;
                return answer.ValueKind != JsonValueKind.String ? $"{field.Label} must be text."
                    : answer.GetString()!.Length > maxLength ? $"{field.Label} must be {maxLength} characters or fewer."
                    : null;

            case FieldType.Number:
                return answer.ValueKind != JsonValueKind.Number || !answer.TryGetDecimal(out var number)
                        ? $"{field.Label} must be a number."
                    : number < field.Min ? Invariant($"{field.Label} must be at least {field.Min}.")
                    : number > field.Max ? Invariant($"{field.Label} must be at most {field.Max}.")
                    : null;

            case FieldType.Date:
                return answer.ValueKind == JsonValueKind.String
                    && DateOnly.TryParseExact(answer.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                        ? null
                        : $"{field.Label} must be a date in the form YYYY-MM-DD.";

            case FieldType.Select:
                return answer.ValueKind == JsonValueKind.String && field.Options!.Contains(answer.GetString())
                    ? null
                    : $"{field.Label} must be one of the listed options.";

            case FieldType.Checkbox:
                return answer.ValueKind is not (JsonValueKind.True or JsonValueKind.False) ? $"{field.Label} must be true or false."
                    : field.Required && !isDraft && answer.ValueKind == JsonValueKind.False ? $"{field.Label} must be ticked."
                    : null;

            default:
                throw new InvalidOperationException($"Unknown field type '{field.Type}'.");
        }
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]{0,49}$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();
}
