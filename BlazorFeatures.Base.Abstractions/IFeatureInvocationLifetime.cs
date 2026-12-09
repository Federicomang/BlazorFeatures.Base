using System;
using System.Threading;
using System.Threading.Tasks;

namespace BlazorFeatures.Abstractions;

/// <summary>Lets the host bind a root feature invocation to the lifetime of its caller.</summary>
public interface IFeatureInvocationLifetime
{
    /// <summary>
    /// Runs the invocation with a token linked to the caller's token and the host lifetime.
    /// Nested calls that pass the feature context inherit the token supplied to <paramref name="invoke"/>.
    /// </summary>
    Task<TResult> RunAsync<TResult>(
        IBaseFeatureRequest request,
        IFeatureContext? featureContext,
        Func<CancellationToken, Task<TResult>> invoke,
        CancellationToken cancellationToken);
}
