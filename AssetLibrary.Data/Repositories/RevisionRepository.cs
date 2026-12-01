using AssetLibrary.Data.Models;
using AssetLibrary.Data.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Data.Repositories
{
    public class RevisionRepository : BaseRepository<Revision>, IRevisionRepository
    {
        private readonly AssetLibraryDbContext dbContext;
        public RevisionRepository(AssetLibraryDbContext dbContext) : base(dbContext)
        {
            this.dbContext = dbContext;
        }
        public async Task<Revision?> GetCurrentForAssetUserAsNoTrackingAsync(int assetId, int userId)
        {
            return await dbContext.Revisions
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.AssetId == assetId && r.Asset.OwnerId == userId && !r.Asset.IsDeleted && r.RevisionId == r.Asset.CurrentRevisionId);
        }

        public async Task<Revision?> GetCurrentRevisionForDeletedAssetAsync(int assetId, int userId)
        {
            return await dbContext.Revisions
                .AsNoTracking()
                .Where(r =>
                    r.AssetId == assetId &&
                    r.Asset.CurrentRevisionId == r.RevisionId &&
                    r.Asset.IsDeleted &&
                    r.Asset.Project.IsDeleted &&
                    r.Asset.Project.OwnerId == userId)
                .FirstOrDefaultAsync();
        }

        public async Task<Revision?> GetForDeletedAssetByUserAsync(int revisionId, int userId)
        {
            return await dbContext.Revisions
                .AsNoTracking()
                .Where(r =>
                    r.RevisionId == revisionId &&
                    r.Asset.IsDeleted &&
                    r.Asset.Project.IsDeleted &&
                    r.Asset.Project.OwnerId == userId)
                .FirstOrDefaultAsync();
        }

        public async Task<Revision?> GetForThumbnailUpdateAsync(int revisionId)
        {
            return await dbContext.Revisions
                .FirstOrDefaultAsync(r => r.RevisionId == revisionId);
        }

        public async Task<Revision?> GetForUserAsNoTrackingAsync(int revisionId, int userId)
        {
            return await dbContext.Revisions
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.RevisionId == revisionId && r.Asset.OwnerId == userId && !r.Asset.IsDeleted);
        }

        public async Task<Revision?> GetForUserWithAssetAsync(int revisionId, int userId)
        {
            return await dbContext.Revisions
                .Include(r => r.Asset)
                .FirstOrDefaultAsync(r => r.RevisionId == revisionId && r.Asset.OwnerId == userId && !r.Asset.IsDeleted);
        }

        public async Task<int?> GetNextRevisionNumberAsync(int assetId)
        {
            return await dbContext.Revisions
                .Where(r => r.AssetId == assetId)
                .MaxAsync(r => (int?)r.RevisionNumber);
        }

        public async Task<Revision?> GetPreviousForAssetAsync(int assetId, int excludedRevisionId)
        {
            return await dbContext.Revisions
                .Where(r => r.AssetId == assetId && r.RevisionId != excludedRevisionId)
                .OrderByDescending(r => r.RevisionNumber)
                .FirstOrDefaultAsync();
        }
    }
}
