# 02 — Architecture Overview

> The static view: what the moving parts are, and the rules that
> keep them from tangling. Companion to
> [`03-request-lifecycle.md`](./03-request-lifecycle.md), which
> follows one request through these parts.

## C4 Level 2 — Containers

The system is four runtime containers. Two are the app, two are
storage.

```mermaid
graph TB
    Browser["👤 Browser<br/><b>Angular 21 SPA</b><br/>standalone components, signals,<br/>JWT in sessionStorage"]

    subgraph API["<b>.NET 10 API</b> (ASP.NET Core)"]
        Controllers["Controllers<br/>11 × thin HTTP layer"]
        MW["Middleware<br/>Exception → CORS → AuthN → AuthZ"]
    end

    Cosmos[("🗄️ Cosmos DB Emulator<br/><b>Docker container</b><br/>9 containers")]
    Identity[("🗄️ SQLite file<br/><b>assetflow-identity.db</b><br/>users, roles, refresh tokens")]

    Browser -->|"/api/** over HTTP<br/>Bearer JWT"| MW
    MW --> Controllers
    Controllers -->|"EF Core Cosmos provider"| Cosmos
    Controllers -->|"EF Core SQLite provider"| Identity

    classDef store fill:#e8eef7,stroke:#4a6fa5
    class Cosmos,Identity store
```

**Why the API is separate from the browser.** The SPA is a static
bundle; the API holds the domain rules. Separating them is what
makes the Angular side replaceable — a mobile client or a CLI
would consume the same `/api/**` surface.

**Why there are two stores.** Cosmos can't model ASP.NET Core
Identity's schema (its `ConcurrencyStamp` is rejected as a
concurrency token — only `_etag` is allowed), so Identity lives on
SQLite while domain data lives on Cosmos. Full detail in
[`05-data-architecture.md`](./05-data-architecture.md).

## C4 Level 3 — Back-end components

```mermaid
graph TB
    subgraph APIproj["<b>AssetFlow.API</b>"]
        C["11 Controllers"]
        EM["ExceptionMiddleware"]
        Prog["Program.cs<br/>DI bootstrap"]
    end

    subgraph AppProj["<b>AssetFlow.Application</b>"]
        Cq["Commands + Queries<br/>27 records"]
        H["Handlers<br/>one per request"]
        V["Validators<br/>FluentValidation"]
        Beh["ValidationPipelineBehavior"]
        Dto["DTOs<br/>wire shapes"]
        Abs["Abstractions<br/>12 interfaces"]
    end

    subgraph InfraProj["<b>AssetFlow.Infrastructure</b>"]
        Repos["8 Repositories<br/>EF Core"]
        UoW["UnitOfWork"]
        Idn["Identity<br/>JWT, roles, policies"]
        DbCtx["AssetFlowDbContext<br/>+ audit override"]
        IdCtx["AssetFlowIdentityDbContext"]
        Boot["CosmosBootstrapper<br/>SeedData"]
    end

    subgraph DomProj["<b>AssetFlow.Domain</b>"]
        Ent["9 Entities"]
        VO["2 Value Objects"]
        Exc["6 Domain Exceptions"]
        Enums["7 Enums"]
        Idt["IDateTimeProvider"]
    end

    C --> Cq
    Cq --> H
    H --> Abs
    H --> Dto
    H --> Ent
    V --> Beh
    Beh --> H
    Repos -.implements.-> Abs
    UoW --> Repos
    Repos --> DbCtx
    Idn -.implements.-> Abs
    DomProj -.->|no dependencies| AppProj

    classDef dom fill:#eef7ec,stroke:#5a9e4d
    classDef app fill:#fdf3e6,stroke:#c98a2e
    classDef infra fill:#e8eef7,stroke:#4a6fa5
    classDef api fill:#f7e9ed,stroke:#a54a68
    class Ent,VO,Exc,Enums,Idt dom
    class Cq,H,V,Beh,Dto,Abs app
    class Repos,UoW,Idn,DbCtx,IdCtx,Boot infra
    class C,EM,Prog api
```

## The layering rules

Four projects, one direction of dependency. **Domain depends on
nothing** — not on the others, and not on a package.

| Project | May reference | Must not reference |
|---|---|---|
| `AssetFlow.Domain` | *(nothing but the BCL)* | Application, Infrastructure, API, EF Core, MediatR |
| `AssetFlow.Application` | Domain | Infrastructure, API, EF Core |
| `AssetFlow.Infrastructure` | Application, Domain | API |
| `AssetFlow.API` | Application, Infrastructure | — |
| `AssetFlow.Tests` | all four | — |

The actual `.csproj` graph:

