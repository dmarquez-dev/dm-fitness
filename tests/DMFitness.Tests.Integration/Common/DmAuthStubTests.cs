using System.Net;
using System.Text.Json;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Covers the refresh token rotation the refresh tests rely on, which has to match DM Auth's.
/// </summary>
public class DmAuthStubTests
{
	[Fact]
	public async Task Refresh_WithRedeemedRefreshToken_ReturnsInvalidGrant()
	{
		// Arrange
		using var stub = new DmAuthStub();
		using var client = new HttpClient(stub);

		using var first = await RefreshAsync(
			client,
			stub.RefreshToken);

		// Act
		using var second = await RefreshAsync(
			client,
			stub.RefreshToken);

		// Assert
		first.StatusCode.Should().Be(HttpStatusCode.OK);
		second.StatusCode.Should().Be(HttpStatusCode.BadRequest);
		(await ReadAsync(second))["error"].Should().Be("invalid_grant");
	}

	[Fact]
	public async Task Refresh_WithEachRotatedRefreshToken_IssuesDifferentTokens()
	{
		// Arrange
		using var stub = new DmAuthStub();
		using var client = new HttpClient(stub);

		// Act
		using var first = await RefreshAsync(
			client,
			stub.RefreshToken);

		var firstTokens = await ReadAsync(first);

		using var second = await RefreshAsync(
			client,
			firstTokens["refresh_token"]);

		var secondTokens = await ReadAsync(second);

		// Assert
		firstTokens["access_token"].Should().Be(stub.RotatedAccessToken);
		firstTokens["refresh_token"].Should().Be(stub.RotatedRefreshToken);
		secondTokens["access_token"].Should().NotBe(firstTokens["access_token"]);
		secondTokens["refresh_token"].Should().NotBe(firstTokens["refresh_token"]);
	}

	private static async Task<HttpResponseMessage> RefreshAsync(
		HttpClient client,
		string refreshToken)
	{
		using var content = new FormUrlEncodedContent(new Dictionary<string, string>
		{
			["grant_type"] = "refresh_token",
			["refresh_token"] = refreshToken
		});

		return await client.PostAsync(
			DmAuthStub.TokenEndpoint,
			content,
			TestContext.Current.CancellationToken);
	}

	private static async Task<Dictionary<string, string>> ReadAsync(HttpResponseMessage response)
	{
		using var document = JsonDocument.Parse(
			await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

		return document.RootElement
			.EnumerateObject()
			.ToDictionary(
				property =>
					property.Name,
				property =>
					property.Value.ToString());
	}
}
