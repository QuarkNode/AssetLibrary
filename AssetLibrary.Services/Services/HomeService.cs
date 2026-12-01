namespace AssetLibrary.Services.Services
{
    using AssetLibrary.Data.Repositories.Contracts;
    using AssetLibrary.Services.Contracts;
    using AssetLibrary.Services.Models.Home;
    using AssetLibrary.Services.Models.Project;

    public class HomeService : IHomeService
    {
        private readonly IProjectRepository projectRepository;

        public HomeService(IProjectRepository projectRepository)
        {
            this.projectRepository = projectRepository;
        }

        public async Task<HomeViewModel> GetHomeViewModelAsync(int? userId)
        {
            var viewModel = new HomeViewModel();

            if (!userId.HasValue)
            {
                return viewModel;
            }

            viewModel.IsLoggedIn = true;

            var projects = await projectRepository
                .GetByUserIdAndOrderedByNameAsNoTrackingAsync(userId.Value);

            viewModel.Projects = projects.Select(p => new ProjectCardViewModel
            {
                ProjectId = p.ProjectId,
                ProjectName = p.ProjectName,
                AssetCount = p.Assets?.Count(a => !a.IsDeleted) ?? 0,
                ThumbnailUrl = p.ThumbnailPath
            }).ToList();

            viewModel.ProjectCount = viewModel.Projects.Count;

            return viewModel;
        }
    }
}