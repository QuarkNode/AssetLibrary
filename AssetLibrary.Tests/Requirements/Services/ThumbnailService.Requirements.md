# ThumbnailService Software Requirements

**Document type:** SWE.1-derived functional requirements  
**Source:** `AssetLibrary.Services/Services/ThumbnailService.cs`

Each requirement is independently verifiable with controlled renderer, repository, and file-storage collaborators.

## Rendering and thumbnail persistence

- **TH-SWE1-001** Asset-thumbnail generation shall delegate the supplied renderer URL and model URL to the renderer and return its byte array result.
- **TH-SWE1-002** Project-thumbnail generation shall delegate the supplied renderer URL and model URL collection to the renderer and return its byte array result.
- **TH-SWE1-003** Saving an asset thumbnail shall retrieve the revision by the supplied identifier and throw `InvalidOperationException` if it is absent.
- **TH-SWE1-004** Saving an asset thumbnail shall validate it before saving; invalid input shall throw `InvalidDataException` and shall not save a file or persist revision changes.
- **TH-SWE1-005** For a valid asset thumbnail, the service shall reset its content stream position to zero and save the stream under `assets/{assetId}/thumbnails` using the supplied file name.
- **TH-SWE1-006** The service shall assign the returned path and a UTC generated time to the revision and save changes.
- **TH-SWE1-007** If revision persistence fails, the service shall request deletion of the newly saved thumbnail and rethrow the original failure.
- **TH-SWE1-008** After successful persistence, the service shall request deletion of a previous non-whitespace thumbnail path only when it differs from the new path.
- **TH-SWE1-009** Saving an asset thumbnail shall return the new path.
- **TH-SWE1-010** Saving a project thumbnail shall retrieve the project by identifier and throw `InvalidOperationException` if absent.
- **TH-SWE1-011** Project-thumbnail validation, stream reset, saving, persistence, failed-save cleanup, and old-thumbnail cleanup shall follow the corresponding behavior in TH-SWE1-004 through TH-SWE1-008, using `projects/{projectId}/thumbnails` and the project entity.
- **TH-SWE1-012** Saving a project thumbnail shall return the new path.
- **TH-SWE1-013** Clearing a project thumbnail shall retrieve the project and throw `InvalidOperationException` if absent.
- **TH-SWE1-014** Clearing shall null the project's thumbnail path and generated time and save changes.
- **TH-SWE1-015** After clearing succeeds, the service shall request deletion of the previous thumbnail only when its path is not null, empty, or whitespace.
- **TH-SWE1-016** Thumbnail-file validation shall be delegated to `IFileStorageService.IsValidThumbnailAsync`.
- **TH-SWE1-017** `DeleteThumbnail` shall return true without calling file storage for a null, empty, or whitespace path.
- **TH-SWE1-018** For a non-whitespace path, `DeleteThumbnail` shall return the result from file storage deletion.
