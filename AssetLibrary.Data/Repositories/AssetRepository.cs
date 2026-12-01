using AssetLibrary.Data.Models;
using AssetLibrary.Data.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Data.Repositories
{
    public class AssetRepository : BaseRepository<Asset>, IAssetRepository
    {
        private readonly AssetLibraryDbContext dbContext;
        public AssetRepository(AssetLibraryDbContext dbContext) : base(dbContext)
        {
            this.dbContext = dbContext;
        }
        public async Task<Asset?> GetDetailsForUserAsNoTrackingAsync(int assetId, int userId)
        {
            return await dbContext.Assets
                .AsNoTracking()
                .Include(a => a.Project)
                .Include(a => a.Material)
                .Include(a => a.Owner)
                .Include(a => a.CurrentRevision)
                .Include(a => a.Revisions)
                    .ThenInclude(r => r.UploadedByUser)
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.OwnerId == userId && !a.IsDeleted);
        }

        public async Task<Asset?> GetForUserAsNoTrackingAsync(int assetId, int userId)
        {
            return await dbContext.Assets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.OwnerId == userId && !a.IsDeleted);
        }
        public async Task<Asset?> GetForUserWithProjectsAndCurrentRevisionAsNoTrackingAsync(int assetId, int userId)
        {
            return await dbContext.Assets
                .AsNoTracking()
                .Include(a => a.Project)
                .Include(a => a.CurrentRevision)
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.OwnerId == userId && !a.IsDeleted);
        }

        public async Task<Asset?> GetForDeleteViewModelAsync(int assetId, int userId)
        {
            return await dbContext.Assets
                .Include(a => a.Project)
                .Include(a => a.CurrentRevision)
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.OwnerId == userId && !a.IsDeleted);
        }

        public async Task<Asset?> GetForUserAsync(int assetId, int userId)
        {
            return await dbContext.Assets
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.OwnerId == userId && !a.IsDeleted);
        }

        public async Task<Asset?> GetWithRevisionsForUserAsync(int assetId, int userId)
        {
            return await dbContext.Assets
                .Include(a => a.Revisions)
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.OwnerId == userId && !a.IsDeleted);
        }

        public async Task<Asset?> GetDeletedWithRevisionsForUserAsync(int assetId, int userId)
        {
            return await dbContext.Assets
                .Include(a => a.Revisions)
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.OwnerId == userId && a.IsDeleted);
        }
    }
}
