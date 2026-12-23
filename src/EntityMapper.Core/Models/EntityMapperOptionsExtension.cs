using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable EF1001
namespace EntityMapper.Core.Models
{
    public sealed class EntityMapperOptionsExtension : IDbContextOptionsExtension
    {
        private DbContextOptionsExtensionInfo? _info;

        public RepositoryOptions RepositoryOptions { get; } = new RepositoryOptions();
        public DbContextOptionsExtensionInfo Info => _info ??= new EntityMapperOptionsExtensionInfo(this);

        public void ApplyServices(IServiceCollection services)
        {
            ServiceDescriptor? existing = services.LastOrDefault(d => d.ServiceType == typeof(IQueryCompiler));
            if (existing is null)
                return;

            services.Remove(existing);
            services.Add(new ServiceDescriptor(typeof(IQueryCompiler), provider =>
            {
                IQueryCompiler inner = existing.ImplementationType is not null
                    ? (IQueryCompiler) ActivatorUtilities.CreateInstance(provider, existing.ImplementationType)
                    : existing.ImplementationFactory is not null
                        ? (IQueryCompiler)existing.ImplementationFactory(provider)
                        : (IQueryCompiler)existing.ImplementationInstance!;

                return new EntityMapperQueryCompiler(inner);
            }, existing.Lifetime));
        }

        public void Validate(IDbContextOptions options) { }
    }
}
