using Microsoft.Extensions.DependencyInjection;
using BaseExtensions = BlazorFeatures.Base.Extensions.ServiceExtensions;

namespace BlazorFeatures.Base.Server.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddFeatures(this IServiceCollection services, Action<FeatureConfigBuilder>? configure = null)
        {
            return BaseExtensions.AddFeatures(services, new ServerFeatureSystemHandler(), configure);
        }
    }
}
