using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace DMFitness.Web.Common.Authentication;

/// <summary>
///		Redeems each refresh token once, however many requests need it: DM Auth treats a second redemption as reuse and revokes every token of the session.
///		Requests that arrive while the refresh runs wait for it, and requests that still carry the old cookie reuse its result for <see cref="SharingTime"/> after it completed.
///		A refresh that was refused or threw is shared only with the requests already waiting on it.
///		The refresh belongs to no request, so a request that is aborted does not end it for the others.
/// </summary>
/// <param name="tokenClient">
///		The client that redeems the refresh token.
/// </param>
/// <param name="timeProvider">
///		The clock the sharing time is measured with.
/// </param>
/// <param name="logger">
///		The logger a refresh that threw is written to.
/// </param>
public sealed class SharedTokenRefresher(
	DmAuthTokenClient tokenClient,
	TimeProvider timeProvider,
	ILogger<SharedTokenRefresher> logger)
{
	/// <summary>
	///		How long the result of a successful refresh is kept after the refresh completed.
	/// </summary>
	public static readonly TimeSpan SharingTime = TimeSpan.FromSeconds(30);

	private readonly ConcurrentDictionary<string, SharedRefresh> _refreshes = new();

	/// <summary>
	///		Gets the number of refreshes held in memory: those still running and those whose result is still shared.
	/// </summary>
	public int HeldCount =>
		_refreshes.Count;

	/// <summary>
	///		Returns the result of redeeming a refresh token, starting the refresh only when no other request has.
	/// </summary>
	/// <param name="refreshToken">
	///		The refresh token saved in the session.
	/// </param>
	/// <param name="cancellationToken">
	///		The caller's own token, which ends its wait and not the refresh.
	/// </param>
	/// <returns>
	///		The rotated tokens, or null when DM Auth refused the grant or could not be reached.
	/// </returns>
	public Task<RefreshedTokens?> RefreshAsync(
		string refreshToken,
		CancellationToken cancellationToken)
	{
		var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
		var started = new SharedRefresh();

		var shared = _refreshes.GetOrAdd(
			key,
			started);

		if (ReferenceEquals(
			shared,
			started))
		{
			// Not awaited: RunAsync never throws, and every caller, this one included, waits on the shared completion instead.
			_ = RunAsync(
				key,
				started,
				refreshToken);
		}

		return shared.Completion.Task.WaitAsync(cancellationToken);
	}

	/// <summary>
	///		Runs a refresh and completes it for every waiting request.
	///		A successful result stays held for <see cref="SharingTime"/>; anything else is dropped before the waiting requests see it, so that their next request tries again.
	/// </summary>
	/// <param name="key">
	///		The key the refresh is held under.
	/// </param>
	/// <param name="shared">
	///		The refresh to complete.
	/// </param>
	/// <param name="refreshToken">
	///		The refresh token to redeem.
	/// </param>
	private async Task RunAsync(
		string key,
		SharedRefresh shared,
		string refreshToken)
	{
		try
		{
			// No request's token is passed, because the refresh outlives the request that started it. The "DmAuth" client's timeout bounds the call.
			var tokens = await tokenClient.RefreshAsync(
				refreshToken,
				CancellationToken.None);

			if (tokens is null)
			{
				Drop(key);
			}
			else
			{
				shared.Expiry = StartExpiry(key);
			}

			shared.Completion.SetResult(tokens);
		}
		catch (Exception exception)
		{
			// Logged here as well as by each waiting request, because every request that waited may have been aborted.
			logger.LogError(
				exception,
				"A shared token refresh at DM Auth threw.");

			Drop(key);
			shared.Completion.SetException(exception);
		}
	}

	/// <summary>
	///		Starts the timer that drops a successful refresh when its sharing time is over.
	/// </summary>
	/// <param name="key">
	///		The key the refresh is held under.
	/// </param>
	/// <returns>
	///		The timer, which has to stay referenced until it fires.
	/// </returns>
	private ITimer StartExpiry(string key)
	{
		// The timer would otherwise keep the starting request's execution context, such as its trace activity, for the whole sharing time.
		using var flow = ExecutionContext.SuppressFlow();

		return timeProvider.CreateTimer(
			_ =>
				Drop(key),
			null,
			SharingTime,
			Timeout.InfiniteTimeSpan);
	}

	/// <summary>
	///		Stops holding a refresh.
	/// </summary>
	/// <param name="key">
	///		The key the refresh is held under.
	/// </param>
	private void Drop(string key)
	{
		if (_refreshes.TryRemove(
			key,
			out var shared))
		{
			shared.Expiry?.Dispose();
		}
	}

	/// <summary>
	///		A refresh that runs or whose result is still shared.
	///		It holds the result only, never the refresh token that was redeemed.
	/// </summary>
	private sealed class SharedRefresh
	{
		/// <summary>
		///		Gets the completion every waiting request awaits.
		/// </summary>
		public TaskCompletionSource<RefreshedTokens?> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>
		///		Gets or sets the timer that ends the sharing time, or null while the refresh runs.
		/// </summary>
		public ITimer? Expiry { get; set; }
	}
}
