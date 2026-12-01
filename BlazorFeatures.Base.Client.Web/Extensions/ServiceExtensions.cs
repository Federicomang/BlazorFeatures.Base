using Microsoft.Extensions.DependencyInjection;
using BaseExtensions = BlazorFeatures.Base.Extensions.ServiceExtensions;

namespace BlazorFeatures.Base.Client.Web.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddFeatures(IServiceCollection services, Action<FeatureConfigBuilder>? configure = null)
        {
            return BaseExtensions.AddFeatures(services, new ClientWebFeatureSystemHandler(), configure);
        }
    }
}
