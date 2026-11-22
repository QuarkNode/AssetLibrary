using AssetLibrary.Data.Models;

namespace AssetLibrary.Data.Repositories.Contracts
{
    public interface IProjectRepository : IRepository<Project>
    {
        Task<List<Project>> GetAllExistingAsync();
        Task<Project?> GetByIdAndUserIdAsync(int projectId, int userId);
        Task<Project?> GetByIdAsync(int projectId);
        Task<Project?> GetDetailsByIdAsync(int projectId);
        Task<Project?> GetProjectWithAssetsAsync(int projectId);
        Task<string?> GetProjectNameAsync(int routeProjectId, int userId);
        Task<bool> ExistsAndBelongsToUserAsync(int projectId, int userId);
        Task<int> CountByOwnerAsync(int userId);
        Task<List<string>?> GetModelPathsAsync(int projectId, int userId);

    }
}
