# RevisionRepository — SWE.1 Software Requirements

## Scope
The repository provides revision lookups and revision-number queries through `AssetLibraryDbContext`.

## Requirements

- **RR-SWE1-001 — Current revision for active user asset:** `GetCurrentForAssetUserAsNoTrackingAsync` shall return a revision only when it belongs to the requested asset, the asset is owned by the user, the asset is not deleted, and the revision ID matches the asset's CurrentRevisionId; otherwise return null. The result shall not be tracked.
- **RR-SWE1-002 — Current revision for deleted asset:** `GetCurrentRevisionForDeletedAssetAsync` shall return a revision only when it is the current revision of a deleted asset whose project is also deleted and owned by the requested user; otherwise return null. The result shall not be tracked.
- **RR-SWE1-003 — Revision for deleted asset:** `GetForDeletedAssetByUserAsync` shall return a revision only when it belongs to a deleted asset in a deleted project owned by the requested user; otherwise return null. The result shall not be tracked.
- **RR-SWE1-004 — Revision for thumbnail update:** `GetForThumbnailUpdateAsync` shall return the revision by ID as a tracked entity, or null if absent.
- **RR-SWE1-005 — Active asset revision lookup:** `GetForUserAsNoTrackingAsync` shall return a revision only when its ID matches, its asset belongs to the user, and the asset is not deleted; otherwise return null. The result shall not be tracked.
- **RR-SWE1-006 — Revision with asset:** `GetForUserWithAssetAsync` shall return a revision only when its ID matches, its asset belongs to the user, and the asset is not deleted; it shall include the Asset and return a tracked entity. Otherwise return null.
- **RR-SWE1-007 — Next revision number:** `GetNextRevisionNumberAsync` shall return the maximum RevisionNumber for the specified asset, or null when the asset has no revisions.
- **RR-SWE1-008 — Previous revision:** `GetPreviousForAssetAsync` shall return the revision for the specified asset, excluding the given revision ID, with the highest remaining RevisionNumber; it shall return null when no candidate exists.

## Verification
Use isolated seeded in-memory databases. Check filtering boundaries, related navigation availability, tracking behavior where specified, nullable maximum behavior, and descending revision selection.