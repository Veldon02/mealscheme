using Microsoft.AspNetCore.Http.Features;

namespace MealScheme.Api.UnitTests.Support;

/// <summary>Runs OnStarting callbacks on demand. The one in DefaultHttpContext ignores them.</summary>
internal sealed class StartableResponseFeature : HttpResponseFeature
{
    private readonly Stack<(Func<object, Task> Callback, object State)> _callbacks = new();

    public override void OnStarting(Func<object, Task> callback, object state) => _callbacks.Push((callback, state));

    public async Task StartAsync()
    {
        while (_callbacks.TryPop(out var item))
        {
            await item.Callback(item.State);
        }
    }
}
