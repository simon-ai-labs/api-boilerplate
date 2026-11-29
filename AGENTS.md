# AGENTS.md — Generic .NET API Rules

These are the rules every SIMON AI LABS product API follows (`filing-service-api`,
`invoice-service-api`, `minimum-tax-api`, `platform-service-api`), reduced to what holds for all of
them. A product adds its own sections below section 12 for what only it needs; it does not weaken
the sections above. Where a rule is enforced, the enforcing test is named.

## 1. Architecture
This repository contains exactly **one standalone .NET API** in `src/Boilerplate.Api`. Use the
structure below and nothing else; do not introduce additional layers or parallel architectures
without a clear technical reason (`ArchitectureTests/LayoutRules`).

| Folder | Content |
| --- | --- |
| `Configuration/` | Options classes, the `IServiceCollection` registration (`BoilerplateServiceCollectionExtensions`), the pipeline (`BoilerplateApplicationExtensions`) and OpenAPI transformers. |
| `Controllers/` | Thin REST controllers and the MCP tool classes (a tool class is a controller in another transport). |
| `Dtos/` | Request and response models of the public contract only. |
| `Domain/` | Internal types, among them `BoilerplateGrants`, the grants the product sells. `Domain/Exceptions/` holds the exceptions the central middleware maps. `Domain/Entities/` and `Persistence/` join only together with persistence (section 4). |
| `Interfaces/` | Every service interface. |
| `Services/` | Every service implementation, named `<Concern>Service`. |
| `Middleware/` | `GlobalExceptionMiddleware`, `McpToolErrorFilter`, `McpPlatformAccessFilter`, `BoilerplateUsageClassifier` and other pipeline components. |

Every handwritten C# file contains **exactly one type declaration**, and the file name matches the
type name. No aggregate files such as `Dtos.cs` or `Services.cs`, no additional named types hidden
as nested declarations in production code (`LayoutRules`). Interfaces live in `Interfaces/`, classes
named `...Service` live in `Services/`.

## 2. Controllers and Services
Controllers stay thin: receive the request, call a service interface, return the response. No
business logic, no database access, no direct external SDK or engine calls. Controllers and MCP
tools depend on interfaces only, never on a service implementation (`DependencyRules`). Services
contain the orchestration and reach repositories, gateways and other dependencies only through
interfaces.

MCP tools and REST routes are two transports for the same operations: a tool binds its arguments
and calls the same service interface as the controller. The OpenAPI document stays the one
contract; a tool never has business logic of its own.

## 3. Models
`Dtos/` contains API request and response models only, documented with XML comments (they feed the
OpenAPI document and therefore Scalar). Generated models come only deterministically from external
schemas or contracts and are never edited by hand. Do not use backend `ViewModels` or ambiguous
`DataModels`.

## 4. Persistence and Multi-Tenancy
This template has no persistence. Customer accounts, tenants, API keys and usage live in
`platform-service-api` and are reached only through `SimonAiLabs.Platform.Access`; never add a key
or customer store to a product. If a product needs persistence, that is an architecture decision
recorded in its `README.md`, with fixed rules: one persistence stack only, tenant-owned entities
carry `TenantId`, reads are isolated centrally (query filters or the repository), writes are
protected centrally against cross-tenant changes, and controllers and services never touch the
concrete database client (`DbContext`, `FirestoreDb`) directly. Tests of persistence run against a
real disposable instance (test container or emulator), never an in-memory substitute.

## 5. Exception Handling
`try`, `catch` and `finally` are forbidden everywhere except in the two central boundaries:
`GlobalExceptionMiddleware` for HTTP and `McpToolErrorFilter` for MCP tool calls (which turns a
`BoilerplateException` or `PlatformAccessException` into a tool error and records its status, so a
failed call is not billed)
(`ExceptionHandlingRules`). All failures flow there. The middleware owns status mapping,
`ProblemDetails` (`application/problem+json`, `type` = `urn:boilerplate:problem:<code>`), the
trace ID and the single log entry. No local catch-and-log, catch-and-rethrow or silent fallback.

A failure the caller can cause on purpose is an exception derived from `BoilerplateException`,
which names its status, stable problem type and title; its message must be safe to show. Any other
exception becomes `500 unexpected-error` with a fixed text.

## 6. Logging and Security
Every failure is logged **exactly once**, centrally. Logs may contain trace ID, route, tenant ID,
operation and exception type, never passwords, certificates, tokens, API keys or complete payloads.
Error responses never expose stack traces, inner exception messages or internal addresses.

API keys, per-tenant limits and usage metering come exclusively from the shared package
`SimonAiLabs.Platform.Access`: `X-API-Key`, checked against `platform-service-api`, the same in
every product. Do not add service-specific authentication, key checks, platform clients or usage
counters. A behaviour the package lacks is a change to the package, not a workaround here.

