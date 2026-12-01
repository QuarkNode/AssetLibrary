namespace AssetLibrary.Services.Services
{
    using AssetLibrary.Data.Repositories.Contracts;
    using AssetLibrary.Services.Contracts;
    using AssetLibrary.Services.Models.Asset;
    using AssetLibrary.Services.Models.Revision;
    using AssetLibrary.Services.Models.Trash;

    public class TrashService : ITrashService
    {
        private readonly IFileStorageService fileStorageService;
        private readonly IProjectRepository projectRepository;
        private readonly IAssetRepository assetRepository;
        private readonly IRevisionRepository revisionRepository;
        private readonly IThumbnailService thumbnailService;
        public TrashService(
            IFileStorageService fileStorageService,
            IProjectRepository projectRepository,
            IAssetRepository assetRepository,
            IRevisionRepository revisionRepository,
            IThumbnailService thumbnailService)
        {
            this.fileStorageService = fileStorageService;
            this.projectRepository = projectRepository;
            this.assetRepository = assetRepository;
            this.revisionRepository = revisionRepository;
            this.thumbnailService = thumbnailService;
        }
        public async Task<DeletedProjectDetailsViewModel?> GetDeletedProjectDetailsAsync(int projectId, int userId)
        {
            var project = await projectRepository.GetDeletedProjectDetailsByIdAsNoTrackingAsync(projectId, userId);

            if (project == null)
            {
                return null;
            }

            var model = new DeletedProjectDetailsViewModel
            {
                ProjectId = project.ProjectId,
                ProjectName = project.ProjectName,
                Description = project.Description,
                OwnerFirstName = project.Owner.FirstName,
                OwnerLastName = project.Owner.LastName,
                Status = project.Status,
                CreatedOn = project.CreatedOn,
                DeletedOn = project.DeletedOn,
                ThumbnailPath = project.ThumbnailPath,
                Assets = project.Assets.Select(a => new AssetCardViewModel
                {
                    ProjectId = project.ProjectId,
                    AssetId = a.AssetId,
                    AssetName = a.AssetName,
                    Status = a.Status,
                    IsDeleted = true,
                    CurrentRevisionNumber = a.CurrentRevision?.RevisionNumber,
                    RevisionCount = a.Revisions?.Count ?? 0,
                    PartNumber = a.PartNumber,
                    MaterialName = a.Material?.MaterialName,
                    ThumbnailPath = a.CurrentRevision?.ThumbnailPath
                })
                .ToList()
            };

            return model;
        }

        public async Task<List<DeletedProjectViewModel>> GetDeletedProjectsViewModelAsync(int userId)
        {
            var project = await projectRepository.GetSoftDeletedProjectsByUserIdAsNoTrackingAsync(userId);

            var result = project.Select(project => new DeletedProjectViewModel
            {
                ProjectId = project.ProjectId,
                ProjectName = project.ProjectName,
                ThumbnailUrl = project.ThumbnailPath,
                AssetCount = project.Assets.Count
            }).ToList();

            return result;
        }

        public async Task<RevisionFileViewModel?> GetDeletedAssetCurrentRevisionFileAsync(int assetId, int userId)
        {
            var revision = await revisionRepository.GetCurrentRevisionForDeletedAssetAsync(assetId, userId);

            if (revision == null)
                return null;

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

        public async Task<RevisionFileViewModel?> GetDeletedRevisionFileAsync(int revisionId, int userId)
        {
            var revision = await revisionRepository.GetForDeletedAssetByUserAsync(revisionId, userId);

            if (revision == null)
            {
                return null;
            }

            return new RevisionFileViewModel
            {
                RevisionId = revision.RevisionId,
                AssetId = revision.AssetId,
                FilePath = revision.FilePath,
                ThumbnailPath = revision.ThumbnailPath,
                OriginalFileName = revision.OriginalFileName,
                FileExtension = revision.FileExtension
            };
        }
        public async Task<bool> RestoreProjectAsync(int projectId, int userId)
        {
            var project = await projectRepository.GetDeletedByIdAndUserAsync(projectId, userId);


            if (project == null)
            {
                return false;
            }

            project.IsDeleted = false;
            project.DeletedOn = null;

            foreach (var asset in project.Assets.Where(a => a.IsDeleted && a.DeletedOn == project.DeletedOn))
            {
                asset.IsDeleted = false;
                asset.DeletedOn = null;
            }

            await projectRepository.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeletePermanentlyAsync(int projectId, int userId)
        {
            var project = await projectRepository.GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync(projectId, userId);

            if (project == null)
            {
                return false;
            }

            var assets = project.Assets;
            var revisions = assets.SelectMany(a => a.Revisions).ToList();

            var assetFilePaths = assets
                .SelectMany(a => a.Revisions)
                .Select(r => r.FilePath)
                .ToList();

            var assetThumbnailPaths = assets
                .SelectMany(a => a.Revisions)
                .Where(r => !string.IsNullOrEmpty(r.ThumbnailPath))
                .Select(r => r.ThumbnailPath)
                .ToList();

            var projectThumbnailPath = project.ThumbnailPath;

            bool allFilesDeleted = true;

            foreach (var filePath in assetFilePaths)
            {
                if (!fileStorageService.DeleteFile(filePath))
                {
                    allFilesDeleted = false;
                }
            }

            foreach (var thumbnailPath in assetThumbnailPaths)
            {
                if (!thumbnailService.DeleteThumbnail(thumbnailPath))
                {
                    allFilesDeleted = false;
                }
            }

            if (!string.IsNullOrWhiteSpace(projectThumbnailPath))
            {
                if (!thumbnailService.DeleteThumbnail(projectThumbnailPath))
                {
                    allFilesDeleted = false;
                }
            }

            if (!allFilesDeleted)
            {
                return false;
            }

            foreach (var asset in assets)
            {
                asset.CurrentRevisionId = null;
            }

            await projectRepository.SaveChangesAsync();

            revisionRepository.RemoveRange(revisions);
            assetRepository.RemoveRange(assets);
            projectRepository.Remove(project);

            await projectRepository.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteAssetPermanentlyAsync(int assetId, int userId)
        {
            var asset = await assetRepository.GetDeletedWithRevisionsForUserAsync(assetId, userId);

            if (asset == null)
            {
                return false;
            }

            var revisions = asset.Revisions;

            var revisionFilePaths = asset.Revisions
                .Select(a => a.FilePath)
                .ToList();
            var revisionThumbnailPaths = asset.Revisions
                .Select(a => a.ThumbnailPath)
                .ToList();


            bool allFilesDeleted = true;

            foreach (var filePath in revisionFilePaths)
            {
                if (!fileStorageService.DeleteFile(filePath))
                {
                    allFilesDeleted = false;
                }
            }

            foreach (var thumbnailPath in revisionThumbnailPaths)
            {
                if (!thumbnailService.DeleteThumbnail(thumbnailPath))
                {
                    allFilesDeleted = false;
                }
            }


            if (!allFilesDeleted)
            {
                return false;
            }

            asset.CurrentRevisionId = null;


            await projectRepository.SaveChangesAsync();

            revisionRepository.RemoveRange(revisions);
            assetRepository.Remove(asset);

            await projectRepository.SaveChangesAsync();

            return true;
        }
    }
}
