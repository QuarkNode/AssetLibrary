# AdminDashboardService Software Requirements

**Document type:** SWE.1-derived functional requirements  
**Source:** `AssetLibrary.Services/Services/AdminDashboardService.cs`

- **AD-SWE1-001** The dashboard operation shall return the total user count from the user query.
- **AD-SWE1-002** The dashboard operation shall return the count of users not marked deleted as active users.
- **AD-SWE1-003** The dashboard operation shall return the count of users marked deleted as deleted users.
- **AD-SWE1-004** The dashboard operation shall return the number of users returned by `UserManager.GetUsersInRoleAsync(AdminRole)` as administrators.
