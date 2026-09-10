# 02 — Architecture Overview

> **Stub.** Full content lands in commit 2.

## What this will contain

C4 Level 2 (container) diagram showing the four runtime
containers: the .NET 10 API process, the Angular SPA, the
Cosmos DB Emulator, the (test-only) SQLite file. C4 Level 3
(component) diagram of the back-end, expanded to show the four
projects (Domain, Application, Infrastructure, API) and the
key components within each. The layering rules stated
explicitly: who can depend on whom. A small sequence diagram
of the DI bootstrap in `Program.cs`. The dependency-inversion
note: Domain owns the interfaces, Infrastructure implements
them, Application depends on the interfaces, the API wires the
concrete implementations.

## The layering rules (summary)

- `Domain` depends on nothing.
- `Application` depends on `Domain` only.
- `Infrastructure` depends on `Application` and `Domain`.
- `API` depends on `Application` and `Infrastructure` (and `Domain`
  transitively).
- `Tests` can depend on any project.

No back-references. No project skipping a layer. The rule is
enforced by the project references in the `.csproj` files and
the build will fail if a layer reaches across.

## The five "moving parts" inside Application

- **Commands** + **queries** (MediatR `IRequest<T>` shapes).
- **Handlers** (one class per command/query).
- **Validators** (FluentValidation; auto-discovered and run
  by `ValidationPipelineBehavior<,>` before the handler).
- **DTOs** (the wire shapes; never the entities).
- **Abstractions** (the interfaces the Infrastructure layer
  implements).
