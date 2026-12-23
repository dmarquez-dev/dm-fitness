using DMFitness.Domain.Policies;
using FluentValidation;

namespace DMFitness.Application.Features.Exercises.Commands;

/// <summary>
///		Lets a command validator apply a domain policy to a property, so the rule is declared once, in the policy.
/// </summary>
internal static class PolicyRuleBuilderExtensions
{
	/// <summary>
	///		Adds a rule that runs <paramref name="policy"/> on the property, null included, and reports the policy's error under the property's name when it is invalid.
	/// </summary>
	/// <typeparam name="T">
	///		The type of the object validated.
	/// </typeparam>
	/// <typeparam name="TProperty">
	///		The type of the property validated.
	/// </typeparam>
	/// <param name="ruleBuilder">
	///		The rule builder of the property.
	/// </param>
	/// <param name="policy">
	///		The policy method that validates the property's value.
	/// </param>
	/// <returns>
	///		The rule builder, for chaining.
	/// </returns>
	public static IRuleBuilderOptionsConditions<T, TProperty> SatisfiesPolicy<T, TProperty>(
		this IRuleBuilder<T, TProperty> ruleBuilder,
		Func<TProperty, PolicyResult> policy) =>
			ruleBuilder.Custom((value, context) =>
			{
				var result = policy(value);

				if (!result.IsValid)
				{
					context.AddFailure(result.Error);
				}
			});
}
