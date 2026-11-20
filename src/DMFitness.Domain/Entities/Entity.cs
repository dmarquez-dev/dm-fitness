namespace DMFitness.Domain.Entities;

/// <summary>
///		Base type for all entities.
/// </summary>
public abstract class Entity
{
	/// <summary>
	///		Initializes a new instance of <see cref="Entity"/> and records its creation time.
	/// </summary>
	protected Entity()
	{
		CreatedAt = DateTimeOffset.UtcNow;
	}

	/// <summary>
	///		Gets the identifier of the entity.
	///		The domain leaves it as <see cref="Guid.Empty"/>; EF Core generates a sequential GUID when the entity is added.
	/// </summary>
	public Guid Id { get; protected set; }

	/// <summary>
	///		Gets the time at which the entity was created.
	///		It is set when the entity is constructed and never modified.
	/// </summary>
	public DateTimeOffset CreatedAt { get; private set; }
}
