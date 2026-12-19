using EntityMapper.Models;
using EntityMapper.Extensions;
using System.Linq.Expressions;
using System.Reflection;

namespace EntityMapper.Core.Models
{
    public sealed class ExpandingVisitor(
        IReadOnlyDictionary<string, object?>? outsideParameters = null,
        IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null) : ExpressionVisitor
    {
        private readonly IReadOnlyDictionary<string, object?>? _outsideParameters = outsideParameters;
        private readonly IReadOnlyDictionary<string, LambdaExpression>? _nestedMappers = nestedMappers;
        private readonly HashSet<string> _activeKeys = new(StringComparer.Ordinal);
        private readonly Stack<string> _activeStack = new();

        public bool Changed { get; private set; }

        public void ResetChanged()
            => Changed = false;

        internal static bool IsMapperExpressionType(Type type)
            => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(MapperExpression<,>)
               || typeof(IMapperExpression).IsAssignableFrom(type);

        internal static bool IsMapperCreateMethod(MethodInfo method)
            => method.DeclaringType == typeof(Mapper) && method.Name == nameof(Mapper.Create);

        internal static bool IsInMemoryMethod(MethodInfo method)
            => method.Name == nameof(MapperExpression<object, object>.InMemory)
               && method.DeclaringType is not null
               && IsMapperExpressionType(method.DeclaringType);

        internal static bool IsCompileMethod(MethodInfo method)
            => method.Name == nameof(LambdaExpression.Compile)
               && method.DeclaringType is not null
               && typeof(LambdaExpression).IsAssignableFrom(method.DeclaringType);

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (_outsideParameters is not null && node.Name is not null && _outsideParameters.TryGetValue(node.Name, out object? value))
            {
                Changed = true;
                return Expression.Constant(value, node.Type);
            }

            return base.VisitParameter(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (IsInMemoryMethod(node.Method))
            {
                if (node.Object is null)
                    throw new InvalidOperationException("Encountered an InMemory() call without a MapperExpression receiver.");

                (LambdaExpression lambda, Expression? targetFromReceiver, string key) = ResolveMapperExpression(node.Object);

                Expression targetArgument;
                if (node.Arguments.Count == 1)
                {
                    targetArgument = Visit(node.Arguments[0]);
                }
                else if (node.Arguments.Count == 0)
                {
                    if (targetFromReceiver is null)
                        throw new InvalidOperationException(
                            $"Cannot expand MapperExpression '{key}' via parameterless .InMemory() in a query. " +
                            "Use .InMemory(entity) for static/unbound mapper templates or invoke a mapper factory with an entity receiver.");

                    targetArgument = Visit(targetFromReceiver);
                }
                else
                {
                    throw new InvalidOperationException($"Unsupported InMemory overload on '{key}' with {node.Arguments.Count} arguments.");
                }

                Changed = true;
                return InlineLambda(lambda, targetArgument, key);
            }

            if (TryGetRegisteredMapper(node.Method, out LambdaExpression? nested, out string registeredKey))
            {
                Expression? targetExpr = node.Object ?? (node.Arguments.Count > 0 ? node.Arguments[0] : null);
                if (targetExpr is null)
                    throw new InvalidOperationException($"Registered mapper '{registeredKey}' was invoked without a source entity argument.");

                Changed = true;
                return InlineLambda(nested!, Visit(targetExpr), registeredKey);
            }

            return base.VisitMethodCall(node);
        }

        internal (LambdaExpression Lambda, Expression? TargetEntityExpr, string Key) ResolveMapperExpression(Expression expression)
        {
            Expression unwrapped = UnwrapExpression(expression);

            switch (unwrapped)
            {
                case MemberExpression member:
                    return ResolveMemberMapper(member);

                case MethodCallExpression call when IsMapperCreateMethod(call.Method):
                    return ResolveMapperCreateCall(call);

                case MethodCallExpression call when IsMapperExpressionType(call.Type):
                    return ResolveFactoryMethodCall(call);

                case ConstantExpression constant when constant.Value is IMapperExpression mapper:
                    return (mapper.RawExpression, null, $"Constant<{constant.Type.Name}>");

                default:
                    throw new InvalidOperationException(
                        $"Unsupported MapperExpression node '{unwrapped.NodeType}' ({unwrapped}) encountered during SQL expansion. " +
                        "Expected a static readonly MapperExpression field/property, a Mapper.Create(...) call, or a method returning MapperExpression<TSource, TResult>.");
            }
        }

        private (LambdaExpression Lambda, Expression? TargetEntityExpr, string Key) ResolveMemberMapper(MemberExpression member)
        {
            string key = FormatMemberKey(member.Member);

            if (member.Expression is not null)
                throw new InvalidOperationException(
                    $"Cannot expand instance member '{key}' as a MapperExpression during SQL translation. " +
                    "Define reusable templates as static readonly MapperExpression<TSource, TResult> fields or properties.");

            object? value = member.Member switch
            {
                FieldInfo field => field.GetValue(null),
                PropertyInfo property => property.GetValue(null),
                _ => throw new InvalidOperationException($"Unsupported member kind '{member.Member.MemberType}' for MapperExpression '{key}'.")
            };

            if (value is not IMapperExpression mapper)
                throw new InvalidOperationException($"Static member '{key}' returned null or a value that is not a MapperExpression.");

            // Intentionally ignore any captured Source on bound instances.
            return (mapper.RawExpression, null, key);
        }

        private static (LambdaExpression Lambda, Expression? TargetEntityExpr, string Key) ResolveMapperCreateCall(MethodCallExpression call)
        {
            if (call.Arguments.Count == 1)
            {
                LambdaExpression lambda = ExtractLambdaArgument(call.Arguments[0], "Mapper.Create(expression)");
                return (lambda, null, $"Mapper.Create<{FormatTypePair(lambda)}>");
            }

            if (call.Arguments.Count == 2)
            {
                LambdaExpression lambda = ExtractLambdaArgument(call.Arguments[1], "Mapper.Create(source, expression)");
                // Use the AST source expression, never evaluate it.
                return (lambda, call.Arguments[0], $"Mapper.Create<{FormatTypePair(lambda)}>");
            }

            throw new InvalidOperationException($"Unsupported Mapper.Create overload with {call.Arguments.Count} arguments.");
        }

        private (LambdaExpression Lambda, Expression? TargetEntityExpr, string Key) ResolveFactoryMethodCall(MethodCallExpression call)
        {
            string key = FormatMethodKey(call.Method);
            Expression? targetEntityExpr = call.Object ?? (call.Arguments.Count > 0 ? call.Arguments[0] : null);

            if (TryGetRegisteredMapper(call.Method, out LambdaExpression? registered, out _))
                return (registered!, targetEntityExpr, key);

            if (!call.Method.IsStatic)
                throw new InvalidOperationException(
                    $"Cannot expand instance method '{key}' returning MapperExpression without registering it in nestedMappers.");

            ParameterInfo[] parameters = call.Method.GetParameters();
            object?[] args = new object?[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                if (i == 0 && targetEntityExpr is not null)
                {
                    // Pass default(TSource) so the factory builds the expression tree without evaluating an entity instance.
                    args[i] = GetDefaultValue(parameters[i].ParameterType);
                }
                else
                {
                    args[i] = EvaluateExtraArgument(call.Arguments[i], key, parameters[i].Name);
                }
            }

            object? result;
            try
            {
                result = call.Method.Invoke(null, args);
            }
            catch (TargetInvocationException ex)
            {
                throw new InvalidOperationException(
                    $"Failed to extract expression template from mapper method '{key}'. " +
                    "Ensure the factory does not dereference the source entity outside the lambda expression.",
                    ex.InnerException ?? ex);
            }

            if (result is not IMapperExpression mapper)
                throw new InvalidOperationException($"Mapper method '{key}' returned null or a value that is not a MapperExpression.");

            // Intentionally ignore any captured Source on the returned MapperExpression.
            return (mapper.RawExpression, targetEntityExpr, key);
        }

        private Expression InlineLambda(LambdaExpression lambda, Expression targetArgument, string key)
        {
            if (lambda.Parameters.Count != 1)
                throw new InvalidOperationException(
                    $"MapperExpression '{key}' must have exactly 1 parameter, but found {lambda.Parameters.Count}.");

            if (!_activeKeys.Add(key))
            {
                string cycle = string.Join(" -> ", _activeStack.Reverse());
                throw new InvalidOperationException($"Cyclic MapperExpression detected: {cycle} -> {key}.");
            }

            _activeStack.Push(key);
            try
            {
                Expression replaced = ParameterReplacer.Replace(lambda.Body, lambda.Parameters[0], targetArgument);
                return Visit(replaced);
            }
            finally
            {
                _activeStack.Pop();
                _activeKeys.Remove(key);
            }
        }

        private bool TryGetRegisteredMapper(MethodInfo method, out LambdaExpression? lambda, out string key)
        {
            key = FormatMethodKey(method);
            lambda = null;

            if (_nestedMappers is null)
                return false;

            if (_nestedMappers.TryGetValue(key, out lambda))
                return true;

            if (_nestedMappers.TryGetValue(method.Name, out lambda))
            {
                key = method.Name;
                return true;
            }

            return false;
        }

        private static LambdaExpression ExtractLambdaArgument(Expression argument, string context)
        {
            Expression unwrapped = UnwrapExpression(argument);
            if (unwrapped is LambdaExpression lambda)
                return lambda;

            throw new InvalidOperationException(
                $"Cannot extract lambda expression from {context}. " +
                $"Expected an inline lambda expression, but found '{unwrapped.NodeType}'.");
        }

        private static Expression UnwrapExpression(Expression expression)
        {
            while (expression is UnaryExpression { NodeType: ExpressionType.Quote or ExpressionType.Convert or ExpressionType.ConvertChecked } unary)
                expression = unary.Operand;

            return expression;
        }

        private static object? EvaluateExtraArgument(Expression argument, string methodKey, string? parameterName)
        {
            if (argument is ConstantExpression constant)
                return constant.Value;

            if (ContainsUnboundParameter(argument))
                throw new InvalidOperationException(
                    $"Cannot expand mapper method '{methodKey}': argument '{parameterName}' references a query parameter that cannot be evaluated locally.");

            try
            {
                return Expression.Lambda<Func<object?>>(Expression.Convert(argument, typeof(object))).Compile()();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to evaluate argument '{parameterName}' while expanding mapper method '{methodKey}'.",
                    ex);
            }
        }

        private static bool ContainsUnboundParameter(Expression expression)
        {
            var finder = new ParameterFinder();
            finder.Visit(expression);
            return finder.Found;
        }

        private static object? GetDefaultValue(Type type)
            => type.IsValueType ? Activator.CreateInstance(type) : null;

        private static string FormatMemberKey(MemberInfo member)
            => member.DeclaringType is not null ? $"{member.DeclaringType.FullName}.{member.Name}" : member.Name;

        private static string FormatMethodKey(MethodInfo method)
            => method.DeclaringType is not null ? $"{method.DeclaringType.FullName}.{method.Name}" : method.Name;

        private static string FormatTypePair(LambdaExpression lambda)
            => lambda.Parameters.Count == 1
                ? $"{lambda.Parameters[0].Type.Name}, {lambda.ReturnType.Name}"
                : lambda.ReturnType.Name;
    }
}
