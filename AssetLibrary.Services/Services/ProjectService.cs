namespace AssetLibrary.Services.Services
{
    using AssetLibrary.Data.Exceptions;
    using AssetLibrary.Data.Models;
    using AssetLibrary.Data.Models.Enum;
    using AssetLibrary.Data.Repositories.Contracts;
    using AssetLibrary.Services.Contracts;
    using AssetLibrary.Services.Models;
    using AssetLibrary.Services.Models.Asset;
    using AssetLibrary.Services.Models.Project;

    using Microsoft.AspNetCore.Mvc.Rendering;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Logging;
    using static AssetLibrary.Data.Common.ViewModelValidation;

    public class ProjectService : IProjectService
    {
        private readonly IFileStorageService fileStorageService;
        private readonly IProjectRepository projectRepository;
        private readonly IAssetRepository assetRepository;
        private readonly IRevisionRepository revisionRepository;
        private readonly IMaterialRepository materialRepository;
        private readonly IThumbnailService thumbnailService;
        private readonly ILogger<ProjectService> logger;

        public ProjectService(
            ILogger<ProjectService> logger,
            IFileStorageService fileStorageService,
            IProjectRepository projectRepository,
            IAssetRepository assetRepository,
            IRevisionRepository revisionRepository,
            IMaterialRepository materialRepository,
            IThumbnailService thumbnailService
            )
        {
            this.logger = logger;
            this.fileStorageService = fileStorageService;
            this.materialRepository = materialRepository;
            this.projectRepository = projectRepository;
            this.assetRepository = assetRepository;
            this.revisionRepository = revisionRepository;
            this.thumbnailService = thumbnailService;
        }

        // Test the implemented repositories <-- To-Do

        public async Task<ProjectDetailsViewModel?> GetDetailsAsync(int projectId)
        {
            var project = await projectRepository.GetDetailsByIdAsync(projectId);

            if (project == null)
            {
                return null;
            }

            if (project.Assets == null)
            {
                throw new Exception("Project.Assets is null");
            }

            if (project.Assets.Any(a => a == null))
            {
                throw new Exception("Project.Assets contains a null asset");
            }

            var model = new ProjectDetailsViewModel
            {
                ProjectId = project.ProjectId,
                OwnerId = project.OwnerId,
                ProjectName = project.ProjectName,
                Description = project.Description,
                OwnerFirstName = project.Owner.FirstName,
                OwnerLastName = project.Owner.LastName,
                CreatedOn = project.CreatedOn,
                Status = project.Status,

                Assets = project.Assets
                .Where(a => !a.IsDeleted)
                .Select(a => new AssetCardViewModel
                {
                    AssetId = a.AssetId,
                    PartNumber = a.PartNumber,
                    AssetName = a.AssetName,
                    Status = a.Status,
                    MaterialName = a.Material?.MaterialName,
                    CurrentRevisionNumber = a.CurrentRevision?.RevisionNumber,
                    ThumbnailPath = a.CurrentRevision?.ThumbnailPath,
                    IsDeleted = false
                })
                .ToList()
            };

            return model;
        }

        public async Task<UploadAssetViewModel> GetUploadAssetViewModelAsync()
        {
            var projects = await projectRepository.GetAllExistingAsync();
            var materials = await materialRepository.GetAllAsync();

            var model = new UploadAssetViewModel
            {
                Projects = projects.Select(p => new SelectListItem { Value = p.ProjectId.ToString(), Text = p.ProjectName }),
                Materials = materials.Select(m => new SelectListItem { Value = m.MaterialId.ToString(), Text = m.MaterialName })
            };

            return model;
        }

        public async Task<AddAssetViewModel> AddNewAssetUploadViewModelAsync(int routeId, string projectName)
        {
            var materials = await materialRepository.GetAllAsync();

            var model = new AddAssetViewModel
            {
                ProjectId = routeId,
                ProjectName = projectName,
                Materials = materials
                .Select(m => new SelectListItem { Value = m.MaterialId.ToString(), Text = m.MaterialName })
            };

            return model;
        }

        public async Task ProcessAssetUploadViewModelAsync(AddAssetViewModel model, ThumbnailUpload? thumbnail, int userId)
        {
            Asset asset = new Asset
            {
                ProjectId = model.ProjectId,
                PartNumber = model.PartNumber,
                AssetName = model.AssetName,
                Description = model.Description,
                MaterialId = model.MaterialId,
                Status = Status.Draft,
                CurrentRevisionId = null,
                OwnerId = userId,
                CreatedOn = DateTime.UtcNow
            };

            assetRepository.Add(asset);
            await projectRepository.SaveChangesAsync();

            string subFolder = $"assets/{asset.AssetId}";
            string relativeFilePath = await fileStorageService.SaveAsync(model.File, subFolder);
            string extension = Path.GetExtension(model.File.FileName).ToLowerInvariant();

            Revision revision = new Revision
            {
                AssetId = asset.AssetId,
                FilePath = relativeFilePath,
                FileExtension = extension,
                FileSizeBytes = model.File.Length,
                OriginalFileName = Path.GetFileName(model.File.FileName),
                RevisionNumber = 1,
                UploadedByUserId = userId,
                UploadedOn = DateTime.UtcNow,
                ChangeNotes = "Initial upload"
            };

            revisionRepository.Add(revision);
            await projectRepository.SaveChangesAsync();

            asset.CurrentRevisionId = revision.RevisionId;

            await projectRepository.SaveChangesAsync();
            await TrySaveThumbnailAsync(thumbnail, revision);
        }
        public async Task<int> ProcessAssetUploadViewModelAsync(UploadAssetViewModel viewModel, ThumbnailUpload? thumbnail, int userId)
        {
            int count = await projectRepository.CountByOwnerAsync(userId);

            if (count >= ProjectsMaxLength)
            {
                throw new ProjectLimitExceededException(ProjectsMaxLength);
            }

            int projectId;

            if (viewModel.IsNewProject)
            {
                if (count >= ProjectsMaxLength)
                {
                    throw new ProjectLimitExceededException(ProjectsMaxLength);
                }

                Project newProject = CreateNewProject(viewModel, userId);

                projectRepository.Add(newProject);
                await projectRepository.SaveChangesAsync();

                projectId = newProject.ProjectId;
            }
            else
            {
                bool userOwns = await projectRepository.ExistsAndBelongsToUserAsync(viewModel.ProjectId!.Value, userId);

                if (!userOwns)
                {
                    throw new InvalidOperationException("Project not found.");
                }

                projectId = viewModel.ProjectId!.Value;
            }

            Asset newAsset = CreateNewAsset(viewModel, userId, projectId);

            assetRepository.Add(newAsset);
            await projectRepository.SaveChangesAsync();

            // File Creation

            string subFolder = $"assets/{newAsset.AssetId}";
            string relativeFilePath = await fileStorageService.SaveAsync(viewModel.File, subFolder);
            string extension = Path.GetExtension(viewModel.File.FileName).ToLowerInvariant();

            // File Creation

            Revision revision = CreateNewRevision(viewModel, userId, newAsset, relativeFilePath, extension);

            revisionRepository.Add(revision);
            await projectRepository.SaveChangesAsync();

            newAsset.CurrentRevisionId = revision.RevisionId;

            await projectRepository.SaveChangesAsync();

            await TrySaveThumbnailAsync(thumbnail, revision);

            return newAsset.ProjectId;
        }

        public async Task<string?> GetProjectNameAsync(int routeProjectId, int userId)
        {
            string? projectName = await projectRepository.GetProjectNameAsync(routeProjectId, userId);

            if (projectName == null)
            {
                projectName = null;
            }

            return projectName;
        }

        public async Task<bool> DeleteProjectAsync(int projectId, int userId)
        {
            var project = await projectRepository.GetByIdAndUserIdAsync(projectId, userId);

            if (project == null)
            {
                return false;
            }

            DateTime now = DateTime.UtcNow;

            project.IsDeleted = true;
            project.DeletedOn = now;

            foreach (var asset in project.Assets.Where(a => !a.IsDeleted))
            {
                asset.IsDeleted = true;
                asset.DeletedOn = now;
            }

            await projectRepository.SaveChangesAsync();

            return true;
        }

        public async Task<EditProjectViewModel?> GetEditFormAsync(int projectId, int userId)
        {
            var project = await projectRepository.GetByIdAndUserIdAsync(projectId, userId);

            var model = new EditProjectViewModel
            {
                ProjectId = project.ProjectId,
                ProjectName = project.ProjectName,
                Description = project.Description,
                Status = project.Status
            };

            return model;
        }

        public async Task<bool> EditAsync(EditProjectViewModel model, int userId)
        {
            var project = await projectRepository.GetByIdAndUserIdAsync(model.ProjectId, userId);

            if (project == null)
            {
                return false;
            }

            project.ProjectName = model.ProjectName;
            project.Description = model.Description;
            project.UpdatedOn = DateTime.UtcNow;
            project.Status = model.Status;

            await projectRepository.SaveChangesAsync();

            return true;
        }

        // Methods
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
        private static Project CreateNewProject(UploadAssetViewModel viewModel, int userId)
        {
            return new()
            {
                ProjectName = viewModel.NewProjectName!,
                Description = viewModel.NewProjectDescription,
                OwnerId = userId,
                Status = Status.Draft,
                CreatedOn = DateTime.UtcNow
            };
        }
        private static Asset CreateNewAsset(UploadAssetViewModel viewModel, int userId, int projectId)
        {
            return new Asset
            {
                ProjectId = projectId,
                PartNumber = viewModel.PartNumber,
                AssetName = viewModel.AssetName,
                Description = viewModel.Description,
                MaterialId = viewModel.MaterialId,
                Status = Status.Draft,
                CurrentRevisionId = null,
                OwnerId = userId,
                CreatedOn = DateTime.UtcNow

            };
        }
        private static Revision CreateNewRevision(UploadAssetViewModel viewModel, int userId, Asset newAsset, string relativeFilePath, string extension)
        {
            return new()
            {
                AssetId = newAsset.AssetId,
                FilePath = relativeFilePath,
                FileExtension = extension,
                FileSizeBytes = viewModel.File.Length,
                OriginalFileName = Path.GetFileName(viewModel.File.FileName),
                RevisionNumber = 1,
                UploadedByUserId = userId,
                UploadedOn = DateTime.UtcNow,
                ChangeNotes = "Initial upload"
            };
        }
        public async Task<List<string>?> GetProjectModelPathsAsync(int projectId, int userId)
        {
            var project = await dbContext.Projects
                .Where(p => p.ProjectId == projectId
                        && p.OwnerId == userId
                        && !p.IsDeleted)
                .Select(p => new
                {
                    ModelPaths = p.Assets
                 .Where(a => !a.IsDeleted && a.CurrentRevision != null)
                 .Select(a => a.CurrentRevision!.FilePath)
                 .ToList()
                })
         .FirstOrDefaultAsync();

            return project?.ModelPaths;
        }
    }
}
