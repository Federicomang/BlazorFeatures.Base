using BlazorFeatures.Base.Shared.Web;

namespace BlazorFeatures.Base.Server.Web
{
    internal class ServerWebFeatureSystemHandler : IFeatureSystemHandler
    {
        private readonly ServerFeatureSystemHandler ServerSystemHandler = new();
        private readonly WebFeatureSystemHandler WebSystemHandler = new(false);
        public bool IsClientEnvironment => false;

        public void HandlePostRegistration(FeaturePostRegistrationContext context)
        {
            ServerSystemHandler.HandlePostRegistration(context);
            WebSystemHandler.HandlePostRegistration(context);
        }

        public void HandleRegistrationLoop(FeatureRegistrationLoopContext context)
        {
            ServerSystemHandler.HandleRegistrationLoop(context);
            WebSystemHandler.HandleRegistrationLoop(context);
        }
    }
}
