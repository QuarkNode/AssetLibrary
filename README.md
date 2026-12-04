# Asset Library

A web-based asset management application built with ASP.NET Core MVC and .NET 10, designed to help users organize, manage, and track 3D models and engineering parts in one centralized workspace. Asset Library provides project-based organization, 3D file uploads, revision tracking, and asset recovery through a dedicated trash system. Users can also preview their 3D files with a built-in 3D Viewer tool powered by Three.js.

## Features

### User Management
- User registration and authentication.
- Individual user accounts with separated project and asset management.

### Project Management
- Create, view, edit, and delete projects.
- Organize related assets and parts into dedicated projects.

### Asset Management
- Create, view, edit, and delete assets.
- Store and manage asset information, including part numbers, materials, and status.
- Keep related 3D model files organized within projects.

### 3D File Uploads
- Upload 3D model files in the following formats: `.obj`, `.stl`, `.fbx`
- Server-side file extension validation.
- Maximum upload size of 20 MB.
- Uploaded files are stored in `wwwroot/uploads/` (created automatically at runtime; not part of the repository).

### Revision History
- Upload new versions of existing assets.
- Preserve previous file revisions.
- Review revision history.
- Download individual revisions.

### Trash and Recovery
- Deleted items are moved to the trash.
- Review deleted items.
- Restore items when needed.

### 3D Viewer
- Assets contained inside a project can be inspected with the built-in 3D Viewer tool, available from the asset's options menu.

## Tech Stack

| Area | Technology |
| --- | --- |
| Framework | ASP.NET Core MVC (.NET 10) |
| Database | SQL Server |
| ORM | Entity Framework Core (code-first migrations) |
| Auth | ASP.NET Core Identity |
| Front end | Razor Views, Bootstrap, jQuery Validation, Three.js |
| Browser Automation | Playwright |

## Project Structure

```
AssetLibrary/
|-- AssetLibrary.Web/        # Controllers, Views, wwwroot, validation attributes, Program.cs
|-- AssetLibrary.Data/       # DbContext, entities, configurations, migrations
|-- AssetLibrary.Tests/      # Dedicated project for automated testing
|-- AssetLibrary.Services/   # Service contracts, implementations, ViewModels
```

## Getting Started

### Prerequisites

- .NET 10 SDK
- SQL Server
- Git

NuGet packages are restored automatically when the solution is built. The packages used are:

| Package | Project |
| --- | --- |
| `Microsoft.Playwright` | `AssetLibrary.Web` |
| `Microsoft.EntityFrameworkCore.Tools` | `AssetLibrary.Web`, `AssetLibrary.Data` |
| `Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore` | `AssetLibrary.Data` |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `AssetLibrary.Data` |
| `Microsoft.EntityFrameworkCore.SqlServer` | `AssetLibrary.Data` |
| `System.Security.Cryptography.Pkcs` | `AssetLibrary.Data` |
| `Microsoft.EntityFrameworkCore.InMemory` | `AssetLibrary.Tests` |
| `MockQueryable.Moq` | `AssetLibrary.Tests` |
| `Moq` | `AssetLibrary.Tests` |
| `Microsoft.NET.Test.Sdk` | `AssetLibrary.Tests` |
| `NUnit` | `AssetLibrary.Tests` |
| `NUnit.Analyzers` | `AssetLibrary.Tests` |
| `NUnit3TestAdapter` | `AssetLibrary.Tests` |

### Frontend Dependencies

The project uses [Three.js](https://threejs.org/) for 3D model visualization and manages frontend packages with `npm`.

1. Open **Developer PowerShell**.

2. Navigate to the `AssetLibrary.Web` project directory:

```powershell
cd .\AssetLibrary.Web
```

3. Afterwards, install the dependencies defined in `package.json` with:

```powershell
npm install
```

### Playwright Browser Installation

The project uses Microsoft Playwright for browser automation and testing. **Build the solution first** (Playwright generates its install script during the build), then install Chromium so Playwright can run browser tests.

1. Open **Developer PowerShell**.

2. Navigate to the `AssetLibrary.Web` project directory:

```powershell
cd .\AssetLibrary.Web
```

3. Afterwards, install Chromium using the generated Playwright script with:

```powershell
powershell -ExecutionPolicy Bypass -File .\bin\Debug\net10.0\playwright.ps1 install chromium
```

### Setup

1. Download the project with **Code > Download ZIP** and extract it.

2. Configure the connection string in `appsettings.json` of the `AssetLibrary.Web` project:

   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=.;Database=AssetLibrary;Trusted_Connection=True;Encrypt=False"
   }
   ```

3. Create the database. In Visual Studio open **Tools > NuGet Package Manager > Package Manager Console**, then set:

   - **Default project:** `AssetLibrary.Data`
   - **Startup project:** `AssetLibrary.Web` (Solution Explorer > right-click > Set as Startup Project)

   and run:

   ```powershell
   Update-Database
   ```

4. Run the app (press **Ctrl+F5** in Visual Studio, or run `dotnet run --project AssetLibrary.Web`).

## Test Credentials

| Role | Username | Password |
| --- | --- | --- |
| User | user | Password123! |
| Admin | admin | AdminDemo123! |

- Upon running the application, you'll see the seeded data to test out functionalities.
- You can also create your own account from the Register page.

## Usage

1. Register or log in.
2. Create a project.
3. Add an asset to the project and upload a 3D file.
4. Upload new files to the same asset to create further revisions.
5. Edit or delete projects and assets from their detail pages.
6. Use the built-in 3D viewer to inspect uploaded files.

## 3D Inspection Tool

Open the tool from an asset's options menu by selecting **3D Inspect**.

### Navigation Profile

| Input | Action | Description |
| :--- | :--- | :--- |
| <kbd>Left Mouse Button</kbd> | Hold + Drag | Orbit around the 3D object's origin. |
| <kbd>Right Mouse Button</kbd> | Hold + Drag | Pan across the viewport. |
| <kbd>Mouse Wheel Up</kbd> | Scroll Up | Zoom in incrementally. |
| <kbd>Mouse Wheel Down</kbd> | Scroll Down | Zoom out incrementally. |

### Interactions

| Control | Description |
| :--- | :--- |
| **Reset View** | Reset the camera to its default position and orientation. |
| **Front** | Switch to the front orthographic view. |
| **Side** | Switch to a side orthographic view. |
| **Top** | Switch to the top orthographic view. |
| **Isometric** | Switch to an isometric view. |
| **Perspective** | Toggle between orthographic and perspective projection. |
| **Wireframe** | Toggle between solid and wireframe rendering. |
| **Grid** | Toggle viewport grid visibility. |

## Database

Main entities: `User`, `Project`, `Asset`, `Revision`, `Material`.

<img width="1200" height="960" alt="ER Diagram" src="https://github.com/user-attachments/assets/845ef993-8afd-42a0-9de8-60bcdd18e74c" />

## Known Limitations

- Upload validation currently checks the file extension only, not the file contents.
- Formats like `.obj` and `.stl` are unitless and don't store unit/scale metadata, so mixing them with `.fbx` or other formats can produce disproportionate geometry.

## Roadmap

| Feature | Description | Completed |
| --- | --- | :---: |
| 3D Viewer | View a 3D asset in the browser: rotate, zoom and pan. | ✅ |
| Tags | Custom tag system for projects. | ❌ |
| Search | Search field and filters for projects, assets and tags. | ❌ |
| Content validation | Check file headers (magic bytes) on upload. | ❌ |
| Re-vamped UI/UX | Improved styling, user experience, and navigation. | ❌ |

## Author

Chris, built for the ASP.NET Fundamentals and Advanced course.
