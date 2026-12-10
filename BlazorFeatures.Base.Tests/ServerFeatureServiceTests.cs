using BlazorFeatures.Abstractions;
using BlazorFeatures.Base.Server;
using BlazorFeatures.Base.Server.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Security.Claims;

namespace BlazorFeatures.Base.Tests;

public class ServerFeatureServiceTests
{
    [Fact]
    public void AddFeatures_registers_the_default_server_orchestrator()
    {
        var services = new ServiceCollection();

        services.AddFeatures(features =>
            features.AddAssemblyContaining<ServerFeatureService>());

        Assert.Contains(services, descriptor =>
            descriptor.ServiceType == typeof(IServerFeatureService)
            && descriptor.ImplementationType == typeof(ServerFeatureService));
        Assert.Contains(services, descriptor =>
            descriptor.ServiceType == typeof(IFeatureService)
            && descriptor.ImplementationType == typeof(FeatureService)
            && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor =>
            descriptor.ServiceType == typeof(IFeatureCallerContextEnricher)
            && descriptor.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public async Task Mandatory_authorization_runs_before_addon_behaviors()
    {
        var behavior = new DenyingMarkerBehavior();
        using var provider = CreateProvider(behavior);
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
            throw new InvalidOperationException("The handler must not run."));

        var response = await scope.ServiceProvider
            .GetRequiredService<IServerFeatureService>()
            .HandleServer(
                new AuthorizedMarkerFeature(),
                handler,
                typeof(TestRequest),
                new TestRequest(),
                new BaseFeatureContext(new TestRequest()),
                TestContext.Current.CancellationToken);

        Assert.False(response.Success);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, behavior.InvocationCount);
        Assert.Equal(0, handler.InvocationCount);
    }

    [Fact]
    public async Task Addon_behavior_can_short_circuit_a_marked_feature()
    {
        var behavior = new DenyingMarkerBehavior();
        using var provider = CreateProvider(behavior);
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
            Task.FromResult(FeatureResponse<TestResponse>.AsSuccess(new())));

        var response = await scope.ServiceProvider
            .GetRequiredService<IServerFeatureService>()
            .HandleServer(
                new MarkerFeature(),
                handler,
                typeof(TestRequest),
                new TestRequest(),
                new BaseFeatureContext(new TestRequest()),
                TestContext.Current.CancellationToken);

