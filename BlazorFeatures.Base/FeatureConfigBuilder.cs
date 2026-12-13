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

        public bool ScanLoadedAssemblies { get; set; } = true;

        public RenderType ApplicationRenderType { get; set; } = RenderType.Both;

        public Action<IFeatureOptions>? OptionsConfigurator { get; set; }

        public Func<Type, bool>? TypeIgnoreFunc { get; set; }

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
