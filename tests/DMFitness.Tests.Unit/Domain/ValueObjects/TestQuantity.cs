using DMFitness.Domain.Exceptions;
using DMFitness.Domain.ValueObjects;

namespace DMFitness.Tests.Unit.Domain.ValueObjects;

public record TestQuantity
	: ValueObject
{
	public TestQuantity(
		int amount,
		string unit)
	{
		if (amount < 0)
		{
			throw new DomainException("Amount must not be negative.");
		}

		ArgumentException.ThrowIfNullOrWhiteSpace(unit);

		Amount = amount;
		Unit = unit.Trim().ToLowerInvariant();
	}

	public int Amount { get; }

	public string Unit { get; }
}
