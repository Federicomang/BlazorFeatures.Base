using BlazorFeatures.Abstractions.Enums;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace BlazorFeatures.Base
{
    internal class FeatureRegistrationLoopContext
    {
        public required IEnumerable<Type> Interfaces { get; init; }
        public required Type Type { get; init; }
    }

    internal class FeaturePostRegistrationContext
    {
        public required IServiceCollection Services { get; init; }
        public required FeatureSystemContainerService FeatureContainer { get; init; }
        public required List<(string Name, MethodInfo Builder)> Policies { get; init; }
    }

    internal interface IFeatureSystemHandler
    {
        bool IsClientEnvironment { get; }
        void HandleRegistrationLoop(FeatureRegistrationLoopContext context);
        void HandlePostRegistration(FeaturePostRegistrationContext context);
    }
}
