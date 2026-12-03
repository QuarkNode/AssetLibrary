# ProjectRepository — SWE.1 Software Requirements

## Scope
The repository provides project counts, existence checks, project queries, and project detail/path lookups through `AssetLibraryDbContext`.

## Requirements

- **PR-SWE1-001 — Count active projects by owner:** `CountByOwnerAsync` shall count only non-deleted projects for the requested owner.
- **PR-SWE1-002 — Active project existence:** `ExistsAndBelongsToUserAsync` shall return true only for the specified project owned by the user and not deleted.
- **PR-SWE1-003 — All active projects:** `GetAllExistingAsNoTrackingAsync` shall return all non-deleted projects without tracking.
- **PR-SWE1-004 — Deleted projects for owner:** `GetSoftDeletedProjectsByUserIdAsNoTrackingAsync` shall return only deleted projects owned by the user, include Assets, and not track returned entities.
- **PR-SWE1-005 — Active projects ordered by name:** `GetByUserIdAndOrderedByNameAsNoTrackingAsync` shall return only active projects owned by the user, ordered by ProjectName ascending, include Assets, and not track returned entities.
- **PR-SWE1-006 — Active project lookup:** `GetByIdAndUserAsync` shall return the matching active project for the owner and include Assets; otherwise return null.
- **PR-SWE1-007 — Deleted project lookup:** `GetDeletedByIdAndUserAsync` shall return the matching deleted project for the owner and include Assets; otherwise return null.
- **PR-SWE1-008 — Active project by ID:** `GetByIdAsNoTrackingAsync` shall return the matching non-deleted project without tracking, or null.
- **PR-SWE1-009 — Deleted project details:** `GetDeletedProjectDetailsByIdAsNoTrackingAsync` shall return only the matching deleted project owned by the user, with Owner, Assets, each Asset's Revisions and Material, and CurrentRevision available; otherwise null. It shall not track results.
- **PR-SWE1-010 — Active project details:** `GetProjectDetailsByIdAsNoTrackingAsync` shall return only the matching active project with Owner, Assets, each Asset's Material and CurrentRevision available; otherwise null. It shall not track results.
- **PR-SWE1-011 — Model paths:** `GetModelPathsAsync` shall return the file paths of current revisions of non-deleted assets for the matching active project and owner. It shall return null when the project does not match or is deleted.
- **PR-SWE1-012 — Project name:** `GetProjectNameAsNoTrackingAsync` shall return the name only for the matching active project owned by the user, or null when no match exists.
- **PR-SWE1-013 — Deleted project with revisions:** `GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync` shall return the matching deleted project owned by the user with Assets and their Revisions available, or null.
- **PR-SWE1-014 — Project for thumbnail update:** `GetForThumbnailUpdateAsync` shall return the project by ID as a tracked entity, or null when absent.
- **PR-SWE1-015 — Active project details for owner:** `GetProjectDetailsByIdAndUserAsNoTrackingAsync` shall return only the matching active project owned by the user with Owner, Assets, each Asset's Material, and CurrentRevision available; otherwise null. It shall not track results.

## Verification
Use isolated seeded in-memory databases to check ownership, deletion state, ordering, counts, null/empty results, navigation loading, model-path selection, and tracking behavior.