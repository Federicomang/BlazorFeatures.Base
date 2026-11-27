using BlazorFeatures.Abstractions.Options;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace BlazorFeatures.Base
{
    public interface IFeatureRegistrationHandler
    {
        public static abstract void BeforeRegistration(FeatureRegistrationConfig config);

        public static abstract void AfterRegistration(IServiceProvider services);
    }

    public class FeatureRegistrationConfig
    {
        private readonly FeatureCapabilityRegistry _capabilities;
        private readonly Dictionary<Type, IFeatureOptions> _featureOptions;
        private readonly Dictionary<string, object> _internalValues;

        internal FeatureRegistrationConfig(
            IServiceCollection services,
            Dictionary<Type, IFeatureOptions> featureOptions,
            Dictionary<string, object> internalValues,
            FeatureCapabilityRegistry capabilities,
            IFeatureRegistry registry,
            Type? registrationHandlerType = null)
        {
            Services = services;
            _featureOptions = featureOptions;
            _capabilities = capabilities;
            _internalValues = internalValues;
            Registry = registry;
            RegistrationHandlerType = registrationHandlerType;
        }

        public IServiceCollection Services { get; }

        public IFeatureRegistry Registry { get; }

        public Type? RegistrationHandlerType { get; }

        public IFeatureOptions? GetOptionsOf<T>() where T : IFeatureOptions
        {
            if (_featureOptions.TryGetValue(typeof(T), out var options))
            {
                return options;
            }
            return null;
        }

        public void RequireCapability<TCapability>()
        {
            if (RegistrationHandlerType == null)
            {
                throw new InvalidOperationException(
                    "A capability requirement can only be declared while a feature registration handler is executing.");
            }

            _capabilities.Require(typeof(TCapability), RegistrationHandlerType);
        }

        public void ProvideCapability<TCapability>(string providerName) =>
            _capabilities.Provide(typeof(TCapability), providerName, RegistrationHandlerType);

        internal FeatureRegistrationConfig ForHandler(Type registrationHandlerType) =>
            new(Services, _featureOptions, _internalValues, _capabilities, Registry, registrationHandlerType);

        internal bool TryGetInternalValue(string key, out object? value)
        {
            return _internalValues.TryGetValue(key, out value);
        }
    }

    internal static class FeatureRegistrationHandlerRunner
    {
        internal static void InvokeBefore(Type type, FeatureRegistrationConfig config)
        {
            var method = typeof(FeatureRegistrationHandlerRunner)
                .GetMethod(nameof(InvokeBeforeGeneric), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(type);

            method.Invoke(null, [config]);
        }

        internal static void InvokeAfter(Type type, IServiceProvider services)
        {
            var method = typeof(FeatureRegistrationHandlerRunner)
                .GetMethod(nameof(InvokeAfterGeneric), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(type);

            method.Invoke(null, [services]);
        }

        private static void InvokeBeforeGeneric<T>(FeatureRegistrationConfig config)
            where T : IFeatureRegistrationHandler
        {
            T.BeforeRegistration(config);
        }

        private static void InvokeAfterGeneric<T>(IServiceProvider services)
            where T : IFeatureRegistrationHandler
        {
            T.AfterRegistration(services);
        }
    }
}
