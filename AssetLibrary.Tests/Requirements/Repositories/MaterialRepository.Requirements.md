# MaterialRepository — SWE.1 Software Requirements

## Scope
The repository provides access to material records using `AssetLibraryDbContext`.

## Requirements

- **MR-SWE1-001 — Retrieve all materials:** `GetAllAsync` shall return every material record in the database.
- **MR-SWE1-002 — No tracking:** `GetAllAsync` shall return material entities that are not tracked by the current DbContext.
- **MR-SWE1-003 — Empty result:** `GetAllAsync` shall return an empty list when no material records exist.

## Verification
Verify results, empty-database behavior, and EF change-tracker state using an isolated database per test.