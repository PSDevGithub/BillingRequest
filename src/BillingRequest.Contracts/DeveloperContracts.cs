using System.ComponentModel.DataAnnotations;

namespace BillingRequest.Contracts;

public sealed record UserProfileDto(
    string Subject,
    string DisplayName,
    string UserName,
    string Email,
    UserRole Role,
    int LegacyUserType,
    string LegacyStaffRole,
    bool IsRegisteredOverride,
    bool RoleManagedManually,
    DateTimeOffset LastSyncedAt);

public sealed class SaveUserProfile
{
    [Required, StringLength(100)] public string Subject { get; set; } = "";
    [Required, StringLength(250)] public string DisplayName { get; set; } = "";
    [StringLength(150)] public string UserName { get; set; } = "";
    [EmailAddress, StringLength(250)] public string Email { get; set; } = "";
    public UserRole Role { get; set; }
}

public enum GenerationRunStatus { Running, Succeeded, Failed, Skipped, CompletedWithErrors }
public sealed record GenerationRunDto(
    Guid Id,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    DateOnly AsOf,
    string Trigger,
    string Actor,
    GenerationRunStatus Status,
    int GeneratedCount,
    string Error);

public sealed record AuditLogDto(
    long Id,
    DateTimeOffset At,
    string Actor,
    string ActorName,
    string Method,
    string Path,
    string Action,
    string TargetType,
    string TargetId,
    int StatusCode,
    long DurationMs);

public sealed record AuditLogQuery(string? Actor = null, string? Action = null, string? TargetType = null, string? TargetId = null, DateOnly? From = null, DateOnly? To = null, int Page = 1, int PageSize = 100);
