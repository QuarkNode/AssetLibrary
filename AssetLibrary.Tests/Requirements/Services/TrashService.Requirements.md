# TrashService Software Requirements

**Document type:** SWE.1-derived functional requirements  
**Source:** `AssetLibrary.Services/Services/TrashService.cs`

Each requirement is independently verifiable with controlled repositories, file storage, and thumbnail collaborators. Repository internals are outside this scope.

## Deleted project queries

- **TR-SWE1-001** Deleted-project details shall be requested with the supplied project and user identifiers; if absent, the service shall return null.
- **TR-SWE1-002** For an existing deleted project, the details result shall map project identifier, name, description, owner first and last names, status, creation and deletion times, thumbnail path, and assets.
- **TR-SWE1-003** Each returned asset card shall contain the project and asset identifiers, asset name, status, part number, material name, current revision number, and current revision thumbnail path when available.
- **TR-SWE1-004** Each asset card in deleted-project details shall have `IsDeleted` set to true and revision count equal to the number of revisions, or zero when the revision collection is null.
- **TR-SWE1-005** The deleted-project list query shall use the supplied user identifier and map each project to identifier, name, thumbnail URL, and its asset collection count.
- **TR-SWE1-006** Deleted-project list results shall preserve the order returned by the repository.
- **TR-SWE1-007** The deleted asset current-revision file query shall use supplied asset and user identifiers and return null when no revision is found.
- **TR-SWE1-008** For a found current revision, the result shall map revision and asset identifiers, file path, original file name, and extension; null thumbnail path shall map to an empty string.
- **TR-SWE1-009** The deleted revision-file query shall use supplied revision and user identifiers and return null when no revision is found.
- **TR-SWE1-010** For a found deleted revision, the result shall map revision and asset identifiers, file path, thumbnail path, original file name, and extension.

## Restore and permanent deletion

- **TR-SWE1-011** Restore shall return false without saving when the deleted-project lookup returns null.
- **TR-SWE1-012** Restore shall mark a found project as not deleted, clear its deletion time, mark every associated asset as not deleted, clear each asset deletion time, save changes, and return true.
- **TR-SWE1-013** Permanent project deletion shall return false without file deletion or database changes when the deleted-project lookup returns null.
- **TR-SWE1-014** For a found project, permanent deletion shall collect every revision file path, every non-empty revision thumbnail path, and the project thumbnail path when it is not null, empty, or whitespace.
- **TR-SWE1-015** Permanent project deletion shall attempt deletion of all collected revision files and thumbnails, even after an earlier deletion returns false.
- **TR-SWE1-016** If any collected file or thumbnail deletion returns false, the service shall return false without saving or removing database entities.
- **TR-SWE1-017** If all file deletions succeed, the service shall clear the current revision identifier on every project asset and save changes before removing entities.
- **TR-SWE1-018** After that save, the service shall remove all revisions, all assets, and the project, save changes again, and return true.
- **TR-SWE1-019** Permanent asset deletion shall return false without file deletion or database changes when the deleted-asset lookup returns null.
- **TR-SWE1-020** For a found asset, permanent deletion shall request deletion of every revision file and every revision thumbnail path, including null or empty thumbnail values passed to the thumbnail collaborator.
- **TR-SWE1-021** Permanent asset deletion shall attempt all file and thumbnail deletions even if an earlier deletion returns false.
- **TR-SWE1-022** If any deletion returns false, permanent asset deletion shall return false without saving or removing database entities.
- **TR-SWE1-023** If all deletions succeed, the service shall clear the asset current revision identifier and save before removing revisions and the asset.
- **TR-SWE1-024** After removing revisions and the asset, the service shall save changes again and return true.
