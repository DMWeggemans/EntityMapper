using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.EntityFrameworkCore.Query;
using System.Collections.Concurrent;
using EntityMapper.Core.Rewriting;
using EntityMapper.Models.Scopes;
using EntityMapper.Core.Options;
using System.Linq.Expressions;
using System.Collections;
using System.Reflection;

namespace EntityMapper.Core.Query
{
    /// <summary>
    /// Wraps EF Core's query compiler to rewrite active <see cref="MappingScope"/> projections during execution.
    /// </summary>
    internal sealed class EntityMapperQueryCompiler(IQueryCompiler innerCompiler, RepositoryOptions? options = null) : IQueryCompiler
    {
        private readonly IQueryCompiler InnerCompiler = innerCompiler
            ?? throw new ArgumentNullException(nameof(innerCompiler));
        private readonly RepositoryOptions Options = options
            ?? new RepositoryOptions();

        private static readonly ConcurrentDictionary<Type, Action<EntityMapperQueryCompiler, Expression, MappingScopeData>> SyncScalarCache = new ConcurrentDictionary<Type, Action<EntityMapperQueryCompiler, Expression, MappingScopeData>>();
        private static readonly ConcurrentDictionary<Type, Action<EntityMapperQueryCompiler, Expression, MappingScopeData>> SyncListCache = new ConcurrentDictionary<Type, Action<EntityMapperQueryCompiler, Expression, MappingScopeData>>();
        private static readonly ConcurrentDictionary<Type, Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>> AsyncScalarCache = new ConcurrentDictionary<Type, Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>>();
        private static readonly ConcurrentDictionary<Type, Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>> AsyncListCache = new ConcurrentDictionary<Type, Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>>();
        private static readonly ConcurrentDictionary<Type, Func<Task, object?>> CompletedTaskFactoryCache = new ConcurrentDictionary<Type, Func<Task, object?>>();
        private static readonly ConcurrentDictionary<Type, Func<MappingScopeData, object>> DeferredEnumerableFactoryCache = new ConcurrentDictionary<Type, Func<MappingScopeData, object>>();

        private static readonly MethodInfo ExecuteSyncScalarHelperMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(ExecuteSyncScalarHelper), BindingFlags.NonPublic | BindingFlags.Instance)!;

