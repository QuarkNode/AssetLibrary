ProjectService Software Requirements
====================================

Document type: SWE.1-derived functional requirements
Source: AssetLibrary.Services/Services/ProjectService.cs
Scope: Observable behavior of ProjectService and its interactions with supplied collaborators.

Verification guidance
---------------------
Each requirement has a unique identifier and is intended to be independently verifiable in unit tests. Tests should use controlled repository, storage, thumbnail, and logging collaborators. For generated timestamps, verify that values are set within the operation's execution interval and, where specified, are shared by related entities. Do not infer behavior of collaborators beyond the calls and results described here.

Project details
---------------
PS-SWE1-001 The service shall request project details using both the supplied project identifier and user identifier.
PS-SWE1-002 If the project-details query returns no project, the service shall return null.
PS-SWE1-003 If the returned project has a null Assets collection, the service shall throw an Exception.
PS-SWE1-004 If the returned Assets collection contains a null asset, the service shall throw an Exception.
PS-SWE1-005 For a project with a valid Assets collection, the service shall map the project's identifier, owner identifier, name, description, owner's first and last names, creation time, and status to ProjectDetailsViewModel.
PS-SWE1-006 The project details result shall omit assets marked deleted and preserve the source order of the remaining assets.
PS-SWE1-007 For each included asset, the service shall map its identifier, part number, name, and status to an AssetCardViewModel and set IsDeleted to false.
PS-SWE1-008 For each included asset, the service shall map the material name, current revision number, and thumbnail path when available; each of these values shall be null when its corresponding navigation value is absent.

Upload form models
------------------
PS-SWE1-009 The upload-asset form operation shall request the supplied user's projects using the ordered-by-name query and request all materials.
PS-SWE1-010 The upload-asset form result shall represent each project as a SelectListItem whose Value is the project identifier formatted as a string and whose Text is the project name.
PS-SWE1-011 The upload-asset form result shall represent each material as a SelectListItem whose Value is the material identifier formatted as a string and whose Text is the material name.
PS-SWE1-012 The add-asset form operation shall request all materials, copy the supplied route identifier and project name into the result, and represent materials using the mapping defined in PS-SWE1-011.

Upload asset to a specified project
-----------------------------------
PS-SWE1-013 Before creating an asset for the add-asset form, the service shall verify that the supplied user owns the specified project.
PS-SWE1-014 If the user does not own the specified project, the service shall throw InvalidOperationException and shall not create an asset or save an uploaded file.
PS-SWE1-015 If ownership is verified, the service shall create an asset using the supplied project, part number, asset name, description, and material identifier; set its owner to the supplied user; set its status to Draft; set its current revision identifier to null initially; and assign a UTC creation time.
PS-SWE1-016 The service shall persist the new asset before saving its uploaded file.
PS-SWE1-017 The service shall save the uploaded file in the assets/{asset identifier} subfolder and use the returned relative path for the initial revision.
PS-SWE1-018 The initial revision shall reference the new asset, record the uploaded file size and basename, use the file extension converted to lowercase, have revision number 1, record the supplied user as uploader, have a UTC upload time, and use the change note "Initial upload".
PS-SWE1-019 The service shall persist the initial revision, assign its identifier as the asset's current revision identifier, and persist that assignment.
PS-SWE1-020 If a thumbnail is supplied, the service shall ask the thumbnail service to save it for the initial revision.
PS-SWE1-021 If no thumbnail is supplied, the service shall not ask the thumbnail service to save one.
PS-SWE1-022 If saving a thumbnail throws an Exception, the service shall log a warning containing the revision identifier and shall not propagate that exception to the caller.

Upload asset with optional new project
--------------------------------------
PS-SWE1-023 When the upload form requests a new project, the service shall obtain the count of projects owned by the supplied user before creating the project.
PS-SWE1-024 If the user's project count is greater than or equal to the configured project maximum, the service shall throw ProjectLimitExceededException containing that configured maximum and shall not create a project or asset.
PS-SWE1-025 If the project limit is not reached, the service shall create and persist a Draft project using the supplied new project name and description, the supplied user as owner, and a UTC creation time.
PS-SWE1-026 When the upload form selects an existing project, the service shall verify that the supplied user owns it before creating an asset.
PS-SWE1-027 If the selected project is not owned by the supplied user, the service shall throw InvalidOperationException and shall not create an asset or save an uploaded file.
PS-SWE1-028 For either accepted project path, the service shall create and persist a Draft asset using the form's part number, asset name, description, and material identifier, the supplied user as owner, and the selected or newly created project identifier.
PS-SWE1-029 The service shall save the uploaded asset file and create its initial revision according to PS-SWE1-017 through PS-SWE1-019.
PS-SWE1-030 The service shall process the optional thumbnail according to PS-SWE1-020 through PS-SWE1-022.
PS-SWE1-031 On successful completion, the service shall return the project identifier associated with the newly created asset.

Project name and model paths
----------------------------
PS-SWE1-032 The project-name operation shall return the result of the repository query made with the supplied project and user identifiers, including null when no name is returned.
PS-SWE1-033 The model-paths operation shall return the repository result for the supplied project and user identifiers, including null when the repository returns null.

Project deletion
----------------
PS-SWE1-034 The service shall look up a project using both the supplied project identifier and user identifier.
PS-SWE1-035 If no matching project is returned, the service shall return false and shall not save changes.
PS-SWE1-036 If a matching project is returned, the service shall mark it deleted and assign a UTC deletion time.
PS-SWE1-037 When deleting a project, the service shall mark each associated asset that is not already deleted as deleted and assign it the same deletion time as the project.
PS-SWE1-038 When deleting a project, the service shall leave already-deleted assets unchanged, save the changes, and return true.

Project editing
---------------
PS-SWE1-039 The edit-form operation shall look up a project using both the supplied project identifier and user identifier and return null if no matching project is found.
PS-SWE1-040 For a matching project, the edit-form result shall contain its identifier, name, description, and status.
PS-SWE1-041 The edit operation shall look up a project using the identifier in the supplied model and the supplied user identifier.
PS-SWE1-042 If no matching project is found during editing, the service shall return false and shall not save changes.
PS-SWE1-043 If a matching project is found, the service shall update its name, description, and status from the supplied model, assign a UTC update time, and save the changes.
PS-SWE1-044 After successfully updating a project, the service shall return true.
