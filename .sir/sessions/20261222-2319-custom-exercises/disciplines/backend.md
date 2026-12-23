<!-- source: sir-sdlc disciplines/backend.md -->

---
name: backend
description: Language-agnostic server-side conventions - layering, error handling, dependency injection, logging, async discipline, configuration
---

# Backend discipline

Rules are binding. Where one conflicts with a frozen contract, the contract wins.

## Layering and boundaries

- A layer may depend inward only. Nothing in the domain layer imports from transport, persistence, or presentation.
- Types that cross a boundary are declared at that boundary. A persistence type must not appear in a transport signature.
- A module exposes behavior, not its internal state. Public mutable fields are not an interface.

## Error handling

- Distinguish expected failure from defect. Expected failure is a value the caller must handle; a defect terminates the operation.
- Never swallow an error to keep a code path quiet. If it is genuinely ignorable, say why in a comment at the catch site.
- An error crossing a boundary is translated to that boundary's vocabulary. Internal failure detail does not leak outward.
- Include the operation and its inputs in the failure, never a secret or a credential.

## Dependency injection

- Dependencies are declared in the constructor and are immutable thereafter.
- A type resolves nothing at runtime from a global container. Service location hides the dependency graph the constructor would have shown.
- Lifetime is declared where the dependency is registered, not inferred at the call site.

## Logging

- Log at boundaries and at decisions, not at every step. A log line per statement is noise that hides the one line that mattered.
- A log message states what happened and the identifiers needed to find it again. It does not restate the code.
- Never log a secret, a credential, or an entire request body.

## Async discipline

- Async is contagious at the boundary it starts from. Do not block on an asynchronous call to satisfy a synchronous signature; change the signature.
- Every asynchronous operation crossing a process boundary carries a cancellation mechanism and a timeout.
- Concurrent work whose results are all required is awaited together, not sequentially in a loop.

## Configuration

- Configuration is read once, at startup, into a typed shape, and validated there. A missing or malformed value fails startup, not the first request that needs it.
- No secret is committed. A default that works locally must not be a working default anywhere else.
- Behavior differing by environment is a declared configuration value, never a branch on an environment name.

<!-- source: ../dm-conventions/backend/backend-conventions.md -->

# Backend Conventions

> Domain-level, language-agnostic patterns for backend projects.
> For ASP.NET Core best practices, see [dotnet-guidelines.md](dotnet-guidelines.md).
> For C# naming, formatting, and code style rules, see [dotnet-format.md](dotnet-format.md).

---

## Table of Contents

