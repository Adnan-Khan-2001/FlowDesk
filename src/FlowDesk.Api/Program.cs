using System.Text.Json.Serialization;
using FlowDesk.Api;
using FlowDesk.Api.Errors;
using FlowDesk.Api.Security;
using FlowDesk.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.AddApiSecurity();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentActor>();
builder.Services
    .AddControllers(options => options.Filters.Add<AntiforgeryFilter>())
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ValidationResponse.Create)
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        // Parser messages would expose internal type names.
        options.AllowInputFormatterExceptionMessages = false;
    });
builder.Services.AddOpenApi();

var app = builder.Build();

if (MaintenanceCommands.IsCommand(args))
{
    return await MaintenanceCommands.RunAsync(app.Services, args[0]);
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.RequiresHttps())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

// Unknown API paths are a 404. Any other path belongs to the web app's own router.
app.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound)).AllowAnonymous();
app.MapFallbackToFile("index.html").AllowAnonymous();

await app.RunAsync();
return 0;
