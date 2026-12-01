using Microsoft.Extensions.DependencyInjection;
using BaseExtensions = BlazorFeatures.Base.Extensions.ServiceExtensions;

namespace BlazorFeatures.Base.Client.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddFeatures(this IServiceCollection services, Action<FeatureConfigBuilder>? configure = null)
        {
            return BaseExtensions.AddFeatures(services, new ClientFeatureSystemHandler(), configure);
        }

        public static void UseFeatures(this IServiceProvider serviceProvider) => BaseExtensions.UseFeatures(serviceProvider);
    }
}
