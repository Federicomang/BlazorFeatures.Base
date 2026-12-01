using BlazorFeatures.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BlazorFeatures.Base.Client
{
    internal class ClientFeatureSystemHandler : IFeatureSystemHandler
    {
        public bool IsClientEnvironment => true;

        public void HandlePostRegistration(FeaturePostRegistrationContext context)
        {
            context.Services.TryAddEnumerable(
                ServiceDescriptor.Scoped<
                    IFeatureCallerContextEnricher,
                    AuthenticationFeatureCallerContextEnricher>());

            if (context.Policies.Count > 0)
            {
                context.Services.AddAuthorizationCore(options =>
                {
                    foreach (var (Name, Builder) in context.Policies)
                    {
                        options.AddPolicy(Name, builder =>
                        {
                            Builder.Invoke(null, [builder]);
                        });
                    }
                });
            }
        }

        public void HandleRegistrationLoop(FeatureRegistrationLoopContext context) { }
    }
}
