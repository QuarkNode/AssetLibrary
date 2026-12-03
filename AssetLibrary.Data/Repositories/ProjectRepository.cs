using AssetLibrary.Data.Models;
using AssetLibrary.Data.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Data.Repositories
{
    public class ProjectRepository : BaseRepository<Project>, IProjectRepository
    {
        private readonly AssetLibraryDbContext dbContext;

        public ProjectRepository(AssetLibraryDbContext dbContext)
            : base(dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<int> CountByOwnerAsync(int userId)
        {
            return await dbContext.Projects
                .CountAsync(p => p.OwnerId == userId && !p.IsDeleted);
        }

        public async Task<bool> ExistsAndBelongsToUserAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .AnyAsync(p => p.ProjectId == projectId && p.OwnerId == userId && !p.IsDeleted);
        }

        public async Task<List<Project>> GetAllExistingAsNoTrackingAsync()
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Where(p => !p.IsDeleted)
                .ToListAsync();
        }

        public async Task<List<Project>> GetSoftDeletedProjectsByUserIdAsNoTrackingAsync(int userId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Include(p => p.Assets)
                .Where(p => p.OwnerId == userId && p.IsDeleted)
                .ToListAsync();
        }

        public async Task<List<Project>> GetByUserIdAndOrderedByNameAsNoTrackingAsync(int userId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Include(a => a.Assets)
                .Where(p => p.OwnerId == userId && !p.IsDeleted)
                .OrderBy(p => p.ProjectName)
                .ToListAsync();
        }
        public async Task<Project?> GetByIdAndUserAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .Include(p => p.Assets)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.OwnerId == userId && !p.IsDeleted);
        }

        public async Task<Project?> GetDeletedByIdAndUserAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .Include(p => p.Assets)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.OwnerId == userId && p.IsDeleted);
        }

        public async Task<Project?> GetByIdAsNoTrackingAsync(int projectId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && !p.IsDeleted);
        }

        public async Task<Project?> GetDeletedProjectDetailsByIdAsNoTrackingAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Include(p => p.Owner)
                .Include(p => p.Assets)
                    .ThenInclude(a => a.Revisions)
                .Include(p => p.Assets)
                    .ThenInclude(a => a.Material)
                .Include(p => p.Assets)
                    .ThenInclude(a => a.CurrentRevision)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.OwnerId == userId && p.IsDeleted);
        }

        public async Task<Project?> GetProjectDetailsByIdAsNoTrackingAsync(int projectId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Include(p => p.Owner)
                .Include(p => p.Assets)
                    .ThenInclude(a => a.Material)
                .Include(p => p.Assets)
                    .ThenInclude(a => a.CurrentRevision)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && !p.IsDeleted);
        }

        public async Task<List<string>?> GetModelPathsAsync(int projectId, int userId)
        {
            var project = await dbContext.Projects
                .AsNoTracking()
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

        public async Task<string?> GetProjectNameAsNoTrackingAsync(int routeProjectId, int userId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Where(p => p.ProjectId == routeProjectId && p.OwnerId == userId && !p.IsDeleted)
                .Select(p => p.ProjectName)
                .FirstOrDefaultAsync();
        }

        public async Task<Project?> GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .Include(p => p.Assets)
                    .ThenInclude(a => a.Revisions)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.OwnerId == userId && p.IsDeleted);
        }

        public async Task<Project?> GetForThumbnailUpdateAsync(int projectId)
        {
            return await dbContext.Projects
                .FirstOrDefaultAsync(p => p.ProjectId == projectId);
        }

        public async Task<Project?> GetProjectDetailsByIdAndUserAsNoTrackingAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Include(p => p.Owner)
                .Include(p => p.Assets)
                .ThenInclude(a => a.Material)
                    .Include(p => p.Assets)
                .ThenInclude(a => a.CurrentRevision)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.OwnerId == userId && !p.IsDeleted);
        }
    }
}
