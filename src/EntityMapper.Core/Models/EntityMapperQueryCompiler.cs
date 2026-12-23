using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Query.Internal;

#pragma warning disable EF1001, EF9100
namespace EntityMapper.Core.Models
{
    internal sealed class EntityMapperQueryCompiler(IQueryCompiler inner) : IQueryCompiler
    {
        private readonly IQueryCompiler _inner = inner ?? throw new ArgumentNullException(nameof(inner));

        private static readonly MethodInfo ExecuteAsyncListHelperMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(ExecuteAsyncListHelper), BindingFlags.NonPublic | BindingFlags.Instance)!;

        private static readonly MethodInfo ExecuteAsyncScalarHelperMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(ExecuteAsyncScalarHelper), BindingFlags.NonPublic | BindingFlags.Instance)!;

        private static readonly MethodInfo ExecuteSyncScalarHelperMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(ExecuteSyncScalarHelper), BindingFlags.NonPublic | BindingFlags.Instance)!;

        private static readonly MethodInfo ExecuteSyncListHelperMethod = typeof(EntityMapperQueryCompiler)
            .GetMethod(nameof(ExecuteSyncListHelper), BindingFlags.NonPublic | BindingFlags.Instance)!;

        public TResult Execute<TResult>(Expression query)
        {
            MappingScopeData? scope = MappingScope.Current;
            if (scope is null || scope.HasCapturedResult)
                return _inner.Execute<TResult>(query);

            Type dtoType = scope.Projection.ReturnType;

            if (QueryProjectionRewriter.TryRewriteScalar(query, scope.SourceType, scope.Projection, out Expression scalarQuery))
            {
                ExecuteSyncScalarHelperMethod
                    .MakeGenericMethod(dtoType)
                    .Invoke(this, [scalarQuery, scope]);

                return default!;
            }

            if (QueryProjectionRewriter.TryRewriteQueryable(query, scope.SourceType, scope.Projection, out Expression queryableQuery))
            {
                ExecuteSyncListHelperMethod
                    .MakeGenericMethod(dtoType)
                    .Invoke(this, [queryableQuery, scope]);

                return default!;
            }

            return _inner.Execute<TResult>(query);
        }

        public TResult ExecuteAsync<TResult>(Expression query, CancellationToken cancellationToken)
        {
            MappingScopeData? scope = MappingScope.Current;
            if (scope is null || scope.HasCapturedResult)
                return _inner.ExecuteAsync<TResult>(query, cancellationToken);

            Type dtoType = scope.Projection.ReturnType;
            Type resultType = typeof(TResult);

            // Handle IAsyncEnumerable<TEntity> (used by ToListAsync, ToArrayAsync, await foreach).
            if (resultType.IsGenericType
                && resultType.GetGenericTypeDefinition() == typeof(IAsyncEnumerable<>)
                && resultType.GetGenericArguments()[0] == scope.SourceType
                && QueryProjectionRewriter.TryRewriteQueryable(query, scope.SourceType, scope.Projection, out Expression queryableQuery))
            {
                object taskObj = ExecuteAsyncListHelperMethod
                    .MakeGenericMethod(dtoType)
                    .Invoke(this, [queryableQuery, scope, cancellationToken])!;

                // For Task<List<T>> callers, complete synchronously after executing the projected SQL query.
                if (taskObj is Task task)
                    task.GetAwaiter().GetResult();

                Type emptyType = typeof(EmptyAsyncEnumerable<>).MakeGenericType(scope.SourceType);
                object empty = emptyType.GetField(nameof(EmptyAsyncEnumerable<object>.Instance), BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
                return (TResult)empty;
            }

            // Handle Task<TEntity?> scalar queries (SingleOrDefaultAsync, FirstOrDefaultAsync, SingleAsync, FirstAsync).
            if (resultType.IsGenericType
                && resultType.GetGenericTypeDefinition() == typeof(Task<>)
                && resultType.GetGenericArguments()[0] == scope.SourceType
                && QueryProjectionRewriter.TryRewriteScalar(query, scope.SourceType, scope.Projection, out Expression scalarQuery))
            {
                object result = ExecuteAsyncScalarHelperMethod
                    .MakeGenericMethod(dtoType)
                    .Invoke(this, [scalarQuery, scope, cancellationToken])!;

                if (result is Task task)
                    return CreateCompletedTaskResult<TResult>(task, scope.SourceType);
            }

            return _inner.ExecuteAsync<TResult>(query, cancellationToken);
        }

        public Func<Microsoft.EntityFrameworkCore.Query.QueryContext, TResult> CreateCompiledQuery<TResult>(Expression query)
            => _inner.CreateCompiledQuery<TResult>(query);

        public Func<Microsoft.EntityFrameworkCore.Query.QueryContext, TResult> CreateCompiledAsyncQuery<TResult>(Expression query)
            => _inner.CreateCompiledAsyncQuery<TResult>(query);

        public Expression<Func<Microsoft.EntityFrameworkCore.Query.QueryContext, TResult>> PrecompileQuery<TResult>(Expression query, bool async)
            => _inner.PrecompileQuery<TResult>(query, async);

        private void ExecuteSyncScalarHelper<TDto>(Expression rewrittenQuery, MappingScopeData scope)
        {
            MappingScopeData? previous = MappingScope.Swap(null);
            try
            {
                TDto? value = _inner.Execute<TDto?>(rewrittenQuery);
                scope.CapturedResult = value;
                scope.HasCapturedResult = true;
            }
            finally
            {
                MappingScope.Restore(previous);
            }
        }

        private void ExecuteSyncListHelper<TDto>(Expression rewrittenQuery, MappingScopeData scope)
        {
            MappingScopeData? previous = MappingScope.Swap(null);
            try
            {
                IEnumerable<TDto> sequence = _inner.Execute<IEnumerable<TDto>>(rewrittenQuery);
                scope.CapturedResult = sequence.ToList();
                scope.HasCapturedResult = true;
            }
            finally
            {
                MappingScope.Restore(previous);
            }
        }

        private async Task ExecuteAsyncScalarHelper<TDto>(
            Expression rewrittenQuery,
            MappingScopeData scope,
            CancellationToken cancellationToken)
        {
            MappingScopeData? previous = MappingScope.Swap(null);
            try
            {
                TDto? value = await _inner.ExecuteAsync<Task<TDto?>>(rewrittenQuery, cancellationToken).ConfigureAwait(false);
                scope.CapturedResult = value;
                scope.HasCapturedResult = true;
            }
            finally
            {
                MappingScope.Restore(previous);
            }
        }

        private async Task ExecuteAsyncListHelper<TDto>(
            Expression rewrittenQuery,
            MappingScopeData scope,
            CancellationToken cancellationToken)
        {
            MappingScopeData? previous = MappingScope.Swap(null);
            try
            {
                IAsyncEnumerable<TDto> stream = _inner.ExecuteAsync<IAsyncEnumerable<TDto>>(rewrittenQuery, cancellationToken);
                List<TDto> list = new();
                await foreach (TDto item in stream.WithCancellation(cancellationToken).ConfigureAwait(false))
                    list.Add(item);

                scope.CapturedResult = list;
                scope.HasCapturedResult = true;
            }
            finally
            {
                MappingScope.Restore(previous);
            }
        }

        private static TResult CreateCompletedTaskResult<TResult>(Task projectedTask, Type sourceType)
        {
            Task? defaultTask = typeof(Task)
                .GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(sourceType)
                .Invoke(null, [null]) as Task;

            Task continued = projectedTask.ContinueWith(
                t =>
                {
                    if (t.IsFaulted && t.Exception is not null)
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(t.Exception.InnerException ?? t.Exception).Throw();
                },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);

            return (TResult)(object)ContinueAsDefault(continued, sourceType, defaultTask!);
        }

        private static object ContinueAsDefault(Task projectedTask, Type sourceType, Task defaultTask)
        {
            MethodInfo helper = typeof(EntityMapperQueryCompiler)
                .GetMethod(nameof(WaitThenDefault), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(sourceType);
            return helper.Invoke(null, [projectedTask])!;
        }

        private static async Task<TSource?> WaitThenDefault<TSource>(Task projectedTask)
        {
            await projectedTask.ConfigureAwait(false);
            return default;
        }
    }
}
