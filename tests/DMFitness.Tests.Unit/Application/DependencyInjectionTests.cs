using DMFitness.Application;
using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Common.Results;
using DMFitness.Application.Features.Health.DTOs;
using DMFitness.Application.Features.Health.Queries.GetHealth;
using Microsoft.Extensions.DependencyInjection;

namespace DMFitness.Tests.Unit.Application;

public class DependencyInjectionTests
{
	private readonly IHealthCheckRunner _healthCheckRunner;
	private readonly ServiceCollection _services;

	public DependencyInjectionTests()
	{
		_healthCheckRunner = Substitute.For<IHealthCheckRunner>();
		_services = new ServiceCollection();
	}

	[Fact]
	public async Task AddApplication_WithSubstituteRunner_DispatchesGetHealthQueryToItsHandler()
	{
		// Arrange
		IReadOnlyList<HealthCheckDto> checks =
		[
			new HealthCheckDto(
				"self",
				HealthState.Degraded)
		];

		_healthCheckRunner
			.RunAsync(
				HealthScope.Live,
				Arg.Any<CancellationToken>())
			.Returns(checks);

		_services.AddLogging();
		_services.AddApplication();
		_services.AddSingleton(_healthCheckRunner);

		using var provider = _services.BuildServiceProvider(validateScopes: true);
		using var scope = provider.CreateScope();
		var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();

		// Act
		var result = await dispatcher.QueryAsync(
			new GetHealthQuery(HealthScope.Live),
			CancellationToken.None);

		// Assert
		result.Should().Be(
			new HealthDto(
				HealthState.Degraded,
				checks));
	}

	[Fact]
	public async Task AddApplication_WithFailingValidator_ReturnsValidationFailureWithoutInvokingHandler()
	{
		// Arrange
		var log = new HandlerInvocationLog();

		_services.AddLogging();
		_services.AddApplication(typeof(DependencyInjectionTests).Assembly);
		_services.AddSingleton(log);

		using var provider = _services.BuildServiceProvider(validateScopes: true);
		using var scope = provider.CreateScope();
		var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();

		// Act
		var result = await dispatcher.SendAsync(
			new RejectedTestCommand("anything"),
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeFalse();
		result.Errors.Should().Contain(error => error.Type == ErrorType.Validation);
		log.Entries.Should().BeEmpty();
	}

	[Fact]
	public void AddApplication_WithNullServices_ThrowsArgumentNullException()
	{
		// Arrange
		IServiceCollection services = null!;

		// Act
		var act = () =>
			services.AddApplication();

		// Assert
		act.Should().Throw<ArgumentNullException>();
	}
}
