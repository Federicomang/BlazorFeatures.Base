using BlazorFeatures.Abstractions;
using BlazorFeatures.Abstractions.Enums;
using BlazorFeatures.Base.Attributes;
using BlazorFeatures.Base.Server;
using BlazorFeatures.Base.Server.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using System.Reflection.Emit;

namespace BlazorFeatures.Base.Tests;

public class FeatureTypeResolverTests
{
    [Fact]
    public void Resolve_prefers_exact_feature_over_generic_feature()
    {
        var resolver = new FeatureTypeResolver([
            Descriptor(typeof(StringFeature), FeatureContract(typeof(StringFeature))),
            Descriptor(typeof(GenericFeature<>), FeatureContract(typeof(GenericFeature<>)))
        ]);

        var resolution = resolver.Resolve(typeof(GenericRequest<string>), typeof(GenericResponse<string>));

        Assert.Equal(typeof(StringFeature), resolution.ImplementationType);
        Assert.False(resolution.WasClosedFromGeneric);
    }

    [Fact]
    public void Resolve_closes_compatible_generic_feature()
    {
        var descriptor = Descriptor(
            typeof(GenericFeature<>),
            FeatureContract(typeof(GenericFeature<>)));
        var resolver = new FeatureTypeResolver([descriptor]);

        var resolution = resolver.Resolve(typeof(GenericRequest<int>), typeof(GenericResponse<int>));

        Assert.Equal(typeof(GenericFeature<int>), resolution.ImplementationType);
        Assert.Same(descriptor, resolution.Descriptor);
        Assert.True(resolution.WasClosedFromGeneric);
    }

