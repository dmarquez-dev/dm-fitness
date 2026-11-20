namespace DMFitness.Application.Common.Results;

/// <summary>
///		Categorizes an expected failure so the Web layer can map it to an HTTP status.
/// </summary>
public enum ErrorType
{
	/// <summary>
	///		The input failed validation.
	/// </summary>
	Validation,

	/// <summary>
	///		The requested resource does not exist.
	/// </summary>
	NotFound,

	/// <summary>
	///		The operation conflicts with the current state.
	/// </summary>
	Conflict,

	/// <summary>
	///		The caller is not authenticated.
	/// </summary>
	Unauthorized,

	/// <summary>
	///		The caller is authenticated but not permitted to perform the operation.
	/// </summary>
	Forbidden,

	/// <summary>
	///		The operation failed for a reason no other category describes.
	/// </summary>
	Failure
}
