using EntityMapper.Models.Interfaces;
using EntityMapper.Models.Models;
using System.Linq.Expressions;
using System.Reflection;

namespace EntityMapper.Models.Expressions
{
    /// <summary>
    /// Walks an expression tree and replaces mapper calls and <c>.InMemory(...)</c> markers with their inline bodies.
    /// </summary>
    public sealed class ExpandingVisitor(IReadOnlyDictionary<string, object?>? outsideParameters = null, IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null) : ExpressionVisitor
    {
        private readonly IReadOnlyDictionary<string, object?>? OutsideParameters = outsideParameters;
        private readonly IReadOnlyDictionary<string, LambdaExpression>? NestedMappers = nestedMappers;

        private readonly HashSet<string> ActiveKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly Stack<string> ActiveStack = new Stack<string>();

        /// <summary>
        /// True if the last walk rewrote at least one node.
        /// </summary>
        public bool Changed { get; private set; }

        /// <summary>
        /// Clears <see cref="Changed"/> before another pass.
        /// </summary>
        public void ResetChanged()
            => Changed = false;

        internal static bool IsMapperExpressionType(Type type)
            => (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(MapperExpression<,>)) || typeof(IMapperExpression).IsAssignableFrom(type);

        internal static bool IsMapperCreateMethod(MethodInfo method)
            => method.Name == "Create" && method.DeclaringType?.FullName == "EntityMapper.Extensions.Mapper";

        internal static bool IsInMemoryMethod(MethodInfo method)
            => method.Name == nameof(MapperExpression<,>.InMemory) && method.DeclaringType is not null && IsMapperExpressionType(method.DeclaringType);

        internal static bool IsCompileMethod(MethodInfo method)
            => method.Name == nameof(LambdaExpression.Compile) && method.DeclaringType is not null && typeof(LambdaExpression).IsAssignableFrom(method.DeclaringType);

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (OutsideParameters is not null && node.Name is not null && OutsideParameters.TryGetValue(node.Name, out object? value))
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

                (LambdaExpression lambdaExpression, Expression? targetFromReceiver, string key) = ResolveMapperExpression(node.Object);
                Expression targetArgument = node.Arguments.Count switch
                {
                    1 => Visit(node.Arguments[0]),
                    0 when targetFromReceiver is not null => Visit(targetFromReceiver),
                    0 => throw new InvalidOperationException($"Cannot expand MapperExpression '{key}' via parameterless .InMemory() in a query. Use .InMemory(entity) for static/unbound templates or invoke a bound mapper factory with an entity receiver."),
                    _ => throw new InvalidOperationException($"Unsupported InMemory overload on '{key}' with {node.Arguments.Count} arguments.")
                };

                Changed = true;
                return InlineLambda(lambdaExpression, targetArgument, key);
            }

            if (TryGetRegisteredMapper(node.Method, out LambdaExpression? nestedLambda, out string registeredKey))
            {
                Expression? targetExpression = (node.Object ?? (node.Arguments.Count > 0 ? node.Arguments[0] : null))
                    ?? throw new InvalidOperationException($"Registered mapper '{registeredKey}' was invoked without a source entity argument.");

                Changed = true;
                return InlineLambda(nestedLambda!, Visit(targetExpression), registeredKey);
            }

