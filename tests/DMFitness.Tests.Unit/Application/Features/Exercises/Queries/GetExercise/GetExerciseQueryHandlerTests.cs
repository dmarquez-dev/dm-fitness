using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Application.Features.Exercises.Queries.GetExercise;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Queries.GetExercise;

public class GetExerciseQueryHandlerTests
{
	private readonly IExerciseReadRepository _repository;
	private readonly GetExerciseQueryHandler _handler;

	public GetExerciseQueryHandlerTests()
	{
		_repository = Substitute.For<IExerciseReadRepository>();

		_handler = new GetExerciseQueryHandler(_repository);
	}

	[Fact]
	public async Task HandleAsync_WithUnknownId_ReturnsNull()
	{
		// Arrange
		var id = new Guid("0b6f2b8e-4d6a-4c55-9a4f-2f1e3d5c7a91");

		_repository
			.GetByIdAsync(
				Arg.Any<Guid>(),
				Arg.Any<CancellationToken>())
			.Returns((ExerciseDto?)null);

		// Act
		var result = await _handler.HandleAsync(
			new GetExerciseQuery(id),
			CancellationToken.None);

		// Assert
		result.Should().BeNull();

		await _repository
			.Received(1)
			.GetByIdAsync(
				id,
				Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task HandleAsync_WithKnownId_ReturnsRepositoryDtoUnchanged()
	{
		// Arrange
		var id = new Guid("5d3c1a2b-7e8f-4a9b-8c7d-6e5f4a3b2c1d");

		var dto = new ExerciseDto(
			id,
			"Dumbbell Bicep Curl",
			"pull",
			"beginner",
			"isolation",
			"dumbbell",
			["biceps"],
			["forearms"],
			["Stand up straight.", "Curl the weights."],
			"strength");

		_repository
			.GetByIdAsync(
				id,
				Arg.Any<CancellationToken>())
			.Returns(dto);

		// Act
		var result = await _handler.HandleAsync(
			new GetExerciseQuery(id),
			CancellationToken.None);

		// Assert
		result.Should().BeSameAs(dto);
	}
}
