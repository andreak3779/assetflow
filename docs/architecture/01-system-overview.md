# 01 — System Overview

> What AssetFlow is, who uses it, and — just as importantly —
> what it deliberately is **not**. Read this first: it sets the
> boundaries that the rest of the document set stays inside.

## The one-paragraph version

AssetFlow is a single-organisation asset-management API + web
front-end. It tracks physical assets (laptops, monitors, phones)
through their full lifecycle — purchase → assign → return →
maintain → retire — and models the two sides that make that
lifecycle possible: the people (employees, departments, managers)
and the workflow (issues filed against an asset, maintenance
records, role-scoped dashboards). It runs locally against the Azure
Cosmos DB Emulator in Docker, demonstrates Clean Architecture with
MediatR, FluentValidation, ASP.NET Core Identity + JWT and EF
Core 10's Cosmos provider, and is **designed to be read
end-to-end**. There is **no production deploy**.

## C4 Level 1 — System context

```mermaid
graph TB
    Admin["👤 Administrator<br/>Manages assets, vendors,<br/>employees, categories"]
    Manager["👤 Manager<br/>Assigns/returns assets for<br/>their direct reports"]
    Employee["👤 Employee<br/>Views their own<br/>assignments"]
    Auditor["👤 Auditor<br/>Read-only across<br/>the whole org"]

    AssetFlow["🏢 AssetFlow<br/>Asset-management system<br/>.NET 10 API + Angular SPA"]

    Cosmos[("🗄️ Azure Cosmos DB<br/>Emulator (Docker)<br/><i>domain data</i>")]
    Identity[("🗄️ SQLite<br/><i>Identity: users,<br/>roles, refresh tokens</i>")]
    Angular["🖥️ Angular 21 SPA<br/><i>browser</i>"]

    Admin -->|HTTPS + JWT| AssetFlow
    Manager -->|HTTPS + JWT| AssetFlow
    Employee -->|HTTPS + JWT| AssetFlow
    Auditor -->|HTTPS + JWT| AssetFlow

    AssetFlow -->|EF Core Cosmos provider| Cosmos
    AssetFlow -->|EF Core SQLite provider| Identity
    Angular -->|HTTP/JSON| AssetFlow
```

The browser is a separate container because the Angular app is a
deployable SPA — in production it would sit behind a CDN or a
Static Web App, talking to the API over HTTPS. Today it is served
by `ng serve` and reaches the API through a dev-server proxy.

Note the **two** data stores. That split is deliberate and
explained in [`05-data-architecture.md`](./05-data-architecture.md).

## Actors

| Actor | What they do | Role |
|---|---|---|
| **Administrator** | Creates and edits assets, vendors, categories, employees. Sees every report. | `Admin` |
| **Manager** | Assigns and returns assets for their direct reports. Schedules maintenance. Sees their team's dashboard scope. | `Manager` |
| **Employee** | Reads their own assignments. Files issues against assets they hold. | `Employee` |
| **Auditor** | Read-only across the whole org. Owns the reporting endpoints. | `Auditor` |

Roles are defined once, in `AssetFlow.Domain.Enums.UserRole`, and
mapped to ASP.NET Core Identity roles by name. Admin outranks every
other role — the Angular `hasAtLeastRole` helper encodes the same
hierarchy the backend's policies encode.

## In scope

- **Asset lifecycle** — create, update descriptive fields, assign,
  return, send to maintenance, retire, dispose. The status machine
  is enforced in the Domain layer, not the UI.
- **People and structure** — employees, departments, manager
  relationships, and the optional link from an Identity user to an
  `Employee` row (which is what makes role-scoped dashboards
  possible).
- **Reference data** — categories, vendors.
- **Issues** — filed against an asset, with priority and a
  lifecycle (`Open → InProgress → Resolved → Closed`).
- **Maintenance** — records with a type, cost, scheduled/completed
  dates, and a lifecycle (`Scheduled → InProgress → Completed`).
- **Reporting** — assets by status, warranty expiry, assignments by
  department, plus a role-scoped dashboard summary.
- **Audit trail** — every persisted change writes an append-only
  `AuditLog` row.
- **Angular front-end** — login, app shell, dashboard, asset list
  and detail.

## Out of scope

These are not oversights. They are the edges of the portfolio
sample.

| Not included | Why |
|---|---|
| **Production deployment** | Runs locally only. No Azure subscription, no App Service, no managed Cosmos. |
| **Multi-tenancy** | One organisation, one database. No tenant column, no tenant-scoped partition keys. |
| **Real OAuth / OpenID Connect** | A symmetric-key JWT issued by the app itself. No external IdP. |
| **Email / push notifications** | Issue and assignment events don't notify anyone. |
| **File attachments** | No blob storage for purchase receipts or warranty documents. |
| **Reporting exports (CSV/PDF)** | Reports are JSON only. |
| **Mobile clients** | Angular SPA only. |
| **Realtime updates** | No WebSockets, no SignalR, no push. The UI is request/response. |
| **Asset lifecycle automation** | Warranty expiry is *reported*, not acted on. |
| **Financial / depreciation tracking** | Purchase cost is stored, not depreciated. |

## Non-goals

Three things AssetFlow is explicitly **not trying** to be:

1. **A replacement for a real IT asset-management platform.**
   ServiceNow, AssetWorks and friends have decade of
   institutional depth. AssetFlow demonstrates the *shape* of such
   a system — its layering, its domain model, its authorization
   model — in a few thousand lines you can read in an afternoon.

2. **A production service.** No SLAs, no HA, no on-call. The
   Cosmos DB Emulator is the target; a real Cosmos account would
   work with the same connection-string shape but is explicitly
   out of scope.

3. **A framework or a library.** Every abstraction here earns its
   place by being used *by this application*. No speculative
   genericity — if a repository method has no caller, it gets
   removed (see decision #7 in [`08-decisions.md`](./08-decisions.md)).

## Reading paths

| If you want to… | Go to |
|---|---|
| Run it | [`00-getting-started.md`](./00-getting-started.md) |
| Understand the layering | [`02-architecture-overview.md`](./02-architecture-overview.md) |
| Trace one request | [`03-request-lifecycle.md`](./03-request-lifecycle.md) |
| Understand the domain | [`04-domain-model.md`](./04-domain-model.md) |
| Understand the storage | [`05-data-architecture.md`](./05-data-architecture.md) |
| Understand the auth model | [`06-security-and-auth.md`](./06-security-and-auth.md) |
| Build and test | [`07-development-and-ci.md`](./07-development-and-ci.md) |
| Know *why* | [`08-decisions.md`](./08-decisions.md) |

## Where the truth lives

The code on `main` wins every argument. This document set is the
architect's view of it; where they disagree, the code is right
and the doc is a bug.