            return base.VisitMethodCall(node);
        }

        internal (LambdaExpression Lambda, Expression? TargetEntityExpression, string Key) ResolveMapperExpression(Expression expression)
        {
            Expression unwrappedExpression = UnwrapExpression(expression);
            return unwrappedExpression switch
            {
                MemberExpression memberExpression => ResolveMemberMapper(memberExpression),
                MethodCallExpression callExpression when IsMapperCreateMethod(callExpression.Method) => ResolveMapperCreateCall(callExpression),
                MethodCallExpression callExpression when IsMapperExpressionType(callExpression.Type) => ResolveFactoryMethodCall(callExpression),
                ConstantExpression { Value: IMapperExpression mapperExpression } constantExpression => (mapperExpression.RawExpression, null, $"Constant<{constantExpression.Type.Name}>"),
                _ => throw new InvalidOperationException($"Unsupported MapperExpression node '{unwrappedExpression.NodeType}' ({unwrappedExpression}) encountered during SQL expansion. Expected a static readonly MapperExpression field/property, a Mapper.Create(...) call, or a method returning MapperExpression<TSource, TResult>.")
            };
        }

        private static (LambdaExpression Lambda, Expression? TargetEntityExpression, string Key) ResolveMemberMapper(MemberExpression memberExpression)
        {
            string key = FormatMemberKey(memberExpression.Member);
            if (memberExpression.Expression is not null)
                throw new InvalidOperationException($"Cannot expand instance member '{key}' as a MapperExpression during SQL translation. Define reusable templates as static readonly MapperExpression<TSource, TResult> fields or properties.");

            object? memberValue = memberExpression.Member switch
            {
                FieldInfo fieldInfo => fieldInfo.GetValue(null),
                PropertyInfo propertyInfo => propertyInfo.GetValue(null),
                _ => throw new InvalidOperationException($"Unsupported member kind '{memberExpression.Member.MemberType}' for MapperExpression '{key}'.")
            };

            if (memberValue is not IMapperExpression mapperExpression)
                throw new InvalidOperationException($"Static member '{key}' returned null or a value that is not a MapperExpression.");

            return (mapperExpression.RawExpression, null, key);
        }

        private static (LambdaExpression Lambda, Expression? TargetEntityExpression, string Key) ResolveMapperCreateCall(MethodCallExpression callExpression)
        {
            if (callExpression.Arguments.Count == 1)
            {
                LambdaExpression lambdaExpression = ExtractLambdaArgument(callExpression.Arguments[0], "Mapper.Create(expression)");
                return (lambdaExpression, null, $"Mapper.Create<{FormatTypePair(lambdaExpression)}>");
            }

            if (callExpression.Arguments.Count == 2)
            {
                LambdaExpression lambdaExpression = ExtractLambdaArgument(callExpression.Arguments[1], "Mapper.Create(source, expression)");
                return (lambdaExpression, callExpression.Arguments[0], $"Mapper.Create<{FormatTypePair(lambdaExpression)}>");
            }

            throw new InvalidOperationException($"Unsupported Mapper.Create overload with {callExpression.Arguments.Count} arguments.");
        }

        private (LambdaExpression Lambda, Expression? TargetEntityExpression, string Key) ResolveFactoryMethodCall(MethodCallExpression callExpression)
        {
            string key = FormatMethodKey(callExpression.Method);
            Expression? targetEntityExpression = callExpression.Object ?? (callExpression.Arguments.Count > 0 ? callExpression.Arguments[0] : null);

            if (TryGetRegisteredMapper(callExpression.Method, out LambdaExpression? registeredLambda, out _))
                return (registeredLambda!, targetEntityExpression, key);

            if (!callExpression.Method.IsStatic)
                throw new InvalidOperationException($"Cannot expand instance method '{key}' returning MapperExpression without registering it in nestedMappers.");

            ParameterInfo[] parameters = callExpression.Method.GetParameters();
            object?[] arguments = new object?[parameters.Length];

            for (int index = 0; index < parameters.Length; index++)
                arguments[index] = index == 0 && targetEntityExpression is not null
                    ? GetDefaultValue(parameters[index].ParameterType)
                    : EvaluateExtraArgument(callExpression.Arguments[index], key, parameters[index].Name);

            object? invocationResult;
            try
            {
                invocationResult = callExpression.Method.Invoke(null, arguments);
            }
            catch (TargetInvocationException exception)
            {
                throw new InvalidOperationException($"Failed to extract expression template from mapper method '{key}'. Ensure the factory does not dereference the source entity outside the lambda expression.", exception.InnerException ?? exception);
            }

            if (invocationResult is not IMapperExpression mapperExpression)
                throw new InvalidOperationException($"Mapper method '{key}' returned null or a value that is not a MapperExpression.");

            return (mapperExpression.RawExpression, targetEntityExpression, key);
        }

        private Expression InlineLambda(LambdaExpression lambdaExpression, Expression targetArgument, string key)
        {
            if (lambdaExpression.Parameters.Count != 1)
                throw new InvalidOperationException($"MapperExpression '{key}' must have exactly 1 parameter, but found {lambdaExpression.Parameters.Count}.");

            if (!ActiveKeys.Add(key))
            {
                string cyclePath = string.Join(" -> ", ActiveStack.Reverse());
                throw new InvalidOperationException($"Cyclic MapperExpression detected: {cyclePath} -> {key}.");
            }

            ActiveStack.Push(key);
            try
            {
                Expression replacedExpression = ParameterReplacer.Replace(lambdaExpression.Body, lambdaExpression.Parameters[0], targetArgument);
                return Visit(replacedExpression);
            }
            finally
            {
                ActiveStack.Pop();
                ActiveKeys.Remove(key);
            }
        }

        private bool TryGetRegisteredMapper(MethodInfo method, out LambdaExpression? lambdaExpression, out string key)
        {
            key = FormatMethodKey(method);
            lambdaExpression = null;

            if (NestedMappers is null)
                return false;

            if (NestedMappers.TryGetValue(key, out lambdaExpression))
                return true;

            if (NestedMappers.TryGetValue(method.Name, out lambdaExpression))
            {
                key = method.Name;
                return true;
            }

            return false;
        }

        private static LambdaExpression ExtractLambdaArgument(Expression argument, string context)
        {
            Expression unwrappedExpression = UnwrapExpression(argument);
            if (unwrappedExpression is LambdaExpression lambdaExpression)
                return lambdaExpression;

            throw new InvalidOperationException($"Cannot extract lambda expression from {context}. Expected an inline lambda expression, but found '{unwrappedExpression.NodeType}'.");
        }

        private static Expression UnwrapExpression(Expression expression)
        {
            while (expression is UnaryExpression { NodeType: ExpressionType.Quote or ExpressionType.Convert or ExpressionType.ConvertChecked } unaryExpression)
                expression = unaryExpression.Operand;

            return expression;
        }

        private static object? EvaluateExtraArgument(Expression argument, string methodKey, string? parameterName)
        {
            if (argument is ConstantExpression constantExpression)
                return constantExpression.Value;

            if (ContainsUnboundParameter(argument))
                throw new InvalidOperationException($"Cannot expand mapper method '{methodKey}': argument '{parameterName}' references a query parameter that cannot be evaluated locally.");

            try
            {
                return Expression.Lambda<Func<object?>>(Expression.Convert(argument, typeof(object))).Compile()();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException($"Failed to evaluate argument '{parameterName}' while expanding mapper method '{methodKey}'.", exception);
            }
        }

        private static bool ContainsUnboundParameter(Expression expression)
        {
            ParameterFinder parameterFinder = new ParameterFinder();
            parameterFinder.Visit(expression);
            return parameterFinder.FoundParameter;
        }

        private static object? GetDefaultValue(Type type)
            => type.IsValueType ? Activator.CreateInstance(type) : null;

        private static string FormatMemberKey(MemberInfo member)
            => member.DeclaringType is not null ? $"{member.DeclaringType.FullName}.{member.Name}" : member.Name;

        private static string FormatMethodKey(MethodInfo method)
            => method.DeclaringType is not null ? $"{method.DeclaringType.FullName}.{method.Name}" : method.Name;

        private static string FormatTypePair(LambdaExpression lambdaExpression)
            => lambdaExpression.Parameters.Count == 1 ? $"{lambdaExpression.Parameters[0].Type.Name}, {lambdaExpression.ReturnType.Name}" : lambdaExpression.ReturnType.Name;
    }
}