1. [Project Structure](#1-project-structure)
2. [CQRS Patterns](#2-cqrs-patterns)
3. [Entity Conventions](#3-entity-conventions)
4. [Value Object Conventions](#4-value-object-conventions)
5. [Policy Conventions](#5-policy-conventions)
6. [Async / Cancellation](#6-async--cancellation)
7. [Dependency Injection](#7-dependency-injection)
8. [Error Handling](#8-error-handling)
9. [Testing Conventions](#9-testing-conventions)

---

## 1. Project Structure

### Solution File

The `.sln` file lives in `src/` alongside the source projects. Build and restore commands are run from the repository root using the explicit solution path:

```bash
dotnet build src/{Solution}.sln
dotnet test src/{Solution}.sln
```

`Directory.Build.props` remains at the repository root so MSBuild picks it up for all projects regardless of where commands are invoked from.

### Layer Organization

Each layer uses a different organizing principle suited to its responsibilities:

- **Domain** — organized by technical category (entities, value objects, policies, events, exceptions, interfaces). Domain concepts are cross-cutting and not feature-owned.
- **Application** — organized by feature. Each feature folder owns its commands, queries, handlers, and validators.
- **Infrastructure** — organized by concern (persistence, security, logging, email). Each folder encapsulates one external system or resource.
- **Web** — organized by feature, mirroring Application. Contains endpoint classes, request models, and the cross-cutting HTTP concerns (exception handler, error-to-HTTP mapping).

```
{Project}.Domain/
  Entities/
    {Entity}/              # Per-entity subdirectory
  ValueObjects/
  Policies/
  Events/
  Exceptions/
  Interfaces/

{Project}.Application/
  Common/
    Interfaces/            # Application service interfaces
    Behaviors/             # Pipeline behaviors (validation)
    Results/               # Result and error types
  Features/
    {Feature}/
      Commands/
        {CommandName}/
          {CommandName}Command
          {CommandName}CommandHandler
          {CommandName}CommandValidator
      Queries/
        {QueryName}/
          {QueryName}Query
          {QueryName}QueryHandler
          {QueryName}Dto
      DTOs/
  DependencyInjection

{Project}.Infrastructure/
  Persistence/
    Configurations/
    Repositories/
    Migrations/
  Security/
  Logging/
  Email/
  DependencyInjection

{Project}.Web/
  Common/
    Errors/                # Exception handler, Error → ProblemDetails mapping
  Features/
    {Feature}/
      {Feature}Endpoints   # Map{Feature}Endpoints(this IEndpointRouteBuilder app)
      Requests/            # Web-layer input models
  Program
```

### Layer Dependencies

```
Application → Domain
Infrastructure → Domain
Web → Application, Infrastructure
```

The Domain layer has zero external dependencies. Web is the composition root.

### Web Layer Mapping

- New projects expose HTTP endpoints as Minimal APIs, not controllers. Endpoints are grouped by feature, one endpoint class per feature (e.g. `Features/Health/HealthEndpoints`), and each class exposes a single mapping extension method that the composition root calls.
  Source: https://learn.microsoft.com/aspnet/core/fundamentals/apis
- An endpoint does three things only: map the input to a command or query, dispatch it, and map the result to an HTTP response. It holds no business logic.
- Web-layer input models capture HTTP-supplied fields and are mapped to Application commands or queries. This keeps HTTP concerns (route values, form fields, multipart data) separate from application-level concerns (current user identity, server-assigned IDs), which the endpoint adds when it builds the command.
- Application response types flow directly to HTTP response bodies — no parallel Web-layer response models.

For the ASP.NET Core shapes, see [dotnet-guidelines.md § 9](dotnet-guidelines.md#9-minimal-api-endpoints).

---

## 2. CQRS Patterns

CQRS is used for structural organization, not for separate read/write databases. All commands and queries are dispatched through a hand-rolled dispatcher whose pipeline runs validation before the handler executes. No mediator package is used.

### Commands

Commands represent operations that change state. A command:
- Is named in the imperative: `RegisterUser`, `DeleteClient`, `ChangePassword`
- Carries only the data supplied by the caller — never server-assigned values (IDs, timestamps)
- Returns a typed result wrapper indicating success, or failure with one or more errors
- Has a corresponding validator that runs before the handler

For C# implementation shapes, see [dotnet-format.md § 10](dotnet-format.md#10-cqrs-in-c).

### Queries

Queries represent read operations that do not change state. A query:
- Is named as a noun phrase: `GetUserProfile`, `ListClients`
- Returns a DTO directly — no result wrapper
- A single-record query returns a nullable DTO; the Web layer maps a null result to a 404 ProblemDetails response
- Has no validator (input is validated at the HTTP layer via model binding)

### Result Type

Expected failures (not found, conflict, validation error, unauthorized) are communicated via a result type, not via exceptions. The result type carries:
- A success flag
- The return value (on success)
- A list of errors, non-empty on failure
- For each error: a code, a description, and an error type (Validation, NotFound, Conflict, Unauthorized, Forbidden, Failure)

Validation returns every validation failure, not only the first.

The Web layer maps each error type to a ProblemDetails response:

| Error type | HTTP status |
|------------|-------------|
| Validation | 400, with the full errors list |
| NotFound | 404 |
| Conflict | 409 |
| Unauthorized | 401 |
| Forbidden | 403 |
| Failure | 500 |

---

## 3. Entity Conventions

- Each aggregate root has a stable, unique identifier generated by the persistence layer when the entity is first added, not by the domain. The domain leaves the identifier empty
- On SQL Server, a GUID primary key is never generated with `Guid.NewGuid()` or `Guid.CreateVersion7()`: SQL Server sorts `uniqueidentifier` by its last bytes first, so both fragment the clustered index. EF Core's sequential GUID generation (the SQL Server provider's default for `Guid` keys) is used instead
  Source: https://learn.microsoft.com/ef/core/providers/sql-server/value-generation
- Domain code that needs an identifier before saving is an exception, and the code must state why in a comment
- All entities record a creation timestamp set in the constructor and never modified
- Mutable entities record a last-modified timestamp updated whenever state changes
- Domain behavior lives in entity methods — handlers orchestrate, entities enforce invariants
- Constructors validate invariants and raise a domain exception if violated
- Properties that may only change through domain methods have restricted write access

---

## 4. Value Object Conventions

- Value objects are immutable — once constructed, their state never changes
- Construction delegates to the corresponding policy class; if validation fails, a domain exception is raised
- Any normalization (case folding, trimming) is applied after the policy check passes, not before
- Equality is based on value, not identity — two value objects with the same value are equal
- Value objects are created only through a constructor or factory that validates. No member can be set after construction, including by a copy-with-changes operation that would bypass the policy check

For C# implementation shapes, see [dotnet-format.md § 11](dotnet-format.md#11-domain-building-blocks-in-c).

---

## 5. Policy Conventions

Each domain concept with non-trivial validation has two separate classes: a **policy** and a **value object**.

| Class | Role | On failure |
|-------|------|------------|
| Policy | Owns the validation rules; returns a structured result | Returns a result — never throws |
| Value object | Owns the state; delegates validation to the policy | Throws a domain exception |

This separation allows the same rules to serve two distinct contexts:
- **Construction** — the value object constructor calls the policy and throws if non-compliant
- **Pre-validation** — command validators call the policy directly to surface user-facing field errors before attempting to construct the value object

**Policies validate input, not derived output.** A policy exists for raw user-supplied or external input. It does not exist for values that are derived from already-validated input (e.g., a hashed password is always structurally valid by construction and needs no policy).

For C# implementation shapes, see [dotnet-format.md § 11](dotnet-format.md#11-domain-building-blocks-in-c).

---

## 6. Async / Cancellation

- All I/O operations are asynchronous — never block a thread waiting for a database call, network call, or file operation
- Every async operation accepts a cancellation signal so in-flight work can be abandoned when a caller disconnects
- Async methods are named with an `Async` suffix to distinguish them from synchronous counterparts. Exception: handler methods defined by a framework interface contract use the interface's prescribed name regardless of whether they are async

---

## 7. Dependency Injection

- Each layer registers its own services via a dedicated extension method on the service collection
- Prefer constructor injection — dependencies are declared as constructor parameters
- Services that hold request-scoped state (repositories, database context) use a scoped lifetime
- Stateless services (cryptography, token generation, configuration) use a singleton lifetime

---

## 8. Error Handling

- Business rule violations raise a domain exception. Unhandled exceptions, domain exceptions included, are caught by the framework's global exception handler, which logs the exception and returns a ProblemDetails response. No custom error-handling middleware is written
  Source: https://learn.microsoft.com/aspnet/core/fundamentals/error-handling
- Expected failure paths (not found, conflict, wrong credentials) use the result type — not exceptions — to communicate failure
- Stack traces and exception messages are never included in HTTP responses, in any environment
- All exceptions are logged with a correlation ID for traceability

For the ASP.NET Core shape, see [dotnet-guidelines.md § 6.3](dotnet-guidelines.md#63-handle-unhandled-exceptions-with-iexceptionhandler-and-problemdetails).

---

## 9. Testing Conventions

### Tools

The backend test suite uses:
- A unit test framework for isolated handler and domain tests
- An assertion library for expressive, readable assertions
- A mocking library for substituting dependencies
- A real SQL Server instance (a Testcontainers container, or a dedicated local test database) for integration tests that need a database. No in-memory database provider is used, because its behaviour differs from the real database
  Source: https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy
- A substitute at the boundary for tests that need no database
- A test server factory for HTTP-level integration tests that exercise the full request pipeline

For specific tool names and configuration, see [dotnet-format.md § 12](dotnet-format.md#12-testing-in-c).

### Naming

Test method names follow the pattern: `MethodName_Scenario_ExpectedResult`

```
HandleAsync_WithValidCommand_ReturnsSuccessWithUserId
HandleAsync_WithDuplicateEmail_ReturnsConflictError
Validate_WithShortPassword_ReturnsViolation
```

### Test Structure

All tests follow Arrange-Act-Assert:

```
// Arrange — set up inputs, mocks, and expected values
// Act     — invoke the unit under test
// Assert  — verify the result
```

### Test Organization

Unit tests mirror the source structure: a test file per source file, grouped by layer. Integration test classes are grouped by feature and share a test server fixture.

### Isolation

- Each test class gets its own database instance — no shared state between classes
- Tests within a class run sequentially to allow safe shared fixtures
- Each test seeds its own data — no reliance on data left by other tests

<!-- source: ../dm-conventions/backend/dotnet-format.md -->

# .NET Format

> C# code style, naming, and formatting rules.
> For ASP.NET Core best practices, see [dotnet-guidelines.md](dotnet-guidelines.md).
> For domain-level patterns, see [backend-conventions.md](backend-conventions.md).

---

## Table of Contents

1. [Naming](#1-naming)
2. [File Organization](#2-file-organization)
3. [Parameter Formatting](#3-parameter-formatting)
4. [Control Flow Braces](#4-control-flow-braces)
5. [Blank Lines Within Method Bodies](#5-blank-lines-within-method-bodies)
6. [Inheritance, Interfaces, and Generic Constraints](#6-inheritance-interfaces-and-generic-constraints)
7. [Lambda Expressions](#7-lambda-expressions)
8. [Method Chaining](#8-method-chaining)
9. [XML Documentation Comments](#9-xml-documentation-comments)
10. [CQRS in C#](#10-cqrs-in-c)
11. [Domain Building Blocks in C#](#11-domain-building-blocks-in-c)
12. [Testing in C#](#12-testing-in-c)

---

## 1. Naming

| Element | Convention | Example |
|---------|-----------|---------|
| Namespace | PascalCase, matches folder structure | `{Project}.Application.Features.Users.Commands.RegisterUser` |
| Class / Record | PascalCase | `RegisterUserCommand` |
| Interface | `I` prefix + PascalCase | `IUserRepository` |
| Method | PascalCase | `FindByEmail()` |
| Property | PascalCase | `CreatedAt` |
| Private field | `_camelCase` | `_userRepository` |
| Parameter | camelCase | `cancellationToken` |
| Constant | PascalCase | `MaxLoginAttempts` |
| Enum member | PascalCase | `ClientType.Confidential` |

### Lambda Variable Names

Use descriptive names in lambda expressions — never single-letter variables.

```csharp
// Incorrect
users.Where(u => u.IsActive)

// Correct
users.Where(user => user.IsActive)
```

---

## 2. File Organization

- One type per file (class, record, interface, enum)
- File name matches the type name exactly: `RegisterUserCommand.cs`
- Folder structure mirrors the namespace hierarchy

---

## 3. Parameter Formatting

### Primary Constructors

Use primary constructors where supported. They are preferred for classes, records, and any type where they apply.

**Primary constructor parameters**: always one per line, regardless of count. Primary constructors are structural type declarations and benefit from vertical clarity at any arity.

**Regular (body) constructor and method parameters**: one per line when there are 2 or more; inline when exactly 1. Regular constructors and methods are implementation — the 2+ threshold avoids noise for simple single-argument signatures.

```csharp
// Primary constructor — always wrap, even with 1 param
public class DomainException(
	string message)
		: Exception(message);

// Primary constructor — always wrap
public sealed class RegisterUserCommandHandler(
	IUserRepository userRepository,
	IPasswordHasher passwordHasher)
		: ICommandHandler<RegisterUserCommand, Guid>
{
}

// Regular constructor, 1 param — inline
public Email(string value)
{
	Value = value.ToLowerInvariant();
}

// Regular constructor, 2+ params — wrap
public User(
	Email email,
	string username,
	HashedPassword password,
	string displayName)
{
	Email = email;
	Username = username;
}

// Method, 1 parameter — inline
public async Task InvokeAsync(HttpContext context)
{
}

// Method, 2+ parameters — wrap
public async Task<Result<Guid>> HandleAsync(
	RegisterUserCommand command,
	CancellationToken cancellationToken)
{
}

// Expression-body, 1 parameter — inline
public static Result<T> Failure(Error error) =>
	Failure([error]);

// Expression-body, 2+ parameters — wrap (and the 2+ argument call in the body wraps too)
private static Error Conflict(
	string code,
	string description) =>
		new(
			code,
			description,
			ErrorType.Conflict);
```

### Method Call Arguments

The 2+ parameter wrapping rule applies at call sites as well — not just method and constructor declarations. Any method call or object construction invoked with 2 or more arguments wraps each argument onto its own line.

```csharp
// 1 argument — inline
var wrapper = Activator.CreateInstance(wrapperType);

// 2+ arguments — wrap, at any call site
var wrapperType = typeof(CommandHandlerWrapper<,>)
	.MakeGenericType(
		commandType,
		typeof(TResult));

var error = new Error(
	failure.PropertyName,
	failure.ErrorMessage,
	ErrorType.Validation);

var user = new User(
	email,
	username,
	password);
```

---

## 4. Control Flow Braces

All control flow statements (`if`, `else`, `for`, `foreach`, `while`, `do`, `using`, `lock`) must use full brace notation `{ }`, even when the body is a single statement. Never omit braces.

```csharp
// Incorrect
if (errors.Count > 0)
	return Result<TResult>.Failure(errors);

foreach (var item in items)
	Process(item);

// Correct
if (errors.Count > 0)
{
	return Result<TResult>.Failure(errors);
}

foreach (var item in items)
{
	Process(item);
}
```

---

## 5. Blank Lines Within Method Bodies

Blank lines separate logical groups within a method body. The rule is based on complexity and relatedness of consecutive statements.

**No blank line** between consecutive statements when both are single-line and the second directly uses or immediately follows from the first.

**Add a blank line** before a statement when any of the following is true:
- The preceding statement spans multiple lines due to method chaining or 2+ wrapped arguments
- The current statement is not directly related to the preceding one

The examples below are the body of the strongly typed command wrapper from [§ 10](#dispatcher).

```csharp
// Correct — related single-line statements stay together; no blank between them
var next = pipeline;
pipeline = () =>
	behavior.HandleAsync(
		typedCommand,
		next,
		cancellationToken);

// Correct — blank line after every multi-line statement; blank line between unrelated steps
var typedCommand = (TCommand)command;

var handler = serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>();

var behaviors = serviceProvider
	.GetServices<IPipelineBehavior<TCommand, Result<TResult>>>()
	.Reverse()
	.ToList();

Func<Task<Result<TResult>>> pipeline = () =>
	handler.HandleAsync(
		typedCommand,
		cancellationToken);

foreach (var behavior in behaviors)
{
	var next = pipeline;
	pipeline = () =>
		behavior.HandleAsync(
			typedCommand,
			next,
			cancellationToken);
}

return pipeline();
```

---

## 6. Inheritance, Interfaces, and Generic Constraints

Base classes, interface implementations, and `where` clauses each go on their own line. Each successive element type gets **+1 tab** of indentation from the previous element type that is present. Indentation is cumulative and relative — absent element types do not consume a level.

**Element types in declaration order:**

1. **Declaration** (type name) — base indentation (0 tabs)
2. **Parameters** — +1 tab from declaration
3. **Inheritance / interfaces** (`: BaseClass, IFoo`) — +1 tab from previous element
4. **`where` clauses** — +1 tab from previous element

```csharp
// All elements present: params(+1), inheritance(+2), where(+3)
public class TestClass(
	IService service,
	IOtherService otherService)
		: BaseClass, ITestClass<T>
			where T : class
{
}

// Params(+1) + inheritance(+2), no where clause
public record TestCommand(
	string Param1,
	ICollection<int> Param2)
		: ICommand<Guid>;

// Params(+1) only
public record TestRecord(
	int Param1,
	string Param2);

// No params — where(+1) directly after declaration
public class OtherClass<T>
	where T : class
{
}

// Params(+1), no inheritance, where(+2)
public class AnotherClass<T>(
	IService service)
		where T : class
{
}
```

**Summary:**

| Element | Indentation | Rule |
|---------|-------------|------|
| Primary constructor parameters | +1 tab from declaration | Always one per line |
| Regular constructor / method parameters | +1 tab from declaration | One per line when 2+; inline when exactly 1 |
| Base class / interfaces | +1 tab from previous element | New line |
| `where` clauses | +1 tab from previous element | New line |

---

## 7. Lambda Expressions

Everything after `=>` goes on a new line, indented one level.

```csharp
// Single-line body
var activeUsers = users
	.Where(user =>
		user.IsActive)
	.ToList();

// Multi-line body
var result = items
	.Select(item =>
		new ItemDto
		{
			Id = item.Id,
			Name = item.Name
		})
	.ToList();

// Expression-bodied members
public string FullName =>
	$"{FirstName} {LastName}";

public bool IsExpired =>
	ExpiresAt < DateTimeOffset.UtcNow;
```

---

## 8. Method Chaining

Each chained call goes on its own line, indented one level from the initial target.

```csharp
// LINQ chains
var results = dbContext.Users
	.Where(user =>
		user.IsActive)
	.OrderBy(user =>
		user.CreatedAt)
	.Select(user =>
		new UserDto
		{
			Id = user.Id,
			Email = user.Email
		})
	.ToListAsync(cancellationToken);

// Builder / fluent API chains
services
	.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
	.AddCookie(options =>
	{
		options.HttpOnly = true;
		options.SecurePolicy = CookieSecurePolicy.Always;
	});

// FluentValidation chains
RuleFor(command =>
	command.Email)
	.NotEmpty()
	.EmailAddress()
	.MaximumLength(256);

// String / general chains
var normalized = input
	.Trim()
	.ToLowerInvariant()
	.Replace(" ", "-");
```

---

## 9. XML Documentation Comments

All public types, members, and parameters must have XML documentation comments.

**Rules:**
- Tag descriptions go on a **new line**, indented with **two tabs** from the `///` marker
- All descriptions are complete sentences ending with a period
- Multi-sentence descriptions are allowed; each sentence ends with a period
- **Line breaks occur only at sentence boundaries.** Never break a sentence across multiple `///` lines. Each new `///` continuation line begins a new sentence.

```csharp
/// <summary>
///		Represents a user account in the system.
/// </summary>
public class User
	: AuditableEntity
{
}

/// <summary>
///		Base exception for domain rule violations.
/// </summary>
/// <param name="message">
///		Description of the domain rule that was violated.
/// </param>
public class DomainException(
	string message)
		: Exception(message);

/// <summary>
///		Handles the <see cref="RegisterUserCommand"/> by creating a new user account.
///		Returns a conflict result if the email or username is already in use.
/// </summary>
/// <param name="command">
///		The command containing the registration details.
/// </param>
/// <param name="cancellationToken">
///		Token used to cancel the operation.
/// </param>
public async Task<Result<RegisterUserResponse>> HandleAsync(
	RegisterUserCommand command,
	CancellationToken cancellationToken)
{
}
```

---

## 10. CQRS in C#

### Command

Commands are records with positional properties. A command implements `ICommand<TResult>`, and its handler always returns `Result<TResult>`.

```csharp
public record RegisterUserCommand(
	string Email,
	string Username,
	string Password,
	string DisplayName)
		: ICommand<Guid>;
```

### Query

Queries are records with positional properties. A query implements `IQuery<TResult>`, and its handler returns the DTO directly — no result wrapper. A single-record query declares a nullable DTO and returns `null` when the record does not exist; the endpoint maps `null` to a 404 ProblemDetails response (see [dotnet-guidelines.md § 9.4](dotnet-guidelines.md#94-map-errors-to-problemdetails)).

```csharp
public record GetUserProfileQuery(
	Guid UserId)
		: IQuery<UserProfileDto?>;
```

### Handler

Handlers are sealed classes with a primary constructor. Command handlers return `Result<T>`; query handlers return the DTO directly.

```csharp
// Command handler
public sealed class RegisterUserCommandHandler(
	IUserRepository userRepository,
	IPasswordHasher passwordHasher)
		: ICommandHandler<RegisterUserCommand, Guid>
{
	/// <summary>
	///		Handles the <see cref="RegisterUserCommand"/> by creating a new user account.
	/// </summary>
	/// <param name="command">
	///		The command containing the registration details.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<Result<Guid>> HandleAsync(
		RegisterUserCommand command,
		CancellationToken cancellationToken)
	{
		// ...
	}
}

// Query handler
public sealed class GetUserProfileQueryHandler(
	IUserRepository userRepository)
		: IQueryHandler<GetUserProfileQuery, UserProfileDto?>
{
	/// <summary>
	///		Handles the <see cref="GetUserProfileQuery"/> by returning the user's profile, or null when the user does not exist.
	/// </summary>
	/// <param name="query">
	///		The query identifying the user to retrieve.
	/// </param>
	/// <param name="cancellationToken">
	///		Token used to cancel the operation.
	/// </param>
	public async Task<UserProfileDto?> HandleAsync(
		GetUserProfileQuery query,
		CancellationToken cancellationToken)
	{
		// ...
	}
}
```

### Validator

Validators are sealed classes that extend `AbstractValidator<TCommand>`. Rules use method chaining. Lambda variable names are descriptive (matches the field name, lowercased).

```csharp
public sealed class RegisterUserCommandValidator
	: AbstractValidator<RegisterUserCommand>
{
	/// <summary>
	///		Initializes a new instance of <see cref="RegisterUserCommandValidator"/> with rules for all command fields.
	/// </summary>
	public RegisterUserCommandValidator()
	{
		RuleFor(command =>
			command.Email)
			.NotEmpty()
			.EmailAddress()
			.MaximumLength(256);

		RuleFor(command =>
			command.Password)
			.NotEmpty()
			.MinimumLength(8);
	}
}
```

### Result Type

The result type is hand-rolled in `Application/Common/Results/`. A failure carries one or more `Error` values, each with a `Code`, a `Description`, and an `ErrorType`. `ErrorType` is the only error-category enum; no other name (`ResultError`, `ErrorCategory`, `ResultErrorType`) is used. For validation errors, `Code` is the name of the failing property.

```csharp
public enum ErrorType
{
	Validation,
	NotFound,
	Conflict,
	Unauthorized,
	Forbidden,
	Failure
}

public sealed record Error(
	string Code,
	string Description,
	ErrorType Type);

public sealed class Result<T>
{
	private Result(
		bool isSuccess,
		T? value,
		IReadOnlyList<Error> errors)
	{
		IsSuccess = isSuccess;
		Value = value;
		Errors = errors;
	}

	public bool IsSuccess { get; }
	public T? Value { get; }
	public IReadOnlyList<Error> Errors { get; }

	public static Result<T> Success(T value) =>
		new(
			true,
			value,
			[]);

	public static Result<T> Failure(Error error) =>
		Failure([error]);

	public static Result<T> Failure(IReadOnlyList<Error> errors)
	{
		ArgumentNullException.ThrowIfNull(errors);
		ArgumentOutOfRangeException.ThrowIfZero(errors.Count);

		return new(
			false,
			default,
			errors);
	}
}
```

### Dispatcher

Commands and queries are dispatched through a hand-rolled `IDispatcher`. No mediator package is used, and the dispatcher uses no `dynamic`.

- `ICommandHandler<TCommand, TResult>` returns `Task<Result<TResult>>`; `IQueryHandler<TQuery, TResult>` returns `Task<TResult>`
- `IPipelineBehavior<TRequest, TResponse>` wraps a handler; `next` invokes the rest of the pipeline
- The dispatcher resolves one closed generic wrapper type per request type, once, and caches the wrapper instance in a `ConcurrentDictionary<Type, object>`
- The wrapper is strongly typed: it resolves the handler and `IEnumerable<IPipelineBehavior<TRequest, TResponse>>` from the container and composes them, so no reflection runs per call after the first

```csharp
public interface ICommand<TResult>
{
}

public interface IQuery<TResult>
{
}

public interface ICommandHandler<TCommand, TResult>
	where TCommand : ICommand<TResult>
{
	Task<Result<TResult>> HandleAsync(
		TCommand command,
		CancellationToken cancellationToken);
}

public interface IQueryHandler<TQuery, TResult>
	where TQuery : IQuery<TResult>
{
	Task<TResult> HandleAsync(
		TQuery query,
		CancellationToken cancellationToken);
}

public interface IPipelineBehavior<TRequest, TResponse>
{
	Task<TResponse> HandleAsync(
		TRequest request,
		Func<Task<TResponse>> next,
		CancellationToken cancellationToken);
}

public interface IDispatcher
{
	Task<Result<TResult>> SendAsync<TResult>(
		ICommand<TResult> command,
		CancellationToken cancellationToken);

	Task<TResult> QueryAsync<TResult>(
		IQuery<TResult> query,
		CancellationToken cancellationToken);
}
```

The implementation. The query side (`QueryHandlerWrapperBase<TResult>`, `QueryHandlerWrapper<TQuery, TResult>`) has the same shape, resolving `IQueryHandler<TQuery, TResult>` and `IEnumerable<IPipelineBehavior<TQuery, TResult>>`.

```csharp
public sealed class Dispatcher(
	IServiceProvider serviceProvider)
		: IDispatcher
{
	private static readonly ConcurrentDictionary<Type, object> _wrappers = new();

	public Task<Result<TResult>> SendAsync<TResult>(
		ICommand<TResult> command,
		CancellationToken cancellationToken)
	{
		var wrapper = (CommandHandlerWrapperBase<TResult>)_wrappers.GetOrAdd(
			command.GetType(),
			static commandType =>
				Activator.CreateInstance(
					typeof(CommandHandlerWrapper<,>)
						.MakeGenericType(
							commandType,
							typeof(TResult)))!);

		return wrapper.HandleAsync(
			command,
			serviceProvider,
			cancellationToken);
	}

	public Task<TResult> QueryAsync<TResult>(
		IQuery<TResult> query,
		CancellationToken cancellationToken)
	{
		var wrapper = (QueryHandlerWrapperBase<TResult>)_wrappers.GetOrAdd(
			query.GetType(),
			static queryType =>
				Activator.CreateInstance(
					typeof(QueryHandlerWrapper<,>)
						.MakeGenericType(
							queryType,
							typeof(TResult)))!);

		return wrapper.HandleAsync(
			query,
			serviceProvider,
			cancellationToken);
	}
}

internal abstract class CommandHandlerWrapperBase<TResult>
{
	public abstract Task<Result<TResult>> HandleAsync(
		ICommand<TResult> command,
		IServiceProvider serviceProvider,
		CancellationToken cancellationToken);
}

internal sealed class CommandHandlerWrapper<TCommand, TResult>
	: CommandHandlerWrapperBase<TResult>
		where TCommand : ICommand<TResult>
{
	public override Task<Result<TResult>> HandleAsync(
		ICommand<TResult> command,
		IServiceProvider serviceProvider,
		CancellationToken cancellationToken)
	{
		var typedCommand = (TCommand)command;

		var handler = serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>();

		var behaviors = serviceProvider
			.GetServices<IPipelineBehavior<TCommand, Result<TResult>>>()
			.Reverse()
			.ToList();

		Func<Task<Result<TResult>>> pipeline = () =>
			handler.HandleAsync(
				typedCommand,
				cancellationToken);

		foreach (var behavior in behaviors)
		{
			var next = pipeline;
			pipeline = () =>
				behavior.HandleAsync(
					typedCommand,
					next,
					cancellationToken);
		}

		return pipeline();
	}
}
```

### Validation Behavior

The validation behavior runs every validator for the command and returns **all** failures, not only the first. The handler runs only when there are none.

```csharp
public sealed class ValidationBehavior<TCommand, TResult>(
	IEnumerable<IValidator<TCommand>> validators)
		: IPipelineBehavior<TCommand, Result<TResult>>
			where TCommand : ICommand<TResult>
{
	public async Task<Result<TResult>> HandleAsync(
		TCommand request,
		Func<Task<Result<TResult>>> next,
		CancellationToken cancellationToken)
	{
		var errors = new List<Error>();

		foreach (var validator in validators)
		{
			var validationResult = await validator.ValidateAsync(
				request,
				cancellationToken);

			errors.AddRange(
				validationResult.Errors
					.Select(failure =>
						new Error(
							failure.PropertyName,
							failure.ErrorMessage,
							ErrorType.Validation)));
		}

		if (errors.Count > 0)
		{
			return Result<TResult>.Failure(errors);
		}

		return await next();
	}
}
```

### Registration

Handlers and validators are registered by assembly scanning in the Application layer's `AddApplication(this IServiceCollection services)` extension. Each command also gets a closed `ValidationBehavior<TCommand, TResult>` registration, because the behavior's service type (`IPipelineBehavior<TCommand, Result<TResult>>`) cannot be closed from an open generic registration.

```csharp
public static class DependencyInjection
{
	public static IServiceCollection AddApplication(this IServiceCollection services)
	{
		var assembly = typeof(DependencyInjection).Assembly;

		services.AddScoped<IDispatcher, Dispatcher>();
		services.AddValidatorsFromAssembly(assembly);

		var handlerTypes = assembly
			.GetTypes()
			.Where(type =>
				type is { IsClass: true, IsAbstract: false });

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
```

Scrutor (MIT) is an allowed alternative for the scanning and for decorator registration (`Scan`, `Decorate`).

---

## 11. Domain Building Blocks in C#

### Entity File Split

Entities are split across two files in the same `Entities/{Entity}/` directory using `partial class`:

| File | Contains |
|------|----------|
| `{Entity}.cs` | Properties and constructors only |
| `{Entity}Methods.cs` | Domain behavior methods |

Both files declare `public [sealed] partial class {Entity}`. This keeps the data shape readable at a glance and isolates domain behavior so it can grow independently.

```csharp
// Dungeon.cs — properties and constructors
namespace DmProject.Domain.Entities.Dungeon;

/// <summary>
///		Represents a dungeon in the campaign world.
/// </summary>
public sealed partial class Dungeon
	: Entity
{
	public Dungeon(string name)
	{
		Name = name;
	}

	/// <summary>
	///		Gets the display name of the dungeon.
	/// </summary>
	public string Name { get; private set; }
}

// DungeonMethods.cs — domain behavior
namespace DmProject.Domain.Entities.Dungeon;

public sealed partial class Dungeon
{
	/// <summary>
	///		Renames the dungeon and records the modification time.
	/// </summary>
	/// <param name="name">
	///		The new display name. Must not be null or whitespace.
	/// </param>
	public void Rename(string name)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		Name = name;

		Touch();
	}
}
```

### Nullable Initialisers

- Never silence a non-nullable property with `= default!` (or `= null!`)
- Where the intent is "the caller must set this when creating the object" (DTOs, options, request models with public setters), declare the member `required`
- An entity property with a `private set` cannot be `required` (a required member's setter must be as visible as its type). Assign it in a constructor instead, and let EF Core bind that constructor: its parameter names match the property names, so no private parameterless constructor is needed
  Source: https://learn.microsoft.com/ef/core/modeling/constructors

### Entity Identity

The `Entity` base exposes `Guid Id` with a protected setter. The domain leaves it as `Guid.Empty`; EF Core generates a sequential GUID when the entity is added, which is the SQL Server provider's default for `Guid` keys. Do not assign `Guid.NewGuid()` or `Guid.CreateVersion7()` to a SQL Server clustered primary key: SQL Server sorts `uniqueidentifier` by its last bytes first, so both fragment the index.

Source: https://learn.microsoft.com/ef/core/providers/sql-server/value-generation

```csharp
/// <summary>
///		Base type for all entities.
/// </summary>
public abstract class Entity
{
	/// <summary>
	///		Gets the identifier of the entity.
	///		It is generated by EF Core as a sequential GUID when the entity is added.
	/// </summary>
	public Guid Id { get; protected set; }
}
```

Domain code that must know the identifier before saving is the exception. It assigns the id explicitly and states in a comment why it cannot wait for the save.

### Value Object

Value objects are records with get-only properties — never `init` setters and never positional parameters (which generate `init` setters). A `with` expression can set any `init` property and would bypass the policy check. Construct a value object only through a constructor or static factory that validates: the constructor calls the policy and throws on failure. Normalization is applied after the policy check.

```csharp
/// <summary>
///		Represents a validated, normalized email address.
/// </summary>
public record Email
{
	/// <summary>
	///		The normalized email address value.
	/// </summary>
	public string Value { get; }

	/// <summary>
	///		Initializes a new <see cref="Email"/> by validating and normalizing the input.
	/// </summary>
	/// <param name="value">
	///		The raw email address string to validate.
	/// </param>
	/// <exception cref="DomainException">
	///		Thrown when the provided value fails policy validation.
	/// </exception>
	public Email(string value)
	{
		var result = EmailPolicy.Validate(value);

		if (!result.IsValid)
		{
			throw new DomainException(result.Error);
		}

		Value = value.Trim().ToLowerInvariant();
	}
}
```

### Policy

Policies are static classes with a single `Validate` method that returns a `PolicyResult`. They never throw.

```csharp
/// <summary>
///		Defines and enforces the validation rules for an email address.
/// </summary>
public static class EmailPolicy
{
	/// <summary>
	///		Validates the provided email address string against all rules.
	/// </summary>
	/// <param name="value">
	///		The raw email address string to validate.
	/// </param>
	public static PolicyResult Validate(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return PolicyResult.Invalid("Email is required.");
		}

		if (!value.Contains('@'))
		{
			return PolicyResult.Invalid("Email must be a valid address.");
		}

		if (value.Length > 256)
		{
			return PolicyResult.Invalid("Email must not exceed 256 characters.");
		}

		return PolicyResult.Valid();
	}
}
```

---

## 12. Testing in C#

### Tools

- **xUnit v3** — test framework
- **AwesomeAssertions** — assertions (Apache-2.0 fork of FluentAssertions; namespace `AwesomeAssertions`). FluentAssertions is not used: from v8 it is commercially licensed (Xceed), which fails the licence rule
  Source: https://www.infoq.com/news/2025/01/fluent-assertions-v8-license
  Source: https://www.nuget.org/packages/AwesomeAssertions
- **NSubstitute** — mocking
- **`WebApplicationFactory<TEntryPoint>`** — HTTP-level integration tests
- **SQL Server via Testcontainers, or a dedicated local test database** — integration tests that need a database. The EF Core in-memory provider is not used
  Source: https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy
- **Microsoft.Testing.Platform (opt-in)** — with the .NET 10 SDK or later, a repository may run `dotnet test` in its Microsoft.Testing.Platform mode by adding the following to `global.json`. Every test project in the solution must then support Microsoft.Testing.Platform (version 1.7 or later)
  Source: https://learn.microsoft.com/dotnet/core/tools/dotnet-test

```json
{
	"test": {
		"runner": "Microsoft.Testing.Platform"
	}
}
```

### Test Class Structure

Each test class creates its own mocks and system under test in the constructor. No shared state between test classes.

```csharp
public class RegisterUserCommandHandlerTests
{
	private readonly IUserRepository _userRepository;
	private readonly IPasswordHasher _passwordHasher;
	private readonly RegisterUserCommandHandler _handler;

	public RegisterUserCommandHandlerTests()
	{
		_userRepository = Substitute.For<IUserRepository>();
		_passwordHasher = Substitute.For<IPasswordHasher>();

		_handler = new RegisterUserCommandHandler(
			_userRepository,
			_passwordHasher);
	}

	[Fact]
	public async Task HandleAsync_WithValidCommand_ReturnsSuccessWithUserId()
	{
		// Arrange
		var command = new RegisterUserCommand(
			"test@example.com",
			"testuser",
			"Password123!",
			"Test User");

		_userRepository
			.FindByEmailAsync(
				Arg.Any<string>(),
				Arg.Any<CancellationToken>())
			.Returns((User?)null);

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeTrue();
		result.Value.Should().NotBeEmpty();
	}

	[Fact]
	public async Task HandleAsync_WithDuplicateEmail_ReturnsConflictError()
	{
		// Arrange
		var command = new RegisterUserCommand(
			"existing@example.com",
			"newuser",
			"Password123!",
			"New User");

		_userRepository
			.FindByEmailAsync(
				Arg.Any<string>(),
				Arg.Any<CancellationToken>())
			.Returns(new User(...));

		// Act
		var result = await _handler.HandleAsync(
			command,
			CancellationToken.None);

		// Assert
		result.IsSuccess.Should().BeFalse();
		result.Errors.Should().ContainSingle(error =>
			error.Type == ErrorType.Conflict);
	}
}
```

### Assertions

Use AwesomeAssertions for all assertions. Chain `.Should()` directly off the subject.

```csharp
// Success / failure
result.IsSuccess.Should().BeTrue();
result.IsSuccess.Should().BeFalse();

// Value assertions
result.Value.Should().NotBeEmpty();
result.Value.Should().Be(expectedId);

// Error assertions
result.Errors.Should().ContainSingle(error =>
	error.Type == ErrorType.Conflict);

result.Errors.Should().Contain(error =>
	error.Description.Contains("already in use"));

// Collection assertions
users.Should().HaveCount(3);
users.Should().ContainSingle(user => user.Email == "test@example.com");
```

### Mock Setup (NSubstitute)

```csharp
// Return a value
_userRepository
	.FindByEmailAsync(
		Arg.Any<string>(),
		Arg.Any<CancellationToken>())
	.Returns(existingUser);

// Return null
_userRepository
	.FindByEmailAsync(
		Arg.Any<string>(),
		Arg.Any<CancellationToken>())
	.Returns((User?)null);

// Verify a call was made
await _userRepository
	.Received(1)
	.AddAsync(
		Arg.Any<User>(),
		Arg.Any<CancellationToken>());

// Verify no calls
_userRepository
	.DidNotReceive()
	.AddAsync(
		Arg.Any<User>(),
		Arg.Any<CancellationToken>());
```

<!-- source: ../dm-conventions/backend/dotnet-guidelines.md -->

# .NET Guidelines

> Best practices for writing performant, reliable ASP.NET Core code.
> For domain-level patterns, see [backend-conventions.md](backend-conventions.md).
> For C# naming, formatting, and code style rules, see [dotnet-format.md](dotnet-format.md).

**Stack context:** These guidelines target .NET 10 and ASP.NET Core Minimal APIs using EF Core with SQL Server. New projects use Minimal APIs, not controllers.

Source: https://learn.microsoft.com/aspnet/core/fundamentals/apis

---

## Table of Contents

1. [Async / Await](#1-async--await) — CRITICAL
2. [Data Access & EF Core](#2-data-access--ef-core) — HIGH
3. [HttpContext Safety](#3-httpcontext-safety) — HIGH
4. [Memory & Allocations](#4-memory--allocations) — MEDIUM
5. [HTTP Clients](#5-http-clients) — MEDIUM
6. [Exception Handling](#6-exception-handling) — MEDIUM
7. [Request & Response Handling](#7-request--response-handling) — MEDIUM
8. [Performance Patterns](#8-performance-patterns) — LOW-MEDIUM
9. [Minimal API Endpoints](#9-minimal-api-endpoints) — HIGH
10. [Hosting & Operations](#10-hosting--operations) — MEDIUM

---

## 1. Async / Await

> **Impact: CRITICAL** — Blocking calls starve the thread pool and degrade throughput under concurrent load. Every I/O operation must be async.

### 1.1 Never Block on Async Code

Do not call `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` on a `Task`. These block the current thread while waiting, which can cause deadlocks and thread pool starvation.

```csharp
// Incorrect — blocks thread pool thread
public User? FindUser(string email)
{
	return _userRepository.FindByEmailAsync(email).Result;
}

// Correct — async all the way
public async Task<User?> FindUserAsync(
	string email,
	CancellationToken cancellationToken)
{
	return await _userRepository.FindByEmailAsync(
		email,
		cancellationToken);
}
```

### 1.2 Do Not Wrap Synchronous Code in Task.Run

`Task.Run` offloads to a thread pool thread. In ASP.NET Core, the request is already on a thread pool thread. Wrapping synchronous work in `Task.Run` adds scheduling overhead without any benefit.

```csharp
// Incorrect — pointless thread pool hop
var result = await Task.Run(() => ComputeSomething());

// Correct — call directly if synchronous, or use a true async API
var result = ComputeSomething();
```

**Exception:** Use `Task.Run` for CPU-bound work that would otherwise block for a long time (e.g., cryptographic key generation). For I/O, always use the native async API.

### 1.3 Make Endpoint Handlers Async

Every endpoint handler that performs any I/O is `async`, returns `Task<Results<...>>`, and takes a `CancellationToken` parameter. Synchronous handlers that call async code are a hidden deadlock risk. See [§ 9](#9-minimal-api-endpoints) for the full endpoint shape.

```csharp
// Incorrect — sync handler calling async code via .Result
private static Ok<ClientDto?> GetClient(
	Guid id,
	IDispatcher dispatcher)
{
	var client = dispatcher.QueryAsync(
		new GetClientQuery(id),
		CancellationToken.None).Result;

	return TypedResults.Ok(client);
}

// Correct
private static async Task<Results<Ok<ClientDto>, ProblemHttpResult>> GetClientAsync(
	Guid id,
	IDispatcher dispatcher,
	CancellationToken cancellationToken)
{
	var client = await dispatcher.QueryAsync(
		new GetClientQuery(id),
		cancellationToken);

	if (client is null)
	{
		return TypedResults.Problem(
			detail: "Client not found.",
			statusCode: StatusCodes.Status404NotFound);
	}

	return TypedResults.Ok(client);
}
```

### 1.4 Pass CancellationToken Through the Call Stack

Accept `CancellationToken` in every async method and propagate it to all awaited calls. This allows in-flight requests to be cancelled cleanly when a client disconnects. Minimal APIs bind a `CancellationToken` handler parameter to `HttpContext.RequestAborted`.

```csharp
// Correct — token flows through every layer
private static async Task<Results<Created<Guid>, ProblemHttpResult>> RegisterAsync(
	RegisterUserRequest request,
	IDispatcher dispatcher,
	CancellationToken cancellationToken)
{
	var command = new RegisterUserCommand(
		request.Email,
		request.Username,
		request.Password,
		request.DisplayName);

	var result = await dispatcher.SendAsync(
		command,
		cancellationToken);

	if (!result.IsSuccess)
	{
		return result.Errors.ToProblem();
	}

	return TypedResults.Created(
		$"/api/users/{result.Value}",
		result.Value);
}
```

---

## 2. Data Access & EF Core

> **Impact: HIGH** — Database access is typically the slowest part of a request. Small mistakes multiply under concurrent load.

### 2.1 Always Use Async EF Core Methods

Every EF Core database call must use its async equivalent. `ToList()`, `FirstOrDefault()`, `SaveChanges()` — all have async counterparts.

```csharp
// Incorrect
var users = dbContext.Users.ToList();

// Correct
var users = await dbContext.Users.ToListAsync(cancellationToken);
```

### 2.2 Use AsNoTracking for Read-Only Queries

When reading data that will not be modified and saved back, use `AsNoTracking()`. EF Core skips change tracking, which reduces memory allocation and CPU overhead.

```csharp
// Incorrect — tracks entities that will never be modified
var clients = await dbContext.Clients
	.Where(client =>
		client.IsActive)
	.ToListAsync(cancellationToken);

// Correct — no tracking for read-only projections
var clients = await dbContext.Clients
	.AsNoTracking()
	.Where(client =>
		client.IsActive)
	.ToListAsync(cancellationToken);
```

### 2.3 Project Only What You Need

Never select full entities when the use case only needs a subset of fields. Use `.Select()` to project to a DTO directly in the query.

```csharp
// Incorrect — loads all columns + navigation properties
var user = await dbContext.Users
	.FirstOrDefaultAsync(
		user =>
			user.Id == id,
		cancellationToken);

// Correct — projects only required fields, translated to SQL SELECT
var dto = await dbContext.Users
	.AsNoTracking()
	.Where(user =>
		user.Id == id)
	.Select(user =>
		new UserProfileDto(
			user.Id,
			user.Email.Value,
			user.Username,
			user.DisplayName))
	.FirstOrDefaultAsync(cancellationToken);
```

### 2.4 Avoid the N+1 Query Problem

Loading a collection and then accessing a navigation property on each item in a loop executes one query per item. Use `.Include()` or split queries to load related data in bulk.

```csharp
// Incorrect — 1 query for clients + N queries for redirect URIs
var clients = await dbContext.Clients.ToListAsync(cancellationToken);

foreach (var client in clients)
{
	var uris = client.RedirectUris; // triggers a query per client
}

// Correct — one query with JOIN
var clients = await dbContext.Clients
	.Include(client =>
		client.RedirectUris)
	.ToListAsync(cancellationToken);
```

### 2.5 Filter in the Database, Not In-Memory

Apply `.Where()`, `.OrderBy()`, and `.Select()` before materializing the query. LINQ expressions over `IQueryable<T>` are translated to SQL; the same expressions over `IEnumerable<T>` run in-process on a fully-loaded collection.

```csharp
// Incorrect — loads entire table into memory, then filters
var active = (await dbContext.Clients.ToListAsync(cancellationToken))
	.Where(client =>
		client.IsActive)
	.ToList();

// Correct — WHERE clause is in SQL
var active = await dbContext.Clients
	.Where(client =>
		client.IsActive)
	.ToListAsync(cancellationToken);
```

### 2.6 Return Paginated Results for Collections

Returning unbounded collections risks memory exhaustion and slow response times. All list endpoints must accept pagination parameters.

```csharp
// Correct — page size enforced, both SQL OFFSET/FETCH applied
var clients = await dbContext.Clients
	.AsNoTracking()
	.OrderBy(client =>
		client.CreatedAt)
	.Skip((page - 1) * pageSize)
	.Take(pageSize)
	.Select(client =>
		new ClientSummaryDto(...))
	.ToListAsync(cancellationToken);
```

---

## 3. HttpContext Safety

> **Impact: HIGH** — Incorrect `HttpContext` usage causes data corruption, crashes, and subtle bugs that only appear under concurrent load.

### 3.1 Do Not Store HttpContext in a Field

`HttpContext` is valid only for the duration of a single request. Storing it in a field or variable and using it later (e.g., in a background task or after an `await`) reads a stale or null context.

```csharp
// Incorrect — captures HttpContext in constructor; may be stale when used
public class BadAuthService
{
	private readonly HttpContext _context;

	public BadAuthService(IHttpContextAccessor accessor)
	{
		_context = accessor.HttpContext; // captured too early
	}

	public bool IsAdmin() =>
		_context.User.IsInRole("admin");
}

// Correct — access HttpContext at the call site, always check for null
public class GoodAuthService(
	IHttpContextAccessor accessor)
{
	public bool IsAdmin()
	{
		var context = accessor.HttpContext;
		return context?.User.IsInRole("admin") ?? false;
	}
}
```

### 3.2 Do Not Access HttpContext from Multiple Threads

`HttpContext` is not thread-safe. Never read from it inside a `Task.Run`, `Parallel.ForEach`, or parallel LINQ expression without copying the values you need first.

```csharp
// Incorrect — HttpContext.Request.Path accessed from a background thread
private static async Task<Ok> SearchAsync(
	string query,
	HttpContext httpContext)
{
	var task1 = Task.Run(() =>
		SearchProviderA(
			query,
			httpContext.Request.Path));

	var task2 = Task.Run(() =>
		SearchProviderB(
			query,
			httpContext.Request.Path));

	await Task.WhenAll(
		task1,
		task2);

	return TypedResults.Ok();
}

// Correct — copy what you need before spawning threads
private static async Task<Ok> SearchAsync(
	string query,
	HttpContext httpContext)
{
	var path = httpContext.Request.Path.Value; // copy on the request thread

	var task1 = Task.Run(() =>
		SearchProviderA(
			query,
			path));

	var task2 = Task.Run(() =>
		SearchProviderB(
			query,
			path));

	await Task.WhenAll(
		task1,
		task2);

	return TypedResults.Ok();
}
```

### 3.3 Do Not Use HttpContext After the Request Completes

`HttpContext` is recycled once the response is sent. Do not access it from fire-and-forget tasks or `async void` methods.

```csharp
// Incorrect — async void completes the request at the first await
private static async void Exchange(
	TokenRequest request,
	HttpResponse response)
{
	await Task.Delay(100);
	await response.WriteAsync("done"); // crashes — response already disposed
}

// Correct — return Task so ASP.NET Core keeps the request alive
private static async Task<Ok> ExchangeAsync(
	TokenRequest request,
	CancellationToken cancellationToken)
{
	await Task.Delay(
		100,
		cancellationToken);

	return TypedResults.Ok();
}
```

### 3.4 Do Not Capture Scoped Services in Background Threads

Scoped services (repositories, `DbContext`) are tied to the request lifetime. Capturing them in a `Task.Run` or a hosted service means using a disposed service.

```csharp
// Incorrect — DbContext may be disposed before the task runs
private static Accepted Audit(AppDbContext context)
{
	_ = Task.Run(async () =>
	{
		await context.AuditLog.AddAsync(new AuditEntry()); // ObjectDisposedException
		await context.SaveChangesAsync();
	});

	return TypedResults.Accepted((string?)null);
}

// Correct — create a new scope in the background task
private static Accepted Audit(IServiceScopeFactory scopeFactory)
{
	_ = Task.Run(async () =>
	{
		await using var scope = scopeFactory.CreateAsyncScope();
		var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		await context.AuditLog.AddAsync(new AuditEntry());
		await context.SaveChangesAsync();
	});

	return TypedResults.Accepted((string?)null);
}
```

---

## 4. Memory & Allocations

> **Impact: MEDIUM** — Large object allocations trigger full GC pauses. Avoid on hot paths (high-traffic endpoints, per-request operations).

### 4.1 Do Not Read Large Request Bodies into a Single Buffer

Buffering an entire request body into a `string` or `byte[]` allocates on the Large Object Heap (≥ 85 KB) and may trigger full GC pauses. Use `System.Text.Json`'s streaming deserialization instead.

```csharp
// Incorrect — reads entire body into string, LOH allocation risk
private static async Task<Ok> PostAsync(HttpRequest request)
{
	var json = await new StreamReader(request.Body).ReadToEndAsync();
	var data = JsonSerializer.Deserialize<TokenRequest>(json);

	return TypedResults.Ok();
}

// Correct — streaming deserialization, no large buffer
private static async Task<Ok> PostAsync(
	HttpRequest request,
	CancellationToken cancellationToken)
{
	var data = await JsonSerializer.DeserializeAsync<TokenRequest>(
		request.Body,
		cancellationToken: cancellationToken);

	return TypedResults.Ok();
}
```

### 4.2 Avoid Frequent Large Object Allocations on Hot Paths

On frequently-invoked handlers and middleware:
- Cache expensive-to-load resources (signing credentials, encryption keys, config) at startup — do not reload per request.
- Use `StringBuilder` pooling or `string.Create()` for dynamically-built strings.
- Return `IEnumerable<T>` (lazy) rather than materializing to `List<T>` when the caller only iterates once.

---

## 5. HTTP Clients

> **Impact: MEDIUM** — Applies whenever the application makes outbound HTTP calls.

### 5.1 Use HttpClientFactory, Not New HttpClient

Creating and disposing `HttpClient` directly leaves sockets in `TIME_WAIT` and can exhaust available ports under load. Always resolve `HttpClient` instances from `IHttpClientFactory`.

```csharp
// Incorrect — socket exhaustion risk
public class WebhookService
{
	public async Task NotifyAsync(
		string url,
		object payload)
	{
		using var client = new HttpClient();
		await client.PostAsJsonAsync(
			url,
			payload);
	}
}

// Correct — pooled connections via IHttpClientFactory
public class WebhookService(
	IHttpClientFactory httpClientFactory)
{
	public async Task NotifyAsync(
		string url,
		object payload,
		CancellationToken cancellationToken)
	{
		var client = httpClientFactory.CreateClient("webhooks");
		await client.PostAsJsonAsync(
			url,
			payload,
			cancellationToken);
	}
}
```

Register named clients in `Program.cs`:

```csharp
builder.Services.AddHttpClient(
	"webhooks",
	client =>
	{
		client.Timeout = TimeSpan.FromSeconds(10);
	});
```

---

## 6. Exception Handling

> **Impact: MEDIUM** — Exceptions are expensive. Using them for normal control flow degrades throughput.

### 6.1 Do Not Use Exceptions for Normal Control Flow

Throwing and catching an exception is orders of magnitude slower than a conditional check. Use `Result<T>` for expected failure paths.

```csharp
// Incorrect — throws for a predictable "not found" condition
public async Task<User> GetUserAsync(
	Guid id,
	CancellationToken cancellationToken)
{
	var user = await _repo.FindByIdAsync(
		id,
		cancellationToken);

	if (user is null)
	{
		throw new UserNotFoundException(id);
	}

	return user;
}

// Correct — Result<T> communicates failure without exception overhead
public async Task<Result<User>> GetUserAsync(
	Guid id,
	CancellationToken cancellationToken)
{
	var user = await _repo.FindByIdAsync(
		id,
		cancellationToken);

	if (user is null)
	{
		return Result<User>.Failure(
			new Error(
				"User.NotFound",
				"User not found.",
				ErrorType.NotFound));
	}

	return Result<User>.Success(user);
}
```

A query handler does not use `Result<T>` for a missing record: it returns a nullable DTO, and the endpoint maps `null` to a 404 ProblemDetails response (see [§ 9.4](#94-map-errors-to-problemdetails)).

### 6.2 Reserve Exceptions for Truly Unexpected Conditions

Exceptions are appropriate for: infrastructure failures (DB unreachable), programming errors (null argument), domain invariant violations (`DomainException`). They are not appropriate for: user validation errors, not-found lookups, or business rule checks that are expected to fail occasionally.

### 6.3 Handle Unhandled Exceptions with IExceptionHandler and ProblemDetails

Do not write custom error-handling middleware. Register `AddProblemDetails()` and an `IExceptionHandler`, and add `UseExceptionHandler()` to the pipeline.

Source: https://learn.microsoft.com/aspnet/core/fundamentals/error-handling

- The handler logs the exception itself. In .NET 10 the exception handler middleware no longer emits diagnostics for exceptions that an `IExceptionHandler` handles, so nothing else will log them
- No stack trace or exception message appears in any response, in any environment. The ProblemDetails body carries a status and a generic title only
- A `DomainException` that reaches the handler maps to 400; every other exception maps to 500

```csharp
internal sealed class GlobalExceptionHandler(
	IProblemDetailsService problemDetailsService,
	ILogger<GlobalExceptionHandler> logger)
		: IExceptionHandler
{
	public async ValueTask<bool> TryHandleAsync(
		HttpContext httpContext,
		Exception exception,
		CancellationToken cancellationToken)
	{
		logger.LogError(
			exception,
			"Unhandled exception for {Method} {Path}.",
			httpContext.Request.Method,
			httpContext.Request.Path);

		var statusCode = exception is DomainException
			? StatusCodes.Status400BadRequest
			: StatusCodes.Status500InternalServerError;

		httpContext.Response.StatusCode = statusCode;

		return await problemDetailsService.TryWriteAsync(
			new ProblemDetailsContext
			{
				HttpContext = httpContext,
				ProblemDetails = new ProblemDetails
				{
					Status = statusCode,
					Title = statusCode == StatusCodes.Status400BadRequest
						? "The request violates a business rule."
						: "An unexpected error occurred."
				}
			});
	}
}
```

```csharp
// Program.cs
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
```

---

## 7. Request & Response Handling

> **Impact: MEDIUM** — Middleware and response pipeline correctness.

### 7.1 Prefer ReadFormAsync Over Request.Form

`HttpContext.Request.Form` performs synchronous I/O, which can starve the thread pool. Always use `ReadFormAsync`.

```csharp
// Incorrect
var form = HttpContext.Request.Form;

// Correct
var form = await HttpContext.Request.ReadFormAsync(cancellationToken);
```

### 7.2 Do Not Modify Headers After the Response Has Started

Once the first byte of the response body is written, headers are flushed to the client and cannot be changed.

```csharp
// Incorrect — throws if next() already wrote the body
app.Use(async (context, next) =>
{
	await next();
	context.Response.Headers["X-Custom"] = "value"; // may throw
});

// Correct — register a callback that runs before headers are sent
app.Use(async (context, next) =>
{
	context.Response.OnStarting(() =>
	{
		context.Response.Headers["X-Custom"] = "value";
		return Task.CompletedTask;
	});

	await next();
});
```

### 7.3 Do Not Call next() After Starting to Write the Response

If your middleware has already begun writing the response body, calling `next()` hands off to the next middleware which will attempt to write headers that are already sent.

---

## 8. Performance Patterns

> **Impact: LOW-MEDIUM** — Applied selectively on hot code paths.

### 8.1 Keep Middleware Fast

Middleware runs on every request. Avoid long-running operations, database calls, or synchronous I/O in middleware registered early in the pipeline. Authentication and exception-handling middleware must remain lean.

### 8.2 Cache Aggressively

Frequently-read, rarely-changed data (lookup tables, configuration data, reference data) should be cached in memory at startup or on first use, not re-read from the database or external secrets store per request.

```csharp
// Computed once at startup, cached as a singleton
builder.Services.AddSingleton<IPermissionSetProvider, PermissionSetProvider>();
```

### 8.3 Use the Latest Runtime

Each .NET major release includes measurable throughput and latency improvements. Do not downgrade the `<TargetFramework>` without a documented reason.

### 8.4 Long-Running Work Belongs Outside the Request

If a request triggers work that cannot complete within a reasonable HTTP timeout (e.g., sending an email, calling a slow external API), hand it off to a background service or message queue and return `202 Accepted` immediately.

```csharp
// Correct — accept-and-queue pattern
private static async Task<Accepted> RequestVerificationAsync(
	ClaimsPrincipal user,
	IEmailQueue emailQueue,
	CancellationToken cancellationToken)
{
	await emailQueue.EnqueueAsync(
		new VerificationEmail(user.GetUserId()),
		cancellationToken);

	return TypedResults.Accepted((string?)null);
}
```

---

## 9. Minimal API Endpoints

> **Impact: HIGH** — Endpoints are the Web layer's only entry point. A consistent shape keeps HTTP concerns out of the Application layer.

### 9.1 Use Minimal APIs for New Projects

New projects map endpoints with Minimal APIs. Controllers are not used.

Source: https://learn.microsoft.com/aspnet/core/fundamentals/apis

### 9.2 Organize Endpoints by Feature

- Each feature has one static endpoint class in `Web/Features/{Feature}/`, e.g. `Features/Health/HealthEndpoints.cs`
- The class exposes one extension method, `Map{Feature}Endpoints(this IEndpointRouteBuilder app)`, which `Program.cs` calls
- The method creates a route group with `MapGroup` and maps every route of the feature on that group
- Handlers are named `private static` methods, not inline lambdas, so they can carry XML docs and typed return values

```csharp
public static class UserEndpoints
{
	public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app
			.MapGroup("/api/users")
			.WithTags("Users");

		group.MapPost(
			"/",
			RegisterAsync);

		group.MapGet(
			"/{id:guid}",
			GetProfileAsync);

		return app;
	}

	private static async Task<Results<Created<Guid>, ProblemHttpResult>> RegisterAsync(
		RegisterUserRequest request,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var command = new RegisterUserCommand(
			request.Email,
			request.Username,
			request.Password,
			request.DisplayName);

		var result = await dispatcher.SendAsync(
			command,
			cancellationToken);

		if (!result.IsSuccess)
		{
			return result.Errors.ToProblem();
		}

		return TypedResults.Created(
			$"/api/users/{result.Value}",
			result.Value);
	}

	private static async Task<Results<Ok<UserProfileDto>, ProblemHttpResult>> GetProfileAsync(
		Guid id,
		IDispatcher dispatcher,
		CancellationToken cancellationToken)
	{
		var profile = await dispatcher.QueryAsync(
			new GetUserProfileQuery(id),
			cancellationToken);

		if (profile is null)
		{
			return TypedResults.Problem(
				detail: "User not found.",
				statusCode: StatusCodes.Status404NotFound);
		}

		return TypedResults.Ok(profile);
	}
}
```

```csharp
// Program.cs
app.MapHealthEndpoints();
app.MapUserEndpoints();
```

### 9.3 Keep Handlers Thin and Typed

- A handler only maps the input to a command or query, dispatches it through `IDispatcher`, and maps the result. Business logic belongs in the Application handler
- Handlers return `TypedResults` values, and the return type is a typed `Results<...>` union of every outcome, so the outcomes are checked at compile time and appear in the OpenAPI document
- Handlers are `async` and take a `CancellationToken` parameter, which they pass to the dispatcher
- Web-layer input models (`Requests/{Name}Request`) capture only the HTTP-supplied fields. Server-supplied values, such as the current user's id from `ClaimsPrincipal`, are added by the handler when it builds the command

### 9.4 Map Errors to ProblemDetails

Every failure response is a ProblemDetails body. A failed `Result<T>` maps by the first error's `Error.Type`; a `null` from a single-record query maps to 404.

| `ErrorType` | Status |
|---|---|
| `Validation` | 400, with every validation error in an `errors` extension |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Unauthorized` | 401 |
| `Forbidden` | 403 |
| `Failure` | 500 |

```csharp
public static class ErrorProblemMapping
{
	public static ProblemHttpResult ToProblem(this IReadOnlyList<Error> errors)
	{
		var first = errors[0];

		var statusCode = first.Type switch
		{
			ErrorType.Validation => StatusCodes.Status400BadRequest,
			ErrorType.NotFound => StatusCodes.Status404NotFound,
			ErrorType.Conflict => StatusCodes.Status409Conflict,
			ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
			ErrorType.Forbidden => StatusCodes.Status403Forbidden,
			_ => StatusCodes.Status500InternalServerError
		};

		if (first.Type != ErrorType.Validation)
		{
			return TypedResults.Problem(
				detail: first.Description,
				statusCode: statusCode);
		}

		var validationErrors = errors
			.Select(error =>
				new
				{
					error.Code,
					error.Description
				})
			.ToList();

		return TypedResults.Problem(
			title: "One or more validation errors occurred.",
			statusCode: statusCode,
			extensions: new Dictionary<string, object?>
			{
				["errors"] = validationErrors
			});
	}
}
```

---

## 10. Hosting & Operations

> **Impact: MEDIUM** — Startup wiring that every service needs.

### 10.1 Expose Liveness and Readiness Health Checks

Register health checks with `AddHealthChecks()`, and tag infrastructure checks (such as `AddDbContextCheck<TContext>()`) with `"ready"`. The liveness endpoint runs no dependency checks; the readiness endpoint runs only the checks tagged `"ready"`.

Source: https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks

```csharp
// Program.cs
builder.Services
	.AddHealthChecks()
	.AddDbContextCheck<AppDbContext>(tags: ["ready"]);
```

```csharp
// Web/Features/Health/HealthEndpoints.cs
public static class HealthEndpoints
{
	public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/health");

		group.MapHealthChecks(
			"/live",
			new HealthCheckOptions
			{
				Predicate = _ =>
					false
			});

		group.MapHealthChecks(
			"/ready",
			new HealthCheckOptions
			{
				Predicate = healthCheck =>
					healthCheck.Tags.Contains("ready")
			});

		return app;
	}
}
```

`AddDbContextCheck<TContext>` comes from the `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` package.

### 10.2 Use the Built-in OpenAPI Support

Generate the OpenAPI document with the built-in `Microsoft.AspNetCore.OpenApi` package (`builder.Services.AddOpenApi()` and `app.MapOpenApi()`). Do not add Swashbuckle.

Source: https://learn.microsoft.com/aspnet/core/tutorials/web-api-help-pages-using-swagger

### 10.3 Use the Microsoft OpenTelemetry Distro for Telemetry

New apps send telemetry through the Microsoft OpenTelemetry Distro (`Microsoft.OpenTelemetry`, registered with `builder.UseMicrosoftOpenTelemetry(...)`). Do not start a new app on the Application Insights 2.x SDK, and do not initialize a second distro (such as `Azure.Monitor.OpenTelemetry.AspNetCore`) alongside it.

Source: https://learn.microsoft.com/azure/azure-monitor/app/migrate-to-opentelemetry
Source: https://learn.microsoft.com/azure/azure-monitor/app/opentelemetry-enable

Tests and local runs must start without an Application Insights connection string, so Azure Monitor export is registered only when one is configured. The connection string is read from `APPLICATIONINSIGHTS_CONNECTION_STRING` first, then from `AzureMonitor:ConnectionString`.

Source: https://learn.microsoft.com/azure/azure-monitor/app/opentelemetry-configuration

```csharp
// Program.cs
var appInsightsConnectionString = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]
	?? builder.Configuration["AzureMonitor:ConnectionString"];

if (!string.IsNullOrWhiteSpace(appInsightsConnectionString))
{
	builder.UseMicrosoftOpenTelemetry(options =>
	{
		options.Exporters = ExportTarget.AzureMonitor;
		options.AzureMonitor.ConnectionString = appInsightsConnectionString;
	});
}
```

---

## Quick Reference

| Category | Key Rules |
|---|---|
| **Async** | No `.Result`/`.Wait()`, no `Task.Run` for I/O, always pass `CancellationToken` |
| **EF Core** | `AsNoTracking` for reads, project with `.Select()`, paginate collections, filter in SQL |
| **HttpContext** | Never store in field, never access across threads, copy values before `Task.Run` |
| **Memory** | Avoid LOH allocations on hot paths, cache keys/credentials at startup |
| **HTTP Clients** | Always use `IHttpClientFactory` |
| **Exceptions** | Use `Result<T>` for expected failures, throw only for unexpected conditions, `IExceptionHandler` + ProblemDetails for the rest |
| **Middleware** | Keep fast, register callbacks via `OnStarting`, don't call `next()` after writing body |
| **Performance** | Cache static data, use `202 Accepted` for long-running work |
| **Endpoints** | Minimal APIs grouped by feature, `TypedResults` with `Results<...>`, thin handlers, `Error.Type` → ProblemDetails |
| **Hosting** | Liveness/readiness health checks, built-in OpenAPI, Microsoft OpenTelemetry Distro with export only when a connection string is set |
