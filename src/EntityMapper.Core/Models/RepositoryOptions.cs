namespace EntityMapper.Core.Models
{
    /// <summary>
    /// Configures repository naming conventions and expression expansion limits for EntityMapper.
    /// </summary>
    public sealed class RepositoryOptions
    {
        /// <summary>
        /// The required placeholder token (<c>{repositoryName}</c>) in repository naming templates.
        /// </summary>
        public const string RepositoryNameToken = "{repositoryName}";

        private int _maxExpansionIterations = 32;

        /// <summary>
        /// Gets the template used to match concrete repository implementation names.
        /// Defaults to <c>{repositoryName}Repository</c>.
        /// </summary>
        public string ImplementationTemplate { get; private set; } = $"{RepositoryNameToken}Repository";

        /// <summary>
        /// Gets the template used to match repository interface names.
        /// Defaults to <c>I{repositoryName}Repository</c>.
        /// </summary>
        public string InterfaceTemplate { get; private set; } = $"I{RepositoryNameToken}Repository";

        /// <summary>
        /// Gets or sets the maximum fixed-point expansion passes allowed before failing on cycles.
        /// Defaults to <c>32</c>.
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
        /// Configures custom implementation and interface naming templates for repository discovery.
        /// Both templates must be compile-time constant strings containing <c>{repositoryName}</c>
        /// exactly once, must include a prefix or suffix, and must not be identical.
        /// </summary>
        /// <param name="implementationTemplate">Template for concrete repository classes (e.g. <c>{repositoryName}Repository</c>).</param>
        /// <param name="interfaceTemplate">Template for repository interfaces (e.g. <c>I{repositoryName}Repository</c>).</param>
        /// <returns>The current <see cref="RepositoryOptions"/> instance for chaining.</returns>
        /// <exception cref="ArgumentException">
        /// Thrown when a template is missing <c>{repositoryName}</c>, repeats it, lacks a prefix/suffix,
        /// or matches <paramref name="implementationTemplate"/>.
        /// </exception>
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

        private static void ValidateTemplate(string template, string paramName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(template, paramName);

            int count = 0;
            int firstIndex = -1;
            int searchIndex = 0;

            while (true)
            {
                int foundIndex = template.IndexOf(RepositoryNameToken, searchIndex, StringComparison.Ordinal);
                if (foundIndex < 0)
                    break;

                if (count == 0)
                    firstIndex = foundIndex;

                count++;
                searchIndex = foundIndex + RepositoryNameToken.Length;
            }

            if (count != 1)
                throw new ArgumentException($"Template '{template}' must contain '{RepositoryNameToken}' exactly once (found {count}).", paramName);

            bool hasPrefix = firstIndex > 0;
            bool hasSuffix = firstIndex + RepositoryNameToken.Length < template.Length;
            if (!hasPrefix && !hasSuffix)
                throw new ArgumentException($"Template '{template}' must include a prefix or suffix around '{RepositoryNameToken}'.", paramName);
        }
    }
}