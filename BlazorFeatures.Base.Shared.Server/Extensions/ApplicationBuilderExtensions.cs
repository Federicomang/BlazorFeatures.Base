using BlazorFeatures.Base.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace BlazorFeatures.Base.Server.Extensions
{
    public static class ApplicationBuilderExtensions
    {
        private const string EndpointsMappedKey = "BlazorFeatures.EndpointsMapped";

        public static void MapFeatureEndpoints(this IApplicationBuilder applicationBuilder)
        {
            ArgumentNullException.ThrowIfNull(applicationBuilder);

            if (applicationBuilder.Properties.ContainsKey(EndpointsMappedKey))
            {
                throw new InvalidOperationException(
                    "BlazorFeatures endpoints have already been mapped for this application builder.");
            }

            applicationBuilder.Properties[EndpointsMappedKey] = true;

            var featureContainerService = applicationBuilder.ApplicationServices.GetRequiredService<FeatureSystemContainerService>();

            var endpointRegisterTypes = featureContainerService.ServerTypes
                .Where(type => !type.IsAbstract
                    && !type.IsInterface
                    && typeof(IBaseFeatureEndpoint).IsAssignableFrom(type));

            foreach (var endpointType in endpointRegisterTypes)
            {
                endpointType.GetMethod(nameof(IBaseFeatureEndpoint.MapEndpoints), BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [applicationBuilder]);
            }
        }

        [Obsolete($"Use {nameof(MapFeatureEndpoints)} instead. This alias will be removed in a future major version.")]
        public static void UseFeatureEndpoints(this IApplicationBuilder applicationBuilder)
        {
            applicationBuilder.MapFeatureEndpoints();
        }

        public static void UseFeatures(this IApplicationBuilder applicationBuilder)
        {
            Base.Extensions.ServiceExtensions.UseFeatures(applicationBuilder.ApplicationServices);
            applicationBuilder.MapFeatureEndpoints();
        }
    }
}
