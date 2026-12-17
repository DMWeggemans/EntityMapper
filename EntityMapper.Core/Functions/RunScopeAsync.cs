using EntityMapper.Core.Models;
using System.Linq.Expressions;
using System.Reflection;

namespace EntityMapper.Core.Functions
{
    public static partial class MapperFunctions
    {
        public static async Task<List<TValue>> RunScopeAsync<TValue>(object target, MethodInfo method, object?[]? args, LambdaExpression selector)
        {
            ScopeData previous = MappingScope.Current.Value!;
            ScopeData current = new ScopeData()
            {
                Selector = selector
            };

            MappingScope.Current.Value = current;
            try
            {
                Task task = (Task) method.Invoke(target, args)!;
                await task.ConfigureAwait(false);
                return (List<TValue>) current.Result!;
            }
            finally
            {
                MappingScope.Current.Value = previous;
            }
        }
    }
}
