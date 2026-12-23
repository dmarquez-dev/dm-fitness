using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Application.Features.Exercises.Queries.ListExercises;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Queries.ListExercises;

public class ListExercisesQueryHandlerTests
{
	private const string Owner = "6f1c2d3e-4b5a-4c7d-8e9f-0a1b2c3d4e5f";

	private readonly IExerciseReadRepository _repository;
	private readonly ListExercisesQueryHandler _handler;
	private readonly ExercisePageDto _page;
	private ExerciseListCriteria? _received;

	public ListExercisesQueryHandlerTests()
	{
		_repository = Substitute.For<IExerciseReadRepository>();

		_page = new ExercisePageDto(
			[],
			1,
			20,
			0);

		_repository
			.ListAsync(
				Arg.Do<ExerciseListCriteria>(criteria =>
					_received = criteria),
				Arg.Any<CancellationToken>())
			.Returns(_page);

		_handler = new ListExercisesQueryHandler(_repository);
	}

	[Theory]
	[InlineData(ExerciseSource.All)]
	[InlineData(ExerciseSource.Catalog)]
	[InlineData(ExerciseSource.Mine)]
	public async Task HandleAsync_WithOwnerAndSource_PassesBothToRepositoryUnchanged(ExerciseSource source)
	{
		// Arrange
		// Surrounding spaces and mixed case would not survive a trim or a case fold.
		const string owner = " MixedCase-Subject ";

		var query = new ListExercisesQuery(
			owner,
			null,
			null,
			null,
			null,
			null,
			source,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				owner,
				null,
				null,
				null,
				null,
				null,
				source,
				1,
				20));
	}

	[Theory]
	[InlineData("  curl ", "curl")]
	[InlineData("   ", null)]
	[InlineData("", null)]
	[InlineData(null, null)]
	public async Task HandleAsync_WithSearch_PassesSearchTrimmedOrNull(
		string? search,
		string? expected)
	{
		// Arrange
		var query = new ListExercisesQuery(
			Owner,
			search,
			null,
			null,
			null,
			null,
			ExerciseSource.All,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				Owner,
				expected,
				null,
				null,
				null,
				null,
				ExerciseSource.All,
				1,
				20));
	}

	[Theory]
	[InlineData("  biceps ", "biceps")]
	[InlineData("   ", null)]
	[InlineData("", null)]
	[InlineData(null, null)]
	public async Task HandleAsync_WithMuscle_PassesMuscleTrimmedOrNull(
		string? muscle,
		string? expected)
	{
		// Arrange
		var query = new ListExercisesQuery(
			Owner,
			null,
			muscle,
			null,
			null,
			null,
			ExerciseSource.All,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				Owner,
				null,
				expected,
				null,
				null,
				null,
				ExerciseSource.All,
				1,
				20));
	}

	[Theory]
	[InlineData("  dumbbell ", "dumbbell")]
	[InlineData("   ", null)]
	[InlineData("", null)]
	[InlineData(null, null)]
	public async Task HandleAsync_WithEquipment_PassesEquipmentTrimmedOrNull(
		string? equipment,
		string? expected)
	{
		// Arrange
		var query = new ListExercisesQuery(
			Owner,
			null,
			null,
			equipment,
			null,
			null,
			ExerciseSource.All,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				Owner,
				null,
				null,
				expected,
				null,
				null,
				ExerciseSource.All,
				1,
				20));
	}

	[Theory]
	[InlineData("  beginner ", "beginner")]
	[InlineData("   ", null)]
	[InlineData("", null)]
	[InlineData(null, null)]
	public async Task HandleAsync_WithLevel_PassesLevelTrimmedOrNull(
		string? level,
		string? expected)
	{
		// Arrange
		var query = new ListExercisesQuery(
			Owner,
			null,
			null,
			null,
			level,
			null,
			ExerciseSource.All,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				Owner,
				null,
				null,
				null,
				expected,
				null,
				ExerciseSource.All,
				1,
				20));
	}

	[Theory]
	[InlineData("  strength ", "strength")]
	[InlineData("   ", null)]
	[InlineData("", null)]
	[InlineData(null, null)]
	public async Task HandleAsync_WithCategory_PassesCategoryTrimmedOrNull(
		string? category,
		string? expected)
	{
		// Arrange
		var query = new ListExercisesQuery(
			Owner,
			null,
			null,
			null,
			null,
			category,
			ExerciseSource.All,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				Owner,
				null,
				null,
				null,
				null,
				expected,
				ExerciseSource.All,
				1,
				20));
	}

	[Fact]
	public async Task HandleAsync_WithPaging_PassesPagingUnchangedAndReturnsRepositoryPage()
	{
		// Arrange
		var query = new ListExercisesQuery(
			Owner,
			null,
			null,
			null,
			null,
			null,
			ExerciseSource.All,
			3,
			50);

		// Act
		var result = await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received!.Page.Should().Be(3);
		_received.PageSize.Should().Be(50);
		result.Should().BeSameAs(_page);
	}
}
