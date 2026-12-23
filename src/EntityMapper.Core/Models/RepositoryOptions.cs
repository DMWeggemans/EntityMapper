namespace EntityMapper.Core.Models
{
    public sealed class RepositoryOptions
    {
        public const string RepositoryNameToken = "{repositoryName}";

        public string ImplementationTemplate { get; private set; } = $"{RepositoryNameToken}Repository";
        public string InterfaceTemplate { get; private set; } = $"I{RepositoryNameToken}Repository";
        public int MaxExpansionIterations { get; set; } = 32;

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
