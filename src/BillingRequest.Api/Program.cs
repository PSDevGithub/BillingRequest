using BillingRequest.Api;
using BillingRequest.Api.Browser;
using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.EnvironmentVariables;

var builder = WebApplication.CreateBuilder(args);
// Application settings come from appsettings files (and explicit test/CLI overrides), not process variables.
foreach (var source in builder.Configuration.Sources.OfType<EnvironmentVariablesConfigurationSource>().ToArray())
    builder.Configuration.Sources.Remove(source);
var settingsProfile = builder.Configuration["BillingRequest:SettingsProfile"];
if (!string.IsNullOrWhiteSpace(settingsProfile))
{
    if (!builder.Environment.IsDevelopment() || settingsProfile is not ("LegacyAuth" or "Sqlite"))
        throw new InvalidOperationException("Ismeretlen vagy nem engedélyezett helyi appsettings profil.");
    builder.Configuration.AddJsonFile($"appsettings.Development.{settingsProfile}.json", optional: false, reloadOnChange: false);
}
if (!builder.Environment.IsDevelopment())
    builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.local.json", optional: false, reloadOnChange: false);
if (!builder.Environment.IsDevelopment() && builder.Configuration["Authentication:Mode"] != "Bearer")
    throw new InvalidOperationException("Development környezeten kívül Bearer hitelesítés szükséges.");
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.AddBillingAuthentication();
var browserOidc = builder.AddBrowserHosting();
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSingleton(TimeProvider.System);
builder.AddBillingDatabase();
builder.Services.AddScoped<IBillingStore, EfBillingStore>();
builder.Services.AddScoped<IOperationsStore, EfOperationsStore>();
builder.Services.AddScoped<OperationsService>();
builder.Services.AddScoped<BillingService>();
builder.Services.AddScoped<DeveloperAdministrationService>();
builder.Services.AddScoped<GenerationExecutionService>();
builder.Services.AddOptions<ReferenceDataSourceOptions>().Bind(builder.Configuration.GetSection("ReferenceDataSync"))
    .Validate(x => x.IntervalMinutes is >= 5 and <= 1440, "Reference data sync interval must be 5–1440 minutes.").ValidateOnStart();
builder.Services.AddScoped<JsonReferenceDataSource>();
builder.Services.AddHttpClient<BusinessCentralReferenceDataSource>();
builder.Services.AddHttpClient<BusinessCentralDocumentSource>(client => client.Timeout = TimeSpan.FromMinutes(2));
builder.Services.AddScoped<IInvoiceDocumentSource>(services => services.GetRequiredService<BusinessCentralDocumentSource>());
builder.Services.AddScoped<IReferenceDataSource>(services =>
    string.Equals(services.GetRequiredService<Microsoft.Extensions.Options.IOptions<ReferenceDataSourceOptions>>().Value.Provider, "BusinessCentralSynapse", StringComparison.OrdinalIgnoreCase)
        ? services.GetRequiredService<BusinessCentralReferenceDataSource>()
        : services.GetRequiredService<JsonReferenceDataSource>());
builder.Services.AddScoped<ISeniorPlanningSource, SqlSeniorPlanningSource>();
builder.Services.AddScoped<ReferenceDataSyncService>();
builder.Services.AddHostedService<ReferenceDataSyncWorker>();
builder.Services.AddOptions<ExternalOperationsOptions>().Bind(builder.Configuration.GetSection("ExternalOperations"))
    .Validate(x => x.TimeoutSeconds is >= 1 and <= 300, "External operations timeout must be 1–300 seconds.").ValidateOnStart();
builder.Services.AddScoped<JsonExternalOperationsSource>();
builder.Services.AddHttpClient<BusinessCentralExternalOperationsSource>();
builder.Services.AddScoped<IExternalOperationsSource>(services =>
    string.Equals(services.GetRequiredService<Microsoft.Extensions.Options.IOptions<ExternalOperationsOptions>>().Value.Provider, "BusinessCentralSynapse", StringComparison.OrdinalIgnoreCase)
        ? services.GetRequiredService<BusinessCentralExternalOperationsSource>()
        : services.GetRequiredService<JsonExternalOperationsSource>());
builder.Services.AddScoped<ExternalOperationsSyncService>(sp => new(
    sp.GetRequiredService<IOperationsStore>(), sp.GetRequiredService<IBillingStore>(), sp.GetRequiredService<IExternalOperationsSource>(),
    sp.GetRequiredService<ICurrentUser>(), sp.GetRequiredService<TimeProvider>(),
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ExternalOperationsOptions>>().Value.TimeoutSeconds));
builder.Services.AddOptions<GenerationOptions>().Bind(builder.Configuration.GetSection("Generation"))
    .Validate(x => x.IntervalMinutes is >= 1 and <= 1440, "Generation interval must be 1–1440 minutes.")
    .Validate(x => TimeZoneInfo.TryFindSystemTimeZoneById(x.TimeZone, out _), "Unknown generation time zone.").ValidateOnStart();
