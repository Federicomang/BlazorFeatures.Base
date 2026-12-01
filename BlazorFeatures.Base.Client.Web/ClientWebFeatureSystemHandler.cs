using BlazorFeatures.Base.Shared.Web;

namespace BlazorFeatures.Base.Client.Web
{
    internal class ClientWebFeatureSystemHandler : IFeatureSystemHandler
    {
        private readonly ClientFeatureSystemHandler ClientSystemHandler = new();
        private readonly WebFeatureSystemHandler WebSystemHandler = new(true);
        public bool IsClientEnvironment => true;

        public void HandlePostRegistration(FeaturePostRegistrationContext context)
        {
            ClientSystemHandler.HandlePostRegistration(context);
            WebSystemHandler.HandlePostRegistration(context);
        }

        public void HandleRegistrationLoop(FeatureRegistrationLoopContext context)
        {
            ClientSystemHandler.HandleRegistrationLoop(context);
            WebSystemHandler.HandleRegistrationLoop(context);
        }
    }
}
