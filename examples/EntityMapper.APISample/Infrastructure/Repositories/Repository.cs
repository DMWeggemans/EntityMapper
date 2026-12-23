using EntityMapper.APISample.Infrastructure.Persistence;
using EntityMapper.APISample.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EntityMapper.APISample.Infrastructure.Repositories;

public class Repository<TEntity>(ApplicationDBContext context) : IRepository<TEntity> where TEntity : class
{
    protected DbSet<TEntity> Set => context.Set<TEntity>();

    public async Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.ToListAsync(cancellationToken);
}
