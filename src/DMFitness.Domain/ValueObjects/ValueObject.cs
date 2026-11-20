namespace DMFitness.Domain.ValueObjects;

/// <summary>
///		Base type for all value objects.
///		Two value objects of the same type are equal when their values are equal.
///		Derived records declare get-only properties set by a validating constructor, never init setters or positional parameters.
/// </summary>
public abstract record ValueObject;
