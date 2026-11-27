namespace BlazorFeatures.Base
{
    public sealed record FeatureCapabilityRequirement(Type CapabilityType, Type RequiredBy);

    public sealed record FeatureCapabilityProvider(Type CapabilityType, string Name, Type? ProvidedBy);

    public interface IFeatureCapabilityRegistry
    {
        IReadOnlyList<FeatureCapabilityRequirement> Requirements { get; }

        IReadOnlyList<FeatureCapabilityProvider> Providers { get; }

        void Validate();
    }

    internal sealed class FeatureCapabilityRegistry : IFeatureCapabilityRegistry
    {
        private readonly List<FeatureCapabilityRequirement> _requirements = [];
        private readonly List<FeatureCapabilityProvider> _providers = [];

        public IReadOnlyList<FeatureCapabilityRequirement> Requirements => _requirements;

        public IReadOnlyList<FeatureCapabilityProvider> Providers => _providers;

        internal void Require(Type capabilityType, Type requiredBy)
        {
            ArgumentNullException.ThrowIfNull(capabilityType);
            ArgumentNullException.ThrowIfNull(requiredBy);

            var requirement = new FeatureCapabilityRequirement(capabilityType, requiredBy);
            if (!_requirements.Contains(requirement))
                _requirements.Add(requirement);
        }

        internal void Provide(Type capabilityType, string providerName, Type? providedBy)
        {
            ArgumentNullException.ThrowIfNull(capabilityType);
            ArgumentException.ThrowIfNullOrWhiteSpace(providerName);

            var provider = new FeatureCapabilityProvider(capabilityType, providerName, providedBy);
            if (!_providers.Contains(provider))
                _providers.Add(provider);
        }

        public void Validate()
        {
            var errors = new List<string>();

            foreach (var requirementGroup in _requirements.GroupBy(requirement => requirement.CapabilityType))
            {
                var providers = _providers
                    .Where(provider => provider.CapabilityType == requirementGroup.Key)
                    .ToArray();

                if (providers.Length == 0)
                {
                    errors.Add(
                        $"Capability {FormatType(requirementGroup.Key)} is required by: " +
                        string.Join(", ", requirementGroup
                            .Select(requirement => FormatType(requirement.RequiredBy))
                            .Distinct()
                            .OrderBy(name => name, StringComparer.Ordinal)));
                }
            }

            foreach (var providerGroup in _providers.GroupBy(provider => provider.CapabilityType))
            {
                var providerNames = providerGroup
                    .Select(provider => provider.Name)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray();

                if (providerNames.Length > 1)
                {
                    errors.Add(
                        $"Capability {FormatType(providerGroup.Key)} has multiple providers: " +
                        string.Join(", ", providerNames));
                }
            }

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    "Feature capability validation failed:" + Environment.NewLine +
                    string.Join(Environment.NewLine, errors));
            }
        }

        private static string FormatType(Type type) => type.FullName ?? type.Name;
    }

    internal sealed class FeatureStartupState
    {
        private int _started;

        internal bool TryStart() => Interlocked.Exchange(ref _started, 1) == 0;
    }
}
