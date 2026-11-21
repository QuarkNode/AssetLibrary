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

        public Task<int> CountByOwnerAsync(int userId)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> ExistsAndBelongsToUserAsync(int projectId, int userId)
        {
            return await dbContext.Projects
                .SingleOrDefaultAsync(p => p.ProjectId == projectId && p.OwnerId == userId && !p.IsDeleted) != null ? true : false;
        }

        public async Task<List<Project>> GetAllAsync()
        {
            return await dbContext.Projects
                .AsNoTracking()
                .ToListAsync();
        }

        public Task<Project?> GetByIdAsync(int projectId)
        {
            throw new NotImplementedException();
        }

        public Task<List<string>?> GetModelPathsAsync(int projectId, int userId)
        {
            throw new NotImplementedException();
        }

        public Task<string?> GetProjectNameAsync(int projectId, int userId)
        {
            throw new NotImplementedException();
        }

        public Task<Project?> GetProjectWithAssetsAsync(int projectId)
        {
            throw new NotImplementedException();
        }
    }
}
