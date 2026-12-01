using AssetLibrary.Services.Models.Revision;
using AssetLibrary.Services.Models.Trash;

namespace AssetLibrary.Services.Contracts
{
    public interface ITrashService
    {
        Task<List<DeletedProjectViewModel>> GetDeletedProjectsViewModelAsync(int userId);
        Task<DeletedProjectDetailsViewModel?> GetDeletedProjectDetailsAsync(int projectId, int userId);
        Task<RevisionFileViewModel?> GetDeletedAssetCurrentRevisionFileAsync(int assetId, int userId);
        Task<RevisionFileViewModel?> GetDeletedRevisionFileAsync(int revisionId, int userId);
        Task<bool> RestoreProjectAsync(int projectId, int userId);
        Task<bool> DeletePermanentlyAsync(int projectId, int userId);
        Task<bool> DeleteAssetPermanentlyAsync(int assetId, int userId);
    }
}
