using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Health.DTOs;
using DMFitness.Application.Features.Health.Queries.GetHealth;

namespace DMFitness.Tests.Unit.Application.Features.Health.Queries.GetHealth;

public class GetHealthQueryHandlerTests
{
	private readonly IHealthCheckRunner _healthCheckRunner;
	private readonly GetHealthQueryHandler _handler;

	public GetHealthQueryHandlerTests()
	{
		_healthCheckRunner = Substitute.For<IHealthCheckRunner>();

		_handler = new GetHealthQueryHandler(_healthCheckRunner);
	}

	[Fact]
	public async Task HandleAsync_WithNoChecks_ReturnsHealthyWithEmptyChecks()
	{
		// Arrange
		SetUpChecks([]);

		// Act
		var result = await _handler.HandleAsync(
			new GetHealthQuery(HealthScope.Live),
			CancellationToken.None);

		// Assert
		result.Status.Should().Be(HealthState.Healthy);
		result.Checks.Should().BeEmpty();
	}

	[Fact]
	public async Task HandleAsync_WithHealthyAndDegradedChecks_ReturnsDegraded()
	{
		// Arrange
		SetUpChecks([HealthState.Healthy, HealthState.Degraded]);

		// Act
		var result = await _handler.HandleAsync(
			new GetHealthQuery(HealthScope.Live),
			CancellationToken.None);

		// Assert
		result.Status.Should().Be(HealthState.Degraded);
	}

	[Theory]
	[InlineData(HealthState.Degraded, HealthState.Unhealthy)]
	[InlineData(HealthState.Unhealthy, HealthState.Healthy)]
	public async Task HandleAsync_WithAnUnhealthyCheck_ReturnsUnhealthy(
		HealthState firstStatus,
		HealthState secondStatus)
	{
		// Arrange
		SetUpChecks([firstStatus, secondStatus]);

		// Act
		var result = await _handler.HandleAsync(
			new GetHealthQuery(HealthScope.Live),
			CancellationToken.None);

		// Assert
		result.Status.Should().Be(HealthState.Unhealthy);
	}

	[Theory]
	[InlineData(HealthScope.Live)]
	[InlineData(HealthScope.Ready)]
	public async Task HandleAsync_WithScope_PassesScopeAndTokenToRunnerAndReturnsChecksInOrder(HealthScope scope)
	{
		// Arrange
		using var cancellationTokenSource = new CancellationTokenSource();
		var cancellationToken = cancellationTokenSource.Token;

		IReadOnlyList<HealthCheckDto> checks =
		[
			new HealthCheckDto(
				"zeta",
				HealthState.Healthy),
			new HealthCheckDto(
				"alpha",
				HealthState.Degraded),
			new HealthCheckDto(
				"mu",
				HealthState.Healthy)
		];

		_healthCheckRunner
			.RunAsync(
				scope,
				cancellationToken)
			.Returns(checks);

		// Act
		var result = await _handler.HandleAsync(
			new GetHealthQuery(scope),
			cancellationToken);

		// Assert
		result.Checks.Should().Equal(checks);

		await _healthCheckRunner
			.Received(1)
			.RunAsync(
				scope,
				cancellationToken);
	}

	private void SetUpChecks(HealthState[] statuses)
	{
		IReadOnlyList<HealthCheckDto> checks = statuses
			.Select((status, index) =>
				new HealthCheckDto(
					$"check-{index}",
					status))
			.ToList();

		_healthCheckRunner
			.RunAsync(
				Arg.Any<HealthScope>(),
				Arg.Any<CancellationToken>())
			.Returns(checks);
	}
}