What a product decides itself is fixed in three places and nowhere else: which calls are billed
and under which name (`BoilerplateUsageClassifier`: the `[EndpointName]` of a REST call, a
successful MCP tool call as `mcp-tool-call`), which grants it sells (`BoilerplateGrants`), and which
endpoint or tool needs which grant (`[RequirePlatformGrant]` on the controller or the MCP tool class;
`McpPlatformAccessFilter` applies it to `tools/list` and `tools/call`, because every tool shares the
one `/mcp` endpoint). Every route under `/v1` and every MCP tool that does business work carries a
grant. Product code reads the tenant only through `HttpContext.GetPlatformAccess()`. The
shipped configuration has keys **on** (`PlatformAccess:Enabled=true`); without the platform's
internal key the service refuses to start instead of running open. Only
`appsettings.Development.json` switches keys off.

`appsettings.json` carries non-secret defaults only. Secrets (`PlatformAccess__InternalKey`, the
GitHub Packages token) arrive as environment configuration or build secrets and are never committed.

## 7. Unit Tests
`tests/Boilerplate.Api.UnitTests`: services, controllers, MCP tools and middleware without an HTTP
server, with NSubstitute for dependencies. Cover success paths, error paths, branches, boundary
values and business rules. Dependency exceptions propagate unchanged to the central boundary.
Every controller and service has a test class `<Type>Tests` (`TestCoverageRules`).

## 8. Integration and End-to-End Tests
`tests/Boilerplate.Api.IntegrationTests`: every public endpoint through the real pipeline with
`WebApplicationFactory<Program>` (`BoilerplateApiFactory`), including problem documents, the key
check, the OpenAPI document, Scalar and raw MCP JSON-RPC. Every REST route is called by at least
one integration test (`TestCoverageRules`).

`tests/Boilerplate.Api.EndToEndTests`: the whole application on a real Kestrel socket
(`WebApplicationFactory.UseKestrel`), driven like a customer drives it: a plain `HttpClient` over
TCP and the official MCP client SDK, with API keys on.

The platform is replaced only at the HTTP handler of the package's named client
(`FakePlatform`, `PlatformAccessDefaults.HttpClientName`), so the package's middleware, cache,
limiter and usage report run unchanged. No test calls a deployed platform. Real external engines
or runtimes get dedicated tests and are never silently replaced by mocks.

## 9. Architecture Tests and Coverage
`tests/Boilerplate.Api.ArchitectureTests` checks the rules of this file against the syntax trees of
the repository with Roslyn. A rule that can be checked gets a test there in the same change that
introduces it.

Handwritten production code requires **at least 90 % line coverage**, merged over the unit,
integration and end-to-end suites by `scripts/coverage-gate.py`. `GlobalExceptionMiddleware`,
`McpToolErrorFilter` and `McpPlatformAccessFilter` stay at **100 %**: an untested error path is only discovered by the request
that needed it. Generated code may be excluded only with `[ExcludeFromCodeCoverage(Justification = …)]`.

## 10. Staged Verification
Verify in two ordered stages. **Fast gate:** the new tests and the directly affected ones first
(`dotnet test --filter`), widened to the shared tests when the change touches `Program.cs`,
`Configuration/`, `Middleware/`, `GlobalUsings.cs` or `tests/TestInfrastructure`. Fix locally
before starting a full run. **Full gate:** build, all four suites, coverage gate and the container
image — exactly what CI runs — plus the three security workflows on the pull request. A security
finding is fixed, not silenced; a proven false positive is suppressed where it occurs with the
reason next to it (`nosemgrep`, `REVIEWED` in `sca.yml`), never by narrowing what a scan sees. A green fast gate is never evidence for the whole repository.

## 11. Definition of Done and Pull Requests
A change is complete only when `dotnet build` (warnings are errors), all four test suites, the
coverage gate, the container build and the security scans (SAST `sast.yml`, SCA `sca.yml`, DAST
`dast.yml`) pass, and `README.md` describes what is now true. No test may
silently switch to a mock or a weaker substitute when the infrastructure it requires is missing.

Pull requests created by an agent start as Draft while incomplete, are marked Ready for Review once
CI represents their acceptance criteria, and then use GitHub Auto-Merge. Required checks, reviews
and resolved threads stay authoritative; Auto-Merge never bypasses them.

## 12. Usings, Namespaces and Documentation
`ImplicitUsings` is disabled. Every project declares every namespace it needs in one
`GlobalUsings.cs` containing nothing but `global using` directives; no other handwritten file has a
`using` directive (`UsingDirectiveRules`). Ambiguities are resolved once with a `global using`
alias. The test projects that host the application share `tests/TestInfrastructure/GlobalUsings.cs`.
Files use file-scoped namespaces that follow the folder.

The repository has exactly two Markdown files: this `AGENTS.md` (the rules) and `README.md` (what
the service does, how it is operated, what is open). No further Markdown files, trackers or ADR
files; history lives in Git and pull requests. Scripts under `scripts/` exist only because CI or the
`Dockerfile` executes them.
