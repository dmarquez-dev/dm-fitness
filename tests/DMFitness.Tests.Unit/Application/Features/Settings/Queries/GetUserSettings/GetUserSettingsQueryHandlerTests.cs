using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Settings.Queries.GetUserSettings;
using DMFitness.Domain.Entities.UserSettings;

namespace DMFitness.Tests.Unit.Application.Features.Settings.Queries.GetUserSettings;

public class GetUserSettingsQueryHandlerTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private readonly IUserSettingsRepository _repository;
	private readonly GetUserSettingsQueryHandler _handler;

	public GetUserSettingsQueryHandlerTests()
	{
		_repository = Substitute.For<IUserSettingsRepository>();

		_handler = new GetUserSettingsQueryHandler(_repository);
	}

	[Fact]
	public async Task HandleAsync_WhenOwnerHasNoSettings_ReturnsKilograms()
	{
		// Arrange
		_repository
			.FindWeightUnitAsync(
				Arg.Any<string>(),
				Arg.Any<CancellationToken>())
			.Returns((string?)null);

		// Act
		var result = await _handler.HandleAsync(
			new GetUserSettingsQuery(Owner),
			CancellationToken.None);

		// Assert
		result.WeightUnit.Should().Be("kg");
	}

	[Fact]
	public async Task HandleAsync_WhenOwnerHasNoSettings_WritesNothing()
	{
		// Arrange
		_repository
			.FindWeightUnitAsync(
				Arg.Any<string>(),
				Arg.Any<CancellationToken>())
			.Returns((string?)null);

		// Act
		await _handler.HandleAsync(
			new GetUserSettingsQuery(Owner),
			CancellationToken.None);

		// Assert
		_repository
			.DidNotReceive()
			.Add(Arg.Any<UserSettings>());

		await _repository
			.DidNotReceive()
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WhenOwnerSavedPounds_ReturnsPounds()
	{
		// Arrange
		_repository
			.FindWeightUnitAsync(
				Owner,
				Arg.Any<CancellationToken>())
			.Returns("lb");

		// Act
		var result = await _handler.HandleAsync(
			new GetUserSettingsQuery(Owner),
			CancellationToken.None);

		// Assert
		result.WeightUnit.Should().Be("lb");
	}
}