```mermaid
graph LR
    API["AssetFlow.API"] --> INFRA["AssetFlow.Infrastructure"]
    API --> APP["AssetFlow.Application"]
    INFRA --> APP
    APP --> DOM["AssetFlow.Domain"]
    DOM["AssetFlow.Domain<br/><b>0 package references</b>"]
```

`AssetFlow.Domain` has **zero** `PackageReference` entries. It
doesn't know EF Core exists. That's the test: if the Domain ever
needs `IQueryable`, the layering has already broken.

### The two rules people actually break

1. **The Domain owns the interfaces.** `IAssetRepository` lives in
   `AssetFlow.Application.Abstractions`, *not* in Infrastructure.
   Application depends on the interface; Infrastructure implements
   it. That's dependency inversion, and it's what lets the unit
   tests substitute hand-written fakes (see decision #3 in
   [`08-decisions.md`](./08-decisions.md)).

2. **Entities never leave the Domain.** Controllers never return an
   `Asset`; they return a `AssetDetailDto`. A handler maps
   entity → DTO on the way out. This is why the wire format can
   change (it did — enums became strings in Pass D) without
   touching the domain model.

## The five moving parts inside Application

```mermaid
graph LR
    CmdQ["Command / Query<br/><i>record : IRequest&lt;T&gt;</i>"] --> Beh["ValidationPipelineBehavior"]
    Beh -->|"FluentValidation"| H["Handler"]
    H -->|"maps"| Dto["DTO"]
    H -->|"reads/writes"| Repo["Repository<br/><i>via IUnitOfWork</i>"]
    H -->|"domain rules"| Ent["Entity<br/><i>state machine</i>"]
```

| Part | Shape | Lives in |
|---|---|---|
| **Commands / Queries** | `record : IRequest<TResponse>` | `Application/Commands`, `Application/Queries` |
| **Handlers** | one class per request | `Application/Handlers` |
| **Validators** | FluentValidation, one per command | `Application/Validators` |
| **DTOs** | the wire shapes — never entities | `Application/Dtos` |
| **Abstractions** | the interfaces Infrastructure implements | `Application/Abstractions` |

### The validation pipeline

Every command and query passes through one behaviour before its
handler runs:

```mermaid
sequenceDiagram
    participant C as Controller
    participant S as MediatR Sender
    participant B as ValidationPipelineBehavior
    participant V as FluentValidation
    participant H as Handler

    C->>S: Send(new CreateAssetCommand(dto))
    S->>B: dispatch
    B->>V: ValidateAsync(request)
    alt validation fails
        V-->>B: ValidationException
        B-->>C: throws → 400 with field errors
    else valid
        V-->>B: ok
        B->>H: Handle(request, ct)
        H-->>C: TResponse
    end
```

`ValidationPipelineBehavior<,>` is registered once in
`ApplicationServiceExtensions`. Validators are auto-discovered by
`AddValidatorsFromAssembly`. A handler can therefore assume its
input is already validated — which is why handlers re-check
nothing.

## DI bootstrap

`Program.cs` is the composition root. It's the only place that
knows about both the Cosmos and SQLite paths.

```mermaid
sequenceDiagram
    participant P as Program.cs
    participant I as InfrastructureServiceExtensions
    participant A as ApplicationServiceExtensions
    participant J as IdentityServiceExtensions

    P->>P: AddOpenApi()
    P->>I: AddCosmosInfrastructure(connStr, dbName, identityConnStr)
    I->>I: AddDbContext<AssetFlowDbContext>(UseCosmos)
    I->>I: AddDbContext<AssetFlowIdentityDbContext>(UseSqlite)
    I->>I: AddScoped<IUnitOfWork, UnitOfWork>()
    I->>I: AddSingleton<IDateTimeProvider, SystemDateTimeProvider>()
    I->>J: AddAssetFlowIdentity()
    J->>J: AddIdentityCore<ApplicationUser>() + roles
    J->>J: AddEntityFrameworkStores<AssetFlowIdentityDbContext>()
    J->>J: AddScoped<IAuthTokenIssuer, AuthTokenIssuer>()
    J->>J: AddScoped<IUserContext, CurrentUserService>()
    P->>J: AddJwtAuthentication(jwtSettings)
    J->>J: AddAuthentication(JwtBearer) + 4 policies
    P->>A: AddApplicationServices()
    A->>A: AddMediatR + AddValidatorsFromAssembly
    A->>A: AddTransient<ValidationPipelineBehavior<,>>
    P->>P: AddControllers() + JsonStringEnumConverter
    P->>P: AddHostedService<CosmosBootstrapper>()
    P->>P: AddHostedService<SeedDataHostedService>()
    P->>P: AddHostedService<SeedUsersHostedService>()
```

Three `IHostedService`s run **in registration order**, and that
order matters:

1. **`CosmosBootstrapper`** — `EnsureCreatedAsync()` on the Cosmos
   database and the Identity SQLite schema. The Cosmos equivalent
   of `db.Database.Migrate()`.
2. **`SeedDataHostedService`** — reference data (categories,
   vendors, departments, employees, assets). Idempotent;
   Development/Testing only.
3. **`SeedUsersHostedService`** — Identity users and roles, linked
   to the `Employee` rows seeded in step 2 by employee number. Must
   run *after* step 2, or the link can't be resolved.

## The request pipeline

```mermaid
graph LR
    A["HTTP request"] --> B["ExceptionMiddleware"]
    B --> C["UseCors"]
    C --> D["UseAuthentication"]
    D --> E["UseAuthorization"]
    E --> F["Controller"]
    F --> G["MediatR dispatch"]
    G --> H["ValidationPipelineBehavior"]
    H --> I["Handler"]
    I --> J["IUnitOfWork → repository → EF Core"]
    J --> K["Cosmos / SQLite"]
```

The order is deliberate. **CORS before authentication** — a browser
preflight (`OPTIONS`) carries no credentials, so if authorization
ran first the `[Authorize]` filter would reject the preflight with
401 and the real request would never be sent.

## Front-end architecture

The Angular app is a standalone-component SPA with three zones.
State lives in component signals, not NgRx — a deliberate deviation
from the plan, argued in [`08-decisions.md`](./08-decisions.md).

```mermaid
graph TB
    subgraph Core["core/ — app-wide singletons"]
        AS["AuthService<br/><i>signal: currentUser</i>"]
        API["ApiService<br/><i>thin HttpClient wrapper</i>"]
        JI["jwtInterceptor"]
        EI["errorInterceptor"]
        AG["authGuard"]
        RG["roleGuard"]
    end

    subgraph Shared["shared/ — presentational"]
        SC["status-chip"]
        ES["empty-state"]
        RDP["relative-date pipe"]
        Role["role helpers<br/><i>hasRole, hasAtLeastRole</i>"]
    end

    subgraph Features["features/ — routed"]
        Login["login"]
        Shell["shell<br/><i>toolbar + sidenav</i>"]
        Dash["dashboard"]
        Assets["assets<br/><i>list + detail</i>"]
    end

    Core --> Features
    Shared --> Features

    classDef core fill:#e8eef7,stroke:#4a6fa5
    classDef shared fill:#eef7ec,stroke:#5a9e4d
    classDef feat fill:#fdf3e6,stroke:#c98a2e
    class AS,API,JI,EI,AG,RG core
    class SC,ES,RDP,Role shared
    class Login,Shell,Dash,Assets feat
```

**`core/`** holds singletons: the auth service (session in
`sessionStorage`, exposed as a signal), the HTTP client, the two
functional interceptors, and the two route guards.

**`shared/`** holds presentational pieces with no knowledge of the
API — components, a pipe, and the role helpers that mirror
`AuthorizationPolicies.cs`.

**`features/`** holds one folder per routed area, lazily loaded via
`loadComponent`. Each feature calls `ApiService`; none of them call
`HttpClient` directly, so the interceptors always apply.

### The interceptor order

```mermaid
graph LR
    Req["Request"] --> JI["jwtInterceptor"]
    JI -->|"adds Bearer token<br/>refreshes once on 401"| EI["errorInterceptor"]
    EI -->|"maps status → snackbar"| Srv["API"]
```

`jwtInterceptor` comes first because it owns the 401 → refresh →
retry cycle. `errorInterceptor` therefore never sees the original
401 — it only sees the final outcome.

## What is deliberately absent

| Not present | Why |
|---|---|
| **CQRS (separate read/write stores)** | MediatR gives request/command separation; a second store would be ceremony. |
| **Domain events** | The `AuditLog` override captures changes without an event bus. |
| **AutoMapper / MediatR.AutoMapper** | DTO mapping is explicit — a few lines, no runtime surprises. |
| **FluentValidation DI in the API project** | Registered once in Application, where the validators live. |
| **Repository base class** | Eight repositories, eight small classes. A shared base would hide more than it shared. |
| **Specification pattern** | Queries are simple filters; two methods with optional predicates beat a specification object. |
| **MediatR behaviors beyond validation** | One behaviour is enough to show the mechanism. |

## Related

- [`03-request-lifecycle.md`](./03-request-lifecycle.md) — one request, end to end
- [`04-domain-model.md`](./04-domain-model.md) — the nouns and their rules
- [`05-data-architecture.md`](./05-data-architecture.md) — containers, partition keys
- [`06-security-and-auth.md`](./06-security-and-auth.md) — JWT, claims, policies
- [`08-decisions.md`](./08-decisions.md) — why each of the above is the way it is
