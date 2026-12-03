# AdminUserService Software Requirements

**Document type:** SWE.1-derived functional requirements  
**Source:** `AssetLibrary.Services/Services/AdminUserService.cs`

Each requirement is independently verifiable using a controlled `UserManager<User>` and user query source.

## Listing and filtering users

- **AU-SWE1-001** The user-list operation shall normalize page to at least 1 and page size to the inclusive range 1 through 100.
- **AU-SWE1-002** The service shall enumerate users ordered by identifier and request each user's roles.
- **AU-SWE1-003** Each listed user shall map identity and profile fields, deleted state, and creation time; null username and email shall map to empty strings.
- **AU-SWE1-004** A listed user's role shall be `AdminRole` when the role collection contains it; otherwise it shall be `UserRole`.
- **AU-SWE1-005** A nonblank search term shall be trimmed and matched case-insensitively against username, email, first name, or last name.
- **AU-SWE1-006** A nonblank role filter shall match the mapped role case-insensitively.
- **AU-SWE1-007** An active status filter shall include only users not marked deleted; a deleted status filter shall include only users marked deleted; unrecognized status filters shall not filter results.
- **AU-SWE1-008** `TotalItems` shall be the count after filtering and before pagination.
- **AU-SWE1-009** Returned items shall apply the normalized page and page size; the result shall include normalized current page, page size, total count, and page items.

## User details and updates

- **AU-SWE1-010** User details shall look up the supplied identifier as a string and return null when no user is found.
- **AU-SWE1-011** For a found user, details shall map identity, profile, role, deleted state, and relevant dates; null username/email shall map to empty strings, and role selection shall follow AU-SWE1-004.
- **AU-SWE1-012** The edit-form operation shall return null for a missing or deleted user and shall not request roles in either case.
- **AU-SWE1-013** For a found active user, the edit-form result shall map editable profile fields and role, with role selection following AU-SWE1-004.
- **AU-SWE1-014** Update shall return false for a missing or deleted user or a role other than `AdminRole` or `UserRole`, without updating the user.
- **AU-SWE1-015** For a valid active user and role, update shall assign username, email, first/last names, city, and country from the model; null city/country shall become empty strings.
- **AU-SWE1-016** Update shall retain the existing date of birth or gender when the corresponding model value is null.
- **AU-SWE1-017** If `UserManager.UpdateAsync` fails, update shall return false without changing roles.
- **AU-SWE1-018** After a successful profile update, if the user's current roles contain the requested role, update shall return true without changing roles.
- **AU-SWE1-019** If the requested role is not already assigned, update shall add that role; if adding fails, it shall return false without attempting to remove existing roles.
- **AU-SWE1-020** After successfully adding the requested role, update shall remove the user's former roles and return whether that removal succeeds.
