using BlazorFeatures.Base.Extensions;
using BlazorFeatures.Base.Server.Extensions;
using BlazorFeatures.Abstractions.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace BlazorFeatures.Base.Tests;

public class FeatureCapabilityTests
{
    [Fact]
    public void Validation_reports_missing_capability_and_requesting_handler()
    {
        var services = new ServiceCollection();
        var registry = new FeatureCapabilityRegistry();
        var registration = new FeatureRegistrationConfig(
            services,
            [],
            [],
            registry,
            new FeatureSystemContainerService([], [], RenderType.Server),
            typeof(OrdersRegistration));
        registration.RequireCapability<BackgroundJobsCapability>();

        var exception = Assert.Throws<InvalidOperationException>(registry.Validate);

        Assert.Contains(typeof(BackgroundJobsCapability).FullName!, exception.Message);
        Assert.Contains(typeof(OrdersRegistration).FullName!, exception.Message);
    }

    [Fact]
    public void Validation_accepts_one_provider_for_all_consumers()
    {
        var services = new ServiceCollection();
        services.AddFeatureCapability<BackgroundJobsCapability>("Hangfire");
        services.AddFeatures();
        using var provider = services.BuildServiceProvider();
        var registry = provider
            .GetRequiredService<IFeatureCapabilityRegistry>();
        var mutableRegistry = Assert.IsType<FeatureCapabilityRegistry>(registry);
        var featureRegistry = provider.GetRequiredService<IFeatureRegistry>();
        new FeatureRegistrationConfig(services, [], [], mutableRegistry, featureRegistry, typeof(OrdersRegistration))
            .RequireCapability<BackgroundJobsCapability>();
        new FeatureRegistrationConfig(services, [], [], mutableRegistry, featureRegistry, typeof(BillingRegistration))
            .RequireCapability<BackgroundJobsCapability>();

        registry.Validate();
    }

    [Fact]
    public void Validation_rejects_multiple_providers_for_one_capability()
    {
        var services = new ServiceCollection();
        services.AddFeatureCapability<BackgroundJobsCapability>("Hangfire");
        services.AddFeatureCapability<BackgroundJobsCapability>("Quartz");
        services.AddFeatures();
        using var provider = services.BuildServiceProvider();
        var registry = provider
            .GetRequiredService<IFeatureCapabilityRegistry>();

        var exception = Assert.Throws<InvalidOperationException>(registry.Validate);

        Assert.Contains("Hangfire", exception.Message);
        Assert.Contains("Quartz", exception.Message);
    }

    [Fact]
    public void UseFeatures_can_only_run_once_per_service_provider()
    {
        var services = new ServiceCollection();
        services.AddFeatures();
        using var provider = services.BuildServiceProvider();

        provider.UseFeatures();

        var exception = Assert.Throws<InvalidOperationException>(provider.UseFeatures);
        Assert.Contains("exactly once", exception.Message);
    }

    [Fact]
    public void Feature_endpoints_can_only_be_mapped_once_per_application_builder()
    {
        var services = new ServiceCollection();
        services.AddFeatures(builder => builder.ScanLoadedAssemblies = false);
        using var provider = services.BuildServiceProvider();
        var applicationBuilder = new ApplicationBuilder(provider);

        applicationBuilder.MapFeatureEndpoints();

        Assert.Throws<InvalidOperationException>(applicationBuilder.MapFeatureEndpoints);
    }

    private sealed class BackgroundJobsCapability;
    private sealed class OrdersRegistration;
    private sealed class BillingRegistration;
}
