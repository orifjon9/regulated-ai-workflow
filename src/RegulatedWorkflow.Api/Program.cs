using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using RegulatedWorkflow.Api;
using RegulatedWorkflow.Core;

var builder = WebApplication.CreateBuilder(args);

// Core registers every store as a singleton. The adapter must not register or replace them.
builder.Services.AddRegulatedWorkflowCore();
builder.Services.AddValidation();
builder.Services.AddProblemDetails(options =>
    // The per-request traceId would make two "not found" bodies differ (invariant 11). Correlation is by
    // run id in the logs and audit, not by anything in an error body.
    options.CustomizeProblemDetails = context => context.ProblemDetails.Extensions.Remove("traceId"));

// Bad bodies (malformed JSON, unexpected members) are answered with a plain 400 in every environment.
// The Development default throws instead, which the exception handler below would report as a 500.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    // Enums travel as snake_case strings; a number can never select a different member.
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false));
    // An unexpected body member (for example tenantId) is an error, not something to ignore.
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});

var app = builder.Build();

// Generic ProblemDetails for anything unhandled: no exception message, no stack trace.
app.UseExceptionHandler();
app.UseStatusCodePages();
app.RequireIdentity();

app.MapWorkflowEndpoints();

app.Run();

// Lets WebApplicationFactory<Program> see the entry point from the test project.
public partial class Program;
