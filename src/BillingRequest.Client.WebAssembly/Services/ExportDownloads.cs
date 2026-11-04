using Microsoft.JSInterop;

namespace BillingRequest.Client.Services;

public sealed class ExportDownloads(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? module;
    public async Task<bool> Start(IEnumerable<string> paths)
    {
        var files = paths.Distinct().ToArray();
        if (files.Length == 0) return true;
        try
        {
            module ??= await js.InvokeAsync<IJSObjectReference>("import", "./export-downloads.js");
            return await module.InvokeAsync<int>("downloadExports", (object)files) == 0;
        }
        catch (Exception e) when (e is JSException or TaskCanceledException) { return false; }
    }
    public async ValueTask DisposeAsync()
    {
        if (module is null) return;
        try { await module.DisposeAsync(); } catch (JSDisconnectedException) { }
    }
}
