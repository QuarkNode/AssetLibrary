# HomeService Software Requirements

**Document type:** SWE.1-derived functional requirements  
**Source:** `AssetLibrary.Services/Services/HomeService.cs`  
**Scope:** Observable behavior of `HomeService.GetHomeViewModelAsync` and its interaction with `IProjectRepository`.

## Verification guidance

Each requirement has a unique identifier and is intended to be independently verifiable in unit tests. Use a controlled project repository. Requirements describe only behavior implemented by `HomeService`; repository query internals are outside this scope.

## Home view model

- **HS-SWE1-001** The home-view-model operation shall return a non-null `HomeViewModel` for both authenticated and unauthenticated callers.
- **HS-SWE1-002** If the supplied user identifier is null, the service shall return a view model with `IsLoggedIn` false, an empty project list, and a project count of zero.
- **HS-SWE1-003** If the supplied user identifier is null, the service shall not query the project repository.
- **HS-SWE1-004** If the supplied user identifier has a value, the service shall set `IsLoggedIn` to true.
- **HS-SWE1-005** If the supplied user identifier has a value, the service shall request that user's projects using the repository's ordered-by-name query.
- **HS-SWE1-006** For each returned project, the service shall create one `ProjectCardViewModel` containing the project's identifier, name, and thumbnail path.
- **HS-SWE1-007** For each project whose asset collection is not null, the service shall set `AssetCount` to the number of assets not marked deleted.
- **HS-SWE1-008** For a project whose asset collection is null, the service shall set `AssetCount` to zero.
- **HS-SWE1-009** The project cards shall preserve the order of the projects returned by the repository.
- **HS-SWE1-010** For an authenticated caller, the service shall set `ProjectCount` to the number of project cards in the returned view model.
