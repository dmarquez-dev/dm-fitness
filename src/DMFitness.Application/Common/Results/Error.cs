namespace DMFitness.Application.Common.Results;

/// <summary>
///		Describes one expected failure carried by a <see cref="Result{T}"/>.
/// </summary>
/// <param name="Code">
///		The machine-readable code of the failure.
///		For a validation failure it is the name of the failing property.
/// </param>
/// <param name="Description">
///		The human-readable description of the failure.
/// </param>
/// <param name="Type">
///		The category of the failure.
/// </param>
public sealed record Error(
	string Code,
	string Description,
	ErrorType Type);
