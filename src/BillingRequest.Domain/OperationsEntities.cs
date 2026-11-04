using BillingRequest.Contracts;
namespace BillingRequest.Domain;

public sealed class MasterDataEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long Version { get; set; }
    public MasterDataInput Data { get; set; } = new();
    public string SourceSystem { get; set; } = "Manual";
    public string SourceHash { get; set; } = "";
    public DateTimeOffset? SourceModifiedAt { get; set; }
    public DateTimeOffset? LastSyncedAt { get; set; }
}
public sealed class ExchangeRate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Company { get; set; } = "";
    public string Currency { get; set; } = "";
    public DateOnly Date { get; set; }
    public decimal HufPerUnit { get; set; }
    public string SourceSystem { get; set; } = "Manual";
    public DateTimeOffset? LastSyncedAt { get; set; }
}
public enum ReferenceSyncStatus { Running, Succeeded, PartiallySucceeded, Failed }
public sealed class ReferenceSyncRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SourceSystem { get; set; } = "";
    public ReferenceSyncStatus Status { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int Inserted { get; set; }
    public int Updated { get; set; }
    public int Inactivated { get; set; }
    public int Unchanged { get; set; }
    public int Errors { get; set; }
    public string Message { get; set; } = "";
}
public sealed class ReferenceSyncError
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public string Scope { get; set; } = "";
    public string SourceKey { get; set; } = "";
    public string Message { get; set; } = "";
}
public sealed class InvoiceAttachment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int InvoiceId { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public byte[] Content { get; set; } = [];
    public long Length { get; set; }
    public string Sha256 { get; set; } = "";
    public DateTimeOffset UploadedAt { get; set; }
    public string UploadedBy { get; set; } = "";
    public string SourceSystem { get; set; } = "Manual";
    public string ExternalOperationId { get; set; } = "";
}
public sealed class AttachmentDraft
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SetId { get; set; }
    public string Owner { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public byte[] Content { get; set; } = [];
    public long Length { get; set; }
    public string Sha256 { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
public sealed class RuleAuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int RuleId { get; set; }
    public DateTimeOffset At { get; set; }
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public string Snapshot { get; set; } = "";
}
public sealed class RuleStatusEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int RuleId { get; set; }
    public bool Active { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public long Sequence { get; set; }
    public string Reason { get; set; } = "";
}
public sealed class ExportBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string Actor { get; set; } = "";
    public int InvoiceCount { get; set; }
    public string Sha256 { get; set; } = "";
    public byte[] Content { get; set; } = [];
}
public sealed class DispatchMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int InvoiceId { get; set; }
    public string Recipient { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public DispatchKind Kind { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public DispatchState State { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public string? LeaseOwner { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
    public string? ProviderMessageId { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public long Version { get; set; }
}
public sealed class BackgroundLease
{
    public string Name { get; set; } = "";
    public string? Owner { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
}
public sealed class PlanningForecast
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ForecastInput Data { get; set; } = new("", "", 0, default, "HUF", 0, 0);
    public string SourceSystem { get; set; } = "Manual";
    public string ExternalOperationId { get; set; } = "";
    public DateTimeOffset? SourceModifiedAt { get; set; }
    public DateTimeOffset? LastSyncedAt { get; set; }
}
public enum IntegrationRunStatus { Running, Succeeded, PartiallySucceeded, Failed }
public sealed class IntegrationRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SourceSystem { get; set; } = "";
    public IntegrationRunStatus Status { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int LedgerCompleted { get; set; }
    public int DocumentsAttached { get; set; }
    public int PlanningUpserted { get; set; }
    public int Unchanged { get; set; }
    public int Errors { get; set; }
    public string Message { get; set; } = "";
}
public sealed class IntegrationError
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public string Area { get; set; } = "";
    public string OperationId { get; set; } = "";
    public string Message { get; set; } = "";
}
public sealed class JobAccess
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Subject { get; set; } = "";
    public string Company { get; set; } = "";
    public string JobNumber { get; set; } = "";
    public bool CanEdit { get; set; }
}

public sealed class UserProfile
{
    public string Subject { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Email { get; set; } = "";
    public UserRole Role { get; set; }
    public int LegacyUserType { get; set; }
    public string LegacyStaffRole { get; set; } = "";
    public bool IsRegisteredOverride { get; set; }
    public bool RoleManagedManually { get; set; }
    public DateTimeOffset LastSyncedAt { get; set; }
}

public sealed class GenerationRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateOnly AsOf { get; set; }
    public string Trigger { get; set; } = "";
    public string Actor { get; set; } = "";
    public GenerationRunStatus Status { get; set; }
    public int GeneratedCount { get; set; }
    public string Error { get; set; } = "";
}

public sealed class ApplicationAuditLog
{
    public long Id { get; set; }
    public DateTimeOffset At { get; set; }
    public string Actor { get; set; } = "";
    public string ActorName { get; set; } = "";
    public string Method { get; set; } = "";
    public string Path { get; set; } = "";
    public string Action { get; set; } = "";
    public string TargetType { get; set; } = "";
    public string TargetId { get; set; } = "";
    public int StatusCode { get; set; }
    public long DurationMs { get; set; }
}

public enum LegacyImportStatus { Running, Succeeded, Failed }
public sealed class LegacyImportRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PackageId { get; set; } = "";
    public string PackageHash { get; set; } = "";
    public LegacyImportStatus Status { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int Imported { get; set; }
    public int Unchanged { get; set; }
    public int Errors { get; set; }
    public string Checkpoint { get; set; } = "";
    public string Message { get; set; } = "";
}

public sealed class LegacyImportMapping
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public string PackageId { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string LegacyId { get; set; } = "";
    public Guid TargetId { get; set; }
    public int? TargetLegacyId { get; set; }
    public string SourceHash { get; set; } = "";
    public DateTimeOffset ImportedAt { get; set; }
}

public sealed class LegacyImportError
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public string EntityType { get; set; } = "";
    public string LegacyId { get; set; } = "";
    public string Message { get; set; } = "";
}
