using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EntityMapper.Core.Models
{
    internal sealed class EntityMapperOptionsExtensionInfo(IDbContextOptionsExtension extension)
        : DbContextOptionsExtensionInfo(extension)
    {
        public override bool IsDatabaseProvider => false;

        public override string LogFragment => "using EntityMapper ";

        public override int GetServiceProviderHashCode() => 0;

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other)
            => other is EntityMapperOptionsExtensionInfo;

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
            => debugInfo["EntityMapper:Enabled"] = "true";
    }
}
