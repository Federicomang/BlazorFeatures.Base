using BlazorFeatures.Abstractions;
using BlazorFeatures.Abstractions.Enums;
using BlazorFeatures.Base.Attributes;
using BlazorFeatures.Base.Server;
using BlazorFeatures.Base.Server.Extensions;
using BlazorFeatures.Base.Shared.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Reflection;
using System.Reflection.Emit;
using ServerWebServiceExtensions = BlazorFeatures.Base.Server.Web.Extensions.ServiceExtensions;

namespace BlazorFeatures.Base.Tests;

public class FeatureRegistrationHookTests
{
    private const string ModelAnnotation = "BlazorFeatures:TestExtension";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AddFeature_restores_policy_root_component_and_model_extension(bool useManualRegistrationAttribute)
    {
        var feature = CreateFeatureType(useManualRegistrationAttribute);
        var policyName = FeaturePolicyTools.BuildPolicyName(feature);

        ServiceProvider BuildProvider(bool addFeature)
        {
            var services = new ServiceCollection();
            ServerWebServiceExtensions.AddFeatures(services, builder =>
            {
                builder.ScanLoadedAssemblies = false;
                builder.AddAssemblies(feature.Assembly);
                if (!useManualRegistrationAttribute)
                    builder.RegistrationIgnoreFunc = type => type == feature;

                if (addFeature)
                    builder.AddFeature(feature);
            });
            return services.BuildServiceProvider();
        }

        using var filtered = BuildProvider(addFeature: false);
        Assert.Null(filtered.GetRequiredService<IOptions<AuthorizationOptions>>().Value.GetPolicy(policyName));
        Assert.DoesNotContain(feature, filtered.GetRequiredService<FeatureRootComponentsManager>().RootComponents);
        var filteredModel = new ModelBuilder();
        filtered.GetRequiredService<FeatureSystemContainerService>().AddToDbContext(filteredModel);
        Assert.Null(filteredModel.Model.FindAnnotation(ModelAnnotation));

        using var restored = BuildProvider(addFeature: true);
        Assert.NotNull(restored.GetRequiredService<IOptions<AuthorizationOptions>>().Value.GetPolicy(policyName));
        Assert.Contains(feature, restored.GetRequiredService<FeatureRootComponentsManager>().RootComponents);
        var restoredModel = new ModelBuilder();
        restored.GetRequiredService<FeatureSystemContainerService>().AddToDbContext(restoredModel);
        Assert.Equal(true, restoredModel.Model.FindAnnotation(ModelAnnotation)?.Value);
    }

    private static Type CreateFeatureType(bool useManualRegistrationAttribute)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName($"BlazorFeatures.RegistrationHooks.{useManualRegistrationAttribute}"),
            AssemblyBuilderAccess.RunAndCollect);
        var module = assembly.DefineDynamicModule("Features");
        var feature = module.DefineType("HookFeature", TypeAttributes.Public, typeof(HookFeatureBase),
            [typeof(IFeaturePolicy), typeof(IDbContextExtension)]);
        if (useManualRegistrationAttribute)
        {
            feature.SetCustomAttribute(new CustomAttributeBuilder(
                typeof(FeatureManualRegistrationAttribute).GetConstructor(Type.EmptyTypes)!, []));
        }

        ImplementHook(feature, typeof(IFeaturePolicy), (Action<AuthorizationPolicyBuilder>)HookFeatureBase.BuildFeaturePolicy);
        ImplementHook(feature, typeof(IDbContextExtension), (Action<ModelBuilder>)HookFeatureBase.OnModelCreating);
        var featureType = feature.CreateType();
        assembly.SetCustomAttribute(new CustomAttributeBuilder(
            typeof(FeatureAssemblyAttribute).GetConstructor([typeof(RenderType)])!, [RenderType.Server]));
        return featureType;
    }

    private static void ImplementHook<TContext>(TypeBuilder feature, Type contract, Action<TContext> hook)
    {
        var method = feature.DefineMethod(hook.Method.Name, MethodAttributes.Public | MethodAttributes.Static,
            typeof(void), [typeof(TContext)]);
        feature.DefineMethodOverride(method, contract.GetMethod(hook.Method.Name)!);
        var body = method.GetILGenerator();
        body.Emit(OpCodes.Ldarg_0);
        body.Emit(OpCodes.Call, hook.Method);
        body.Emit(OpCodes.Ret);
    }

    public sealed class HookRequest : IBaseFeatureRequest<HookResponse>;

    public sealed class HookResponse;

    public abstract class HookFeatureBase : ComponentBase, IFeatureRootComponent, IBaseFeature<HookRequest, HookResponse>
    {
        public static void BuildFeaturePolicy(AuthorizationPolicyBuilder builder) => builder.RequireAuthenticatedUser();

        public static void OnModelCreating(ModelBuilder builder) => builder.HasAnnotation(ModelAnnotation, true);

        public Task<FeatureResponse<HookResponse>> HandleClient(
            HookRequest request, IFeatureContext featureContext, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<FeatureResponse<HookResponse>> HandleServer(
            HookRequest request, IFeatureContext featureContext, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
