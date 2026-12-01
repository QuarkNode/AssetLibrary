
namespace AssetLibrary.Services.Services
{
    using AssetLibrary.Data.Repositories.Contracts;
    using AssetLibrary.Services.Contracts;
    using AssetLibrary.Services.Models;

    public class ThumbnailService : IThumbnailService
    {
        private readonly IFileStorageService fileStorageService;
        private readonly IThumbnailRendererService thumbnailRenderer;
        private readonly IProjectRepository projectRepository;
        private readonly IRevisionRepository revisionRepository;

        public ThumbnailService(
            IFileStorageService fileStorageService,
            IThumbnailRendererService thumbnailRenderer,
            IProjectRepository projectRepository,
            IRevisionRepository revisionRepository
            )
        {
            this.fileStorageService = fileStorageService;
            this.thumbnailRenderer = thumbnailRenderer;
            this.projectRepository = projectRepository;
            this.revisionRepository = revisionRepository;
        }


        public Task<byte[]> GenerateAssetThumbnailAsync(string rendererUrl, string modelUrl)
        {
            return this.thumbnailRenderer.RenderAssetAsync(rendererUrl, modelUrl);
        }

        public Task<byte[]> GenerateProjectThumbnailAsync(string rendererUrl, IReadOnlyCollection<string> modelUrls)
        {
            return this.thumbnailRenderer.RenderProjectAsync(rendererUrl, modelUrls);
        }

        public async Task<string> SaveAssetThumbnailAsync(int revisionId, ThumbnailUpload thumbnail)
        {
            var revision = await revisionRepository.GetForThumbnailUpdateAsync(revisionId);

            if (revision == null)
            {
                throw new InvalidOperationException($"Revision {revisionId} was not found.");
            }

            string? oldPath = revision.ThumbnailPath;
            string newPath = await SaveThumbnailFileAsync(thumbnail, $"assets/{revision.AssetId}/thumbnails");

            try
            {
                revision.ThumbnailPath = newPath;
                revision.ThumbnailGeneratedOn = DateTime.UtcNow;

                await revisionRepository.SaveChangesAsync();
            }
            catch
            {
                fileStorageService.DeleteFile(newPath);
                throw;
            }

            if (!string.IsNullOrWhiteSpace(oldPath) && oldPath != newPath)
            {
                fileStorageService.DeleteFile(oldPath);
            }

            return newPath;
        }

        public async Task<string> SaveProjectThumbnailAsync(int projectId, ThumbnailUpload thumbnail)
        {
            var project = await projectRepository.GetForThumbnailUpdateAsync(projectId);

            if (project == null)
            {
                throw new InvalidOperationException($"Project {projectId} was not found.");
            }

            string? oldPath = project.ThumbnailPath;

            string newPath = await SaveThumbnailFileAsync(thumbnail, $"projects/{projectId}/thumbnails");

            try
            {
                project.ThumbnailPath = newPath;
                project.ThumbnailGeneratedOn = DateTime.UtcNow;

                await projectRepository.SaveChangesAsync();
            }
            catch
            {
                fileStorageService.DeleteFile(newPath);
                throw;
            }

            if (!string.IsNullOrWhiteSpace(oldPath) && oldPath != newPath)
            {
                fileStorageService.DeleteFile(oldPath);
            }

            return newPath;
        }

        public async Task ClearProjectThumbnailAsync(int projectId)
        {
            var project = await projectRepository.GetForThumbnailUpdateAsync(projectId);

            if (project == null)
            {
                throw new InvalidOperationException($"Project {projectId} was not found.");
            }

            string? oldPath = project.ThumbnailPath;

            project.ThumbnailPath = null;
            project.ThumbnailGeneratedOn = null;

            await projectRepository.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(oldPath))
            {
                fileStorageService.DeleteFile(oldPath);
            }
        }

        private async Task<string> SaveThumbnailFileAsync(ThumbnailUpload thumbnail, string subFolder)
        {
            bool isValid = await fileStorageService.IsValidThumbnailAsync(thumbnail);

            if (!isValid)
            {
                throw new InvalidDataException("The supplied thumbnail is not a valid PNG file.");
            }

            thumbnail.Content.Position = 0;

            return await fileStorageService.SaveAsync(thumbnail.Content, thumbnail.FileName, subFolder);
        }
        public bool DeleteThumbnail(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return true;
            }

            return fileStorageService.DeleteFile(relativePath);
        }
    }
}
