namespace DMFitness.Tests.Unit.Domain.Entities;

public class EntityTests
{
	[Fact]
	public void Constructor_WhenCreated_LeavesIdEmpty()
	{
		// Arrange
		// Act
		var entity = new TestEntity();

		// Assert
		entity.Id.Should().Be(Guid.Empty);
	}

	[Fact]
	public void Constructor_WhenCreated_SetsCreatedAtToConstructionTime()
	{
		// Arrange
		var before = DateTimeOffset.UtcNow;

		// Act
		var entity = new TestEntity();

		// Assert
		var after = DateTimeOffset.UtcNow;
		entity.CreatedAt.Should().BeOnOrAfter(before);
		entity.CreatedAt.Should().BeOnOrBefore(after);
	}
}
