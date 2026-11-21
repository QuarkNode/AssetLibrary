using AssetLibrary.Data.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Data.Repositories
{
    public abstract class BaseRepository<TEntity> : IRepository<TEntity>, IDisposable
        where TEntity : class
    {
        private readonly AssetLibraryDbContext dbContext;
        private readonly DbSet<TEntity> dbSet;
        protected BaseRepository(AssetLibraryDbContext dbContext)
        {
            this.dbContext = dbContext;
            this.dbSet = dbContext.Set<TEntity>();
        }

        public void Add(TEntity entity)
        {
            dbSet.Add(entity);
        }

        public async Task AddAsync(TEntity entity)
        {
            await dbSet.AddAsync(entity);
        }

        public void AddRange(IEnumerable<TEntity> entities)
        {
            dbSet.AddRange(entities);
        }

        public async Task AddRangeAsync(IEnumerable<TEntity> entities)
        {
            await dbSet.AddRangeAsync(entities);
        }

        public IQueryable<TEntity> All()
        {
            return dbSet.AsQueryable();
        }

        public IQueryable<TEntity> AllAsNoTracking()
        {
            return dbSet.AsNoTracking().AsQueryable();
        }

        public void Remove(TEntity entity)
        {
            dbSet.Remove(entity);
        }

        public void RemoveRange(IEnumerable<TEntity> entities)
        {
            dbSet.RemoveRange(entities);
        }

        public int SaveChanges()
        {
            return dbContext.SaveChanges();
        }

        public async Task<int> SaveChangesAsync()
        {
            return await dbContext.SaveChangesAsync();
        }

        public void Update(TEntity entity)
        {
            dbSet.Update(entity);
        }

        public void UpdateRange(IEnumerable<TEntity> entities)
        {
            dbSet.UpdateRange(entities);
        }
        public void Dispose()
        {
            dbContext.Dispose();
        }
    }
}
