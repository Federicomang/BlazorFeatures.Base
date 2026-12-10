using BlazorFeatures.Abstractions;
using BlazorFeatures.Abstractions.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace BlazorFeatures.Base.Tests;

public sealed class FeatureInvocationLifetimeTests
{
    [Fact]
    public async Task Child_inherits_invocation_cancellation_and_a_new_invocation_can_complete()
    {
        using var lifetime = new CancellationTokenSource();
        var host = new InvocationLifetime(lifetime.Token);
        using var provider = CreateProvider(host);
        var features = provider.GetRequiredService<IFeatureService>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var childToken = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var running = features.Run(new ParentRequest(new ChildRequest(entered, release, childToken)), TestContext.Current.CancellationToken);

        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        host.Token = CancellationToken.None;
        lifetime.Cancel();
        release.SetResult();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
        Assert.True((await childToken.Task).IsCancellationRequested);
        Assert.Equal(1, host.InvocationCount);

        var response = await features.Run(new ParentRequest(new ChildRequest(entered, release, childToken)), TestContext.Current.CancellationToken);
        Assert.True(response.Success);
        Assert.Equal(2, host.InvocationCount);
    }

    [Fact]
    public async Task Caller_can_cancel_with_a_lifetime_in_effect()
    {
        using var lifetime = new CancellationTokenSource();
        using var caller = new CancellationTokenSource();
        var host = new InvocationLifetime(lifetime.Token);
        using var provider = CreateProvider(host);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var childToken = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);

        var running = provider.GetRequiredService<IFeatureService>()
            .Run(new ParentRequest(new ChildRequest(entered, release, childToken)), caller.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        caller.Cancel();
        release.SetResult();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
        Assert.True((await childToken.Task).IsCancellationRequested);
        Assert.False(lifetime.IsCancellationRequested);
    }

    private static ServiceProvider CreateProvider(IFeatureInvocationLifetime lifetime)
    {
        var services = new ServiceCollection();
        services.AddSingleton(new FeatureSystemContainerService([], [], RenderType.Client));
        services.AddSingleton(lifetime);
        services.AddScoped<IFeatureService, FeatureService>();
        services.AddScoped<IBaseFeature<ParentRequest, Response>, ParentFeature>();
        services.AddScoped<IBaseFeature<ChildRequest, Response>, ChildFeature>();
        return services.BuildServiceProvider();
    }

    private sealed class InvocationLifetime(CancellationToken token) : IFeatureInvocationLifetime
    {
        public CancellationToken Token { get; set; } = token;
        public int InvocationCount { get; private set; }

        public async Task<TResult> RunAsync<TResult>(IBaseFeatureRequest request, IFeatureContext? featureContext,
            Func<CancellationToken, Task<TResult>> invoke, CancellationToken cancellationToken)
        {
            InvocationCount++;
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(Token, cancellationToken);
            return await invoke(linked.Token);
        }
    }

    private sealed record ParentRequest(ChildRequest Child) : IBaseFeatureRequest<Response>;

    private sealed record ChildRequest(TaskCompletionSource Entered, TaskCompletionSource Release,
        TaskCompletionSource<CancellationToken> ChildToken) : IBaseFeatureRequest<Response>;

    private sealed class Response;

    private sealed class ParentFeature(IFeatureService features) : IBaseFeature<ParentRequest, Response>
    {
        public Task<FeatureResponse<Response>> HandleClient(ParentRequest request, IFeatureContext featureContext,
            CancellationToken cancellationToken = default) => features.Run(request.Child, featureContext);

        public Task<FeatureResponse<Response>> HandleServer(ParentRequest request, IFeatureContext featureContext,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class ChildFeature : IBaseFeature<ChildRequest, Response>
    {
        public async Task<FeatureResponse<Response>> HandleClient(ChildRequest request, IFeatureContext featureContext,
            CancellationToken cancellationToken = default)
        {
            request.ChildToken.TrySetResult(cancellationToken);
            request.Entered.TrySetResult();
            await request.Release.Task;
            return FeatureResponse<Response>.AsSuccess(new());
        }

        public Task<FeatureResponse<Response>> HandleServer(ChildRequest request, IFeatureContext featureContext,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
