using AssetLibrary.Data.Models;

namespace AssetLibrary.Data.Repositories.Contracts
{
    public interface IProjectRepository : IRepository<Project>
    {
        Task<List<Project>> GetAllExistingAsNoTrackingAsync();
        Task<List<Project>> GetByUserIdAndOrderedByNameAsNoTrackingAsync(int userId);
        Task<Project?> GetDeletedProjectDetailsByIdAsNoTrackingAsync(int projectId, int userId);
        Task<Project?> GetProjectDetailsByIdAsNoTrackingAsync(int projectId);
        Task<List<Project>> GetSoftDeletedProjectsByUserIdAsNoTrackingAsync(int userId);
        Task<string?> GetProjectNameAsNoTrackingAsync(int routeProjectId, int userId);

        Task<List<string>?> GetModelPathsAsync(int projectId, int userId);

        Task<Project?> GetProjectDetailsByIdAndUserAsNoTrackingAsync(int projectId, int userId);
        Task<Project?> GetForThumbnailUpdateAsync(int projectId);

        Task<Project?> GetByIdAndUserAsync(int projectId, int userId);
        Task<Project?> GetDeletedByIdAndUserAsync(int projectId, int userId);
        Task<Project?> GetByIdAsNoTrackingAsync(int projectId);
        Task<Project?> GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync(int projectId, int userId);

        Task<bool> ExistsAndBelongsToUserAsync(int projectId, int userId);
        Task<int> CountByOwnerAsync(int userId);


    }
}
