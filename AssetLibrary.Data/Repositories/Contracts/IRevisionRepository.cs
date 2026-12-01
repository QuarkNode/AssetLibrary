using AssetLibrary.Data.Models;

namespace AssetLibrary.Data.Repositories.Contracts
{
    public interface IRevisionRepository : IRepository<Revision>
    {
        Task<Revision?> GetForUserAsNoTrackingAsync(int revisionId, int userId);
        Task<Revision?> GetCurrentForAssetUserAsNoTrackingAsync(int assetId, int userId);

        Task<Revision?> GetForUserWithAssetAsync(int revisionId, int userId);
        Task<Revision?> GetPreviousForAssetAsync(int assetId, int excludedRevisionId);

        Task<Revision?> GetCurrentRevisionForDeletedAssetAsync(int assetId, int userId);
        Task<Revision?> GetForDeletedAssetByUserAsync(int revisionId, int userId);

        Task<Revision?> GetForThumbnailUpdateAsync(int revisionId);

        Task<int?> GetNextRevisionNumberAsync(int assetId);
    }
}
