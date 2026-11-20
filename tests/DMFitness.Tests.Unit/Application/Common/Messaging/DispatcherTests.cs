using DMFitness.Application.Common.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace DMFitness.Tests.Unit.Application.Common.Messaging;

public class DispatcherTests
{
	private readonly List<string> _log;
	private readonly IQueryHandler<TestQuery, string> _handler;
	private readonly ServiceCollection _services;

	public DispatcherTests()
	{
		_log = [];
		_handler = Substitute.For<IQueryHandler<TestQuery, string>>();
		_services = new ServiceCollection();
	}

	[Fact]
	public async Task QueryAsync_WithTwoBehaviors_RunsThemInRegistrationOrderAroundHandler()
	{
		// Arrange
		var query = new TestQuery("Bench");

		_handler
			.HandleAsync(
				query,
				Arg.Any<CancellationToken>())
			.Returns(callInfo =>
			{
				_log.Add("handler");

				return "handled";
			});

		_services.AddSingleton(_handler);

		_services.AddSingleton<IPipelineBehavior<TestQuery, string>>(
			new RecordingBehavior(
				"first",
				_log));

		_services.AddSingleton<IPipelineBehavior<TestQuery, string>>(
			new RecordingBehavior(
				"second",
				_log));

		using var provider = _services.BuildServiceProvider();
		var dispatcher = new Dispatcher(provider);

		// Act
		var result = await dispatcher.QueryAsync(
			query,
			CancellationToken.None);

		// Assert
		result.Should().Be("handled");
		_log.Should().Equal(
			"first:before",
			"second:before",
			"handler",
			"second:after",
			"first:after");
	}

	[Fact]
	public async Task QueryAsync_WithNoRegisteredHandler_ThrowsInvalidOperationExceptionNamingQueryType()
	{
		// Arrange
		using var provider = _services.BuildServiceProvider();
		var dispatcher = new Dispatcher(provider);

		// Act
		var act = () =>
			dispatcher.QueryAsync(
				new UnhandledTestQuery("Deadlift"),
				CancellationToken.None);

		// Assert
		(await act.Should().ThrowAsync<InvalidOperationException>())
			.Which.Message.Should().Contain(nameof(UnhandledTestQuery));
	}

	[Fact]
	public async Task QueryAsync_WithNullQuery_ThrowsArgumentNullException()
	{
		// Arrange
		using var provider = _services.BuildServiceProvider();
		var dispatcher = new Dispatcher(provider);

		// Act
		var act = () =>
			dispatcher.QueryAsync<string>(
				null!,
				CancellationToken.None);

		// Assert
		await act.Should().ThrowAsync<ArgumentNullException>();
	}
}
