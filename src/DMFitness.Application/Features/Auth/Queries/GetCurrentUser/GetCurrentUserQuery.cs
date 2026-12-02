using DMFitness.Application.Common.Messaging;

namespace DMFitness.Application.Features.Auth.Queries.GetCurrentUser;

/// <summary>
///		Requests the user signed in to the current request.
///		The result is null when the request has no signed-in user.
/// </summary>
public record GetCurrentUserQuery
	: IQuery<CurrentUserDto?>;
