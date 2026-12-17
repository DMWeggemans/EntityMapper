namespace EntityMapper.Core.Models
{
    public sealed class RepositoryOptions
    {
        public bool UsesMapping { get; private set; }

        public RepositoryOptions UseMapping()
        {
            UsesMapping = true;
            return this;
        }
    }
}
