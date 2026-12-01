
namespace AssetLibrary.Extensions
{
    using AssetLibrary.Data.Repositories;
    using AssetLibrary.Data.Repositories.Contracts;
    using AssetLibrary.Services.Contracts;
    using AssetLibrary.Services.Services;
    using AssetLibrary.Web.Infrastructure;

    public static class ServiceCollectionExtension
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddScoped<IFileStorageService, FileStorageService>();
            services.AddScoped<IProjectService, ProjectService>();
            services.AddScoped<IAssetService, AssetService>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IHomeService, HomeService>();
            services.AddScoped<ITrashService, TrashService>();
            services.AddScoped<IThumbnailService, ThumbnailService>();

            services.AddScoped<IAdminDashboardService, AdminDashboardService>();
            services.AddScoped<IAdminUserService, AdminUserService>();

            services.AddScoped<IAssetRepository, AssetRepository>();
            services.AddScoped<IRevisionRepository, RevisionRepository>();
            services.AddScoped<IMaterialRepository, MaterialRepository>();
            services.AddScoped<IProjectRepository, ProjectRepository>();

            services.AddSingleton<IThumbnailRendererService, PlaywrightThumbnailGenerator>();

            return services;
        }
    }
}
