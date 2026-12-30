namespace EntityMapper.Core.Options
{
    /// <summary>
    /// Configures repository naming templates and expression expansion limits for a mapped <c>DbContext</c>.
    /// </summary>
    public sealed class RepositoryOptions
    {
        /// <summary>
        /// Required placeholder token replaced by the discovered repository base name.
        /// </summary>
        public const string RepositoryNameToken = "{repositoryName}";

        private int _maxExpansionIterations = 32;

        /// <summary>
        /// Gets the naming template used to recognize concrete repository classes.
        /// </summary>
        public string ImplementationTemplate { get; private set; } = $"{RepositoryNameToken}Repository";

        /// <summary>
        /// Gets the naming template used to recognize repository interfaces.
        /// </summary>
        public string InterfaceTemplate { get; private set; } = $"I{RepositoryNameToken}Repository";

        /// <summary>
        /// Gets or sets the maximum number of expression rewrite passes before assuming a cycle.
        /// </summary>
        public int MaxExpansionIterations
        {
            get => _maxExpansionIterations;
            set
            {
                if (value < 1)
                    throw new ArgumentOutOfRangeException(nameof(value), "MaxExpansionIterations must be at least 1.");

                _maxExpansionIterations = value;
            }
        }

        /// <summary>
        /// Configures custom concrete and interface repository naming templates.
        /// </summary>
        public RepositoryOptions SetTemplate(string implementationTemplate, string interfaceTemplate)
        {
            ValidateTemplate(implementationTemplate, nameof(implementationTemplate));
            ValidateTemplate(interfaceTemplate, nameof(interfaceTemplate));
            if (string.Equals(implementationTemplate, interfaceTemplate, StringComparison.Ordinal))
                throw new ArgumentException("Implementation and interface templates cannot be identical.", nameof(interfaceTemplate));

            ImplementationTemplate = implementationTemplate;
            InterfaceTemplate = interfaceTemplate;
            return this;
        }

        private static void ValidateTemplate(string template, string parameterName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(template, parameterName);

            int tokenCount = 0;
            int firstTokenIndex = -1;
            int searchIndex = 0;

            while (true)
            {
                int foundIndex = template.IndexOf(RepositoryNameToken, searchIndex, StringComparison.Ordinal);
                if (foundIndex < 0)
                    break;

                if (tokenCount == 0)
                    firstTokenIndex = foundIndex;

                tokenCount++;
                searchIndex = foundIndex + RepositoryNameToken.Length;
            }

            if (tokenCount != 1)
                throw new ArgumentException($"Template '{template}' must contain '{RepositoryNameToken}' exactly once (found {tokenCount}).", parameterName);

            bool hasPrefix = firstTokenIndex > 0;
            bool hasSuffix = firstTokenIndex + RepositoryNameToken.Length < template.Length;
            if (!hasPrefix && !hasSuffix)
                throw new ArgumentException($"Template '{template}' must include a prefix or suffix around '{RepositoryNameToken}'.", parameterName);
        }
    }
}
