using DMFitness.Application.Common.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
}
