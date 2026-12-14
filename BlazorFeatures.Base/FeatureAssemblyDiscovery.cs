using BlazorFeatures.Abstractions.Enums;
using BlazorFeatures.Base.Attributes;
using System.Reflection;

namespace BlazorFeatures.Base
{
    internal static class FeatureAssemblyDiscovery
    {
        internal static IEnumerable<FeatureAssemblyDescriptor> Discover(FeatureConfigBuilder builder)
        {
            var assembliesToScan = builder.GetAssemblies();
            var explicitFeatures = builder.ExplicitFeatures.ToLookup(type => type.Assembly);

            foreach (var assembly in assembliesToScan.Union(explicitFeatures.Select(group => group.Key)))
            {
                var attribute = assembly.GetCustomAttribute<FeatureAssemblyAttribute>();
                var isExplicitAssembly = builder.ExplicitAssemblies.Contains(assembly);
                if (isExplicitAssembly && attribute is null)
                {
                    throw new InvalidOperationException(
                        $"Assembly {assembly.FullName} was explicitly added to BlazorFeatures but is not marked " +
                        $"with {nameof(FeatureAssemblyAttribute)}.");
                }

                var scanAssembly = attribute is not null && assembliesToScan.Contains(assembly);
                if (!scanAssembly && !explicitFeatures.Contains(assembly))
                    continue;

                var scannedTypes = scanAssembly ? GetAssemblyTypes(assembly) : [];
                var types = scannedTypes.Union(explicitFeatures[assembly]).ToArray();
                var registrationTypes = types
                    .Where(type => builder.ExplicitFeatures.Contains(type)
                        || ShouldRegisterAutomatically(type, builder.RegistrationIgnoreFunc))
                    .ToArray();

                yield return new FeatureAssemblyDescriptor(assembly, attribute?.RenderType ?? RenderType.Both,
                    isExplicitAssembly, types, registrationTypes);
            }
        }

        private static bool ShouldRegisterAutomatically(Type type, Func<Type, bool>? ignore) =>
            !type.IsAbstract && !type.IsInterface
            && ignore?.Invoke(type) is not true
            && !type.IsDefined(typeof(FeatureManualRegistrationAttribute), inherit: true);

        private static Type[] GetAssemblyTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes()
                    .OrderBy(type => type.FullName, StringComparer.Ordinal)
                    .ToArray();
            }
            catch (ReflectionTypeLoadException exception)
            {
                var loaderErrors = exception.LoaderExceptions
                    .Where(loaderException => loaderException != null)
                    .Select(loaderException => loaderException!.Message)
                    .Distinct()
                    .OrderBy(message => message, StringComparer.Ordinal);

                throw new InvalidOperationException(
                    $"Unable to scan feature assembly {assembly.FullName}:{Environment.NewLine}" +
                    string.Join(Environment.NewLine, loaderErrors),
                    exception);
            }
        }
    }
}