    [Fact]
    public void Constructor_rejects_duplicate_active_closed_features()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => new FeatureTypeResolver([
            Descriptor(typeof(FirstFeature), FeatureContract(typeof(FirstFeature))),
            Descriptor(typeof(SecondFeature), FeatureContract(typeof(SecondFeature)))
        ]));

        Assert.Contains(typeof(FirstFeature).FullName!, exception.Message);
        Assert.Contains(typeof(SecondFeature).FullName!, exception.Message);
        Assert.Contains(typeof(TestRequest).FullName!, exception.Message);
    }

    [Fact]
    public void Constructor_ignores_duplicate_feature_from_inactive_render_target()
    {
        var active = Descriptor(typeof(FirstFeature), FeatureContract(typeof(FirstFeature)));
        var inactive = Descriptor(
            typeof(SecondFeature),
            FeatureContract(typeof(SecondFeature)),
            isActive: false,
            renderType: RenderType.Client);
        var resolver = new FeatureTypeResolver([active, inactive]);

        var resolution = resolver.Resolve(typeof(TestRequest), typeof(TestResponse));

        Assert.Equal(typeof(FirstFeature), resolution.ImplementationType);
    }

    [Fact]
    public void Resolve_reports_all_ambiguous_generic_features()
    {
        var resolver = new FeatureTypeResolver([
            Descriptor(typeof(GenericFeature<>), FeatureContract(typeof(GenericFeature<>))),
            Descriptor(typeof(OtherGenericFeature<>), FeatureContract(typeof(OtherGenericFeature<>)))
        ]);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            resolver.Resolve(typeof(GenericRequest<Guid>), typeof(GenericResponse<Guid>)));

        Assert.Contains(typeof(GenericFeature<Guid>).FullName!, exception.Message);
        Assert.Contains(typeof(OtherGenericFeature<Guid>).FullName!, exception.Message);
    }

    [Fact]
    public void Constructor_rejects_generic_arguments_that_cannot_be_inferred()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => new FeatureTypeResolver([
            Descriptor(typeof(UninferableFeature<>), FeatureContract(typeof(UninferableFeature<>)))
        ]));

        Assert.Contains("cannot be inferred", exception.Message);
        Assert.Contains("TUnused", exception.Message);
    }

    [Fact]
    public void AddFeatures_rejects_explicit_assembly_without_feature_attribute()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(() => services.AddFeatures(features =>
            features.AddAssemblyContaining<FeatureTypeResolverTests>()));

        Assert.Contains(nameof(BlazorFeatures.Base.Attributes.FeatureAssemblyAttribute), exception.Message);
        Assert.Contains(typeof(FeatureTypeResolverTests).Assembly.GetName().Name!, exception.Message);
    }

    [Fact]
    public void Feature_config_scans_loaded_assemblies_by_default()
    {
        var config = new FeatureConfigBuilder();

        Assert.True(config.ScanLoadedAssemblies);
    }

    [Fact]
    public void AddFeatures_can_scan_only_explicit_assemblies()
    {
        var services = new ServiceCollection();

        services.AddFeatures(features =>
        {
            features.ScanLoadedAssemblies = false;
            features.AddAssemblyContaining<ServerFeatureService>();
        });

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IFeatureRegistry>();
        var assembly = Assert.Single(registry.Assemblies);

        Assert.Equal(typeof(ServerFeatureService).Assembly, assembly.Assembly);
        Assert.True(assembly.IsExplicitlyRegistered);
    }

    [Fact]
    public void Explicit_only_discovery_registers_the_server_handler_without_scanning_its_assembly()
    {
        var services = new ServiceCollection();

        services.AddFeatures(features => features.ScanLoadedAssemblies = false);

        using var provider = services.BuildServiceProvider();
        Assert.Empty(provider.GetRequiredService<IFeatureRegistry>().Assemblies);
        Assert.Contains(services, descriptor =>
            descriptor.ServiceType == typeof(IServerFeatureService)
            && descriptor.ImplementationType == typeof(ServerFeatureService));
    }

    [Fact]
    public async Task AddFeature_overrides_automatic_registration_filters_for_services_and_endpoints()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("BlazorFeatures.ExplicitRegistrationTests"), AssemblyBuilderAccess.RunAndCollect);
        var module = assembly.DefineDynamicModule("Features");
        var filtered = DefineEndpointFeature(module, "FilteredFeature", typeof(TestFeature), "/filtered").CreateType();
        var manualBuilder = DefineEndpointFeature(module, "ManualFeature", typeof(GenericFeatureBase<int>), "/manual");
        manualBuilder.SetCustomAttribute(new CustomAttributeBuilder(
            typeof(FeatureManualRegistrationAttribute).GetConstructor(Type.EmptyTypes)!, []));
        var manual = manualBuilder.CreateType();
        assembly.SetCustomAttribute(new CustomAttributeBuilder(
            typeof(FeatureAssemblyAttribute).GetConstructor([typeof(RenderType)])!, [RenderType.Server]));

        void ConfigureScan(FeatureConfigBuilder builder)
        {
            builder.ScanLoadedAssemblies = false;
            builder.AddAssemblies(filtered.Assembly);
            builder.RegistrationIgnoreFunc = type => type == filtered;
        }

        var automatic = WebApplication.CreateSlimBuilder();
        automatic.Services.AddFeatures(ConfigureScan);
        await using var automaticApp = automatic.Build();
        automaticApp.MapFeatureEndpoints();
        Assert.Empty(automaticApp.Services.GetRequiredService<IFeatureRegistry>().Features);
        Assert.Empty(((IEndpointRouteBuilder)automaticApp).DataSources);

        var explicitRegistration = WebApplication.CreateSlimBuilder();
        explicitRegistration.Services.AddFeatures(builder =>
        {
            ConfigureScan(builder);
            builder.AddFeature(filtered);
            builder.AddFeature(manual);
            builder.AddFeature(filtered);
        });

        await using var explicitApp = explicitRegistration.Build();
        explicitApp.MapFeatureEndpoints();
        using var scope = explicitApp.Services.CreateScope();
        var registry = explicitApp.Services.GetRequiredService<IFeatureRegistry>();
        Assert.Equal(2, registry.ActiveFeatures.Count);
        Assert.All(registry.ActiveFeatures, feature => Assert.Equal(RenderType.Server, feature.RenderType));
        Assert.Equal(filtered, registry.Resolve(typeof(TestRequest), typeof(TestResponse)).ImplementationType);
        Assert.IsType(filtered, Assert.Single(scope.ServiceProvider.GetServices<IBaseFeature<TestRequest, TestResponse>>()));
        Assert.IsType(manual, Assert.Single(scope.ServiceProvider.GetServices<IBaseFeature<GenericRequest<int>, GenericResponse<int>>>()));
        var routes = ((IEndpointRouteBuilder)explicitApp).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .Order(StringComparer.Ordinal);
        Assert.Equal(["/filtered", "/manual"], routes);
    }

    [Fact]
    public void AddFeature_can_register_a_single_type_without_scanning_its_assembly()
    {
        var services = new ServiceCollection();
        services.AddFeatures(builder =>
        {
            builder.ScanLoadedAssemblies = false;
            builder.AddFeature<FirstFeature>();
        });

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IFeatureRegistry>();
        var feature = Assert.Single(registry.ActiveFeatures);
        Assert.Equal(typeof(FirstFeature), feature.ImplementationType);
        Assert.Equal(RenderType.Both, feature.RenderType);
        Assert.Equal(typeof(FirstFeature), Assert.Single(Assert.Single(registry.Assemblies).AllTypes));
    }

    private static TypeBuilder DefineEndpointFeature(ModuleBuilder module, string name, Type baseType, string route)
    {
        var type = module.DefineType(name, TypeAttributes.Public, baseType, [typeof(IBaseFeatureEndpoint)]);
        var mapEndpoints = type.DefineMethod(nameof(IBaseFeatureEndpoint.MapEndpoints),
            MethodAttributes.Public | MethodAttributes.Static, typeof(void), [typeof(IEndpointRouteBuilder)]);
        type.DefineMethodOverride(mapEndpoints, typeof(IBaseFeatureEndpoint).GetMethod(nameof(IBaseFeatureEndpoint.MapEndpoints))!);
        var body = mapEndpoints.GetILGenerator();
        body.Emit(OpCodes.Ldarg_0);
        body.Emit(OpCodes.Ldstr, route);
        body.Emit(OpCodes.Call, ((Action<IEndpointRouteBuilder, string>)TestEndpoints.Map).Method);
        body.Emit(OpCodes.Ret);
        return type;
    }

    public static class TestEndpoints
    {
        public static void Map(IEndpointRouteBuilder builder, string route) => builder.MapGet(route, () => "OK");
    }

    private static FeatureDescriptor Descriptor(
        Type implementation,
        Type contract,
        bool isActive = true,
        RenderType renderType = RenderType.Server)
    {
        var arguments = contract.GetGenericArguments();
        return new FeatureDescriptor(
            contract,
            arguments[0],
            arguments[1],
            implementation,
            renderType,
            ServiceLifetime.Scoped,
            isActive);
    }

    private static Type FeatureContract(Type implementation) => implementation.GetInterfaces()
        .Single(candidate => candidate.IsGenericType
            && candidate.GetGenericTypeDefinition() == typeof(IBaseFeature<,>));

    public sealed class TestRequest : IBaseFeatureRequest<TestResponse>;

    public sealed class TestResponse;

    public sealed class GenericRequest<T> : IBaseFeatureRequest<GenericResponse<T>>;

    public sealed class GenericResponse<T>;

    public sealed class FirstFeature : TestFeature;

    public sealed class SecondFeature : TestFeature;

    public abstract class TestFeature : IBaseFeature<TestRequest, TestResponse>
    {
        public Task<FeatureResponse<TestResponse>> HandleClient(
            TestRequest request,
            IFeatureContext featureContext,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FeatureResponse<TestResponse>.AsSuccess(new()));

        public Task<FeatureResponse<TestResponse>> HandleServer(
            TestRequest request,
            IFeatureContext featureContext,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FeatureResponse<TestResponse>.AsSuccess(new()));
    }

    public sealed class StringFeature : IBaseFeature<GenericRequest<string>, GenericResponse<string>>
    {
        public Task<FeatureResponse<GenericResponse<string>>> HandleClient(
            GenericRequest<string> request,
            IFeatureContext featureContext,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FeatureResponse<GenericResponse<string>>.AsSuccess(new()));

        public Task<FeatureResponse<GenericResponse<string>>> HandleServer(
            GenericRequest<string> request,
            IFeatureContext featureContext,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FeatureResponse<GenericResponse<string>>.AsSuccess(new()));
    }

    public sealed class GenericFeature<T> : GenericFeatureBase<T>;

    public sealed class OtherGenericFeature<T> : GenericFeatureBase<T>;

    public abstract class GenericFeatureBase<T> : IBaseFeature<GenericRequest<T>, GenericResponse<T>>
    {
        public Task<FeatureResponse<GenericResponse<T>>> HandleClient(
            GenericRequest<T> request,
            IFeatureContext featureContext,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FeatureResponse<GenericResponse<T>>.AsSuccess(new()));

        public Task<FeatureResponse<GenericResponse<T>>> HandleServer(
            GenericRequest<T> request,
            IFeatureContext featureContext,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FeatureResponse<GenericResponse<T>>.AsSuccess(new()));
    }

    public sealed class UninferableFeature<TUnused> : TestFeature;
}
