using AssetLibrary.Data.Models;

namespace AssetLibrary.Data.Repositories.Contracts
{
    public interface IProjectRepository : IRepository<Project>
    {
        Task<List<Project>> GetAllAsync();
        Task<Project?> GetByIdAsync(int projectId);
        Task<Project?> GetProjectWithAssetsAsync(int projectId);
        Task<string?> GetProjectNameAsync(int projectId, int userId);
        Task<bool> ExistsAndBelongsToUserAsync(int projectId, int userId);
        Task<int> CountByOwnerAsync(int userId);
        Task<List<string>?> GetModelPathsAsync(int projectId, int userId);

    }
}
