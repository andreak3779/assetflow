# AssetFlow — Architecture

> The system view. **Source of truth = the code on `main`.** This
> document set is the architect-onboarding read; the code is the
> implementation; the existing `docs/AssetFlow_STATUS.md` is the
> phase-by-phase progress log; `docs/AssetFlow_Project_Plan.md` is
> the original long plan.

## 30-second elevator pitch

AssetFlow is a portfolio-grade asset-management API + Angular
front-end that runs locally against the Azure Cosmos DB Emulator
in Docker. It demonstrates Clean Architecture (Domain →
Application → Infrastructure → API) with DDD-style domain
modelling, MediatR for command/query dispatch, FluentValidation
for input validation, ASP.NET Core Identity + JWT for
auth, EF Core 10 with the Cosmos provider for persistence, and an
append-only `AuditLog` that records every change via a
`SaveChangesAsync` override. There is **no production deploy** —
it's a single-machine sample, designed to be read end-to-end.

## Reading order

If you have 30 minutes:

1. **This page** (you're here).
2. [`00-getting-started.md`](./00-getting-started.md) — run it; prove
   it works; the rest of the docs will land better once you've seen
   the moving parts.
3. [`01-system-overview.md`](./01-system-overview.md) — the system
   context, what's in scope and what isn't.

If you have a few hours:

1. The above, then in order:
2. [`02-architecture-overview.md`](./02-architecture-overview.md) —
   the layering rules + the container/component view of the
   back-end.
3. [`03-request-lifecycle.md`](./03-request-lifecycle.md) — what
   happens to a single HTTP request, end to end.
4. [`04-domain-model.md`](./04-domain-model.md) — entities,
   relationships, state machines.
5. [`05-data-architecture.md`](./05-data-architecture.md) — Cosmos
   containers, partition keys, the identity split, the audit
   override.
6. [`06-security-and-auth.md`](./06-security-and-auth.md) — JWT,
   claims, policies.
7. [`07-development-and-ci.md`](./07-development-and-ci.md) — build,
   test, the `workflow_dispatch`-only CI posture.
8. [`08-decisions.md`](./08-decisions.md) — condensed ADRs: why we
   did X over Y.

## The documents

| # | File | What it answers |
|---|---|---|
| 00 | [getting-started](./00-getting-started.md) | "How do I run this in 10 commands?" |
| 01 | [system-overview](./01-system-overview.md) | "What is the system, what isn't it, who's it for?" |
| 02 | [architecture-overview](./02-architecture-overview.md) | "How do the moving parts fit? What are the layering rules?" |
| 03 | [request-lifecycle](./03-request-lifecycle.md) | "What happens to one HTTP request, end to end?" |
| 04 | [domain-model](./04-domain-model.md) | "What are the nouns? What rules do they obey?" |
| 05 | [data-architecture](./05-data-architecture.md) | "Where does data live? How is it partitioned? What about the test path?" |
| 06 | [security-and-auth](./06-security-and-auth.md) | "How does auth work? What policies are there?" |
| 07 | [development-and-ci](./07-development-and-ci.md) | "How do I build, test, ship? Why is CI manual-only?" |
| 08 | [decisions](./08-decisions.md) | "Why did we pick Cosmos / hand-rolled fakes / RFC 9110 409 / global string-enum converter / hard-requirement on `RequireUserId()`?" |

## Conventions used across these docs

- **Diagrams are Mermaid**, embedded directly in Markdown. They
  render on GitHub, in VS Code's Markdown preview, and in any
  Mermaid-aware tool. No external image assets to drift out of
  sync.
- **C4 numbering** (L1, L2, L3) is used for the static
  architecture diagrams so the levels are discoverable across
  documents.
- **No document > 400 lines.** If a topic needs more, it gets
  split. This keeps each doc readable in 5–10 minutes. (The
  original limit was 300; the reference docs grew past it because
  the diagram and table content they carry earns the length. The
  limit was raised rather than the content padded out.)
- **Source-of-truth hierarchy:**
  1. The code on `main` (always wins on disputes).
  2. This document set (architect's view).
  3. `docs/AssetFlow_STATUS.md` (per-phase progress).
  4. `docs/AssetFlow_Project_Plan.md` (original long plan; historical).

## Update protocol

Any change that affects the architecture (new layer, new external
dependency, new policy, new container, new state transition)
updates the relevant doc in the same PR. The CI gate doesn't
enforce this — manual discipline, like the rest of the workflow.

## Related project docs (not architecture)

These exist alongside this directory and serve different
audiences. They are not moved or rewritten by this set.

- [`../AssetFlow_STATUS.md`](../AssetFlow_STATUS.md) — per-phase
  progress log, prioritised backlog, known bugs.
- [`../AssetFlow_Project_Plan.md`](../AssetFlow_Project_Plan.md) —
  the original 970-line plan; historical reference.
- [`../AssetFlow_P4_Angular_Plan.md`](../AssetFlow_P4_Angular_Plan.md)
  and the per-feature P4 designs — the Angular work contract
  and feature specs.
- [`../AssetFlow_Week_*.md`](../) — weekly rhythm notes from
  the early phases; retrospective flavour.
- [`../../README.md`](../../README.md) — repo-root README; stack
  table, project structure, local runtime quick start.