        private static readonly MethodInfo ExecuteSyncListHelperMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(ExecuteSyncListHelper), BindingFlags.NonPublic | BindingFlags.Instance)!;

        private static readonly MethodInfo ExecuteAsyncScalarHelperMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(ExecuteAsyncScalarHelper), BindingFlags.NonPublic | BindingFlags.Instance)!;

        private static readonly MethodInfo ExecuteAsyncListHelperMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(ExecuteAsyncListHelper), BindingFlags.NonPublic | BindingFlags.Instance)!;

        private static readonly MethodInfo CreateCompletedTaskMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(CreateCompletedTask), BindingFlags.NonPublic | BindingFlags.Static)!;

        private static readonly MethodInfo CreateDeferredEnumerableMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(CreateDeferredEnumerable), BindingFlags.NonPublic | BindingFlags.Static)!;

        /// <inheritdoc />
        public TResult Execute<TResult>(Expression query)
        {
            MappingScopeData? scopeData = MappingScope.Current;
            if (scopeData is null || scopeData.HasCapturedResult)
                return InnerCompiler.Execute<TResult>(query);

            Type resultType = scopeData.Projection.ReturnType;

            if (QueryProjectionRewriter.TryRewriteScalar(query, scopeData.SourceType, scopeData.Projection, out Expression scalarQuery, Options.MaxExpansionIterations))
            {
                Action<EntityMapperQueryCompiler, Expression, MappingScopeData> invoker = SyncScalarCache.GetOrAdd(
                    resultType,
                    static t => (Action<EntityMapperQueryCompiler, Expression, MappingScopeData>)Delegate.CreateDelegate(
                        typeof(Action<EntityMapperQueryCompiler, Expression, MappingScopeData>),
                        ExecuteSyncScalarHelperMethod.MakeGenericMethod(t)));

                invoker(this, scalarQuery, scopeData);
                return scopeData.CapturedResult is TResult typedResult ? typedResult : default!;
            }

            if (QueryProjectionRewriter.TryRewriteQueryable(query, scopeData.SourceType, scopeData.Projection, out Expression queryableQuery, Options.MaxExpansionIterations))
            {
                Action<EntityMapperQueryCompiler, Expression, MappingScopeData> invoker = SyncListCache.GetOrAdd(
                    resultType,
                    static t => (Action<EntityMapperQueryCompiler, Expression, MappingScopeData>)Delegate.CreateDelegate(
                        typeof(Action<EntityMapperQueryCompiler, Expression, MappingScopeData>),
                        ExecuteSyncListHelperMethod.MakeGenericMethod(t)));

                invoker(this, queryableQuery, scopeData);
                return scopeData.CapturedResult is TResult typedResult ? typedResult : default!;
            }

            return InnerCompiler.Execute<TResult>(query);
        }

        /// <inheritdoc />
        public TResult ExecuteAsync<TResult>(Expression query, CancellationToken cancellationToken)
        {
            MappingScopeData? scopeData = MappingScope.Current;
            if (scopeData is null || scopeData.HasCapturedResult)
                return InnerCompiler.ExecuteAsync<TResult>(query, cancellationToken);

            Type resultType = scopeData.Projection.ReturnType;
            Type returnType = typeof(TResult);

            if (returnType.IsGenericType
                && returnType.GetGenericTypeDefinition() == typeof(IAsyncEnumerable<>)
                && returnType.GetGenericArguments()[0] == scopeData.SourceType
                && QueryProjectionRewriter.TryRewriteQueryable(query, scopeData.SourceType, scopeData.Projection, out Expression queryableQuery, Options.MaxExpansionIterations))
            {
                Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task> invoker = AsyncListCache.GetOrAdd(
                    resultType,
                    static t => (Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>)Delegate.CreateDelegate(
                        typeof(Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>),
                        ExecuteAsyncListHelperMethod.MakeGenericMethod(t)));

                scopeData.CancellationToken = cancellationToken;
                scopeData.PendingCaptureAsync = ct => invoker(this, queryableQuery, scopeData, ct);

                Func<MappingScopeData, object> factory = DeferredEnumerableFactoryCache.GetOrAdd(
                    scopeData.SourceType,
                    static sourceType => (Func<MappingScopeData, object>)Delegate.CreateDelegate(
                        typeof(Func<MappingScopeData, object>),
                        CreateDeferredEnumerableMethod.MakeGenericMethod(sourceType)));

                return (TResult)factory(scopeData);
            }

            if (returnType.IsGenericType
                && returnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                Type taskInnerType = returnType.GetGenericArguments()[0];

                if (taskInnerType == scopeData.SourceType
                    && QueryProjectionRewriter.TryRewriteScalar(query, scopeData.SourceType, scopeData.Projection, out Expression scalarQuery, Options.MaxExpansionIterations))
                {
                    Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task> invoker = AsyncScalarCache.GetOrAdd(
                        resultType,
                        static t => (Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>)Delegate.CreateDelegate(
                            typeof(Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>),
                            ExecuteAsyncScalarHelperMethod.MakeGenericMethod(t)));

                    scopeData.CancellationToken = cancellationToken;
                    Task projectedTask = invoker(this, scalarQuery, scopeData, cancellationToken);

                    Func<Task, object?> factory = CompletedTaskFactoryCache.GetOrAdd(
                        taskInnerType,
                        static innerType => (Func<Task, object?>)Delegate.CreateDelegate(
                            typeof(Func<Task, object?>),
                            CreateCompletedTaskMethod.MakeGenericMethod(innerType)));

                    return (TResult)factory(projectedTask)!;
                }

                if (TryGetCollectionElementType(taskInnerType, out Type? elementType)
                    && elementType == scopeData.SourceType
                    && QueryProjectionRewriter.TryRewriteQueryable(query, scopeData.SourceType, scopeData.Projection, out Expression listQuery, Options.MaxExpansionIterations))
                {
                    Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task> invoker = AsyncListCache.GetOrAdd(
                        resultType,
                        static t => (Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>)Delegate.CreateDelegate(
                            typeof(Func<EntityMapperQueryCompiler, Expression, MappingScopeData, CancellationToken, Task>),
                            ExecuteAsyncListHelperMethod.MakeGenericMethod(t)));

                    scopeData.CancellationToken = cancellationToken;
                    Task projectedTask = invoker(this, listQuery, scopeData, cancellationToken);

                    Func<Task, object?> factory = CompletedTaskFactoryCache.GetOrAdd(
                        taskInnerType,
                        static innerType => (Func<Task, object?>)Delegate.CreateDelegate(
                            typeof(Func<Task, object?>),
                            CreateCompletedTaskMethod.MakeGenericMethod(innerType)));

                    return (TResult)factory(projectedTask)!;
                }
            }

            return InnerCompiler.ExecuteAsync<TResult>(query, cancellationToken);
        }

        /// <inheritdoc />
        public Func<QueryContext, TResult> CreateCompiledQuery<TResult>(Expression query)
            => InnerCompiler.CreateCompiledQuery<TResult>(RewritePrecompiled(query));

        /// <inheritdoc />
        public Func<QueryContext, TResult> CreateCompiledAsyncQuery<TResult>(Expression query)
            => InnerCompiler.CreateCompiledAsyncQuery<TResult>(RewritePrecompiled(query));

        /// <inheritdoc />
        public Expression<Func<QueryContext, TResult>> PrecompileQuery<TResult>(Expression query, bool async)
            => InnerCompiler.PrecompileQuery<TResult>(RewritePrecompiled(query), async);

        private Expression RewritePrecompiled(Expression query)
        {
            MappingScopeData? scopeData = MappingScope.Current;
            if (scopeData is null || scopeData.HasCapturedResult)
                return query;

            if (QueryProjectionRewriter.TryRewriteScalar(query, scopeData.SourceType, scopeData.Projection, out Expression scalarQuery, Options.MaxExpansionIterations))
                return scalarQuery;

            if (QueryProjectionRewriter.TryRewriteQueryable(query, scopeData.SourceType, scopeData.Projection, out Expression queryableQuery, Options.MaxExpansionIterations))
                return queryableQuery;

            return query;
        }

        private void ExecuteSyncScalarHelper<TResult>(Expression rewrittenQuery, MappingScopeData scopeData)
        {
            MappingScopeData? previousScope = MappingScope.Swap(null);
            try
            {
                TResult? value = InnerCompiler.Execute<TResult?>(rewrittenQuery);
                scopeData.CapturedResult = value;
                scopeData.HasCapturedResult = true;
            }
            finally
            {
                MappingScope.Restore(previousScope);
            }
        }

        private void ExecuteSyncListHelper<TResult>(Expression rewrittenQuery, MappingScopeData scopeData)
        {
            MappingScopeData? previousScope = MappingScope.Swap(null);
            try
            {
                IEnumerable<TResult> sequence = InnerCompiler.Execute<IEnumerable<TResult>>(rewrittenQuery);
                scopeData.CapturedResult = sequence.ToList();
                scopeData.HasCapturedResult = true;
            }
            finally
            {
                MappingScope.Restore(previousScope);
            }
        }

        private async Task ExecuteAsyncScalarHelper<TResult>(Expression rewrittenQuery, MappingScopeData scopeData, CancellationToken cancellationToken)
        {
            MappingScopeData? previousScope = MappingScope.Swap(null);
            try
            {
                TResult? value = await InnerCompiler.ExecuteAsync<Task<TResult?>>(rewrittenQuery, cancellationToken).ConfigureAwait(false);
                scopeData.CapturedResult = value;
                scopeData.HasCapturedResult = true;
            }
            finally
            {
                MappingScope.Restore(previousScope);
            }
        }

        private async Task ExecuteAsyncListHelper<TResult>(Expression rewrittenQuery, MappingScopeData scopeData, CancellationToken cancellationToken)
        {
            MappingScopeData? previousScope = MappingScope.Swap(null);
            try
            {
                IAsyncEnumerable<TResult> stream = InnerCompiler.ExecuteAsync<IAsyncEnumerable<TResult>>(rewrittenQuery, cancellationToken);

                List<TResult> items = [];
                await foreach (TResult item in stream.WithCancellation(cancellationToken).ConfigureAwait(false))
                    items.Add(item);

                scopeData.CapturedResult = items;
                scopeData.HasCapturedResult = true;
            }
            finally
            {
                MappingScope.Restore(previousScope);
            }
        }

        private static bool TryGetCollectionElementType(Type type, out Type? elementType)
        {
            if (type != typeof(string) && type.IsGenericType)
            {
                Type definition = type.GetGenericTypeDefinition();
                if (definition == typeof(List<>)
                    || definition == typeof(IList<>)
                    || definition == typeof(ICollection<>)
                    || definition == typeof(IReadOnlyList<>)
                    || definition == typeof(IReadOnlyCollection<>)
                    || definition == typeof(IEnumerable<>))
                {
                    elementType = type.GetGenericArguments()[0];
                    return true;
                }
            }

            if (type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type))
            {
                Type? iface = type.GetInterfaces()
                    .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
                if (iface is not null)
                {
                    elementType = iface.GetGenericArguments()[0];
                    return true;
                }
            }

            elementType = null;
            return false;
        }

        private static DeferredAsyncEnumerable<TSource> CreateDeferredEnumerable<TSource>(MappingScopeData scopeData)
            => new DeferredAsyncEnumerable<TSource>(scopeData);

        private static Task<TSource?> CreateCompletedTask<TSource>(Task projectedTask)
            => WaitThenDefault<TSource>(projectedTask);

        private static async Task<TSource?> WaitThenDefault<TSource>(Task projectedTask)
        {
            await projectedTask.ConfigureAwait(false);
            return default;
        }
    }
}