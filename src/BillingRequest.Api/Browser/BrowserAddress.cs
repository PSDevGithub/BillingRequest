namespace BillingRequest.Api.Browser;

// Public frontend and internal IIS API can live under different virtual directories.
public static class BrowserAddress
{
    public static string CookiePath(IConfiguration config) =>
        Uri.TryCreate(config["BrowserAuthentication:PublicOrigin"], UriKind.Absolute, out var uri)
            ? uri.AbsolutePath.TrimEnd('/') + "/" : "/";

    public static string PublicUrl(IConfiguration config, string path = "") =>
        Uri.TryCreate(config["BrowserAuthentication:PublicOrigin"], UriKind.Absolute, out var uri)
            ? uri.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/" + path.TrimStart('/')
            : "/" + path.TrimStart('/');
}
