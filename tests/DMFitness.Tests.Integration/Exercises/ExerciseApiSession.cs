using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using DMFitness.Application.Features.Exercises.DTOs;
using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DMFitness.Tests.Integration.Exercises;

/// <summary>
///		One user signed in through the stubbed DM Auth, on a host of its own derived from a test class's factory, with the requests the exercise tests send.
///		Two sessions from the same factory read and write the same database as two different users.
/// </summary>
public sealed class ExerciseApiSession
	: IAsyncDisposable
{
	/// <summary>
	///		The largest page size the list accepts.
	/// </summary>
	public const int LargestPageSize = 100;

	private const int MaxPagesWalked = 20;

	private readonly WebApplicationFactory<Program> _host;

	private readonly HttpClient _browser;

	private readonly SignInRound _round;

	private ExerciseApiSession(
		WebApplicationFactory<Program> host,
		HttpClient browser,
		SignInRound round)
	{
		_host = host;
		_browser = browser;
		_round = round;
	}

	/// <summary>
	///		Signs in as <paramref name="subject"/> on a host derived from <paramref name="factory"/>.
	/// </summary>
	/// <param name="factory">
	///		The test class's factory.
	/// </param>
	/// <param name="subject">
	///		The DM Auth "sub" of the user, which owns every exercise the session creates.
	/// </param>
	/// <returns>
	///		The session, which the caller disposes.
	/// </returns>
	public static async Task<ExerciseApiSession> SignInAsync(
		WebApplicationFactory<Program> factory,
		string subject)
	{
		var stub = new DmAuthStub
		{
			Subject = subject
		};

		var host = factory.WithDmAuthStub(stub);

		var browser = host.CreateBrowser();

		var round = await SignInFlow.SignInAsync(
			browser,
			stub);

		return new ExerciseApiSession(
			host,
			browser,
			round);
	}

	/// <summary>
	///		Sends a request with the session's cookies and, unless told otherwise, the anti-forgery header.
	/// </summary>
	/// <param name="method">
	///		The HTTP method.
	/// </param>
	/// <param name="path">
	///		The path and query to request.
	/// </param>
	/// <param name="body">
	///		The JSON body, or null to send none.
	/// </param>
	/// <param name="withRequestedWith">
	///		Whether to send "X-Requested-With: XMLHttpRequest".
	/// </param>
	/// <returns>
	///		The response, which the caller disposes.
	/// </returns>
	public async Task<HttpResponseMessage> SendAsync(
		HttpMethod method,
		string path,
		JsonNode? body = null,
		bool withRequestedWith = true)
	{
		using var request = new HttpRequestMessage(
			method,
			path);

		if (withRequestedWith)
		{
			request.Headers.Add(
				"X-Requested-With",
				"XMLHttpRequest");
		}

		if (body is not null)
		{
			request.Content = new StringContent(
				body.ToJsonString(),
				Encoding.UTF8,
				"application/json");
		}

		return await _browser.SendAsync(
			request,
			TestContext.Current.CancellationToken);
	}

	/// <summary>
	///		Sends POST /api/exercises with <paramref name="body"/>, requires 201, and reads the created exercise.
	/// </summary>
	/// <param name="body">
	///		The exercise's fields.
	/// </param>
	/// <returns>
	///		The created exercise.
	/// </returns>
	public async Task<ExerciseDto> CreateAsync(JsonObject body)
	{
		using var response = await SendAsync(
			HttpMethod.Post,
			"/api/exercises",
			body);

		response.StatusCode.Should().Be(HttpStatusCode.Created);

		return await ExerciseApiJson.ReadAsync<ExerciseDto>(response);
	}

	/// <summary>
	///		Sends GET /api/exercises/{id}, requires 200, and reads the body as a JSON node.
	/// </summary>
	/// <param name="id">
	///		The exercise's id.
	/// </param>
	/// <returns>
	///		The body.
	/// </returns>
	public async Task<JsonNode> GetExerciseNodeAsync(Guid id)
	{
		using var response = await SendAsync(
			HttpMethod.Get,
			$"/api/exercises/{id}");

		response.StatusCode.Should().Be(HttpStatusCode.OK);

		return await ExerciseApiJson.ReadNodeAsync(response);
	}

	/// <summary>
	///		Sends GET /api/exercises/{id}, requires 200, and reads the exercise.
	/// </summary>
	/// <param name="id">
	///		The exercise's id.
	/// </param>
	/// <returns>
	///		The exercise.
	/// </returns>
	public async Task<ExerciseDto> GetExerciseAsync(Guid id)
	{
		using var response = await SendAsync(
			HttpMethod.Get,
			$"/api/exercises/{id}");

		response.StatusCode.Should().Be(HttpStatusCode.OK);

		return await ExerciseApiJson.ReadAsync<ExerciseDto>(response);
	}

	/// <summary>
	///		Sends GET /api/exercises with <paramref name="query"/>, requires 200, and reads the page.
	/// </summary>
	/// <param name="query">
	///		The query, without the leading "?".
	/// </param>
	/// <returns>
	///		The page.
	/// </returns>
	public async Task<ExercisePageDto> GetPageAsync(string query)
	{
		using var response = await SendAsync(
			HttpMethod.Get,
			"/api/exercises?" + query);

		response.StatusCode.Should().Be(HttpStatusCode.OK);

		return await ExerciseApiJson.ReadAsync<ExercisePageDto>(response);
	}

	/// <summary>
	///		Returns the totalCount of GET /api/exercises?source=mine: the number of custom exercises the user owns.
	/// </summary>
	/// <returns>
	///		The count.
	/// </returns>
	public async Task<int> CountOwnAsync() =>
		(await GetPageAsync("source=mine")).TotalCount;

	/// <summary>
	///		Walks every page of GET /api/exercises with <paramref name="query"/> at the largest page size, requiring every page to report the first page's totalCount.
	/// </summary>
	/// <param name="query">
	///		The filter query, without paging and without the leading "?"; empty for none.
	/// </param>
	/// <returns>
	///		Every item of every page, and the totalCount.
	/// </returns>
	public async Task<(IReadOnlyList<ExerciseSummaryDto> Items, int TotalCount)> GetAllItemsAsync(string query)
	{
		var items = new List<ExerciseSummaryDto>();
		var totalCount = -1;

		for (var pageNumber = 1; pageNumber <= MaxPagesWalked; pageNumber++)
		{
			var page = await GetPageAsync($"{query}&pageSize={LargestPageSize}&page={pageNumber}");

			if (totalCount < 0)
			{
				totalCount = page.TotalCount;
			}

			page.TotalCount.Should().Be(totalCount);

			items.AddRange(page.Items);

			if (page.Items.Count < LargestPageSize)
			{
				break;
			}
		}

		return (items, totalCount);
	}

	/// <summary>
	///		Disposes the sign-in round, the client and the host.
	/// </summary>
	/// <returns>
	///		A task that completes when the host is disposed.
	/// </returns>
	public async ValueTask DisposeAsync()
	{
		_round.Dispose();
		_browser.Dispose();

		await _host.DisposeAsync();
	}
}
