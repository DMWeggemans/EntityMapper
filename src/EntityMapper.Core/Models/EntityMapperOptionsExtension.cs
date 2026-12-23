using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable EF1001
namespace EntityMapper.Core.Models
{
    /// <summary>
    /// EF Core options extension that enables EntityMapper query interception and holds
    /// repository naming and expansion configuration.
    /// </summary>
    public sealed class EntityMapperOptionsExtension : IDbContextOptionsExtension
    {
        private DbContextOptionsExtensionInfo? _info;

        /// <summary>
        /// Gets the repository naming templates and expansion settings for this context.
        /// </summary>
        public RepositoryOptions RepositoryOptions { get; } = new RepositoryOptions();

        /// <summary>
        /// Gets metadata describing this extension for EF Core service-provider caching.
        /// </summary>
        public DbContextOptionsExtensionInfo Info => _info ??= new EntityMapperOptionsExtensionInfo(this);

        /// <summary>
        /// Replaces the registered <c>IQueryCompiler</c> service with the EntityMapper compiler wrapper.
        /// </summary>
        /// <param name="services">The EF Core internal service collection.</param>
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

        /// <summary>
        /// Validates the extension against the active EF Core options.
        /// </summary>
        /// <param name="options">The EF Core context options.</param>
        public void Validate(IDbContextOptions options) { }
    }
}
