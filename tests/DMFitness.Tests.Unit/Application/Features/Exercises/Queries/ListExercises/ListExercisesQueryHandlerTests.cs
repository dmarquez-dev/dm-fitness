using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Application.Features.Exercises.Queries.ListExercises;

namespace DMFitness.Tests.Unit.Application.Features.Exercises.Queries.ListExercises;

public class ListExercisesQueryHandlerTests
{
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
			search,
			null,
			null,
			null,
			null,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				expected,
				null,
				null,
				null,
				null,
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
			null,
			muscle,
			null,
			null,
			null,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				null,
				expected,
				null,
				null,
				null,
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
			null,
			null,
			equipment,
			null,
			null,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				null,
				null,
				expected,
				null,
				null,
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
			null,
			null,
			null,
			level,
			null,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				null,
				null,
				null,
				expected,
				null,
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
			null,
			null,
			null,
			null,
			category,
			1,
			20);

		// Act
		await _handler.HandleAsync(
			query,
			CancellationToken.None);

		// Assert
		_received.Should().Be(
			new ExerciseListCriteria(
				null,
				null,
				null,
				null,
				expected,
				1,
				20));
	}

	[Fact]
	public async Task HandleAsync_WithPaging_PassesPagingUnchangedAndReturnsRepositoryPage()
	{
		// Arrange
		var query = new ListExercisesQuery(
			null,
			null,
			null,
			null,
			null,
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
