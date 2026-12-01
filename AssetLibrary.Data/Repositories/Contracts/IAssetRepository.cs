using AssetLibrary.Data.Models;

namespace AssetLibrary.Data.Repositories.Contracts
{
    public interface IAssetRepository : IRepository<Asset>
    {
        Task<Asset?> GetForUserAsNoTrackingAsync(int assetId, int userId);
        Task<Asset?> GetDetailsForUserAsNoTrackingAsync(int assetId, int userId);
        Task<Asset?> GetForUserWithProjectsAndCurrentRevisionAsNoTrackingAsync(int assetId, int userId);

        Task<Asset?> GetForUserAsync(int assetId, int userId);
        Task<Asset?> GetForDeleteViewModelAsync(int assetId, int userId);
        Task<Asset?> GetWithRevisionsForUserAsync(int assetId, int userId);
        Task<Asset?> GetDeletedWithRevisionsForUserAsync(int assetId, int userId);

    }
}
