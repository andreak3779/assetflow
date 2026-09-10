# 01 — System Overview

> **Stub.** Full content lands in commit 2.

## What this will contain

The one-paragraph elevator pitch expanded. C4 Level 1 (system
context) diagram: AssetFlow as a black box, the actors
(administrator, manager, employee, auditor), the external
dependencies (Cosmos DB Emulator, JWT signing key, Angular
front-end). What's in scope (asset CRUD, assign/return, issues,
maintenance, dashboard, reports). What's out of scope
(production deploy, multi-tenancy, real OAuth, mobile clients,
notifications). Non-goals called out explicitly.

## What the system is

AssetFlow is a single-organisation asset-management API + web
front-end. It tracks physical assets (laptops, monitors, etc.)
through their full lifecycle: purchase → assign → return →
maintain → retire. It models the people side (employees,
departments, managers) and the workflow side (issues filed
against an asset, maintenance records, dashboard summaries for
each role).

## What the system is not

- Not a multi-tenant SaaS. One org, one database.
- Not a real-time collaboration tool. No WebSockets, no push.
- Not a production-deployed service. Runs locally only.
- Not a replacement for an actual IT asset-management platform.
  It's a portfolio sample designed to be read end-to-end.
