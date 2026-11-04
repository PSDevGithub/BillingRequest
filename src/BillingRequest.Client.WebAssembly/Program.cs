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
var apiBaseUrl = builder.Configuration["BillingApi:BaseUrl"]
    ?? throw new InvalidOperationException("A BillingApi:BaseUrl beállítás hiányzik.");
var apiBaseAddress = new Uri(apiBaseUrl, UriKind.Absolute);
if (!apiBaseUrl.EndsWith('/') || (apiBaseAddress.Scheme != "https" && !apiBaseAddress.IsLoopback))
    throw new InvalidOperationException("HTTPS API-cím szükséges záró perjellel (localhost fejlesztés kivétel).");
var local = builder.Configuration["Authentication:Mode"] == "Local";
if (local && (!new Uri(builder.HostEnvironment.BaseAddress).IsLoopback || !apiBaseAddress.IsLoopback))
    throw new InvalidOperationException("Helyi hitelesítés csak localhoston használható.");
builder.Services.AddScoped<BillingAuthorizationHandler>();
builder.Services.AddScoped(sp => new BillingApi(new HttpClient(local
    ? new HttpClientHandler()
    : sp.GetRequiredService<BillingAuthorizationHandler>()) { BaseAddress = apiBaseAddress }));
builder.Services.AddOidcAuthentication(options =>
{
    builder.Configuration.Bind("Authentication", options.ProviderOptions);
    options.ProviderOptions.ResponseType = "id_token token";
    options.ProviderOptions.RedirectUri = new Uri(new Uri(builder.HostEnvironment.BaseAddress), "auth-callback").ToString();
    options.ProviderOptions.PostLogoutRedirectUri = builder.HostEnvironment.BaseAddress;
    options.ProviderOptions.DefaultScopes.Clear();
    foreach (var scope in builder.Configuration.GetSection("Authentication:DefaultScopes").Get<string[]>() ?? [])
        options.ProviderOptions.DefaultScopes.Add(scope);
    options.AuthenticationPaths.LogInCallbackPath = "auth-callback";
    options.AuthenticationPaths.LogOutSucceededPath = "authentication/logged-out";
    options.UserOptions.NameClaim = "name";
    options.UserOptions.RoleClaim = "role";
});
builder.Services.AddScoped<ExportDownloads>();
await builder.Build().RunAsync();
