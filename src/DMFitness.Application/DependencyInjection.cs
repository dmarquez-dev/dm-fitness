using System.Reflection;
using DMFitness.Application.Common.Behaviors;
using DMFitness.Application.Common.Messaging;
using DMFitness.Application.Common.Results;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DMFitness.Application;

/// <summary>
///		Registers the Application layer's services.
/// </summary>
public static class DependencyInjection
{
	/// <summary>
	///		Registers the dispatcher, every handler and validator in the Application assembly, and one closed validation pipeline behavior per command.
	///		It does not register <see cref="Common.Interfaces.IHealthCheckRunner"/>, which the Infrastructure layer provides.
	/// </summary>
	/// <param name="services">
	///		The service collection to register into.
	/// </param>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="services"/> is null.
	/// </exception>
	public static IServiceCollection AddApplication(this IServiceCollection services)
	{
		ArgumentNullException.ThrowIfNull(services);

		return services.AddApplication(typeof(DependencyInjection).Assembly);
	}

	/// <summary>
	///		Registers the dispatcher, every handler and validator in <paramref name="assembly"/>, and one closed validation pipeline behavior per command.
	///		The public overload passes the Application assembly; unit tests pass their own assembly.
	/// </summary>
	/// <param name="services">
	///		The service collection to register into.
	/// </param>
	/// <param name="assembly">
	///		The assembly to scan for handlers and validators.
	/// </param>
	/// <exception cref="ArgumentNullException">
	///		Thrown when <paramref name="services"/> or <paramref name="assembly"/> is null.
	/// </exception>
	internal static IServiceCollection AddApplication(
		this IServiceCollection services,
		Assembly assembly)
	{
		ArgumentNullException.ThrowIfNull(services);
		ArgumentNullException.ThrowIfNull(assembly);

		services.AddScoped<IDispatcher, Dispatcher>();
		services.AddValidatorsFromAssembly(assembly);

		var handlerTypes = assembly
			.GetTypes()
			.Where(type =>
				type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

		foreach (var handlerType in handlerTypes)
		{
			foreach (var handlerInterface in handlerType.GetInterfaces())
			{
				if (!handlerInterface.IsGenericType)
				{
					continue;
				}

				var definition = handlerInterface.GetGenericTypeDefinition();

				if (definition == typeof(IQueryHandler<,>))
				{
					services.AddScoped(
						handlerInterface,
						handlerType);
				}

				if (definition == typeof(ICommandHandler<,>))
				{
					services.AddScoped(
						handlerInterface,
						handlerType);

					var arguments = handlerInterface.GetGenericArguments();

					var resultType = typeof(Result<>)
						.MakeGenericType(arguments[1]);

					services.AddScoped(
						typeof(IPipelineBehavior<,>)
							.MakeGenericType(
								arguments[0],
								resultType),
						typeof(ValidationBehavior<,>)
							.MakeGenericType(arguments));
				}
			}
		}

		return services;
	}
}
