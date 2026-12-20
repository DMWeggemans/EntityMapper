using Microsoft.EntityFrameworkCore;
using EntityMapper.MinimalSample.Domain.Interfaces;
using EntityMapper.MinimalSample.Infrastructure.Persistence;

namespace EntityMapper.MinimalSample.Infrastructure.Repositories;

public class Repository<TEntity>(ApplicationDBContext context) : IRepository<TEntity> where TEntity : class
{
    protected DbSet<TEntity> Set => context.Set<TEntity>();

    public async Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.ToListAsync(cancellationToken);
}
