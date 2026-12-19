using EntityMapper.APISample.Domain.Interfaces;
using EntityMapper.APISample.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EntityMapper.APISample.Infrastructure.Repositories;

public class Repository<TEntity>(SampleDbContext context) : IRepository<TEntity>
    where TEntity : class
{
    protected SampleDbContext Context { get; } = context;
    protected DbSet<TEntity> Set { get; } = context.Set<TEntity>();

    public Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        => Set.ToListAsync(cancellationToken);
}
