using System.Text.Json.Serialization;
using DMFitness.Application;
using DMFitness.Infrastructure;
using DMFitness.Web.Common.Configuration;
using DMFitness.Web.Common.Errors;
using DMFitness.Web.Features.Health;
using Microsoft.OpenTelemetry;

var builder = WebApplication.CreateBuilder(args);

// ADR-008: the vault is bootstrapped before any service registration reads configuration.
builder.Configuration.AddKeyVaultIfConfigured(
	builder.Configuration,
	builder.Environment);

var appInsightsConnectionString = new[]
	{
		builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"],
		builder.Configuration["AzureMonitor:ConnectionString"]
	}
	.FirstOrDefault(value =>
		!string.IsNullOrWhiteSpace(value));

if (appInsightsConnectionString is not null)
{
	var enableLiveMetrics = builder.Configuration.GetValue(
		"AzureMonitor:EnableLiveMetrics",
		true);

	builder.UseMicrosoftOpenTelemetry(options =>
	{
		options.Exporters = ExportTarget.AzureMonitor;
		options.AzureMonitor.ConnectionString = appInsightsConnectionString;
		options.AzureMonitor.EnableLiveMetrics = enableLiveMetrics;
	});
}

var allowedOrigins = builder.Configuration
	.GetSection("Cors:AllowedOrigins")
	.Get<string[]>() ?? [];

var openApiEnabled = builder.Configuration.GetValue<bool>("OpenApi:Enabled");

builder.Services
	.AddApplication()
	.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(options =>
	options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddCors(options =>
	options.AddDefaultPolicy(policy =>
		policy
			.WithOrigins(allowedOrigins)
			.WithMethods(HttpMethods.Get)
			.AllowAnyHeader()));

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors();

if (openApiEnabled)
{
	app.MapOpenApi();
}

app.MapHealthEndpoints();

app.Run();
