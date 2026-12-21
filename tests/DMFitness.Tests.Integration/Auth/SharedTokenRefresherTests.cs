using AwesomeAssertions.Execution;
using DMFitness.Tests.Integration.Common;
using DMFitness.Web.Common.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMFitness.Tests.Integration.Auth;

public class SharedTokenRefresherTests(
	DMFitnessApiFactory factory)
		: IClassFixture<DMFitnessApiFactory>
{
	[Fact]
	public async Task RefreshAsync_WhileTheSameTokenIsBeingRefreshed_SharesOneGrant()
	{
		// Arrange
		var stub = new DmAuthStub();

		await using var host = factory.WithDmAuthStub(stub);

		var refresher = host.Services.GetRequiredService<SharedTokenRefresher>();

		stub.HoldRefreshes();

		var firstRefresh = refresher.RefreshAsync(
			stub.RefreshToken,
			TestContext.Current.CancellationToken);

		await Task.WhenAny(
			firstRefresh,
			stub.RefreshReceived);

		// Act: the second ask is made when the call returns, and the stub is still holding its response then.
		var secondRefresh = refresher.RefreshAsync(
			stub.RefreshToken,
			TestContext.Current.CancellationToken);

		var firstCompletedTooEarly = firstRefresh.IsCompleted;

		stub.ReleaseRefreshes();

		var first = await firstRefresh;
		var second = await secondRefresh;

		// Assert
		using var scope = new AssertionScope();

		firstCompletedTooEarly.Should().BeFalse();
		first.Should().NotBeNull();
		second.Should().BeSameAs(first);
		stub.RefreshRequests.Should().ContainSingle();
	}

	[Fact]
	public async Task RefreshAsync_AfterThirtySeconds_NoLongerHoldsTheResult()
	{
		// Arrange
		var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
		var stub = new DmAuthStub();

		await using var host = factory
			.WithDmAuthStub(stub)
			.WithTimeProvider(clock);

		var refresher = host.Services.GetRequiredService<SharedTokenRefresher>();

		await refresher.RefreshAsync(
			stub.RefreshToken,
			TestContext.Current.CancellationToken);

		// Act: only the clock moves.
		clock.Advance(TimeSpan.FromSeconds(29));

		var heldAfter29Seconds = refresher.HeldCount;

		clock.Advance(TimeSpan.FromSeconds(1));

		var heldAfter30Seconds = refresher.HeldCount;

		// Assert
		using var scope = new AssertionScope();

		heldAfter29Seconds.Should().Be(1);
		heldAfter30Seconds.Should().Be(0);
	}
}
