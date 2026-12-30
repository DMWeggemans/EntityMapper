using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.Extensions.DependencyInjection;
using EntityMapper.Core.Options;
using EntityMapper.Core.Query;

namespace EntityMapper.Core.Extensions
{
    /// <summary>
    /// Registers EntityMapper services and query compiler replacement on the EF Core internal provider.
    /// </summary>
    public sealed class EntityMapperOptionsExtension(RepositoryOptions options) : IDbContextOptionsExtension
    {
        private DbContextOptionsExtensionInfo? _info;

        public RepositoryOptions Options { get; } = options
            ?? throw new ArgumentNullException(nameof(options));

        public DbContextOptionsExtensionInfo Info => _info
            ??= new ExtensionInfo(this);

        public void ApplyServices(IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton(Options);

            ServiceDescriptor? existing = services.FirstOrDefault(d => d.ServiceType == typeof(IQueryCompiler));
            if (existing is null)
            {
                services.AddScoped<IQueryCompiler, EntityMapperQueryCompiler>();
                return;
            }

            services.Remove(existing);

            services.Add(ServiceDescriptor.Scoped<IQueryCompiler>(sp =>
            {
                IQueryCompiler inner = CreateInnerCompiler(sp, existing);
                RepositoryOptions resolvedOptions = sp.GetService<RepositoryOptions>() ?? Options;
                return new EntityMapperQueryCompiler(inner, resolvedOptions);
            }));
        }

        private static IQueryCompiler CreateInnerCompiler(IServiceProvider sp, ServiceDescriptor existing)
        {
            if (existing.ImplementationInstance is IQueryCompiler instance)
                return instance;

            if (existing.ImplementationFactory is not null)
                return (IQueryCompiler)existing.ImplementationFactory(sp);

            if (existing.ImplementationType is not null)
                return (IQueryCompiler)ActivatorUtilities.CreateInstance(sp, existing.ImplementationType);

            throw new InvalidOperationException("Could not resolve original IQueryCompiler descriptor.");
        }

        public void Validate(IDbContextOptions options)
        {
            if (Options.MaxExpansionIterations < 1)
                throw new InvalidOperationException("MaxExpansionIterations must be at least 1.");
        }

        private sealed class ExtensionInfo(EntityMapperOptionsExtension extension) : DbContextOptionsExtensionInfo(extension)
        {
            private readonly EntityMapperOptionsExtension TypedExtension = extension;

            public override bool IsDatabaseProvider
                => false;

            public override string LogFragment
                => $"EntityMapper(MaxExpansionIterations={TypedExtension.Options.MaxExpansionIterations}) ";

            public override int GetServiceProviderHashCode()
                => HashCode.Combine(TypedExtension.Options.MaxExpansionIterations, TypedExtension.Options.ImplementationTemplate, TypedExtension.Options.InterfaceTemplate);

            public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other)
                => other is ExtensionInfo otherInfo
                   && TypedExtension.Options.MaxExpansionIterations == otherInfo.TypedExtension.Options.MaxExpansionIterations
                   && string.Equals(TypedExtension.Options.ImplementationTemplate, otherInfo.TypedExtension.Options.ImplementationTemplate, StringComparison.Ordinal)
                   && string.Equals(TypedExtension.Options.InterfaceTemplate, otherInfo.TypedExtension.Options.InterfaceTemplate, StringComparison.Ordinal);

            public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
            {
                debugInfo["EntityMapper:MaxExpansionIterations"] = TypedExtension.Options.MaxExpansionIterations.ToString();
                debugInfo["EntityMapper:ImplementationTemplate"] = TypedExtension.Options.ImplementationTemplate;
                debugInfo["EntityMapper:InterfaceTemplate"] = TypedExtension.Options.InterfaceTemplate;
            }
        }
    }
}
