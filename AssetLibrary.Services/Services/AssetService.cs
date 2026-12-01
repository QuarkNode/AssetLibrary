namespace AssetLibrary.Services.Services
{
    using AssetLibrary.Data.Models;
    using AssetLibrary.Data.Repositories.Contracts;
    using AssetLibrary.Services.Contracts;
    using AssetLibrary.Services.Models;
    using AssetLibrary.Services.Models.Asset;
    using AssetLibrary.Services.Models.Revision;
    using Microsoft.AspNetCore.Mvc.Rendering;
    using Microsoft.Extensions.Logging;

    public class AssetService : IAssetService
    {
        private readonly IFileStorageService fileStorageService;
        private readonly IThumbnailService thumbnailService;
        private readonly IProjectRepository projectRepository;
        private readonly IAssetRepository assetRepository;
        private readonly IRevisionRepository revisionRepository;
        private readonly IMaterialRepository materialRepository;
        private readonly ILogger<AssetService> logger;
        public AssetService(
            IFileStorageService fileStorageService,
            IThumbnailService thumbnailService,
            IProjectRepository projectRepository,
            IAssetRepository assetRepository,
            IRevisionRepository revisionRepository,
            IMaterialRepository materialRepository,
            ILogger<AssetService> logger)
        {
            this.fileStorageService = fileStorageService;
            this.thumbnailService = thumbnailService;
            this.assetRepository = assetRepository;
            this.projectRepository = projectRepository;
            this.revisionRepository = revisionRepository;
            this.materialRepository = materialRepository;
            this.logger = logger;

        }
        public async Task<AssetDetailsViewModel?> GetAssetDetailsAsync(int assetId, int userId)
        {
            var asset = await assetRepository.GetDetailsForUserAsNoTrackingAsync(assetId, userId);

            if (asset == null)
            {
                return null;
            }

            return new AssetDetailsViewModel
            {
                AssetId = asset.AssetId,
                AssetName = asset.AssetName,
                PartNumber = asset.PartNumber,
                Description = asset.Description,
                Status = asset.Status,
                CreatedOn = asset.CreatedOn,

                CurrentRevisionId = asset.CurrentRevisionId,
                ProjectId = asset.Project != null ? asset.Project.ProjectId : null,
                ProjectName = asset.Project != null ? asset.Project.ProjectName : null,

                MaterialName = asset.Material != null ? asset.Material.MaterialName : null,

                OwnerName = asset.Owner != null ? $"{asset.Owner.FirstName} {asset.Owner.LastName}" : null,

                CurrentRevisionNumber = asset.CurrentRevision != null ? asset.CurrentRevision.RevisionNumber : null,

                Revisions = asset.Revisions
                       .OrderByDescending(r => r.RevisionNumber)
                       .Select(r => new AssetRevisionViewModel
                       {
                           RevisionId = r.RevisionId,
                           RevisionNumber = r.RevisionNumber,
                           UploadedOn = r.UploadedOn,
                           FileSizeBytes = r.FileSizeBytes,
                           ChangeNotes = r.ChangeNotes,

                           UploadedByOwnerName = r.UploadedByUser != null ? $"{r.UploadedByUser.FirstName} {r.UploadedByUser.LastName}" : null
                       })
                       .ToList()
            };
        }
        public async Task<DeleteAssetViewModel?> GetDeleteAssetViewModelAsync(int assetId, int userId)
        {
            var asset = await assetRepository.GetForDeleteViewModelAsync(assetId, userId);

            if (asset == null)
            {
                return null;
            }

            return new DeleteAssetViewModel
            {
                AssetId = asset.AssetId,
                AssetName = asset.AssetName,
                ProjectId = asset.ProjectId,
                ProjectName = asset.Project.ProjectName,
                ThumbnailPath = asset.CurrentRevision != null ? asset.CurrentRevision.ThumbnailPath : null
            };
        }
        public async Task<RevisionFileViewModel?> GetRevisionFileAsync(int revisionId, int userId)
        {
            var revision = await revisionRepository.GetForUserWithAssetAsync(revisionId, userId);

            if (revision == null)
            {
                return null;
            }

            return new RevisionFileViewModel
            {
                RevisionId = revision.RevisionId!,
                AssetId = revision.Asset.AssetId,
                FilePath = revision.FilePath,
                ThumbnailPath = revision.ThumbnailPath ?? string.Empty,
                OriginalFileName = revision.OriginalFileName,
                FileExtension = revision.FileExtension
            };
        }

        public async Task<RevisionFileViewModel?> GetCurrentRevisionFileAsync(int assetId, int userId)
        {
            var revision = await revisionRepository.GetCurrentForAssetUserAsNoTrackingAsync(assetId, userId);

            if (revision == null)
            {
                return null;
            }

            return new RevisionFileViewModel
            {
                RevisionId = revision.RevisionId,
                AssetId = revision.AssetId,
                FilePath = revision.FilePath,
                ThumbnailPath = revision.ThumbnailPath ?? string.Empty,
                OriginalFileName = revision.OriginalFileName,
                FileExtension = revision.FileExtension
            };
        }

        public async Task<string?> DeleteRevisionAsync(int revisionId, int userId)
        {
            var revision = await revisionRepository.GetForUserWithAssetAsync(revisionId, userId);

            if (revision == null)
            {
                return null;
            }

            string filePath = revision.FilePath;
            var asset = revision.Asset;

            if (asset.CurrentRevisionId == revision.RevisionId)
            {
                var previousRevision = await revisionRepository.GetPreviousForAssetAsync(asset.AssetId, revisionId);

                asset.CurrentRevision = previousRevision;
                asset.CurrentRevisionId = previousRevision?.RevisionId;
            }

            revisionRepository.Remove(revision);

            await revisionRepository.SaveChangesAsync();

            return filePath;
        }

        public async Task<AddRevisionViewModel?> GetAddRevisionViewModelAsync(int assetId, int userId)
        {
            var asset = await assetRepository.GetForUserAsNoTrackingAsync(assetId, userId);

            if (asset == null)
            {
                return null;
            }

            return new AddRevisionViewModel
            {
                AssetId = asset.AssetId,
                ProjectId = asset.ProjectId,
                AssetName = asset.AssetName,
                NextRevisionNumber = await GetNextRevisionNumberAsync(asset.AssetId)
            };
        }

        public async Task<bool> CreateRevisionAsync(AddRevisionViewModel model, ThumbnailUpload? thumbnail, int userId)
        {
            var asset = await assetRepository.GetForUserAsync(model.AssetId, userId);

            if (asset == null)
            {
                return false;
            }

            int nextNumber = await GetNextRevisionNumberAsync(asset.AssetId);

            string relativePath = await fileStorageService.SaveAsync(model.File, $"assets/{asset.AssetId}");

            var revision = new Revision
            {
                AssetId = asset.AssetId,
                FilePath = relativePath,
                FileExtension = Path.GetExtension(model.File.FileName).ToLowerInvariant(),
                OriginalFileName = Path.GetFileName(model.File.FileName),
                FileSizeBytes = model.File.Length,
                RevisionNumber = nextNumber,
                UploadedByUserId = userId,
                UploadedOn = DateTime.UtcNow,
                ChangeNotes = model.ChangeNotes
            };

            revisionRepository.Add(revision);

            asset.CurrentRevision = revision;
            asset.UpdatedOn = DateTime.UtcNow;

            try
            {
                await revisionRepository.SaveChangesAsync();

                if (thumbnail != null)
                {
                    await TrySaveThumbnailAsync(thumbnail, revision);
                }

                return true;
            }
            catch
            {
                fileStorageService.DeleteFile(relativePath);
                throw;
            }
        }

        public async Task<EditAssetViewModel?> GetEditFormAsync(int assetId, int userId)
        {
            var asset = await assetRepository.GetForUserAsNoTrackingAsync(assetId, userId);

            if (asset == null)
            {
                return null;
            }

            var result = new EditAssetViewModel
            {
                AssetId = asset.AssetId,
                AssetName = asset.AssetName,
                Description = asset.Description,
                MaterialId = asset.MaterialId,
                PartNumber = asset.PartNumber,
                ProjectId = asset.ProjectId
            };

            if (result == null)
            {
                return null;
            }

            var materials = await materialRepository.GetAllAsync();
            var projects = await projectRepository.GetAllExistingAsNoTrackingAsync();

            result.Materials = materials
                .Select(m => new SelectListItem
                {
                    Value = m.MaterialId.ToString(),
                    Text = m.MaterialName
                })
                .ToList();

            result.Projects = projects
                .Where(p => p.OwnerId == userId && !p.IsDeleted)
                .Select(p => new SelectListItem
                {
                    Value = p.ProjectId.ToString(),
                    Text = p.ProjectName
                });

            return result;
        }

        public async Task<bool> EditAsync(EditAssetViewModel model, int userId)
        {

            var asset = await assetRepository.GetForUserAsync(model.AssetId, userId);

            if (asset == null)
            {
                return false;
            }

            bool projectExist = await projectRepository.ExistsAndBelongsToUserAsync(model.ProjectId, userId);

            if (!projectExist)
            {
                return false;
            }

            asset.PartNumber = model.PartNumber;
            asset.AssetName = model.AssetName;
            asset.Description = model.Description;
            asset.MaterialId = model.MaterialId;
            asset.ProjectId = model.ProjectId;
            asset.UpdatedOn = DateTime.UtcNow;

            await assetRepository.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<SelectListItem>> GetMaterialsAsync()
        {
            var materials = await materialRepository.GetAllAsync();

            return materials.Select(m => new SelectListItem
            {
                Value = m.MaterialId.ToString(),
                Text = m.MaterialName
            });
        }

        public async Task<IEnumerable<SelectListItem>> GetProjectsAsync(int userId)
        {
            var projects = await projectRepository.GetAllExistingAsNoTrackingAsync();

            return projects
                .Where(p => p.OwnerId == userId && !p.IsDeleted)
                .Select(p => new SelectListItem
                {
                    Value = p.ProjectId.ToString(),
                    Text = p.ProjectName
                });
        }

        public async Task<ReplaceAssetFileViewModel?> GetReplaceAssetFileViewModelAsync(int assetId, int userId)
        {
            var asset = await assetRepository.GetForUserAsync(assetId, userId);

            if (asset == null)
            {
                return null;
            }

            return new ReplaceAssetFileViewModel
            {
                AssetId = asset.AssetId,
                AssetName = asset.AssetName
            };
        }
        public async Task<bool> ReplaceAssetFileAsync(int assetId, int userId, ReplaceAssetFileViewModel model, ThumbnailUpload? thumbnail)
        {
            var asset = await assetRepository.GetWithRevisionsForUserAsync(assetId, userId);

            if (asset == null)
            {
                return false;
            }

            var oldFilePaths = asset.Revisions
                .Select(r => r.FilePath)
                .ToList();

            var oldThumbnailPaths = asset.Revisions
                .Select(r => r.ThumbnailPath)
                .Where(p => !string.IsNullOrEmpty(p))
                .ToList();

            string newFilePath = await fileStorageService.SaveAsync(model.File, $"assets/{asset.AssetId}");

            try
            {
                asset.CurrentRevisionId = null;
                await assetRepository.SaveChangesAsync();

                revisionRepository.RemoveRange(asset.Revisions);

                var revision = new Revision
                {
                    AssetId = asset.AssetId,
                    FilePath = newFilePath,
                    FileExtension = Path.GetExtension(model.File.FileName).ToLowerInvariant(),
                    OriginalFileName = Path.GetFileName(model.File.FileName),
                    FileSizeBytes = model.File.Length,
                    RevisionNumber = 1,
                    UploadedByUserId = userId,
                    UploadedOn = DateTime.UtcNow,
                    ChangeNotes = "Initial revision [File Replaced]"
                };

                revisionRepository.Add(revision);

                asset.CurrentRevision = revision;
                asset.UpdatedOn = DateTime.UtcNow;

                await revisionRepository.SaveChangesAsync();

                if (thumbnail != null)
                {
                    await TrySaveThumbnailAsync(thumbnail, revision);
                }
            }
            catch
            {
                fileStorageService.DeleteFile(newFilePath);
                throw;
            }

            foreach (var oldFilePath in oldFilePaths)
            {
                fileStorageService.DeleteFile(oldFilePath);
            }

            foreach (var oldThumbnailPath in oldThumbnailPaths)
            {
                thumbnailService.DeleteThumbnail(oldThumbnailPath);
            }

            return true;
        }

        public async Task<bool> DeleteAssetPermanently(int assetId, int userId)
        {
            var asset = await assetRepository.GetWithRevisionsForUserAsync(assetId, userId);

            if (asset == null)
            {
                return false;
            }

            var revisions = asset.Revisions.ToList();

            var filePaths = revisions
                .Select(r => r.FilePath)
                .ToList();

            var thumbnailPaths = revisions
                .Select(r => r.ThumbnailPath)
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToList();

            bool allFilesDeleted = true;

            foreach (var path in filePaths)
            {
                if (!fileStorageService.DeleteFile(path))
                {
                    allFilesDeleted = false;
                }
            }

            foreach (var path in thumbnailPaths)
            {
                if (!thumbnailService.DeleteThumbnail(path))
                {
                    allFilesDeleted = false;
                }
            }

            if (!allFilesDeleted)
            {
                return false;
            }

            asset.CurrentRevisionId = null;
            await assetRepository.SaveChangesAsync();

            revisionRepository.RemoveRange(revisions);
            assetRepository.Remove(asset);

            await assetRepository.SaveChangesAsync();

            return true;
        }

        // Methods
        private async Task<int> GetNextRevisionNumberAsync(int assetId)
        {
            int? max = await revisionRepository.GetNextRevisionNumberAsync(assetId);
            return (max ?? 0) + 1;
        }
        private async Task TrySaveThumbnailAsync(ThumbnailUpload? thumbnail, Revision revision)
        {
            if (thumbnail == null)
            {
                return;
            }

            try
            {
                await thumbnailService.SaveAssetThumbnailAsync(revision.RevisionId, thumbnail);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to save thumbnail for revision {RevisionId}", revision.RevisionId);
            }
        }
    }
}
