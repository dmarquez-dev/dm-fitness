using System.Text.Json.Serialization;
using DMFitness.Application;
using DMFitness.Infrastructure;
using DMFitness.Web.Common.Authentication;
using DMFitness.Web.Common.Configuration;
using DMFitness.Web.Common.Errors;
using DMFitness.Web.Common.Security;
using DMFitness.Web.Features.Auth;
using DMFitness.Web.Features.Exercises;
using DMFitness.Web.Features.Health;
using DMFitness.Web.Features.Settings;
using DMFitness.Web.Features.Version;
using Microsoft.Net.Http.Headers;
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

var clientOrigins = ClientOrigins.Read(builder.Configuration);

var openApiEnabled = builder.Configuration.GetValue<bool>("OpenApi:Enabled");

builder.Services
	.AddApplication()
	.AddInfrastructure(builder.Configuration);

builder.Services.AddDataProtectionKeyEncryption(
	builder.Configuration,
	builder.Environment);

builder.Services.AddSingleton(clientOrigins);

builder.Services.AddDmAuthAuthentication(
	builder.Configuration,
	builder.Environment,
	clientOrigins);

builder.Services.ConfigureHttpJsonOptions(options =>
	options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddCors(options =>
	options.AddDefaultPolicy(policy =>
		policy
			.WithOrigins([.. clientOrigins.Values])
			.WithMethods(
				HttpMethods.Get,
				HttpMethods.Post,
				HttpMethods.Put,
				HttpMethods.Patch,
				HttpMethods.Delete)
			.WithHeaders(
				HeaderNames.ContentType,
				CsrfHeaderMiddleware.HeaderName)
			.AllowCredentials()));

builder.Services.AddOpenApi();

// Pins browsers to https for two years, subdomains included.
builder.Services.AddHsts(options =>
{
	options.MaxAge = TimeSpan.FromDays(730);
	options.IncludeSubDomains = true;
});

var app = builder.Build();

app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
	app.UseHsts();
}

app.UseCors();

// The anti-forgery check runs before authentication and authorization, so a request without the header is refused whatever its session.
app.UseMiddleware<CsrfHeaderMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

if (openApiEnabled)
{
	app
		.MapOpenApi()
		.AllowAnonymous();
}

app.MapHealthEndpoints();
app.MapAuthEndpoints();
app.MapExerciseEndpoints();
app.MapSettingsEndpoints();
app.MapVersionEndpoints();

app.Run();
