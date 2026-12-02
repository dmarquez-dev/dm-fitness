using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;

namespace DMFitness.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>
///		Handles the <see cref="GetCurrentUserQuery"/> by reading the signed-in user from <see cref="ICurrentUser"/>.
/// </summary>
/// <param name="currentUser">
///		The user signed in to the current request.
/// </param>
public sealed class GetCurrentUserQueryHandler(
	ICurrentUser currentUser)
		: IQueryHandler<GetCurrentUserQuery, CurrentUserDto?>
{
	/// <summary>
	///		Handles the <see cref="GetCurrentUserQuery"/> by returning the signed-in user's subject, name and email unchanged.
	///		It returns null when the subject is null or whitespace, because the request then has no signed-in user.
	/// </summary>
	/// <param name="query">
	///		The query, which carries no input.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public Task<CurrentUserDto?> HandleAsync(
		GetCurrentUserQuery query,
		CancellationToken cancellationToken)
	{
		var subject = currentUser.Subject;

		if (string.IsNullOrWhiteSpace(subject))
		{
			return Task.FromResult<CurrentUserDto?>(null);
		}

		return Task.FromResult<CurrentUserDto?>(
			new CurrentUserDto(
				subject,
				currentUser.Name,
				currentUser.Email));
	}
}
