using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Settings.Commands.UpdateUserSettings;
using DMFitness.Domain.Entities.UserSettings;

namespace DMFitness.Tests.Unit.Application.Features.Settings.Commands.UpdateUserSettings;

public class UpdateUserSettingsCommandHandlerTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private const string AddCall = "Add";

	private const string SaveCall = "SaveChangesAsync";

	private readonly IUserSettingsRepository _repository;
	private readonly List<string> _calls;
	private readonly UpdateUserSettingsCommandHandler _handler;

	public UpdateUserSettingsCommandHandlerTests()
	{
		_repository = Substitute.For<IUserSettingsRepository>();
		_calls = [];

		_repository
			.When(repository =>
				repository.Add(Arg.Any<UserSettings>()))
			.Do(_ =>
				_calls.Add(AddCall));

		_repository
			.SaveChangesAsync(Arg.Any<CancellationToken>())
			.Returns(_ =>
			{
				_calls.Add(SaveCall);

				return Task.CompletedTask;
			});

		_handler = new UpdateUserSettingsCommandHandler(_repository);
	}

	[Fact]
	public async Task HandleAsync_WhenOwnerHasNoSettings_AddsThemThenSavesOnceAndReturnsTheUnit()
	{
		// Arrange
		var command = new UpdateUserSettingsCommand(
			Owner,
			"lb");

		_repository
			.GetOwnedAsync(
				Arg.Any<string>(),
				Arg.Any<CancellationToken>())
			.Returns((UserSettings?)null);

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeTrue();
		result.Value!.WeightUnit.Should().Be("lb");

		_repository
			.Received(1)
			.Add(Arg.Is<UserSettings>(settings =>
				settings.OwnerSubject == Owner
				&& settings.WeightUnit == "lb"));

		await _repository
			.Received(1)
			.SaveChangesAsync(Arg.Any<CancellationToken>());

		_calls.Should().Equal(
			AddCall,
			SaveCall);
	}

	[Fact]
	public async Task HandleAsync_WhenOwnerHasSettings_ChangesThemWithoutAddingSavesOnceAndReturnsTheUnit()
	{
		// Arrange
		var settings = UserSettings.Create(
			Owner,
			"kg");

		var command = new UpdateUserSettingsCommand(
			Owner,
			"lb");

		_repository
			.GetOwnedAsync(
				Owner,
				Arg.Any<CancellationToken>())
			.Returns(settings);

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeTrue();
		result.Value!.WeightUnit.Should().Be("lb");
		settings.WeightUnit.Should().Be("lb");

		_repository
			.DidNotReceive()
			.Add(Arg.Any<UserSettings>());

		await _repository
			.Received(1)
			.SaveChangesAsync(Arg.Any<CancellationToken>());
	}
}
