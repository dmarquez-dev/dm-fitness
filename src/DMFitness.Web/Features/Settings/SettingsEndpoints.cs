using DMFitness.Application.Common.Interfaces;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Features.Settings.Commands.UpdateUserSettings;
using DMFitness.Application.Features.Settings.DTOs;
using DMFitness.Application.Features.Settings.Queries.GetUserSettings;
using DMFitness.Web.Common.Errors;
using DMFitness.Web.Features.Settings.Requests;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DMFitness.Web.Features.Settings;

/// <summary>
///		Maps the settings endpoints: the read and the save of the signed-in user's own settings.
///		The owner is always the signed-in user's subject, never a value from the request.
/// </summary>
public static class SettingsEndpoints
{
	/// <summary>
	///		Maps GET and PUT /api/settings, which the default-deny fallback policy protects.
	///		PUT also passes the app-wide X-Requested-With check first.
	/// </summary>
	/// <param name="app">
	///		The route builder to map the endpoints on.
	/// </param>
	/// <returns>
	///		The route builder, for chaining.
	/// </returns>
	public static IEndpointRouteBuilder MapSettingsEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app
			.MapGroup("/api/settings")
			.WithTags("Settings");

		group
			.MapGet(
				string.Empty,
				GetSettingsAsync)
			.WithName("getSettings")
			.WithSummary("The signed-in user's settings, or the defaults when the user has saved none.")
			.ProducesProblem(StatusCodes.Status401Unauthorized);

		group
			.MapPut(
				string.Empty,
				UpdateSettingsAsync)
			.WithName("updateSettings")
			.WithSummary("Saves the signed-in user's settings.")
			.ProducesProblem(StatusCodes.Status401Unauthorized);

		return app;
	}

	/// <summary>
	///		Dispatches <see cref="GetUserSettingsQuery"/> for the signed-in user and returns the settings.
	/// </summary>
	/// <param name="currentUser">
	///		The signed-in user, whose settings are read.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the query.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the request has no signed-in user's subject, which the fallback policy rules out.
	/// </exception>
	private static async Task<Ok<UserSettingsDto>> GetSettingsAsync(
		ICurrentUser currentUser,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var settings = await dispatcher.QueryAsync(
			new GetUserSettingsQuery(RequireSubject(currentUser)),
			cancellationToken);

		return TypedResults.Ok(settings);
	}

	/// <summary>
	///		Dispatches <see cref="UpdateUserSettingsCommand"/> for the signed-in user and answers 200 with the saved settings.
	///		A body whose weight unit is absent, null or not exactly "kg" or "lb" answers 400 ValidationProblem.
	/// </summary>
	/// <param name="request">
	///		The body holding the new settings.
	/// </param>
	/// <param name="currentUser">
	///		The signed-in user, who owns the settings.
	/// </param>
	/// <param name="dispatcher">
	///		The dispatcher that runs the command.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	/// <exception cref="InvalidOperationException">
	///		Thrown when the request has no signed-in user's subject, which the fallback policy rules out.
	/// </exception>
	private static async Task<Results<Ok<UserSettingsDto>, ValidationProblem, ProblemHttpResult>> UpdateSettingsAsync(
		UserSettingsRequest request,
		ICurrentUser currentUser,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var command = new UpdateUserSettingsCommand(
			RequireSubject(currentUser),
			request.WeightUnit);

		var result = await dispatcher.SendAsync(
			command,
			cancellationToken);

		if (!result.IsSuccess)
		{
			return result.Errors.ToProblem<Ok<UserSettingsDto>>();
		}

		return TypedResults.Ok(result.Value!);
	}

	/// <summary>
	///		Returns the signed-in user's subject, which every settings endpoint uses as the owner.
	/// </summary>
	/// <param name="currentUser">
	///		The signed-in user.
	/// </param>
	/// <returns>
	///		The subject.
	/// </returns>
	/// <exception cref="InvalidOperationException">
	///		Thrown when there is no subject: the fallback policy admits only signed-in users, so reaching an endpoint without one is a defect, not a bad request.
	/// </exception>
	private static string RequireSubject(ICurrentUser currentUser) =>
		currentUser.Subject
			?? throw new InvalidOperationException("A settings endpoint was reached with no signed-in user's subject.");
}
