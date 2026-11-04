namespace BillingRequest.Infrastructure;

public sealed class BusinessCentralCredential
{
    public string TenantId { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    internal bool HasValues => !string.IsNullOrEmpty(TenantId) || !string.IsNullOrEmpty(ClientId) || !string.IsNullOrEmpty(ClientSecret);
    internal ReferenceCredential Resolve(string legacyPath, Func<string, string> resolvePath)
    {
        if (!HasValues)
        {
            if (string.IsNullOrWhiteSpace(legacyPath)) throw new InvalidOperationException("A Business Central hitelesítés nincs beállítva.");
            return ProtectedReferenceCredential.Read(resolvePath(legacyPath));
        }
        if (string.IsNullOrWhiteSpace(TenantId) || string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret))
            throw new InvalidOperationException("A Business Central hitelesítés hiányos: TenantId, ClientId és ClientSecret szükséges.");
        return new ReferenceCredential(TenantId, ClientId, ClientSecret);
    }
    public override string ToString() => "BusinessCentralCredential [redacted]";
}
