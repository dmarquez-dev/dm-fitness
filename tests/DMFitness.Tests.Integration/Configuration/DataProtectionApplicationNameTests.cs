using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DMFitness.Tests.Integration.Configuration;

public class DataProtectionApplicationNameTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task Start_WithDifferentContentRoots_UsesTheSameFixedApplicationName()
	{
		// Arrange
		await using var moved = factory.WithWebHostBuilder(builder =>
			builder.UseContentRoot(AppContext.BaseDirectory));

		// Act
		var applicationName = ApplicationName(factory.Services);
		var movedApplicationName = ApplicationName(moved.Services);

		// Assert
		ContentRoot(moved.Services).Should().NotBe(ContentRoot(factory.Services));
		applicationName.Should().Be("DMFitness");
		movedApplicationName.Should().Be("DMFitness");
	}

	private static string? ApplicationName(IServiceProvider services) =>
		services.GetRequiredService<IOptions<DataProtectionOptions>>().Value.ApplicationDiscriminator;

	private static string ContentRoot(IServiceProvider services) =>
		services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
}
