using AssetLibrary.Data.Models;
using AssetLibrary.Data.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Data.Repositories
{
    public class MaterialRepository : BaseRepository<Material>, IMaterialRepository
    {
        private readonly AssetLibraryDbContext dbContext;
        public MaterialRepository(AssetLibraryDbContext dbContext) : base(dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<List<Material>> GetAllAsync()
        {
            return await dbContext.Materials
                .AsNoTracking()
                .ToListAsync();
        }
    }
}
