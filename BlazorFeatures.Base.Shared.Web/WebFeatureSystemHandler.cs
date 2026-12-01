using Microsoft.Extensions.DependencyInjection;

namespace BlazorFeatures.Base.Shared.Web
{
    internal class WebFeatureSystemHandler(bool isClientEnvironment) : IFeatureSystemHandler
    {
        private readonly List<Type> RootComponents = [];
        public bool IsClientEnvironment => isClientEnvironment;

        public void HandlePostRegistration(FeaturePostRegistrationContext context)
        {
            context.Services.AddSingleton(new FeatureRootComponentsManager([.. RootComponents.Distinct()]));
        }

        public void HandleRegistrationLoop(FeatureRegistrationLoopContext context)
        {
            if (context.Interfaces.Contains(typeof(IFeatureRootComponent)))
            {
                RootComponents.Add(context.Type);
            }
        }
    }
}
