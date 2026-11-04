using BillingRequest.Domain;
using Microsoft.EntityFrameworkCore;
namespace BillingRequest.Infrastructure;

public class BillingDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceCorrection> InvoiceCorrections => Set<InvoiceCorrection>();
    public DbSet<BillingRule> Rules => Set<BillingRule>();
    public DbSet<MasterDataEntry> MasterData => Set<MasterDataEntry>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<InvoiceAttachment> Attachments => Set<InvoiceAttachment>();
    public DbSet<AttachmentDraft> AttachmentDrafts => Set<AttachmentDraft>();
    public DbSet<RuleAuditEntry> RuleHistory => Set<RuleAuditEntry>();
    public DbSet<RuleStatusEntry> RuleStatuses => Set<RuleStatusEntry>();
    public DbSet<RuleJob> RuleJobs => Set<RuleJob>();
    public DbSet<RuleJobHistory> RuleJobHistory => Set<RuleJobHistory>();
    public DbSet<ExportBatch> ExportBatches => Set<ExportBatch>();
    public DbSet<DispatchMessage> DispatchMessages => Set<DispatchMessage>();
    public DbSet<BackgroundLease> BackgroundLeases => Set<BackgroundLease>();
    public DbSet<PlanningForecast> Forecasts => Set<PlanningForecast>();
    public DbSet<JobAccess> JobAccess => Set<JobAccess>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<GenerationRun> GenerationRuns => Set<GenerationRun>();
    public DbSet<ApplicationAuditLog> ApplicationAuditLogs => Set<ApplicationAuditLog>();
    public DbSet<ReferenceSyncRun> ReferenceSyncRuns => Set<ReferenceSyncRun>();
    public DbSet<ReferenceSyncError> ReferenceSyncErrors => Set<ReferenceSyncError>();
    public DbSet<IntegrationRun> IntegrationRuns => Set<IntegrationRun>();
    public DbSet<IntegrationError> IntegrationErrors => Set<IntegrationError>();
    public DbSet<LegacyImportRun> LegacyImportRuns => Set<LegacyImportRun>();
    public DbSet<LegacyImportMapping> LegacyImportMappings => Set<LegacyImportMapping>();
    public DbSet<LegacyImportError> LegacyImportErrors => Set<LegacyImportError>();
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.Properties<decimal>().HavePrecision(28, 8);
    protected override void OnModelCreating(ModelBuilder model)
    {
        var invoice = model.Entity<Invoice>();
        invoice.HasKey(x => x.Id);
        invoice.Property(x => x.Id).ValueGeneratedOnAdd();
        invoice.Property(x => x.Version).IsConcurrencyToken();
        invoice.Property(x => x.Name).HasMaxLength(250).UseCollation(Database.IsSqlServer() ? "Latin1_General_100_CI_AS" : "NOCASE");
        invoice.Property(x => x.CustomerCode).HasMaxLength(150).UseCollation(Database.IsSqlServer() ? "Latin1_General_100_CI_AS" : "NOCASE");
        invoice.Property(x => x.Company).HasMaxLength(150);
        invoice.Property(x => x.GenerationKey).HasMaxLength(128);
        invoice.Property(x => x.Currency).HasMaxLength(11);
        invoice.Property(x => x.OriginalInvoiceNumber).HasMaxLength(100);
        invoice.Property(x => x.ReasonOfModification).HasMaxLength(1000);
        invoice.HasIndex(x => new { x.Company, x.CustomerCode, x.Name }).HasFilter(Database.IsSqlServer() ? "[Archived] = 0" : "\"Archived\" = 0");
        invoice.HasIndex(x => x.GenerationKey).IsUnique();
        invoice.HasIndex(x => new { x.Archived, x.InvoiceDate });
        invoice.Property(x => x.Totals).HasConversion(
            x => System.Text.Json.JsonSerializer.Serialize(x, (System.Text.Json.JsonSerializerOptions?)null),
            x => System.Text.Json.JsonSerializer.Deserialize<BillingRequest.Contracts.InvoiceCalculation>(x, (System.Text.Json.JsonSerializerOptions?)null)!);
        invoice.OwnsOne(x => x.Data, data =>
        {
            data.ToTable("InvoiceDetails");
            data.OwnsMany(x => x.FixedAdminCosts, costs => { costs.ToTable("FixedAdminCosts"); costs.Property<int>("Id").ValueGeneratedOnAdd(); costs.HasKey("Id"); });
            data.OwnsMany(x => x.Lines, lines =>
            {
                lines.ToTable("InvoiceLines");
                lines.Property<int>("Id").ValueGeneratedOnAdd();
                lines.HasKey("Id");
            });
        });
        invoice.HasMany(x => x.History).WithOne().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        var correction = model.Entity<InvoiceCorrection>();
        correction.HasKey(x => x.Id);
        correction.Property(x => x.Id).ValueGeneratedNever();
        correction.HasIndex(x => x.OriginalInvoiceId).IsUnique();
        correction.HasIndex(x => x.StornoInvoiceId).IsUnique();
        correction.HasIndex(x => x.NewInvoiceId).IsUnique();
        correction.HasOne(x => x.OriginalInvoice).WithMany().HasForeignKey(x => x.OriginalInvoiceId).OnDelete(DeleteBehavior.Restrict);
        correction.HasOne(x => x.StornoInvoice).WithMany().HasForeignKey(x => x.StornoInvoiceId).OnDelete(DeleteBehavior.Restrict);
        correction.HasOne(x => x.NewInvoice).WithMany().HasForeignKey(x => x.NewInvoiceId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<AuditEntry>().HasKey(x => x.Id);
        model.Entity<AuditEntry>().Property(x => x.Id).ValueGeneratedNever();
        model.Entity<AuditEntry>().HasIndex(x => x.InvoiceId);
        var rule = model.Entity<BillingRule>();
        rule.HasKey(x => x.Id);
        rule.Property(x => x.Id).ValueGeneratedOnAdd();
        rule.Property(x => x.Version).IsConcurrencyToken();
        rule.Property(x => x.Name).HasMaxLength(250).UseCollation(Database.IsSqlServer() ? "Latin1_General_100_CI_AS" : "NOCASE");
        rule.Property(x => x.Company).HasMaxLength(150);
        rule.Property(x => x.CreatedBy).HasMaxLength(200);
        rule.HasIndex(x => new { x.Company, x.Name }).HasFilter(Database.IsSqlServer() ? "[Archived] = 0" : "\"Archived\" = 0");
        rule.OwnsOne(x => x.Data, data =>
        {
            data.Ignore(x => x.Jobs);
            data.OwnsOne(x => x.Invoice, blueprint =>
            {
                blueprint.ToTable("RuleInvoiceDetails");
                blueprint.OwnsMany(x => x.FixedAdminCosts, costs => { costs.ToTable("RuleFixedAdminCosts"); costs.Property<int>("Id").ValueGeneratedOnAdd(); costs.HasKey("Id"); });
                blueprint.OwnsMany(x => x.Lines, lines => { lines.ToTable("RuleInvoiceLines"); lines.Property<int>("Id").ValueGeneratedOnAdd(); lines.HasKey("Id"); });
            });
        });
        var ruleJob = model.Entity<RuleJob>();
        ruleJob.HasKey(x => x.Id);
        ruleJob.Property(x => x.JobNumber).HasMaxLength(20);
        ruleJob.Property(x => x.CreatedBy).HasMaxLength(200);
        ruleJob.Property(x => x.ModifiedBy).HasMaxLength(200);
        ruleJob.HasIndex(x => new { x.RuleId, x.JobNumber }).IsUnique();
        ruleJob.HasOne<BillingRule>().WithMany(x => x.Jobs).HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
        rule.Navigation(x => x.Jobs).AutoInclude();
        var ruleJobHistory = model.Entity<RuleJobHistory>();
        ruleJobHistory.HasKey(x => x.Id);
        ruleJobHistory.Property(x => x.JobNumber).HasMaxLength(20);
        ruleJobHistory.Property(x => x.Actor).HasMaxLength(200);
        ruleJobHistory.HasIndex(x => new { x.RuleId, x.At });
        ruleJobHistory.HasOne<RuleJob>().WithMany(x => x.History).HasForeignKey(x => x.RuleJobId).OnDelete(DeleteBehavior.Restrict);
        rule.HasOne<Invoice>().WithMany().HasForeignKey(x => x.TemplateInvoiceId).OnDelete(DeleteBehavior.Restrict);
        invoice.HasOne<BillingRule>().WithMany().HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
        ConfigureOperations(model);
    }
    private void ConfigureOperations(ModelBuilder model)
    {
        model.Entity<MasterDataEntry>().OwnsOne(x => x.Data, data => { data.Property(x => x.Code).HasMaxLength(100); data.Property(x => x.Company).HasMaxLength(150); data.HasIndex(x => new { x.Kind, x.Company, x.Code }).IsUnique(); });
        model.Entity<MasterDataEntry>().Property(x => x.Version).IsConcurrencyToken();
        model.Entity<MasterDataEntry>().Property(x => x.SourceSystem).HasMaxLength(100);
        var rate = model.Entity<ExchangeRate>();
        rate.Property(x => x.Company).HasMaxLength(150); rate.Property(x => x.Currency).HasMaxLength(11);
        rate.Property(x => x.SourceSystem).HasMaxLength(100);
        rate.HasIndex(x => new { x.Company, x.Currency, x.Date }).IsUnique();
        model.Entity<InvoiceAttachment>().HasOne<Invoice>().WithMany(x => x.Attachments).HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<InvoiceAttachment>().Property(x => x.FileName).HasMaxLength(250);
        model.Entity<InvoiceAttachment>().Property(x => x.SourceSystem).HasMaxLength(100);
        model.Entity<InvoiceAttachment>().Property(x => x.ExternalOperationId).HasMaxLength(200);
        model.Entity<InvoiceAttachment>().HasIndex(x => new { x.SourceSystem, x.ExternalOperationId }).IsUnique().HasFilter(Database.IsSqlServer() ? "[ExternalOperationId] <> ''" : "\"ExternalOperationId\" <> ''");
        var draft = model.Entity<AttachmentDraft>();
        draft.Property(x => x.Owner).HasMaxLength(200);
        draft.Property(x => x.FileName).HasMaxLength(250);
        draft.HasIndex(x => new { x.Owner, x.SetId });
        draft.HasIndex(x => x.ExpiresAt);
        model.Entity<RuleAuditEntry>().HasOne<BillingRule>().WithMany(x => x.AuditHistory).HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RuleStatusEntry>().HasOne<BillingRule>().WithMany(x => x.StatusHistory).HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RuleStatusEntry>().HasIndex(x => new { x.RuleId, x.Sequence }).IsUnique();
        model.Entity<Invoice>().HasOne<ExportBatch>().WithMany().HasForeignKey(x => x.ExportBatchId).OnDelete(DeleteBehavior.Restrict);
        var dispatch = model.Entity<DispatchMessage>();
        dispatch.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        dispatch.Property(x => x.IdempotencyKey).HasMaxLength(200);
        dispatch.Property(x => x.LeaseOwner).HasMaxLength(100);
        dispatch.Property(x => x.ProviderMessageId).HasMaxLength(250);
        dispatch.HasIndex(x => x.IdempotencyKey).IsUnique();
        dispatch.HasIndex(x => new { x.State, x.NextAttemptAt, x.LeaseUntil });
        dispatch.Property(x => x.Version).IsConcurrencyToken();
        var backgroundLease = model.Entity<BackgroundLease>();
        backgroundLease.HasKey(x => x.Name);
        backgroundLease.Property(x => x.Name).HasMaxLength(100);
        backgroundLease.Property(x => x.Owner).HasMaxLength(100);
        backgroundLease.HasData(new BackgroundLease { Name = "generation" });
        var forecast = model.Entity<PlanningForecast>();
        forecast.OwnsOne(x => x.Data, data => { data.Property(x => x.Company).HasMaxLength(150); data.Property(x => x.JobNumber).HasMaxLength(20); data.Property(x => x.Currency).HasMaxLength(11); data.HasIndex(x => new { x.Company, x.JobNumber, x.ResourceCode, x.Month, x.Currency }).IsUnique(); });
        forecast.Property(x => x.SourceSystem).HasMaxLength(100); forecast.Property(x => x.ExternalOperationId).HasMaxLength(200);
        forecast.HasIndex(x => new { x.SourceSystem, x.ExternalOperationId }).IsUnique().HasFilter(Database.IsSqlServer() ? "[ExternalOperationId] <> ''" : "\"ExternalOperationId\" <> ''");
        var access = model.Entity<JobAccess>();
        access.Property(x => x.Subject).HasMaxLength(200); access.Property(x => x.Company).HasMaxLength(150); access.Property(x => x.JobNumber).HasMaxLength(20);
        access.HasIndex(x => new { x.Subject, x.Company, x.JobNumber }).IsUnique();
        var profile = model.Entity<UserProfile>();
        profile.HasKey(x => x.Subject);
        profile.Property(x => x.Subject).HasMaxLength(100);
        profile.Property(x => x.DisplayName).HasMaxLength(250);
        profile.Property(x => x.UserName).HasMaxLength(150);
        profile.Property(x => x.Email).HasMaxLength(250);
        profile.Property(x => x.LegacyStaffRole).HasMaxLength(50);
        profile.HasIndex(x => x.UserName);
        var generationRun = model.Entity<GenerationRun>();
        generationRun.Property(x => x.Trigger).HasMaxLength(30);
        generationRun.Property(x => x.Actor).HasMaxLength(200);
        generationRun.Property(x => x.Error).HasMaxLength(2000);
        generationRun.HasIndex(x => x.StartedAt);
        var applicationAudit = model.Entity<ApplicationAuditLog>();
        applicationAudit.Property(x => x.Id).ValueGeneratedOnAdd();
        applicationAudit.Property(x => x.Actor).HasMaxLength(200);
        applicationAudit.Property(x => x.ActorName).HasMaxLength(250);
        applicationAudit.Property(x => x.Method).HasMaxLength(10);
        applicationAudit.Property(x => x.Path).HasMaxLength(500);
        applicationAudit.Property(x => x.Action).HasMaxLength(100);
        applicationAudit.Property(x => x.TargetType).HasMaxLength(50);
        applicationAudit.Property(x => x.TargetId).HasMaxLength(100);
        applicationAudit.HasIndex(x => x.At);
        applicationAudit.HasIndex(x => new { x.TargetType, x.TargetId, x.At });
        var syncRun = model.Entity<ReferenceSyncRun>(); syncRun.Property(x => x.SourceSystem).HasMaxLength(100); syncRun.Property(x => x.Message).HasMaxLength(1000); syncRun.HasIndex(x => x.StartedAt);
        var syncError = model.Entity<ReferenceSyncError>(); syncError.Property(x => x.Scope).HasMaxLength(200); syncError.Property(x => x.SourceKey).HasMaxLength(250); syncError.Property(x => x.Message).HasMaxLength(1000); syncError.HasOne<ReferenceSyncRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade); syncError.HasIndex(x => x.RunId);
        var integrationRun = model.Entity<IntegrationRun>(); integrationRun.Property(x => x.SourceSystem).HasMaxLength(100); integrationRun.Property(x => x.Message).HasMaxLength(1000); integrationRun.HasIndex(x => x.StartedAt);
        var integrationError = model.Entity<IntegrationError>(); integrationError.Property(x => x.Area).HasMaxLength(100); integrationError.Property(x => x.OperationId).HasMaxLength(200); integrationError.Property(x => x.Message).HasMaxLength(1000); integrationError.HasOne<IntegrationRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade); integrationError.HasIndex(x => x.RunId);
        var importRun = model.Entity<LegacyImportRun>(); importRun.Property(x => x.PackageId).HasMaxLength(200); importRun.Property(x => x.PackageHash).HasMaxLength(64); importRun.Property(x => x.Checkpoint).HasMaxLength(100); importRun.Property(x => x.Message).HasMaxLength(2000); importRun.HasIndex(x => x.StartedAt);
        var importMap = model.Entity<LegacyImportMapping>(); importMap.Property(x => x.PackageId).HasMaxLength(200); importMap.Property(x => x.EntityType).HasMaxLength(100); importMap.Property(x => x.LegacyId).HasMaxLength(250); importMap.Property(x => x.SourceHash).HasMaxLength(64); importMap.HasOne<LegacyImportRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Restrict); importMap.HasIndex(x => new { x.PackageId, x.EntityType, x.LegacyId }).IsUnique(); importMap.HasIndex(x => x.TargetId);
        var importError = model.Entity<LegacyImportError>(); importError.Property(x => x.EntityType).HasMaxLength(100); importError.Property(x => x.LegacyId).HasMaxLength(250); importError.Property(x => x.Message).HasMaxLength(2000); importError.HasOne<LegacyImportRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade); importError.HasIndex(x => x.RunId);
        foreach (var type in new[] { typeof(MasterDataEntry), typeof(ExchangeRate), typeof(InvoiceAttachment), typeof(AttachmentDraft), typeof(RuleAuditEntry), typeof(RuleStatusEntry), typeof(RuleJob), typeof(RuleJobHistory), typeof(ExportBatch), typeof(DispatchMessage), typeof(PlanningForecast), typeof(JobAccess), typeof(ReferenceSyncRun), typeof(ReferenceSyncError), typeof(IntegrationRun), typeof(IntegrationError), typeof(LegacyImportRun), typeof(LegacyImportMapping), typeof(LegacyImportError), typeof(GenerationRun) })
            model.Entity(type).Property("Id").ValueGeneratedNever();
    }
}
