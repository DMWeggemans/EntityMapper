namespace EntityMapper.Tests.Repositories;

public interface IRepository<TEntity>
{
    Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);
}
