using DMFitness.Domain.Entities;

namespace DMFitness.Tests.Unit.Domain.Entities;

public sealed class TestAuditableEntity
	: AuditableEntity
{
	public void Modify()
	{
		Touch();
	}
}
