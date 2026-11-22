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
                .CountAsync(p => p.OwnerId == userId);
        }

        public async Task<bool> ExistsAndBelongsToUserAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .SingleOrDefaultAsync(p => p.ProjectId == projectId && p.OwnerId == userId && !p.IsDeleted) != null ? true : false;
        }

        public async Task<List<Project>> GetAllExistingAsync()
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Where(p => !p.IsDeleted)
                .ToListAsync();
        }

        public async Task<Project?> GetByIdAndUserIdAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .Include(p => p.Assets)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId
                                       && p.OwnerId == userId
                                       && !p.IsDeleted);
        }

        public async Task<Project?> GetByIdAsync(int projectId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && !p.IsDeleted);
        }

        public async Task<Project?> GetDetailsByIdAsync(int projectId)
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

        public Task<List<string>?> GetModelPathsAsync(int projectId, int userId)
        {
            throw new NotImplementedException();
        }

        public async Task<string?> GetProjectNameAsync(int routeProjectId, int userId)
        {
            return await dbContext.Projects
                .AsNoTracking()
                .Where(p => p.ProjectId == routeProjectId && p.OwnerId == userId && !p.IsDeleted)
                .Select(p => p.ProjectName)
                .FirstOrDefaultAsync();
        }

        public Task<Project?> GetProjectWithAssetsAsync(int projectId)
        {
            throw new NotImplementedException();
        }
    }
}
