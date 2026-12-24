using System.Net;
using System.Text;
using System.Text.Json;
using DMFitness.Tests.Integration.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DMFitness.Tests.Integration.Settings;

/// <summary>
///		One user signed in through the stubbed DM Auth, on a host of its own derived from a test class's factory, with the requests the settings tests send.
///		Two sessions from the same factory read and write the same database as two different users.
/// </summary>
public sealed class SettingsApiSession
	: IAsyncDisposable
{
	/// <summary>
	///		The path of both settings operations.
	/// </summary>
	public const string Path = "/api/settings";

	private readonly WebApplicationFactory<Program> _host;

	private readonly HttpClient _browser;

	private readonly SignInRound _round;

	private SettingsApiSession(
		WebApplicationFactory<Program> host,
		HttpClient browser,
		SignInRound round,
		string subject)
	{
		_host = host;
		_browser = browser;
		_round = round;
		Subject = subject;
	}

	/// <summary>
	///		Gets the DM Auth "sub" the session signed in as, which owns the settings the session saves.
	/// </summary>
	public string Subject { get; }

	/// <summary>
	///		Signs in as <paramref name="subject"/> on a host derived from <paramref name="factory"/>.
	/// </summary>
	/// <param name="factory">
	///		The test class's factory.
	/// </param>
	/// <param name="subject">
	///		The DM Auth "sub" of the user.
	/// </param>
	/// <returns>
	///		The session, which the caller disposes.
	/// </returns>
	public static async Task<SettingsApiSession> SignInAsync(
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

		return new SettingsApiSession(
			host,
			browser,
			round,
			subject);
	}

	/// <summary>
	///		Sends GET /api/settings with the session's cookies.
	/// </summary>
	/// <returns>
	///		The response, which the caller disposes.
	/// </returns>
	public Task<HttpResponseMessage> GetAsync() =>
		SendAsync(
			_browser,
			HttpMethod.Get,
			null,
			withRequestedWith: true);

	/// <summary>
	///		Sends PUT /api/settings with the session's cookies and <paramref name="json"/> as the body sent verbatim.
	/// </summary>
	/// <param name="json">
	///		The JSON body, exactly as it is sent.
	/// </param>
	/// <param name="withRequestedWith">
	///		Whether to send "X-Requested-With: XMLHttpRequest".
	/// </param>
	/// <returns>
	///		The response, which the caller disposes.
	/// </returns>
	public Task<HttpResponseMessage> PutAsync(
		string json,
		bool withRequestedWith = true) =>
			SendAsync(
				_browser,
				HttpMethod.Put,
				json,
				withRequestedWith);

	/// <summary>
	///		Sends GET /api/settings, requires 200, and reads the body's weightUnit.
	/// </summary>
	/// <returns>
	///		The weight unit the API answers for this user.
	/// </returns>
	public async Task<string?> GetWeightUnitAsync()
	{
		using var response = await GetAsync();

		response.StatusCode.Should().Be(HttpStatusCode.OK);

		return ReadWeightUnit(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
	}

	/// <summary>
	///		Sends PUT /api/settings with {"weightUnit": <paramref name="weightUnit"/>} and the anti-forgery header, and requires 200.
	/// </summary>
	/// <param name="weightUnit">
	///		The unit to save.
	/// </param>
	/// <returns>
	///		A task that completes when the unit is saved.
	/// </returns>
	public async Task SaveAsync(string weightUnit)
	{
		using var response = await PutAsync(WeightUnitBody(weightUnit));

		response.StatusCode.Should().Be(HttpStatusCode.OK);
	}

	/// <summary>
	///		Sends a request to /api/settings with <paramref name="client"/>, which may hold a session or none.
	/// </summary>
	/// <param name="client">
	///		The client to send with.
	/// </param>
	/// <param name="method">
	///		The HTTP method.
	/// </param>
	/// <param name="json">
	///		The JSON body sent verbatim, or null to send none.
	/// </param>
	/// <param name="withRequestedWith">
	///		Whether to send "X-Requested-With: XMLHttpRequest".
	/// </param>
	/// <returns>
	///		The response, which the caller disposes.
	/// </returns>
	public static async Task<HttpResponseMessage> SendAsync(
		HttpClient client,
		HttpMethod method,
		string? json,
		bool withRequestedWith)
	{
		using var request = new HttpRequestMessage(
			method,
			Path);

		if (withRequestedWith)
		{
			request.Headers.Add(
				"X-Requested-With",
				"XMLHttpRequest");
		}

		if (json is not null)
		{
			request.Content = new StringContent(
				json,
				Encoding.UTF8,
				"application/json");
		}

		return await client.SendAsync(
			request,
			TestContext.Current.CancellationToken);
	}

	/// <summary>
	///		Builds the body {"weightUnit": <paramref name="weightUnit"/>}.
	/// </summary>
	/// <param name="weightUnit">
	///		The unit.
	/// </param>
	/// <returns>
	///		The JSON body.
	/// </returns>
	public static string WeightUnitBody(string weightUnit) =>
		JsonSerializer.Serialize(
			new Dictionary<string, string>
			{
				["weightUnit"] = weightUnit
			});

	/// <summary>
	///		Returns the names of the members of a JSON object body, in body order.
	/// </summary>
	/// <param name="body">
	///		The response body.
	/// </param>
	/// <returns>
	///		The member names.
	/// </returns>
	public static IReadOnlyList<string> MemberNames(string body)
	{
		using var document = JsonDocument.Parse(body);

		return
		[
			.. document.RootElement
				.EnumerateObject()
				.Select(member =>
					member.Name)
		];
	}

	/// <summary>
	///		Returns the string value of a body's weightUnit member.
	/// </summary>
	/// <param name="body">
	///		The response body.
	/// </param>
	/// <returns>
	///		The value, or null when it is the JSON null.
	/// </returns>
	public static string? ReadWeightUnit(string body)
	{
		using var document = JsonDocument.Parse(body);

		return document.RootElement
			.GetProperty("weightUnit")
			.GetString();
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
