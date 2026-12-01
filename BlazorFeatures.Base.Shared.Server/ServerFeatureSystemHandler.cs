using BlazorFeatures.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BlazorFeatures.Base.Server
{
    internal class ServerFeatureSystemHandler : IFeatureSystemHandler
    {
        public bool IsClientEnvironment => false;

        public void HandlePostRegistration(FeaturePostRegistrationContext context)
        {
            context.Services.AddAuthorization(authorizationOptions =>
            {
                foreach (var (Name, Builder) in context.Policies)
                {
                    authorizationOptions.AddPolicy(Name, builder =>
                    {
                        Builder.Invoke(null, [builder]);
                    });
                }
            });

            context.Services.AddHttpContextAccessor();
            context.Services.TryAddEnumerable(
                ServiceDescriptor.Scoped<
                    IFeatureCallerContextEnricher,
                    AuthenticationFeatureCallerContextEnricher>());
            context.Services.TryAddScoped<IServerFeatureService, ServerFeatureService>();
        }

        public void HandleRegistrationLoop(FeatureRegistrationLoopContext context) { }
    }
}
