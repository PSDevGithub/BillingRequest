using BillingRequest.Client.Components;
using BillingRequest.Client.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using System.Globalization;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("hu-HU");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("hu-HU");
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<BrowserApp>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddScoped(_ => new BrowserSession(new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) }));
builder.Services.AddScoped(sp => new BillingApi(new HttpClient(new BrowserApiHandler(sp.GetRequiredService<BrowserSession>()))
{
    BaseAddress = new Uri(new Uri(builder.HostEnvironment.BaseAddress), "bff/api/")
}));
builder.Services.AddScoped<ExportDownloads>();
await builder.Build().RunAsync();
