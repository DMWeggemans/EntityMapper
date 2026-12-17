using EntityMapper.Core.Functions;
using System.Linq.Expressions;
using System.Reflection;

namespace EntityMapper.Core.Models
{
    public class MappingProxy<TRepository> : DispatchProxy
    {
        private TRepository _target = default!;
        private LambdaExpression _selector = default!;

        internal void Initialize(TRepository target, LambdaExpression selector)
        {
            _target = target;
            _selector = selector;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            MethodInfo method = _target!.GetType()
                .GetMethod(
                    targetMethod!.Name,
                    [..targetMethod.GetParameters().Select(p => p.ParameterType)]
                )!;

            MethodInfo helper = typeof(MappingProxy<TRepository>).GetMethod(
                nameof(MapperFunctions.RunScopeAsync),
                BindingFlags.NonPublic | BindingFlags.Static
            )!;

            return helper.Invoke(null, [_target, method, args, _selector]);
        }
    }
}
