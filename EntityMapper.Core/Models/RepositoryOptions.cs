namespace EntityMapper.Core.Models
{
    public sealed class RepositoryOptions
    {
        public List<Type> GenericRepositoryTypes { get; } = [];
        public bool UsesMapping { get; set; }

        public RepositoryOptions UseGenericRepository<TRepository>()
        {
            GenericRepositoryTypes.Add(typeof(TRepository));
            return this;
        }

        public RepositoryOptions UseGenericRepository<TInterface, TImplementation>() where TImplementation : class, TInterface
        {
            GenericRepositoryTypes.Add(typeof(TInterface));
            GenericRepositoryTypes.Add(typeof(TImplementation));
            return this;
        }

        public RepositoryOptions UseMapping()
        {
            UsesMapping = true;
            return this;
        }
    }
}
