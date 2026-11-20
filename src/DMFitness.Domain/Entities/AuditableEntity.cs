namespace DMFitness.Domain.Entities;

/// <summary>
///		Base type for entities whose state can change after creation.
///		It records the time of the most recent modification.
/// </summary>
public abstract class AuditableEntity
	: Entity
{
	/// <summary>
	///		Gets the time at which the entity was last modified.
	///		It is null until the entity is first modified.
	/// </summary>
	public DateTimeOffset? UpdatedAt { get; private set; }

	/// <summary>
	///		Records that the entity's state has just changed.
	///		Domain methods call it whenever they modify the entity.
	/// </summary>
	protected void Touch()
	{
		UpdatedAt = DateTimeOffset.UtcNow;
	}
}
