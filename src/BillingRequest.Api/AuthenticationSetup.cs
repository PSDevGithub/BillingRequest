using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using BillingRequest.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
namespace BillingRequest.Api;

public static class AuthenticationSetup
{
    public static void AddBillingAuthentication(this WebApplicationBuilder builder)
    {
        var mode = builder.Configuration["Authentication:Mode"] ?? "Local";
        if (mode == "Local")
        {
            if (!builder.Environment.IsDevelopment()) throw new InvalidOperationException("Helyi identitás csak Development környezetben engedélyezett.");
            builder.Services.AddAuthentication("Local").AddScheme<AuthenticationSchemeOptions, LocalAuthenticationHandler>("Local", _ => { });
        }
        else if (mode == "Bearer")
        {
            var authority = builder.Configuration["Authentication:Authority"];
            var audience = builder.Configuration["Authentication:Audience"];
            if (!Uri.TryCreate(authority, UriKind.Absolute, out var uri) || uri.Scheme != "https" || string.IsNullOrWhiteSpace(audience)) throw new InvalidOperationException("HTTPS OIDC authority és audience megadása szükséges.");
            builder.Services.AddOptions<EnterpriseIdentityOptions>().Bind(builder.Configuration.GetSection("Authentication:Identity"))
                .Validate(x => !string.IsNullOrWhiteSpace(x.SubjectClaim) && !string.IsNullOrWhiteSpace(x.GroupClaim), "Az identitás claim-nevei kötelezők.")
                .Validate(x => !x.RequireActiveClaim || !string.IsNullOrWhiteSpace(x.ActiveClaim), "Az aktív claim neve kötelező.")
                .Validate(x => x.UseLegacyUserProfiles || x.GroupRoles.Count > 0 || !string.IsNullOrWhiteSpace(x.DirectRoleClaim), "Legacy felhasználótörzs, csoportmapping vagy közvetlen szerepkör-claim szükséges.")
                .ValidateOnStart();
            builder.Services.AddScoped<LegacyUserIdentityResolver>();
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
            {
                options.Authority = authority; options.Audience = audience; options.RequireHttpsMetadata = true; options.MapInboundClaims = false;
                options.IncludeErrorDetails = builder.Environment.IsDevelopment();
                options.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true, RequireSignedTokens = true, RequireExpirationTime = true, ClockSkew = TimeSpan.FromSeconds(30), NameClaimType = BillingClaims.DisplayName, RoleClaimType = BillingClaims.Role };
                if (builder.Configuration.GetValue<bool>("Authentication:Compatibility:AllowExpiredSigningCertificate"))
                    options.TokenValidationParameters.IssuerSigningKeyValidatorUsingConfiguration = ValidateLegacySigningKey;
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var mapping = context.HttpContext.RequestServices.GetRequiredService<IOptions<EnterpriseIdentityOptions>>().Value;
                        if (context.Principal == null) context.Fail("Hiányzó hitelesített identitás.");
                        else if (mapping.UseLegacyUserProfiles)
                        {
                            var result = await context.HttpContext.RequestServices.GetRequiredService<LegacyUserIdentityResolver>().Map(context.Principal, mapping, context.HttpContext.RequestAborted);
                            if (!result.Success)
                            {
                                context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("BillingRequest.Authentication")
                                    .LogWarning("A legacy felhasználói profil feloldása sikertelen: {Reason}", result.Error);
                                context.HttpContext.Items["BillingRequest.AuthenticationError"] = result.Error;
                                context.Fail(result.Error);
                            }
                        }
                        else if (!EnterpriseIdentityMapper.TryMap(context.Principal, mapping, out var error)) context.Fail(error);
                    },
                    OnAuthenticationFailed = context =>
                    {
                        context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("BillingRequest.Authentication")
                            .LogWarning(context.Exception, "A Bearer token validációja sikertelen: {Reason}", context.Exception.Message);
                        context.HttpContext.Items["BillingRequest.AuthenticationError"] = context.Exception.Message;
                        return Task.CompletedTask;
                    },
                    OnChallenge = context =>
                    {
                        if (builder.Environment.IsDevelopment() && context.HttpContext.Items["BillingRequest.AuthenticationError"] is string reason)
                        {
                            var safe = reason.Replace('\r', ' ').Replace('\n', ' ');
                            context.Response.Headers["X-BillingRequest-Auth-Error"] = safe.Length <= 500 ? safe : safe[..500];
                        }
                        return Task.CompletedTask;
                    }
                };
            });
        }
        else throw new InvalidOperationException("Ismeretlen hitelesítési mód.");
    }

    private static bool ValidateLegacySigningKey(SecurityKey key, SecurityToken token, TokenValidationParameters _, BaseConfiguration configuration)
    {
        if (key is not X509SecurityKey certificateKey || certificateKey.PublicKey.KeySize < 2048 || string.IsNullOrWhiteSpace(key.KeyId)) return false;
        var algorithm = token switch
        {
            JsonWebToken json => json.Alg,
            JwtSecurityToken jwt => jwt.Header.Alg,
            _ => null
        };
        if (!string.Equals(algorithm, SecurityAlgorithms.RsaSha256, StringComparison.Ordinal)) return false;
        return configuration.SigningKeys.Any(candidate => string.Equals(candidate.KeyId, key.KeyId, StringComparison.Ordinal));
    }
}
