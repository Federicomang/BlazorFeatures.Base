using BlazorFeatures.Abstractions;
using BlazorFeatures.Abstractions.Enums;
using BlazorFeatures.Abstractions.Options;
using System.Reflection;

namespace BlazorFeatures.Base
{
    public class FeatureConfigBuilder
    {
        internal FeatureConfigBuilder() { }

        internal Dictionary<string, object> InternalValues { get; } = [];

        internal List<Assembly> Assemblies { get; set; } = [];

        internal List<Assembly> ExplicitAssemblies { get; } = [];
        internal HashSet<Type> ExplicitFeatures { get; } = [];

        public bool ScanLoadedAssemblies { get; set; } = true;

        public RenderType ApplicationRenderType { get; set; } = RenderType.Both;

        public Action<IFeatureOptions>? OptionsConfigurator { get; set; }

        /// <summary>
        /// Returns <see langword="true"/> for types that should be skipped during automatic registration,
        /// as if marked with <see cref="Attributes.FeatureManualRegistrationAttribute"/>.
        /// Use <see cref="AddFeature(Type)"/> to register an individual feature explicitly.
        /// </summary>
        public Func<Type, bool>? RegistrationIgnoreFunc { get; set; }

        /// <inheritdoc cref="AddFeature(Type)"/>
        public void AddFeature<TFeature>() where TFeature : class, IBaseFeature => AddFeature(typeof(TFeature));

        /// <summary>
        /// Registers a single feature explicitly, even when it is marked for manual registration
        /// or skipped by <see cref="RegistrationIgnoreFunc"/>. This does not enable assembly scanning.
        /// Features in assemblies without a render target are available on both client and server.
        /// </summary>
        public void AddFeature(Type featureType)
        {
            ArgumentNullException.ThrowIfNull(featureType);
            if (!featureType.IsClass || featureType.IsAbstract)
                throw new ArgumentException($"Feature type {featureType} must be a concrete class.", nameof(featureType));

            ExplicitFeatures.Add(featureType);
        }

        public bool RemoveAssembly(Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(assembly);
            var removedExplicit = ExplicitAssemblies.Remove(assembly);
            var removedAll = Assemblies.Remove(assembly);
            return removedExplicit || removedAll;
        }

        public void AddAssemblies(params Assembly[] assemblies)
        {
            ArgumentNullException.ThrowIfNull(assemblies);

            foreach (var assembly in assemblies)
            {
                ArgumentNullException.ThrowIfNull(assembly);
                MoveToEnd(Assemblies, assembly);
                MoveToEnd(ExplicitAssemblies, assembly);
            }
        }

        public void AddAssemblyContaining<T>() => AddAssemblies(typeof(T).Assembly);

        internal Assembly[] GetAssemblies()
        {
            var items = ScanLoadedAssemblies ? Assemblies : ExplicitAssemblies;
            return [.. items];
        }

        private static void MoveToEnd(List<Assembly> list, Assembly assembly)
        {
            list.Remove(assembly);
            list.Add(assembly);
        }
    }
}
