using EntityMapper.Generator.Models;

namespace EntityMapper.Generator.Extensions
{
    public static class RepositoryInfoExtensions
    {
        public static bool IsOpenGenericRepository(this RepositoryInfo info)
        => info.InterfaceName.IndexOf('<') >= 0
           || info.EntityTypeName is "TEntity"
           || (!info.EntityTypeName.Contains(".", StringComparison.Ordinal)
               && !info.EntityTypeName.Contains("::", StringComparison.Ordinal)
               && info.EntityTypeName.Length > 1
               && char.IsUpper(info.EntityTypeName[0])
               && char.IsUpper(info.EntityTypeName[1]));
    }
}
