# AssetService Software Requirements

**Document type:** SWE.1-derived functional requirements  
**Source:** `AssetLibrary.Services/Services/AssetService.cs`  
**Scope:** Observable behavior of `AssetService` and its interactions with supplied collaborators.

## Verification guidance

Each requirement has a unique identifier and is intended to be independently verifiable in unit tests. Use controlled repository, file-storage, thumbnail, and logging collaborators. For generated timestamps, verify that values are UTC and fall within the operation's execution interval. Verify repository behavior only to the extent that `AssetService` invokes it and handles its result; repository internals are outside this document's scope.

## Asset details and file view models

- **AS-SWE1-001** The asset-details operation shall request asset details using the supplied asset and user identifiers.
- **AS-SWE1-002** If the asset-details query returns no asset, the service shall return null.
- **AS-SWE1-003** For a returned asset, the service shall map its identifier, name, part number, description, status, creation time, and current revision identifier to `AssetDetailsViewModel`.
- **AS-SWE1-004** The service shall map project identifier and name, material name, and current revision number when the corresponding navigation data is available; otherwise, it shall map null for those values.
- **AS-SWE1-005** The service shall map the asset owner's first and last names joined by one space when an owner is available; otherwise, it shall map a null owner name.
- **AS-SWE1-006** The service shall map the asset's revisions in descending revision-number order.
- **AS-SWE1-007** For each revision, the service shall map its identifier, revision number, upload time, file size, and change notes.
- **AS-SWE1-008** For each revision, the service shall map the uploader's first and last names joined by one space when the uploader is available; otherwise, it shall map a null uploader name.
- **AS-SWE1-009** The delete-asset form operation shall request the asset using the supplied asset and user identifiers and return null when no asset is found.
- **AS-SWE1-010** For a returned asset, the delete-asset form result shall contain its identifier, name, project identifier, project name, and current revision thumbnail path; the thumbnail path shall be null when there is no current revision.
- **AS-SWE1-011** The revision-file operation shall request a revision using the supplied revision and user identifiers and return null when no revision is found.
- **AS-SWE1-012** For a returned revision, the revision-file result shall contain revision identifier, associated asset identifier, file path, original file name, and file extension.
- **AS-SWE1-013** In the revision-file result, a null thumbnail path shall be represented as an empty string.
- **AS-SWE1-014** The current-revision-file operation shall request the current revision using the supplied asset and user identifiers and return null when no revision is found.
- **AS-SWE1-015** For a returned current revision, the current-revision-file result shall contain its revision identifier, asset identifier, file path, original file name, and file extension; a null thumbnail path shall be represented as an empty string.

## Revision deletion and creation

- **AS-SWE1-016** The revision-deletion operation shall request the revision using the supplied revision and user identifiers and return null without removing or saving anything when no revision is found.
- **AS-SWE1-017** When deleting the asset's current revision, the service shall request the previous revision for the associated asset, assign that result as the asset's current revision, and set the current revision identifier to the previous revision identifier or null when no previous revision exists.
- **AS-SWE1-018** When deleting a non-current revision, the service shall not request or change the asset's current revision.
- **AS-SWE1-019** For a found revision, the service shall remove the revision, save changes, and return the revision's file path; it shall not delete the file itself as part of this operation.
- **AS-SWE1-020** The add-revision form operation shall request the asset using the supplied asset and user identifiers and return null if no asset is found.
- **AS-SWE1-021** For a found asset, the add-revision form result shall contain the asset identifier, project identifier, and asset name.
- **AS-SWE1-022** The service shall request the revision-number value for the asset and assign one greater than that value to the add-revision form result, treating a null repository value as zero.
- **AS-SWE1-023** The revision-creation operation shall request the asset using the supplied asset and user identifiers and return false without saving an uploaded file when no asset is found.
- **AS-SWE1-024** For a found asset, the service shall obtain the next revision number using the behavior specified in AS-SWE1-022 and save the uploaded file in the `assets/{asset identifier}` subfolder.
- **AS-SWE1-025** The service shall create a revision using the returned file path, lowercase file extension, uploaded file basename and size, calculated revision number, supplied user as uploader, current UTC upload time, and supplied change notes.
- **AS-SWE1-026** The service shall add the revision, set it as the asset's current revision, assign the asset a UTC update time, and save changes.
- **AS-SWE1-027** If saving changes during revision creation throws an exception, the service shall request deletion of the newly saved file and rethrow the exception.
- **AS-SWE1-028** When a thumbnail is supplied for revision creation, the service shall request thumbnail storage using the created revision identifier.
- **AS-SWE1-029** If thumbnail storage throws an exception, the service shall log a warning containing the revision identifier and shall not propagate that thumbnail exception.
- **AS-SWE1-030** If no thumbnail is supplied for revision creation, the service shall not request thumbnail storage.

