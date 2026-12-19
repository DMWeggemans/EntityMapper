using System.Linq.Expressions;

namespace EntityMapper.Models
{
    public sealed class MapperExpression<TSource, TResult> : IMapperExpression
    {
        private readonly Lazy<Func<TSource, TResult>> _compiled;

        public Expression<Func<TSource, TResult>> Expression { get; }
        public bool HasBoundSource { get; }
        public TSource? Source { get; }

        LambdaExpression IMapperExpression.RawExpression => Expression;

        internal MapperExpression(Expression<Func<TSource, TResult>> expression)
        {
            Expression = expression ?? throw new ArgumentNullException(nameof(expression));
            HasBoundSource = false;
            Source = default;
            _compiled = new Lazy<Func<TSource, TResult>>(Expression.Compile);
        }

        internal MapperExpression(TSource source, Expression<Func<TSource, TResult>> expression)
        {
            Expression = expression ?? throw new ArgumentNullException(nameof(expression));
            HasBoundSource = true;
            Source = source;
            _compiled = new Lazy<Func<TSource, TResult>>(Expression.Compile);
        }

        public TResult InMemory()
        {
            if (!HasBoundSource)
                throw new InvalidOperationException(
                    "This MapperExpression is unbound. Call InMemory(source) or create it with Mapper.Create(source, expression).");

            return _compiled.Value(Source!);
        }

        public TResult InMemory(TSource source)
            => _compiled.Value(source);
    }
}