builder.Services.AddScoped<ScheduledGenerationJob>();
builder.Services.AddHostedService<GenerationWorker>();
builder.Services.AddOptions<EmailDeliveryOptions>().Bind(builder.Configuration.GetSection("EmailDelivery"))
    .Validate(x => !string.IsNullOrWhiteSpace(x.ProfileName) && x.ProfileName.Length <= 100, "Invalid Database Mail profile.")
    .Validate(x => x.AllowedTestRecipient.Equals("richard.havasi@ps-bpo.com", StringComparison.OrdinalIgnoreCase), "Only the authorized BR-10 test recipient is allowed.")
    .Validate(x => x.PollSeconds is >= 1 and <= 3600 && x.TimeoutSeconds is >= 1 and <= 300 && x.BatchSize is >= 1 and <= 100 && x.LeaseSeconds is >= 30 and <= 3600 && x.MaxAttempts is >= 1 and <= 20 && x.BaseRetrySeconds is >= 1 and <= 86400, "Invalid e-mail delivery limits.")
    .ValidateOnStart();
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<EmailDeliveryOptions>>().Value);
builder.Services.AddScoped<IEmailSender>(sp => new StoredProcedureEmailSender(
    sp.GetRequiredService<EmailDeliveryOptions>(),
    sp.GetRequiredService<BillingDbContext>().Database.GetConnectionString() ?? ""));
