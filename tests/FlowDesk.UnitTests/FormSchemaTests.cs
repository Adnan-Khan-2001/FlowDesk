using FlowDesk.Domain.Approvals;
using FlowDesk.Domain.Common;
using FlowDesk.Domain.Templates;

namespace FlowDesk.UnitTests;

public class FormSchemaTests
{
    private static readonly FormSchema Form = new(
    [
        new("text", "Text", FieldType.Text, Required: true, MaxLength: 5),
        new("number", "Number", FieldType.Number, Min: 1, Max: 10),
        new("date", "Date", FieldType.Date),
        new("select", "Select", FieldType.Select, Options: ["A", "B"]),
        new("checkbox", "Checkbox", FieldType.Checkbox, Required: true),
    ]);

    public static TheoryData<object, string[]> Submissions() => new()
    {
        { new { text = "abc", number = 10, date = "2027-02-28", select = "A", checkbox = true }, [] },
        { new { text = "abc", checkbox = true }, [] },
        { new { }, ["payload.checkbox", "payload.text"] },
        { new { text = "  ", checkbox = false }, ["payload.checkbox", "payload.text"] },
        { new { text = "abcdef", number = 11, date = "2027-02-30", select = "C", checkbox = true },
            ["payload.date", "payload.number", "payload.select", "payload.text"] },
        { new { text = 5, number = "5", date = "28/02/2027", select = 1, checkbox = "yes" },
            ["payload.checkbox", "payload.date", "payload.number", "payload.select", "payload.text"] },
        { new { text = "abc", checkbox = true, extra = 1 }, ["payload.extra"] },
    };

    [Theory]
    [MemberData(nameof(Submissions))]
    public void Submission_reports_every_wrong_field(object answers, string[] expected)
    {
        var errors = new ValidationErrors();
        Form.CheckAnswers(Build.Answers(answers), isDraft: false, errors);
        Assert.Equal(expected, errors.Fields.Order());
    }

    [Fact]
    public void Draft_may_be_incomplete_but_not_wrong()
    {
        var incomplete = new ValidationErrors();
        Form.CheckAnswers(Build.Answers(new { }), isDraft: true, incomplete);
        Assert.False(incomplete.Any);

        var wrong = new ValidationErrors();
        Form.CheckAnswers(Build.Answers(new { number = 11 }), isDraft: true, wrong);
        Assert.Equal(["payload.number"], wrong.Fields);
    }

    [Fact]
    public void Template_reports_every_mistake()
    {
        var definition = new TemplateDefinition(
            new FormSchema(
            [
                new("1bad", "Bad key", FieldType.Text),
                new("same", "First", FieldType.Text),
                new("SAME", "Duplicate key", FieldType.Text),
                new("noLabel", " ", FieldType.Text),
                new("noOptions", "No options", FieldType.Select),
                new("limits", "Limits", FieldType.Number, Min: 5, Max: 1),
                new("length", "Length", FieldType.Date, MaxLength: 5),
            ]),
            DueHours: 0,
            [new StepDefinition(1, ApproverRole.Manager), new StepDefinition(1, ApproverRole.Finance)]);

        var refusal = Assert.Throws<InvalidInputException>(() => RequestType.Create(" ", definition, Build.Start));

        Assert.Equal(
            [
                "dueHours", "formSchema.fields[0].key", "formSchema.fields[2].key", "formSchema.fields[3].label",
                "formSchema.fields[4].options", "formSchema.fields[5].min", "formSchema.fields[6].maxLength", "name", "steps",
            ],
            refusal.Errors.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Template_needs_at_least_one_field_and_one_step()
    {
        var refusal = Assert.Throws<InvalidInputException>(() =>
            RequestType.Create("Empty", new TemplateDefinition(new FormSchema([]), 1, []), Build.Start));

        Assert.Equal(["formSchema.fields", "steps"], refusal.Errors.Keys.Order());
    }

    [Fact]
    public void Form_survives_being_stored()
    {
        Assert.Equivalent(Form, FormSchema.Parse(Form.ToJson()), strict: true);
    }
}
