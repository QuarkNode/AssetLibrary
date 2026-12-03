# AssetRepository — SWE.1 Software Requirements

## Scope
The repository provides asset lookups through `AssetLibraryDbContext`, applying ownership and soft-delete conditions as specified by each method.

## Requirements

- **AR-SWE1-001 — Detailed active asset lookup:** `GetDetailsForUserAsNoTrackingAsync` shall return the matching active asset owned by the requested user, with Project, Material, Owner, CurrentRevision, Revisions, and each revision's UploadedByUser available; otherwise it shall return null.
- **AR-SWE1-002 — Detailed lookup no tracking:** `GetDetailsForUserAsNoTrackingAsync` shall not track the returned asset.
- **AR-SWE1-003 — Active asset lookup no tracking:** `GetForUserAsNoTrackingAsync` shall return only an asset matching both the requested asset ID and owner ID with `IsDeleted == false`, without tracking it.
- **AR-SWE1-004 — Active asset/project/revision lookup:** `GetForUserWithProjectsAndCurrentRevisionAsNoTrackingAsync` shall return only an active asset owned by the requested user and include its Project and CurrentRevision; otherwise return null.
- **AR-SWE1-005 — Delete-view lookup:** `GetForDeleteViewModelAsync` shall return only an active asset owned by the requested user and include Project and CurrentRevision; otherwise return null.
- **AR-SWE1-006 — Tracked active asset lookup:** `GetForUserAsync` shall return only an active asset owned by the requested user and shall return a tracked entity when found.
- **AR-SWE1-007 — Active asset with revisions:** `GetWithRevisionsForUserAsync` shall return only an active asset owned by the requested user and include its Revisions; otherwise return null.
- **AR-SWE1-008 — Deleted asset with revisions:** `GetDeletedWithRevisionsForUserAsync` shall return only a deleted asset owned by the requested user and include its Revisions; otherwise return null.

## Verification
Use independently seeded in-memory databases to verify matching, wrong-owner, deleted/active, missing-ID and navigation-loading cases. Verify tracking behavior for no-tracking and tracked lookups.