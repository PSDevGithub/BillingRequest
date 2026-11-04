using Microsoft.JSInterop;

namespace BillingRequest.Client.Services;

public sealed class ExportDownloads(BillingApi api, IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? module;
    public async Task Download(string path, bool preview = false)
    {
        module ??= await js.InvokeAsync<IJSObjectReference>("import", "./export-downloads.js");
        var windowId = preview ? await module.InvokeAsync<string?>("openPreview") : null;
        try
        {
            var file = await api.File(path);
            await module.InvokeVoidAsync("saveFile", file.Content, file.ContentType, file.Name, windowId);
        }
        catch
        {
            if (windowId != null) await module.InvokeVoidAsync("closePreview", windowId);
            throw;
        }
    }
    public async Task<bool> Start(IEnumerable<string> paths)
    {
        var success = true;
        foreach (var path in paths.Distinct())
        {
            try { await Download(path); }
            catch (Exception e) when (e is HttpRequestException or JSException or TaskCanceledException) { success = false; }
        }
        return success;
    }
    public async ValueTask DisposeAsync()
    {
        if (module is null) return;
        try { await module.DisposeAsync(); } catch (JSDisconnectedException) { }
    }
}