## Asset editing and selection lists

- **AS-SWE1-031** The edit-form operation shall request the asset using the supplied asset and user identifiers and return null without requesting materials or projects when no asset is found.
- **AS-SWE1-032** For a found asset, the edit-form result shall map asset identifier, name, description, material identifier, part number, and project identifier.
- **AS-SWE1-033** For a found asset, the service shall request all materials and existing projects to populate the edit form.
- **AS-SWE1-034** The edit-form material list shall represent each material with its identifier formatted as a string for `Value` and its name for `Text`.
- **AS-SWE1-035** The edit-form project list shall include only projects owned by the supplied user that are not deleted, with each represented by its identifier formatted as a string for `Value` and its name for `Text`.
- **AS-SWE1-036** The asset-edit operation shall request the asset using the supplied asset and user identifiers and return false without saving changes when no asset is found.
- **AS-SWE1-037** If the requested project does not belong to the supplied user or does not exist according to the project repository, the asset-edit operation shall return false without modifying or saving the asset.
- **AS-SWE1-038** If the asset and project are found, the service shall update the asset's part number, name, description, material identifier, project identifier, and UTC update time, save changes, and return true.
- **AS-SWE1-039** The materials-list operation shall request all materials and return each as a selection item with the material identifier formatted as a string for `Value` and material name for `Text`.
- **AS-SWE1-040** The projects-list operation shall request existing projects and return selection items only for projects owned by the supplied user that are not deleted, with project identifier formatted as a string for `Value` and project name for `Text`.

## Replacing an asset file

- **AS-SWE1-041** The replace-file form operation shall request the asset using the supplied asset and user identifiers and return null when no asset is found.
- **AS-SWE1-042** For a found asset, the replace-file form result shall contain the asset identifier and name.
- **AS-SWE1-043** The file-replacement operation shall request the asset and its revisions using the supplied asset and user identifiers and return false without saving a new file when no asset is found.
- **AS-SWE1-044** For a found asset, the service shall retain the existing revision file paths and the non-empty thumbnail paths before saving the replacement file in the `assets/{asset identifier}` subfolder.
- **AS-SWE1-045** After saving the replacement file, the service shall clear the asset's current revision identifier and save that change before removing the old revisions.
- **AS-SWE1-046** The service shall remove the old revisions, create a revision numbered 1 for the replacement file using its lowercase extension, basename, size, supplied user as uploader, UTC upload time, and change note `Initial revision [File Replaced]`, and set the new revision as current.
- **AS-SWE1-047** The service shall assign the asset a UTC update time and save the replacement revision.
- **AS-SWE1-048** If a thumbnail is supplied for replacement, the service shall request storage for the new revision; a thumbnail-storage exception shall be logged and suppressed as specified in AS-SWE1-029.
- **AS-SWE1-049** If an exception occurs during the replacement persistence sequence, the service shall request deletion of the newly saved replacement file and rethrow the exception.
- **AS-SWE1-050** Only after the replacement persistence sequence succeeds, the service shall request deletion of every prior revision file and every retained non-empty prior thumbnail path.
- **AS-SWE1-051** The file-replacement operation shall return true after the replacement persistence sequence succeeds, regardless of the boolean results returned by deletion of the prior files or thumbnails.

## Permanent asset deletion

- **AS-SWE1-052** The permanent-delete operation shall request the asset and its revisions using the supplied asset and user identifiers and return false without deleting files or changing database state when no asset is found.
- **AS-SWE1-053** For a found asset, the service shall request deletion of every revision file and every revision thumbnail path that is not null, empty, or whitespace.
- **AS-SWE1-054** The service shall attempt deletion of all collected revision files and thumbnails, even if an earlier deletion request returns false.
- **AS-SWE1-055** If any file or thumbnail deletion returns false, the service shall return false without clearing the current revision identifier, removing revisions or the asset, or saving database changes.
- **AS-SWE1-056** If all file and thumbnail deletion requests succeed, the service shall clear the asset's current revision identifier and save changes before removing its revisions and the asset.
- **AS-SWE1-057** After clearing and saving the current revision identifier, the service shall remove all revisions, remove the asset, save changes, and return true.
