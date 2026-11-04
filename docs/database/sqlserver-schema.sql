-- Generated offline. No connection was opened.
-- New empty database only; NOT an upgrade script for the legacy database.
-- Tables, keys and indexes only. Application code owns all business rules.

CREATE TABLE [ApplicationAuditLogs] (
    [Id] bigint NOT NULL IDENTITY,
    [At] datetimeoffset NOT NULL,
    [Actor] nvarchar(200) NOT NULL,
    [ActorName] nvarchar(250) NOT NULL,
    [Method] nvarchar(10) NOT NULL,
    [Path] nvarchar(500) NOT NULL,
    [Action] nvarchar(100) NOT NULL,
    [TargetType] nvarchar(50) NOT NULL,
    [TargetId] nvarchar(100) NOT NULL,
    [StatusCode] int NOT NULL,
    [DurationMs] bigint NOT NULL,
    CONSTRAINT [PK_ApplicationAuditLogs] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [AttachmentDrafts] (
    [Id] uniqueidentifier NOT NULL,
    [SetId] uniqueidentifier NOT NULL,
    [Owner] nvarchar(200) NOT NULL,
    [FileName] nvarchar(250) NOT NULL,
    [ContentType] nvarchar(max) NOT NULL,
    [Content] varbinary(max) NOT NULL,
    [Length] bigint NOT NULL,
    [Sha256] nvarchar(max) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [ExpiresAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_AttachmentDrafts] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [BackgroundLeases] (
    [Name] nvarchar(100) NOT NULL,
    [Owner] nvarchar(100) NULL,
    [LeaseUntil] datetimeoffset NULL,
    CONSTRAINT [PK_BackgroundLeases] PRIMARY KEY ([Name])
);
GO


CREATE TABLE [ExchangeRates] (
    [Id] uniqueidentifier NOT NULL,
    [Company] nvarchar(150) NOT NULL,
    [Currency] nvarchar(11) NOT NULL,
    [Date] date NOT NULL,
    [HufPerUnit] decimal(28,8) NOT NULL,
    [SourceSystem] nvarchar(100) NOT NULL,
    [LastSyncedAt] datetimeoffset NULL,
    CONSTRAINT [PK_ExchangeRates] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [ExportBatches] (
    [Id] uniqueidentifier NOT NULL,
    [FileName] nvarchar(max) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [Actor] nvarchar(max) NOT NULL,
    [InvoiceCount] int NOT NULL,
    [Sha256] nvarchar(max) NOT NULL,
    [Content] varbinary(max) NOT NULL,
    CONSTRAINT [PK_ExportBatches] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Forecasts] (
    [Id] uniqueidentifier NOT NULL,
    [Data_Company] nvarchar(150) NOT NULL,
    [Data_JobNumber] nvarchar(20) NOT NULL,
    [Data_ResourceCode] int NOT NULL,
    [Data_Month] date NOT NULL,
    [Data_Currency] nvarchar(11) NOT NULL,
    [Data_Amount] decimal(28,8) NOT NULL,
    [Data_ActualAmount] decimal(28,8) NOT NULL,
    [SourceSystem] nvarchar(100) NOT NULL,
    [ExternalOperationId] nvarchar(200) NOT NULL,
    [SourceModifiedAt] datetimeoffset NULL,
    [LastSyncedAt] datetimeoffset NULL,
    CONSTRAINT [PK_Forecasts] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [GenerationRuns] (
    [Id] uniqueidentifier NOT NULL,
    [StartedAt] datetimeoffset NOT NULL,
    [CompletedAt] datetimeoffset NULL,
    [AsOf] date NOT NULL,
    [Trigger] nvarchar(30) NOT NULL,
    [Actor] nvarchar(200) NOT NULL,
    [Status] int NOT NULL,
    [GeneratedCount] int NOT NULL,
    [Error] nvarchar(2000) NOT NULL,
    CONSTRAINT [PK_GenerationRuns] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [IntegrationRuns] (
    [Id] uniqueidentifier NOT NULL,
    [SourceSystem] nvarchar(100) NOT NULL,
    [Status] int NOT NULL,
    [StartedAt] datetimeoffset NOT NULL,
    [CompletedAt] datetimeoffset NULL,
    [LedgerCompleted] int NOT NULL,
    [DocumentsAttached] int NOT NULL,
    [PlanningUpserted] int NOT NULL,
    [Unchanged] int NOT NULL,
    [Errors] int NOT NULL,
    [Message] nvarchar(1000) NOT NULL,
    CONSTRAINT [PK_IntegrationRuns] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [JobAccess] (
    [Id] uniqueidentifier NOT NULL,
    [Subject] nvarchar(200) NOT NULL,
    [Company] nvarchar(150) NOT NULL,
    [JobNumber] nvarchar(20) NOT NULL,
    [CanEdit] bit NOT NULL,
    CONSTRAINT [PK_JobAccess] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [LegacyImportRuns] (
    [Id] uniqueidentifier NOT NULL,
    [PackageId] nvarchar(200) NOT NULL,
    [PackageHash] nvarchar(64) NOT NULL,
    [Status] int NOT NULL,
    [StartedAt] datetimeoffset NOT NULL,
    [CompletedAt] datetimeoffset NULL,
    [Imported] int NOT NULL,
    [Unchanged] int NOT NULL,
    [Errors] int NOT NULL,
    [Checkpoint] nvarchar(100) NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    CONSTRAINT [PK_LegacyImportRuns] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [MasterData] (
    [Id] uniqueidentifier NOT NULL,
    [Version] bigint NOT NULL,
    [Data_Kind] int NOT NULL,
    [Data_Company] nvarchar(150) NOT NULL,
    [Data_Code] nvarchar(100) NOT NULL,
    [Data_Name] nvarchar(250) NOT NULL,
    [Data_Address] nvarchar(500) NOT NULL,
    [Data_CustomerCode] nvarchar(150) NOT NULL,
    [Data_JobCategory] nvarchar(50) NOT NULL,
    [Data_VatNumber] nvarchar(50) NOT NULL,
    [Data_EuVatNumber] nvarchar(50) NOT NULL,
    [Data_PostCode] nvarchar(20) NOT NULL,
    [Data_LanguageCode] nvarchar(10) NOT NULL,
    [Data_VatPostingGroup] nvarchar(50) NOT NULL,
    [Data_CustomerDimension] nvarchar(50) NOT NULL,
    [Data_PaymentTerm] nvarchar(50) NOT NULL,
    [Data_NumericValue] decimal(28,8) NULL,
    [Data_Active] bit NOT NULL,
    [Data_ManagerId] nvarchar(200) NOT NULL,
    [Data_ManagerName] nvarchar(250) NOT NULL,
    [Data_RegionalManagerId] nvarchar(200) NOT NULL,
    [Data_RegionalManagerName] nvarchar(250) NOT NULL,
    [Data_SeniorId] nvarchar(200) NOT NULL,
    [Data_SeniorName] nvarchar(250) NOT NULL,
    [Data_InvoiceResponsibleId] nvarchar(200) NOT NULL,
    [Data_InvoiceResponsibleName] nvarchar(250) NOT NULL,
    [SourceSystem] nvarchar(100) NOT NULL,
    [SourceHash] nvarchar(max) NOT NULL,
    [SourceModifiedAt] datetimeoffset NULL,
    [LastSyncedAt] datetimeoffset NULL,
    CONSTRAINT [PK_MasterData] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [ReferenceSyncRuns] (
    [Id] uniqueidentifier NOT NULL,
    [SourceSystem] nvarchar(100) NOT NULL,
    [Status] int NOT NULL,
    [StartedAt] datetimeoffset NOT NULL,
    [CompletedAt] datetimeoffset NULL,
    [Inserted] int NOT NULL,
    [Updated] int NOT NULL,
    [Inactivated] int NOT NULL,
    [Unchanged] int NOT NULL,
    [Errors] int NOT NULL,
    [Message] nvarchar(1000) NOT NULL,
    CONSTRAINT [PK_ReferenceSyncRuns] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [UserProfiles] (
    [Subject] nvarchar(100) NOT NULL,
    [DisplayName] nvarchar(250) NOT NULL,
    [UserName] nvarchar(150) NOT NULL,
    [Email] nvarchar(250) NOT NULL,
    [Role] int NOT NULL,
    [LegacyUserType] int NOT NULL,
    [LegacyStaffRole] nvarchar(50) NOT NULL,
    [IsRegisteredOverride] bit NOT NULL,
    [RoleManagedManually] bit NOT NULL,
    [LastSyncedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_UserProfiles] PRIMARY KEY ([Subject])
);
GO


CREATE TABLE [IntegrationErrors] (
    [Id] uniqueidentifier NOT NULL,
    [RunId] uniqueidentifier NOT NULL,
    [Area] nvarchar(100) NOT NULL,
    [OperationId] nvarchar(200) NOT NULL,
    [Message] nvarchar(1000) NOT NULL,
    CONSTRAINT [PK_IntegrationErrors] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_IntegrationErrors_IntegrationRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [IntegrationRuns] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [LegacyImportErrors] (
    [Id] uniqueidentifier NOT NULL,
    [RunId] uniqueidentifier NOT NULL,
    [EntityType] nvarchar(100) NOT NULL,
    [LegacyId] nvarchar(250) NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    CONSTRAINT [PK_LegacyImportErrors] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LegacyImportErrors_LegacyImportRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [LegacyImportRuns] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [LegacyImportMappings] (
    [Id] uniqueidentifier NOT NULL,
    [RunId] uniqueidentifier NOT NULL,
    [PackageId] nvarchar(200) NOT NULL,
    [EntityType] nvarchar(100) NOT NULL,
    [LegacyId] nvarchar(250) NOT NULL,
    [TargetId] uniqueidentifier NOT NULL,
    [TargetLegacyId] int NULL,
    [SourceHash] nvarchar(64) NOT NULL,
    [ImportedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_LegacyImportMappings] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LegacyImportMappings_LegacyImportRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [LegacyImportRuns] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [ReferenceSyncErrors] (
    [Id] uniqueidentifier NOT NULL,
    [RunId] uniqueidentifier NOT NULL,
    [Scope] nvarchar(200) NOT NULL,
    [SourceKey] nvarchar(250) NOT NULL,
    [Message] nvarchar(1000) NOT NULL,
    CONSTRAINT [PK_ReferenceSyncErrors] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ReferenceSyncErrors_ReferenceSyncRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [ReferenceSyncRuns] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [Attachments] (
    [Id] uniqueidentifier NOT NULL,
    [InvoiceId] int NOT NULL,
    [FileName] nvarchar(250) NOT NULL,
    [ContentType] nvarchar(max) NOT NULL,
    [Content] varbinary(max) NOT NULL,
    [Length] bigint NOT NULL,
    [Sha256] nvarchar(max) NOT NULL,
    [UploadedAt] datetimeoffset NOT NULL,
    [UploadedBy] nvarchar(max) NOT NULL,
    [SourceSystem] nvarchar(100) NOT NULL,
    [ExternalOperationId] nvarchar(200) NOT NULL,
    CONSTRAINT [PK_Attachments] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [AuditEntry] (
    [Id] uniqueidentifier NOT NULL,
    [InvoiceId] int NOT NULL,
    [At] datetimeoffset NOT NULL,
    [Actor] nvarchar(max) NOT NULL,
    [Action] nvarchar(max) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [Snapshot] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_AuditEntry] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [DispatchMessages] (
    [Id] uniqueidentifier NOT NULL,
    [InvoiceId] int NOT NULL,
    [Recipient] nvarchar(max) NOT NULL,
    [Subject] nvarchar(max) NOT NULL,
    [Body] nvarchar(max) NOT NULL,
    [Kind] int NOT NULL,
    [IdempotencyKey] nvarchar(200) NOT NULL,
    [State] int NOT NULL,
    [Attempts] int NOT NULL,
    [LastError] nvarchar(max) NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [LastAttemptAt] datetimeoffset NULL,
    [NextAttemptAt] datetimeoffset NULL,
    [LeaseOwner] nvarchar(100) NULL,
    [LeaseUntil] datetimeoffset NULL,
    [ProviderMessageId] nvarchar(250) NULL,
    [SentAt] datetimeoffset NULL,
    [Version] bigint NOT NULL,
    CONSTRAINT [PK_DispatchMessages] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [FixedAdminCosts] (
    [Id] int NOT NULL IDENTITY,
    [JobNumber] nvarchar(20) NOT NULL,
    [BudgetCode] nvarchar(50) NOT NULL,
    [NetAmount] decimal(28,8) NOT NULL,
    [InvoiceInputInvoiceId] int NOT NULL,
    CONSTRAINT [PK_FixedAdminCosts] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [InvoiceCorrections] (
    [Id] uniqueidentifier NOT NULL,
    [OriginalInvoiceId] int NOT NULL,
    [StornoInvoiceId] int NOT NULL,
    [NewInvoiceId] int NULL,
    CONSTRAINT [PK_InvoiceCorrections] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [InvoiceDetails] (
    [InvoiceId] int NOT NULL,
    [Name] nvarchar(250) NOT NULL,
    [Company] nvarchar(max) NOT NULL,
    [CustomerCode] nvarchar(150) NOT NULL,
    [CustomerName] nvarchar(250) NOT NULL,
    [InvoiceDate] date NOT NULL,
    [PaymentTermCode] nvarchar(50) NOT NULL,
    [PaymentDays] int NOT NULL,
    [FixedDueDate] date NULL,
    [PeriodicSettlement] bit NOT NULL,
    [PeriodStart] date NULL,
    [PeriodEnd] date NULL,
    [PerformanceDate] date NULL,
    [Currency] nvarchar(max) NOT NULL,
    [AgreementCurrency] nvarchar(max) NOT NULL,
    [ExchangeRate] decimal(28,8) NOT NULL,
    [LanguageCode] nvarchar(10) NOT NULL,
    [HeaderText] nvarchar(250) NOT NULL,
    [ServiceDescription] nvarchar(250) NOT NULL,
    [CustomerDimension] nvarchar(50) NOT NULL,
    [VatNumber] nvarchar(50) NOT NULL,
    [EuVatNumber] nvarchar(50) NOT NULL,
    [RegisteredAddress] nvarchar(500) NOT NULL,
    [RegisteredPostCode] nvarchar(20) NOT NULL,
    [VatPostingGroup] nvarchar(50) NOT NULL,
    [InvoiceDeadline] date NULL,
    [InvoiceType] nvarchar(10) NOT NULL,
    [RecipientName] nvarchar(250) NOT NULL,
    [RecipientPerson] nvarchar(150) NOT NULL,
    [PostalCountry] nvarchar(150) NOT NULL,
    [PostalCode] nvarchar(100) NOT NULL,
    [PostalCity] nvarchar(150) NOT NULL,
    [AdminVatPercent] decimal(28,8) NOT NULL,
    [AdminVatCode] nvarchar(15) NOT NULL,
    [AdminMergeGroup] int NOT NULL,
    [BlockedExport] bit NOT NULL,
    [ForecastAccepted] bit NOT NULL,
    [SendByPost] bit NOT NULL,
    [SendEmailCentrally] bit NOT NULL,
    [RecipientEmail] nvarchar(500) NOT NULL,
    [PostalAddress] nvarchar(500) NOT NULL,
    [Comment] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_InvoiceDetails] PRIMARY KEY ([InvoiceId])
);
GO


CREATE TABLE [InvoiceLines] (
    [Id] int NOT NULL IDENTITY,
    [Kind] int NOT NULL,
    [JobNumber] nvarchar(20) NOT NULL,
    [BudgetCode] nvarchar(50) NOT NULL,
    [ResourceCode] int NOT NULL,
    [Description] nvarchar(200) NOT NULL,
    [Unit] nvarchar(20) NOT NULL,
    [Quantity] decimal(28,8) NOT NULL,
    [UnitPrice] decimal(28,8) NOT NULL,
    [VatPercent] decimal(28,8) NOT NULL,
    [AdminPercent] decimal(28,8) NOT NULL,
    [VatCode] nvarchar(15) NOT NULL,
    [Currency] nvarchar(max) NULL,
    [ExchangeRate] decimal(28,8) NULL,
    [MergeGroup] int NOT NULL,
    [InvoiceInputInvoiceId] int NOT NULL,
    CONSTRAINT [PK_InvoiceLines] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_InvoiceLines_InvoiceDetails_InvoiceInputInvoiceId] FOREIGN KEY ([InvoiceInputInvoiceId]) REFERENCES [InvoiceDetails] ([InvoiceId]) ON DELETE CASCADE
);
GO


CREATE TABLE [Invoices] (
    [Id] int NOT NULL IDENTITY,
    [Version] bigint NOT NULL,
    [Name] nvarchar(250) COLLATE Latin1_General_100_CI_AS NOT NULL,
    [CustomerName] nvarchar(max) NOT NULL,
    [CustomerCode] nvarchar(150) COLLATE Latin1_General_100_CI_AS NOT NULL,
    [Company] nvarchar(150) NOT NULL,
    [InvoiceDate] date NOT NULL,
    [PerformanceDate] date NOT NULL,
    [Currency] nvarchar(11) NOT NULL,
    [Status] int NOT NULL,
    [Archived] bit NOT NULL,
    [SendByPost] bit NOT NULL,
    [Posted] bit NOT NULL,
    [RuleId] int NULL,
    [GenerationKey] nvarchar(128) NOT NULL,
    [Totals] nvarchar(max) NOT NULL,
    [CalculationVersion] nvarchar(max) NOT NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [ExternalId] nvarchar(max) NOT NULL,
    [DocumentNumber] nvarchar(max) NOT NULL,
    [FormType] int NOT NULL,
    [OriginalInvoiceNumber] nvarchar(100) NOT NULL,
    [InvoiceReceivedByCustomer] bit NULL,
    [ReasonOfModification] nvarchar(1000) NOT NULL,
    [ExportBatchId] uniqueidentifier NULL,
    CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Invoices_ExportBatches_ExportBatchId] FOREIGN KEY ([ExportBatchId]) REFERENCES [ExportBatches] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Rules] (
    [Id] int NOT NULL IDENTITY,
    [Version] bigint NOT NULL,
    [Name] nvarchar(250) COLLATE Latin1_General_100_CI_AS NOT NULL,
    [Company] nvarchar(150) NOT NULL,
    [CreatedBy] nvarchar(200) NOT NULL,
    [TemplateInvoiceId] int NULL,
    [Data_Name] nvarchar(250) NOT NULL,
    [Data_TemplateInvoiceId] int NULL,
    [Data_StartDate] date NOT NULL,
    [Data_EndDate] date NULL,
    [Data_InvoiceDay] int NOT NULL,
    [Data_FrequencyMonths] int NOT NULL,
    [Data_CreateDaysBefore] int NOT NULL,
    [Data_Active] bit NOT NULL,
    [Data_UseLegacyCalendar] bit NOT NULL,
    [Data_FixedInvoice] bit NOT NULL,
    [Data_LegacyFrequencyId] int NOT NULL,
    [Data_InvoiceMonth] int NOT NULL,
    [Data_DeadlineFlag] int NOT NULL,
    [Archived] bit NOT NULL,
    CONSTRAINT [PK_Rules] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Rules_Invoices_TemplateInvoiceId] FOREIGN KEY ([TemplateInvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [RuleHistory] (
    [Id] uniqueidentifier NOT NULL,
    [RuleId] int NOT NULL,
    [At] datetimeoffset NOT NULL,
    [Actor] nvarchar(max) NOT NULL,
    [Action] nvarchar(max) NOT NULL,
    [Snapshot] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_RuleHistory] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RuleHistory_Rules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [Rules] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [RuleInvoiceDetails] (
    [RuleInputBillingRuleId] int NOT NULL,
    [Name] nvarchar(250) NOT NULL,
    [Company] nvarchar(max) NOT NULL,
    [CustomerCode] nvarchar(150) NOT NULL,
    [CustomerName] nvarchar(250) NOT NULL,
    [InvoiceDate] date NOT NULL,
    [PaymentTermCode] nvarchar(50) NOT NULL,
    [PaymentDays] int NOT NULL,
    [FixedDueDate] date NULL,
    [PeriodicSettlement] bit NOT NULL,
    [PeriodStart] date NULL,
    [PeriodEnd] date NULL,
    [PerformanceDate] date NULL,
    [Currency] nvarchar(max) NOT NULL,
    [AgreementCurrency] nvarchar(max) NOT NULL,
    [ExchangeRate] decimal(28,8) NOT NULL,
    [LanguageCode] nvarchar(10) NOT NULL,
    [HeaderText] nvarchar(250) NOT NULL,
    [ServiceDescription] nvarchar(250) NOT NULL,
    [CustomerDimension] nvarchar(50) NOT NULL,
    [VatNumber] nvarchar(50) NOT NULL,
    [EuVatNumber] nvarchar(50) NOT NULL,
    [RegisteredAddress] nvarchar(500) NOT NULL,
    [RegisteredPostCode] nvarchar(20) NOT NULL,
    [VatPostingGroup] nvarchar(50) NOT NULL,
    [InvoiceDeadline] date NULL,
    [InvoiceType] nvarchar(10) NOT NULL,
    [RecipientName] nvarchar(250) NOT NULL,
    [RecipientPerson] nvarchar(150) NOT NULL,
    [PostalCountry] nvarchar(150) NOT NULL,
    [PostalCode] nvarchar(100) NOT NULL,
    [PostalCity] nvarchar(150) NOT NULL,
    [AdminVatPercent] decimal(28,8) NOT NULL,
    [AdminVatCode] nvarchar(15) NOT NULL,
    [AdminMergeGroup] int NOT NULL,
    [BlockedExport] bit NOT NULL,
    [ForecastAccepted] bit NOT NULL,
    [SendByPost] bit NOT NULL,
    [SendEmailCentrally] bit NOT NULL,
    [RecipientEmail] nvarchar(500) NOT NULL,
    [PostalAddress] nvarchar(500) NOT NULL,
    [Comment] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_RuleInvoiceDetails] PRIMARY KEY ([RuleInputBillingRuleId]),
    CONSTRAINT [FK_RuleInvoiceDetails_Rules_RuleInputBillingRuleId] FOREIGN KEY ([RuleInputBillingRuleId]) REFERENCES [Rules] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [RuleJobs] (
    [Id] uniqueidentifier NOT NULL,
    [RuleId] int NOT NULL,
    [JobNumber] nvarchar(20) NOT NULL,
    [LegacyJobId] int NULL,
    [Obsolete] bit NOT NULL,
    [ValidFrom] date NOT NULL,
    [ValidTo] date NULL,
    [CreatedBy] nvarchar(200) NOT NULL,
    [ModifiedBy] nvarchar(200) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [ModifiedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_RuleJobs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RuleJobs_Rules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [Rules] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [RuleStatuses] (
    [Id] uniqueidentifier NOT NULL,
    [RuleId] int NOT NULL,
    [Active] bit NOT NULL,
    [EffectiveFrom] date NOT NULL,
    [Sequence] bigint NOT NULL,
    [Reason] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_RuleStatuses] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RuleStatuses_Rules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [Rules] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [RuleFixedAdminCosts] (
    [Id] int NOT NULL IDENTITY,
    [JobNumber] nvarchar(20) NOT NULL,
    [BudgetCode] nvarchar(50) NOT NULL,
    [NetAmount] decimal(28,8) NOT NULL,
    [InvoiceInputRuleInputBillingRuleId] int NOT NULL,
    CONSTRAINT [PK_RuleFixedAdminCosts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RuleFixedAdminCosts_RuleInvoiceDetails_InvoiceInputRuleInputBillingRuleId] FOREIGN KEY ([InvoiceInputRuleInputBillingRuleId]) REFERENCES [RuleInvoiceDetails] ([RuleInputBillingRuleId]) ON DELETE CASCADE
);
GO


CREATE TABLE [RuleInvoiceLines] (
    [Id] int NOT NULL IDENTITY,
    [Kind] int NOT NULL,
    [JobNumber] nvarchar(20) NOT NULL,
    [BudgetCode] nvarchar(50) NOT NULL,
    [ResourceCode] int NOT NULL,
    [Description] nvarchar(200) NOT NULL,
    [Unit] nvarchar(20) NOT NULL,
    [Quantity] decimal(28,8) NOT NULL,
    [UnitPrice] decimal(28,8) NOT NULL,
    [VatPercent] decimal(28,8) NOT NULL,
    [AdminPercent] decimal(28,8) NOT NULL,
    [VatCode] nvarchar(15) NOT NULL,
    [Currency] nvarchar(max) NULL,
    [ExchangeRate] decimal(28,8) NULL,
    [MergeGroup] int NOT NULL,
    [InvoiceInputRuleInputBillingRuleId] int NOT NULL,
    CONSTRAINT [PK_RuleInvoiceLines] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RuleInvoiceLines_RuleInvoiceDetails_InvoiceInputRuleInputBillingRuleId] FOREIGN KEY ([InvoiceInputRuleInputBillingRuleId]) REFERENCES [RuleInvoiceDetails] ([RuleInputBillingRuleId]) ON DELETE CASCADE
);
GO


CREATE TABLE [RuleJobHistory] (
    [Id] uniqueidentifier NOT NULL,
    [RuleJobId] uniqueidentifier NOT NULL,
    [RuleId] int NOT NULL,
    [JobNumber] nvarchar(20) NOT NULL,
    [Obsolete] bit NOT NULL,
    [ValidFrom] date NOT NULL,
    [ValidTo] date NULL,
    [Actor] nvarchar(200) NOT NULL,
    [At] datetimeoffset NOT NULL,
    CONSTRAINT [PK_RuleJobHistory] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RuleJobHistory_RuleJobs_RuleJobId] FOREIGN KEY ([RuleJobId]) REFERENCES [RuleJobs] ([Id]) ON DELETE NO ACTION
);
GO


IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Name', N'LeaseUntil', N'Owner') AND [object_id] = OBJECT_ID(N'[BackgroundLeases]'))
    SET IDENTITY_INSERT [BackgroundLeases] ON;
INSERT INTO [BackgroundLeases] ([Name], [LeaseUntil], [Owner])
VALUES (N'generation', NULL, NULL);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Name', N'LeaseUntil', N'Owner') AND [object_id] = OBJECT_ID(N'[BackgroundLeases]'))
    SET IDENTITY_INSERT [BackgroundLeases] OFF;
GO


CREATE INDEX [IX_ApplicationAuditLogs_At] ON [ApplicationAuditLogs] ([At]);
GO


CREATE INDEX [IX_ApplicationAuditLogs_TargetType_TargetId_At] ON [ApplicationAuditLogs] ([TargetType], [TargetId], [At]);
GO


CREATE INDEX [IX_AttachmentDrafts_ExpiresAt] ON [AttachmentDrafts] ([ExpiresAt]);
GO


CREATE INDEX [IX_AttachmentDrafts_Owner_SetId] ON [AttachmentDrafts] ([Owner], [SetId]);
GO


CREATE INDEX [IX_Attachments_InvoiceId] ON [Attachments] ([InvoiceId]);
GO


CREATE UNIQUE INDEX [IX_Attachments_SourceSystem_ExternalOperationId] ON [Attachments] ([SourceSystem], [ExternalOperationId]) WHERE [ExternalOperationId] <> '';
GO


CREATE INDEX [IX_AuditEntry_InvoiceId] ON [AuditEntry] ([InvoiceId]);
GO


CREATE UNIQUE INDEX [IX_DispatchMessages_IdempotencyKey] ON [DispatchMessages] ([IdempotencyKey]);
GO


CREATE INDEX [IX_DispatchMessages_InvoiceId] ON [DispatchMessages] ([InvoiceId]);
GO


CREATE INDEX [IX_DispatchMessages_State_NextAttemptAt_LeaseUntil] ON [DispatchMessages] ([State], [NextAttemptAt], [LeaseUntil]);
GO


CREATE UNIQUE INDEX [IX_ExchangeRates_Company_Currency_Date] ON [ExchangeRates] ([Company], [Currency], [Date]);
GO


CREATE INDEX [IX_FixedAdminCosts_InvoiceInputInvoiceId] ON [FixedAdminCosts] ([InvoiceInputInvoiceId]);
GO


CREATE UNIQUE INDEX [IX_Forecasts_Data_Company_Data_JobNumber_Data_ResourceCode_Data_Month_Data_Currency] ON [Forecasts] ([Data_Company], [Data_JobNumber], [Data_ResourceCode], [Data_Month], [Data_Currency]);
GO


CREATE UNIQUE INDEX [IX_Forecasts_SourceSystem_ExternalOperationId] ON [Forecasts] ([SourceSystem], [ExternalOperationId]) WHERE [ExternalOperationId] <> '';
GO


CREATE INDEX [IX_GenerationRuns_StartedAt] ON [GenerationRuns] ([StartedAt]);
GO


CREATE INDEX [IX_IntegrationErrors_RunId] ON [IntegrationErrors] ([RunId]);
GO


CREATE INDEX [IX_IntegrationRuns_StartedAt] ON [IntegrationRuns] ([StartedAt]);
GO


CREATE UNIQUE INDEX [IX_InvoiceCorrections_NewInvoiceId] ON [InvoiceCorrections] ([NewInvoiceId]) WHERE [NewInvoiceId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_InvoiceCorrections_OriginalInvoiceId] ON [InvoiceCorrections] ([OriginalInvoiceId]);
GO


CREATE UNIQUE INDEX [IX_InvoiceCorrections_StornoInvoiceId] ON [InvoiceCorrections] ([StornoInvoiceId]);
GO


CREATE INDEX [IX_InvoiceLines_InvoiceInputInvoiceId] ON [InvoiceLines] ([InvoiceInputInvoiceId]);
GO


CREATE INDEX [IX_Invoices_Archived_InvoiceDate] ON [Invoices] ([Archived], [InvoiceDate]);
GO


CREATE INDEX [IX_Invoices_Company_CustomerCode_Name] ON [Invoices] ([Company], [CustomerCode], [Name]) WHERE [Archived] = 0;
GO


CREATE INDEX [IX_Invoices_ExportBatchId] ON [Invoices] ([ExportBatchId]);
GO


CREATE UNIQUE INDEX [IX_Invoices_GenerationKey] ON [Invoices] ([GenerationKey]);
GO


CREATE INDEX [IX_Invoices_RuleId] ON [Invoices] ([RuleId]);
GO


CREATE UNIQUE INDEX [IX_JobAccess_Subject_Company_JobNumber] ON [JobAccess] ([Subject], [Company], [JobNumber]);
GO


CREATE INDEX [IX_LegacyImportErrors_RunId] ON [LegacyImportErrors] ([RunId]);
GO


CREATE UNIQUE INDEX [IX_LegacyImportMappings_PackageId_EntityType_LegacyId] ON [LegacyImportMappings] ([PackageId], [EntityType], [LegacyId]);
GO


CREATE INDEX [IX_LegacyImportMappings_RunId] ON [LegacyImportMappings] ([RunId]);
GO


CREATE INDEX [IX_LegacyImportMappings_TargetId] ON [LegacyImportMappings] ([TargetId]);
GO


CREATE INDEX [IX_LegacyImportRuns_StartedAt] ON [LegacyImportRuns] ([StartedAt]);
GO


CREATE UNIQUE INDEX [IX_MasterData_Data_Kind_Data_Company_Data_Code] ON [MasterData] ([Data_Kind], [Data_Company], [Data_Code]);
GO


CREATE INDEX [IX_ReferenceSyncErrors_RunId] ON [ReferenceSyncErrors] ([RunId]);
GO


CREATE INDEX [IX_ReferenceSyncRuns_StartedAt] ON [ReferenceSyncRuns] ([StartedAt]);
GO


CREATE INDEX [IX_RuleFixedAdminCosts_InvoiceInputRuleInputBillingRuleId] ON [RuleFixedAdminCosts] ([InvoiceInputRuleInputBillingRuleId]);
GO


CREATE INDEX [IX_RuleHistory_RuleId] ON [RuleHistory] ([RuleId]);
GO


CREATE INDEX [IX_RuleInvoiceLines_InvoiceInputRuleInputBillingRuleId] ON [RuleInvoiceLines] ([InvoiceInputRuleInputBillingRuleId]);
GO


CREATE INDEX [IX_RuleJobHistory_RuleId_At] ON [RuleJobHistory] ([RuleId], [At]);
GO


CREATE INDEX [IX_RuleJobHistory_RuleJobId] ON [RuleJobHistory] ([RuleJobId]);
GO


CREATE UNIQUE INDEX [IX_RuleJobs_RuleId_JobNumber] ON [RuleJobs] ([RuleId], [JobNumber]);
GO


CREATE INDEX [IX_Rules_Company_Name] ON [Rules] ([Company], [Name]) WHERE [Archived] = 0;
GO


CREATE INDEX [IX_Rules_TemplateInvoiceId] ON [Rules] ([TemplateInvoiceId]);
GO


CREATE UNIQUE INDEX [IX_RuleStatuses_RuleId_Sequence] ON [RuleStatuses] ([RuleId], [Sequence]);
GO


CREATE INDEX [IX_UserProfiles_UserName] ON [UserProfiles] ([UserName]);
GO


ALTER TABLE [Attachments] ADD CONSTRAINT [FK_Attachments_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
GO


ALTER TABLE [AuditEntry] ADD CONSTRAINT [FK_AuditEntry_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
GO


ALTER TABLE [DispatchMessages] ADD CONSTRAINT [FK_DispatchMessages_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
GO


ALTER TABLE [FixedAdminCosts] ADD CONSTRAINT [FK_FixedAdminCosts_InvoiceDetails_InvoiceInputInvoiceId] FOREIGN KEY ([InvoiceInputInvoiceId]) REFERENCES [InvoiceDetails] ([InvoiceId]) ON DELETE CASCADE;
GO


ALTER TABLE [InvoiceCorrections] ADD CONSTRAINT [FK_InvoiceCorrections_Invoices_NewInvoiceId] FOREIGN KEY ([NewInvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
GO


ALTER TABLE [InvoiceCorrections] ADD CONSTRAINT [FK_InvoiceCorrections_Invoices_OriginalInvoiceId] FOREIGN KEY ([OriginalInvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
GO


ALTER TABLE [InvoiceCorrections] ADD CONSTRAINT [FK_InvoiceCorrections_Invoices_StornoInvoiceId] FOREIGN KEY ([StornoInvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
GO


ALTER TABLE [InvoiceDetails] ADD CONSTRAINT [FK_InvoiceDetails_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE CASCADE;
GO


ALTER TABLE [Invoices] ADD CONSTRAINT [FK_Invoices_Rules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [Rules] ([Id]) ON DELETE NO ACTION;
GO


