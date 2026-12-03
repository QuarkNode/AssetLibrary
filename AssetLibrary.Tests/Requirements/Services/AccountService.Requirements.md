# AccountService Software Requirements

**Document type:** SWE.1-derived functional requirements  
**Source:** `AssetLibrary.Services/Services/AccountService.cs`

## Login and logout

- **AC-SWE1-001** Login shall call password sign-in with the supplied username, password, and remember-me value, and with lockout-on-failure set to false.
- **AC-SWE1-002** Login shall return the `SignInResult` returned by `SignInManager`.
- **AC-SWE1-003** Logout shall call `SignInManager.SignOutAsync`.

## Registration

- **AC-SWE1-004** User creation shall map username, email, company, first and last names, gender, date of birth, city, and country from the registration model and assign a UTC creation time.
- **AC-SWE1-005** Registration shall create the user with the supplied password.
- **AC-SWE1-006** If user creation fails, registration shall return that result without attempting role assignment or user deletion.
- **AC-SWE1-007** If user creation succeeds, registration shall attempt to add the new user to `UserRole`.
- **AC-SWE1-008** If role assignment succeeds, registration shall return `IdentityResult.Success`.
- **AC-SWE1-009** If role assignment fails, registration shall attempt to delete the newly created user.
- **AC-SWE1-010** If compensating user deletion succeeds, registration shall return the role-assignment failure result.
- **AC-SWE1-011** If both role assignment and compensating deletion fail, registration shall return a failed identity result containing errors from both operations.
