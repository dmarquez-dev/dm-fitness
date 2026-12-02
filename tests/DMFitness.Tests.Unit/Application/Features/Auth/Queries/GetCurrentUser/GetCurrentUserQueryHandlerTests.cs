using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Features.Auth.Queries.GetCurrentUser;

namespace DMFitness.Tests.Unit.Application.Features.Auth.Queries.GetCurrentUser;

public class GetCurrentUserQueryHandlerTests
{
	private readonly ICurrentUser _currentUser;
	private readonly GetCurrentUserQueryHandler _handler;

	public GetCurrentUserQueryHandlerTests()
	{
		_currentUser = Substitute.For<ICurrentUser>();

		_handler = new GetCurrentUserQueryHandler(_currentUser);
	}

	[Fact]
	public async Task HandleAsync_WithSignedInUser_ReturnsDtoWithSubjectNameAndEmail()
	{
		// Arrange
		_currentUser.Subject.Returns("user-123");
		_currentUser.Name.Returns("Ada Lovelace");
		_currentUser.Email.Returns("ada@example.com");

		// Act
		var result = await _handler.HandleAsync(
			new GetCurrentUserQuery(),
			CancellationToken.None);

		// Assert
		result.Should().Be(
			new CurrentUserDto(
				"user-123",
				"Ada Lovelace",
				"ada@example.com"));
	}

	[Fact]
	public async Task HandleAsync_WithAbsentNameAndEmailClaims_ReturnsDtoWithNullNameAndEmail()
	{
		// Arrange
		_currentUser.Subject.Returns("user-456");
		_currentUser.Name.Returns((string?)null);
		_currentUser.Email.Returns((string?)null);

		// Act
		var result = await _handler.HandleAsync(
			new GetCurrentUserQuery(),
			CancellationToken.None);

		// Assert
		result.Should().Be(
			new CurrentUserDto(
				"user-456",
				null,
				null));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public async Task HandleAsync_WithNoSignedInSubject_ReturnsNull(string? subject)
	{
		// Arrange
		_currentUser.Subject.Returns(subject);
		_currentUser.Name.Returns("Ada Lovelace");
		_currentUser.Email.Returns("ada@example.com");

		// Act
		var result = await _handler.HandleAsync(
			new GetCurrentUserQuery(),
			CancellationToken.None);

		// Assert
		result.Should().BeNull();
	}
}
