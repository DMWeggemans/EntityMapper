namespace Project.Domain.Interfaces;

public interface IRepository<TEntity>
{
    Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);
}
