using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;

namespace BillingRequest.Client.Components.Shared;

public sealed class AppErrorBoundary : ErrorBoundary, IDisposable
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ILogger<AppErrorBoundary> Logger { get; set; } = default!;

    protected override void OnInitialized()
    {
        Navigation.LocationChanged += LocationChanged;
    }

    protected override Task OnErrorAsync(Exception exception)
    {
        Logger.LogError(exception, "Unhandled BillingRequest client component error at {Uri}.", Navigation.Uri);
        return Task.CompletedTask;
    }

    private void LocationChanged(object? sender, LocationChangedEventArgs args) => Recover();

    public void Dispose() => Navigation.LocationChanged -= LocationChanged;
}
