# FileStorageService Software Requirements

**Document type:** SWE.1-derived functional requirements  
**Source:** `AssetLibrary.Services/Services/FileStorageService.cs`

File operations shall be verified against an isolated temporary web-root directory. Each requirement describes observable service behavior.

## Thumbnail validation and path resolution

- **FS-SWE1-001** Thumbnail validation shall return false for a null upload, null/unreadable/unseekable content, non-positive size, or size greater than 5 MiB.
- **FS-SWE1-002** Thumbnail validation shall return false unless the file name extension is `.png`, ignoring extension case.
- **FS-SWE1-003** Thumbnail validation shall return true only when the stream begins with the eight-byte PNG signature.
- **FS-SWE1-004** Thumbnail validation shall restore the stream position to its original position after reading the signature.
- **FS-SWE1-005** `GetPhysicalPath` shall return null for null/empty/whitespace paths and for paths resolving outside the configured web root.
- **FS-SWE1-006** For a valid relative path within the web root, `GetPhysicalPath` shall return its normalized absolute path.

## File deletion and saving

- **FS-SWE1-007** `DeleteFile` shall return false and log a warning when the supplied path cannot be resolved within the web root.
- **FS-SWE1-008** `DeleteFile` shall return true when the resolved file does not exist.
- **FS-SWE1-009** `DeleteFile` shall remove an existing file and return true when deletion succeeds.
- **FS-SWE1-010** If deleting an existing file throws, `DeleteFile` shall log a warning and return false.
- **FS-SWE1-011** Saving an `IFormFile` shall create the destination directory under `wwwroot/uploads/{subFolder}` when needed and copy the uploaded content to a uniquely named file.
- **FS-SWE1-012** The stored extension for an `IFormFile` shall be lowercased, and the returned path shall begin with `/uploads/{subFolder}/` and use forward slashes.
- **FS-SWE1-013** Saving a stream shall throw `ArgumentException` for a null or unreadable stream, blank file name, blank subfolder, or file name with no extension.
- **FS-SWE1-014** Saving a stream shall discard directory components from the supplied file name and use a unique stored file name with the extension lowercased.
- **FS-SWE1-015** Saving a stream shall create the target directory, copy stream contents, and return a root-relative path beginning with `/uploads/{subFolder}/`.
- **FS-SWE1-016** If a stream save resolves to an invalid path or has no destination directory, it shall throw `InvalidOperationException`.