        Assert.False(response.Success);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1, behavior.InvocationCount);
        Assert.Equal(0, handler.InvocationCount);
    }

    [Fact]
    public async Task Behaviors_wrap_the_handler_in_deterministic_order()
    {
        var events = new List<string>();
        using var provider = CreateProvider(
            new RecordingBehavior(20, "second", events),
            new RecordingBehavior(10, "first", events));
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
        {
            events.Add("handler");
            return Task.FromResult(FeatureResponse<TestResponse>.AsSuccess(new()));
        });

        var response = await scope.ServiceProvider
            .GetRequiredService<IServerFeatureService>()
            .HandleServer(
                new PlainFeature(),
                handler,
                typeof(TestRequest),
                new TestRequest(),
                new BaseFeatureContext(new TestRequest()),
                TestContext.Current.CancellationToken);

        Assert.True(response.Success);
        Assert.Equal(
            ["before:first", "before:second", "handler", "after:second", "after:first"],
            events);
    }

    [Fact]
    public async Task In_process_exceptions_are_converted_to_a_failure_response()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
            throw new InvalidOperationException("failure"));

        var response = await scope.ServiceProvider
            .GetRequiredService<IServerFeatureService>()
            .HandleServer(
                new PlainFeature(),
                handler,
                typeof(TestRequest),
                new TestRequest(),
                new BaseFeatureContext(new TestRequest()),
                TestContext.Current.CancellationToken);

        Assert.False(response.Success);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(["Internal server error"], response.Messages);
    }

    [Fact]
    public async Task Http_exceptions_are_rethrown_to_the_host_pipeline()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
            throw new InvalidOperationException("failure"));
        var featureContext = new HttpFeatureContext(
            new Microsoft.AspNetCore.Http.DefaultHttpContext(),
            new TestRequest());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope.ServiceProvider
                .GetRequiredService<IServerFeatureService>()
                .HandleServer(
                    new PlainFeature(),
                    handler,
                    typeof(TestRequest),
                    new TestRequest(),
                    featureContext,
                    TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Cancellation_is_never_converted_to_a_failure_response()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
            Task.FromCanceled<FeatureResponse<TestResponse>>(cancellation.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            scope.ServiceProvider
                .GetRequiredService<IServerFeatureService>()
                .HandleServer(
                    new PlainFeature(),
                    handler,
                    typeof(TestRequest),
                    new TestRequest(),
                    new BaseFeatureContext(new TestRequest()),
                    cancellation.Token));
    }

    [Fact]
    public async Task Plain_feature_uses_the_captured_anonymous_user()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
            Task.FromResult(FeatureResponse<TestResponse>.AsSuccess(new())));

        var response = await scope.ServiceProvider
            .GetRequiredService<IServerFeatureService>()
            .HandleServer(
                new PlainFeature(),
                handler,
                typeof(TestRequest),
                new TestRequest(),
                new BaseFeatureContext(new TestRequest()),
                TestContext.Current.CancellationToken);

        Assert.True(response.Success);
    }

    [Fact]
    public async Task Captured_user_is_reused_when_a_behavior_requests_it_more_than_once()
    {
        using var provider = CreateProvider(new PrincipalReadingBehavior());
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
            Task.FromResult(FeatureResponse<TestResponse>.AsSuccess(new())));

        var response = await scope.ServiceProvider
            .GetRequiredService<IServerFeatureService>()
            .HandleServer(
                new PlainFeature(),
                handler,
                typeof(TestRequest),
                new TestRequest(),
                new BaseFeatureContext(
                    new TestRequest(),
                    callerContext: new FeatureCallerContext(AuthenticatedPrincipal())),
                TestContext.Current.CancellationToken);

        Assert.True(response.Success);
    }

    [Fact]
    public async Task Captured_context_user_is_used_for_authorization()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = new DelegateHandler<TestResponse>(() =>
            Task.FromResult(FeatureResponse<TestResponse>.AsSuccess(new())));
        var user = AuthenticatedPrincipal();

        var response = await scope.ServiceProvider
            .GetRequiredService<IServerFeatureService>()
            .HandleServer(
                new AuthorizedFeature(),
                handler,
                typeof(TestRequest),
                new TestRequest(),
                new BaseFeatureContext(
                    new TestRequest(),
                    callerContext: new FeatureCallerContext(user)),
                TestContext.Current.CancellationToken);

        Assert.True(response.Success);
    }

    private static ServiceProvider CreateProvider(
        params IServerFeatureBehavior[] behaviors)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddOptions();
        services.AddHttpContextAccessor();
        foreach (var behavior in behaviors)
            services.AddSingleton(typeof(IServerFeatureBehavior), behavior);
        services.AddScoped<IServerFeatureService, ServerFeatureService>();
        return services.BuildServiceProvider();
    }

    private static ClaimsPrincipal AuthenticatedPrincipal() =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test"));

    private sealed class DelegateHandler<TResponse>(
        Func<Task<FeatureResponse<TResponse>>> handler) : IFeatureHandler<TResponse>
        where TResponse : class
    {
        public int InvocationCount { get; private set; }

        public Task<FeatureResponse<TResponse>> Handle(IFeatureContext featureContext)
        {
            InvocationCount++;
            return handler();
        }
    }

    private interface IRequiresAddonPermission;

    private sealed class DenyingMarkerBehavior : IServerFeatureBehavior
    {
        public int Order => 0;

        public int InvocationCount { get; private set; }

        public Task<FeatureResponse<TResponse>> HandleAsync<TResponse>(
            ServerFeatureExecutionContext<TResponse> context,
            ServerFeatureDelegate<TResponse> next,
            CancellationToken cancellationToken = default)
            where TResponse : class
        {
            InvocationCount++;
            return context.Feature is IRequiresAddonPermission
                ? Task.FromResult(FeatureResponse<TResponse>.AsFailure(
                    statusCode: HttpStatusCode.Forbidden))
                : next();
        }
    }

    private sealed class RecordingBehavior(
        int order,
        string name,
        ICollection<string> events) : IServerFeatureBehavior
    {
        public int Order => order;

        public async Task<FeatureResponse<TResponse>> HandleAsync<TResponse>(
            ServerFeatureExecutionContext<TResponse> context,
            ServerFeatureDelegate<TResponse> next,
            CancellationToken cancellationToken = default)
            where TResponse : class
        {
            events.Add($"before:{name}");
            var response = await next();
            events.Add($"after:{name}");
            return response;
        }
    }

    private sealed class PrincipalReadingBehavior : IServerFeatureBehavior
    {
        public int Order => 0;

        public async Task<FeatureResponse<TResponse>> HandleAsync<TResponse>(
            ServerFeatureExecutionContext<TResponse> context,
            ServerFeatureDelegate<TResponse> next,
            CancellationToken cancellationToken = default)
            where TResponse : class
        {
            var first = await context.GetPrincipalAsync(cancellationToken);
            var second = await context.GetPrincipalAsync(cancellationToken);
            Assert.Same(first, second);
            return await next();
        }
    }

    public sealed class TestRequest : IBaseFeatureRequest<TestResponse>;

    public sealed class TestResponse;

    private abstract class TestFeature : IBaseFeature<TestRequest, TestResponse>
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

    private sealed class PlainFeature : TestFeature;

    private sealed class MarkerFeature : TestFeature, IRequiresAddonPermission;

    private sealed class AuthorizedMarkerFeature :
        TestFeature,
        IRequiresAddonPermission,
        IBaseFeatureAuthorization
    {
        public void BuildPolicy(AuthorizationPolicyBuilder policy) =>
            policy.RequireAuthenticatedUser();
    }

    private sealed class AuthorizedFeature : TestFeature, IBaseFeatureAuthorization
    {
        public void BuildPolicy(AuthorizationPolicyBuilder policy) =>
            policy.RequireAuthenticatedUser();
    }
}
