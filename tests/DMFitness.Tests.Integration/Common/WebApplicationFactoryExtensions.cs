using DMFitness.Application.Common.Interfaces;
using DMFitness.Web.Common.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Derives per-test hosts from the shared factory.
/// </summary>
public static class WebApplicationFactoryExtensions
{
	/// <summary>
	///		Derives a host that runs in <paramref name="environmentName"/> and resolves <paramref name="runner"/> as its health-check runner.
	/// </summary>
	/// <param name="factory">
	///		The factory to derive from.
	/// </param>
	/// <param name="runner">
	///		The runner that replaces the registered one.
	/// </param>
	/// <param name="environmentName">
	///		The environment the host runs in.
	/// </param>
	/// <returns>
	///		The derived factory, which the caller disposes.
	/// </returns>
	public static WebApplicationFactory<Program> WithHealthCheckRunner(
		this WebApplicationFactory<Program> factory,
		IHealthCheckRunner runner,
		string environmentName) =>
			factory.WithWebHostBuilder(builder =>
			{
				builder.UseEnvironment(environmentName);

				builder.ConfigureTestServices(services =>
				{
					services.RemoveAll<IHealthCheckRunner>();
					services.AddSingleton(runner);
				});
			});

	/// <summary>
	///		Derives a host whose calls to DM Auth are answered by <paramref name="stub"/>, so the test can shape and inspect them.
	/// </summary>
	/// <param name="factory">
	///		The factory to derive from.
	/// </param>
	/// <param name="stub">
	///		The stub that replaces the factory's default one.
	/// </param>
	/// <returns>
	///		The derived factory, which the caller disposes.
	/// </returns>
	public static WebApplicationFactory<Program> WithDmAuthStub(
		this WebApplicationFactory<Program> factory,
		DmAuthStub stub) =>
			factory.WithWebHostBuilder(builder =>
				builder.ConfigureTestServices(services =>
					services
						.AddHttpClient(DmAuthTokenClient.HttpClientName)
						.ConfigurePrimaryHttpMessageHandler(() =>
							stub)));

	/// <summary>
	///		Derives a host whose clock is <paramref name="timeProvider"/>.
	///		Start a fake clock at the real current time: the cookies and the ID token of a sign-in are also checked against the real clock.
	/// </summary>
	/// <param name="factory">
	///		The factory to derive from.
	/// </param>
	/// <param name="timeProvider">
	///		The clock that replaces the registered one.
	/// </param>
	/// <returns>
	///		The derived factory, which the caller disposes.
	/// </returns>
	public static WebApplicationFactory<Program> WithTimeProvider(
		this WebApplicationFactory<Program> factory,
		TimeProvider timeProvider) =>
			factory.WithWebHostBuilder(builder =>
				builder.ConfigureTestServices(services =>
				{
					services.RemoveAll<TimeProvider>();
					services.AddSingleton(timeProvider);
				}));

	/// <summary>
	///		Derives a host that also writes every log entry, from every category and at every level from Trace up, to <paramref name="recorder"/>.
	/// </summary>
	/// <param name="factory">
	///		The factory to derive from.
	/// </param>
	/// <param name="recorder">
	///		The recorder the entries are written to.
	/// </param>
	/// <returns>
	///		The derived factory, which the caller disposes.
	/// </returns>
	public static WebApplicationFactory<Program> WithLogRecorder(
		this WebApplicationFactory<Program> factory,
		LogRecorder recorder) =>
			factory.WithWebHostBuilder(builder =>
				builder.ConfigureLogging(logging =>
					logging
						.AddProvider(recorder)
						.AddFilter<LogRecorder>(
							null,
							LogLevel.Trace)));

	/// <summary>
	///		Derives a host that runs in <paramref name="environmentName"/>.
	/// </summary>
	/// <param name="factory">
	///		The factory to derive from.
	/// </param>
	/// <param name="environmentName">
	///		The environment the host runs in.
	/// </param>
	/// <returns>
	///		The derived factory, which the caller disposes.
	/// </returns>
	public static WebApplicationFactory<Program> InEnvironment(
		this WebApplicationFactory<Program> factory,
		string environmentName) =>
			factory.WithWebHostBuilder(builder =>
				builder.UseEnvironment(environmentName));

	/// <summary>
	///		Creates a client that neither keeps cookies nor follows redirects, so a test sends exactly the cookies it chooses.
	/// </summary>
	/// <param name="factory">
	///		The host to call.
	/// </param>
	/// <returns>
	///		The client, which the caller disposes.
	/// </returns>
	public static HttpClient CreateCookielessClient(this WebApplicationFactory<Program> factory) =>
		factory.CreateClient(
			new WebApplicationFactoryClientOptions
			{
				AllowAutoRedirect = false,
				HandleCookies = false
			});

	/// <summary>
	///		Creates a client that behaves like a browser for the sign-in flow: it keeps cookies and does not follow redirects.
	/// </summary>
	/// <param name="factory">
	///		The host to call.
	/// </param>
	/// <param name="baseAddress">
	///		The base address, whose scheme decides whether requests are HTTPS.
	/// </param>
	/// <returns>
	///		The client, which the caller disposes.
	/// </returns>
	public static HttpClient CreateBrowser(
		this WebApplicationFactory<Program> factory,
		string baseAddress = "http://localhost") =>
			factory.CreateClient(
				new WebApplicationFactoryClientOptions
				{
					AllowAutoRedirect = false,
					BaseAddress = new Uri(baseAddress),
					HandleCookies = true
				});
}
