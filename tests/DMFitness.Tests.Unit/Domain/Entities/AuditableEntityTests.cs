namespace DMFitness.Tests.Unit.Domain.Entities;

public class AuditableEntityTests
{
	[Fact]
	public void Constructor_WhenCreated_LeavesUpdatedAtNull()
	{
		// Arrange
		// Act
		var entity = new TestAuditableEntity();

		// Assert
		entity.UpdatedAt.Should().BeNull();
	}

	[Fact]
	public void Touch_WhenEntityIsModified_SetsUpdatedAtNotEarlierThanCreatedAt()
	{
		// Arrange
		var entity = new TestAuditableEntity();

		// Act
		entity.Modify();

		// Assert
		entity.UpdatedAt.Should().NotBeNull();
		entity.UpdatedAt!.Value.Should().BeOnOrAfter(entity.CreatedAt);
	}
}
