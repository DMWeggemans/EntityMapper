namespace EntityMapper.Generator.Models
{
    public record struct RepositoryTemplateInfo(
        string ImplementationTemplate,
        string InterfaceTemplate,
        string ImplementationPrefix,
        string ImplementationSuffix,
        string InterfacePrefix,
        string InterfaceSuffix
    )
    {
        public const string RepositoryNameToken = "{repositoryName}";
        public const string DefaultImplementationTemplate = $"{RepositoryNameToken}Repository";
        public const string DefaultInterfaceTemplate = $"I{RepositoryNameToken}Repository";

        public static RepositoryTemplateInfo Default { get; } = Create(DefaultImplementationTemplate, DefaultInterfaceTemplate);

        public static RepositoryTemplateInfo Create(string implementationTemplate, string interfaceTemplate)
        {
            (string implementationPrefix, string implementationSuffix) = SplitTemplate(implementationTemplate);
            (string interfacePrefix, string interfaceSuffix) = SplitTemplate(interfaceTemplate);

            return new RepositoryTemplateInfo(
                implementationTemplate,
                interfaceTemplate,
                implementationPrefix,
                implementationSuffix,
                interfacePrefix,
                interfaceSuffix
            );
        }

        private static (string Prefix, string Suffix) SplitTemplate(string template)
        {
            int tokenIndex = template.IndexOf(RepositoryNameToken, System.StringComparison.Ordinal);
            string prefix = template.Substring(0, tokenIndex);
            string suffix = template.Substring(tokenIndex + RepositoryNameToken.Length);
            return (prefix, suffix);
        }
    }
}