builder.Services.AddScoped<DispatchDeliveryService>();
builder.Services.AddHostedService<EmailDeliveryWorker>();
var app = builder.Build();
app.UseExceptionHandler();
app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    if (!BrowserHosting.AllowedOrigin(context, app.Configuration, app.Environment.IsDevelopment())) { context.Response.StatusCode = 403; return; }
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<ApplicationAuditMiddleware>();
app.MapBrowserBackend(browserOidc);
app.MapBrowserLogin(browserOidc);
app.MapGet("/health", () => Results.Ok(new { status = "healthy", authentication = builder.Configuration["Authentication:Mode"] ?? "Local", database = builder.Configuration["Database:Provider"] ?? "Sqlite" }));
var api = app.MapGroup("/api").RequireAuthorization();
api.MapOperations();
api.MapGet("/session", (ICurrentUser user) => new SessionDto(user.DisplayName, user.Role, builder.Configuration["Authentication:Mode"] is null or "Local"));
api.MapGet("/lookups", () => new LookupDto(InvoicePolicy.Companies, InvoicePolicy.Currencies));
api.MapGet("/reports", (DateOnly from, DateOnly? to, BillingService service, CancellationToken ct) => service.Report(from, to ?? DateOnly.MaxValue, ct));
api.MapGet("/invoices", (string? search, RequestStatus? status, string? number, string? documentNumber, string? name, string? customer, string? period, string? deadline, string? statusText, string? invoiceType, bool? responsibleFilter, string? responsible, bool? responsibleOther, int? page, int? pageSize, int? sortColumn, bool? descending, BillingService service, CancellationToken ct) => service.List(new InvoiceListQuery
{
    Search = search, Status = status, Number = number, DocumentNumber = documentNumber, Name = name, Customer = customer,
    Period = period, Deadline = deadline, StatusText = statusText, InvoiceType = invoiceType, Page = page ?? 1, PageSize = pageSize ?? 20,
    SortColumn = sortColumn ?? 0, Descending = descending ?? true, ResponsibleFilter = responsibleFilter ?? false, Responsible = responsible, ResponsibleOther = responsibleOther ?? false
}, ct));
api.MapGet("/invoice-responsibles", (string? search, RequestStatus? status, string? number, string? documentNumber, string? name, string? customer, string? period, string? deadline, string? statusText, string? invoiceType, BillingService service, CancellationToken ct) => service.ResponsibleOptions(new InvoiceListQuery
{
    Search = search, Status = status, Number = number, DocumentNumber = documentNumber, Name = name, Customer = customer,
    Period = period, Deadline = deadline, StatusText = statusText, InvoiceType = invoiceType
}, ct));
api.MapGet("/invoices/{id:int}", (int id, BillingService service, CancellationToken ct) => service.Get(id, ct));
api.MapGet("/invoices/by-number/{number:int}", (int number, BillingService service, CancellationToken ct) => service.GetByNumber(number, ct));
api.MapGet("/rule-templates/{id:int}", (int id, BillingService service, CancellationToken ct) => service.GetRuleTemplate(id, ct));
api.MapGet("/rule-templates/by-number/{number:int}", (int number, BillingService service, CancellationToken ct) => service.GetRuleTemplateByNumber(number, ct));
api.MapPost("/invoices/preview", (InvoiceInput input, BillingService service) => service.Preview(input));
api.MapPost("/invoices/action-readiness", (InvoiceInput input, BillingService service, CancellationToken ct) => service.ActionReadiness(input, ct));
api.MapPost("/invoices/similar", (InvoiceInput input, int? except, BillingService service, CancellationToken ct) => service.Similar(input, except, ct));
api.MapPost("/invoices", async (InvoiceInput input, BillingService service, CancellationToken ct) => { var result = await service.Create(input, ct); return Results.Created($"/api/invoices/{result.Id}", result); });
api.MapPost("/invoices/with-attachments", async (CreateInvoiceRequest input, BillingService service, CancellationToken ct) => { var result = await service.Create(input, ct); return Results.Created($"/api/invoices/{result.Id}", result); });
api.MapPut("/invoices/{id:int}", (int id, SaveInvoice input, BillingService service, CancellationToken ct) => service.Update(id, input, ct));
api.MapPost("/invoices/{id:int}/status", (int id, TransitionRequest input, BillingService service, CancellationToken ct) => service.Transition(id, input, ct));
api.MapPost("/invoices/{id:int}/archive", async (int id, VersionRequest input, BillingService service, CancellationToken ct) => { await service.Archive(id, input.Version, ct); return Results.NoContent(); });
api.MapPost("/invoices/{id:int}/copy", (int id, CopyInvoiceRequest request, BillingService service, CancellationToken ct) => service.Copy(id, request, ct));
api.MapPost("/invoices/{id:int}/storno", (int id, CreateStornoRequest request, BillingService service, CancellationToken ct) => service.CreateStorno(id, request, ct));
api.MapPut("/invoices/{id:int}/storno", (int id, UpdateStornoRequest request, BillingService service, CancellationToken ct) => service.UpdateStorno(id, request, ct));
api.MapGet("/rules", (BillingService service, CancellationToken ct) => service.Rules(ct));
api.MapGet("/rules/{id:int}", (int id, BillingService service, CancellationToken ct) => service.GetRule(id, ct));
api.MapGet("/rules/by-number/{number:int}", (int number, BillingService service, CancellationToken ct) => service.GetRuleByNumber(number, ct));
api.MapPost("/rules", (SaveRule input, BillingService service, CancellationToken ct) => service.SaveRule(null, input, ct));
api.MapPut("/rules/{id:int}", (int id, SaveRule input, BillingService service, CancellationToken ct) => service.SaveRule(id, input, ct));
api.MapPost("/rules/{id:int}/copy", (int id, CopyRuleRequest input, BillingService service, CancellationToken ct) => service.CopyRule(id, input, ct));
api.MapPost("/rules/preview", (RuleInput input, DateOnly? from) => RecurrencePolicy.Preview(input, from));
api.MapPost("/rules/generate", (GenerateRequest input, GenerationExecutionService service, CancellationToken ct) => service.RunManual(input.AsOf, ct));
api.MapGet("/developer/users", (DeveloperAdministrationService service, CancellationToken ct) => service.Users(ct));
api.MapPost("/developer/users", (SaveUserProfile input, DeveloperAdministrationService service, CancellationToken ct) => service.SaveUser(null, input, ct));
api.MapPut("/developer/users/{subject}", (string subject, SaveUserProfile input, DeveloperAdministrationService service, CancellationToken ct) => service.SaveUser(subject, input, ct));
api.MapDelete("/developer/users/{subject}", async (string subject, DeveloperAdministrationService service, CancellationToken ct) => { await service.DeleteUser(subject, ct); return Results.NoContent(); });
api.MapGet("/developer/generation-runs", (int? count, DeveloperAdministrationService service, CancellationToken ct) => service.GenerationRuns(count ?? 100, ct));
api.MapGet("/developer/audit-log", (string? actor, string? action, string? targetType, string? targetId, DateOnly? from, DateOnly? to, int? page, int? pageSize, DeveloperAdministrationService service, CancellationToken ct)
    => service.Audit(new(actor, action, targetType, targetId, from, to, page ?? 1, pageSize ?? 100), ct));
await app.InitializeBillingDatabase();
app.Run();
public partial class Program { }
