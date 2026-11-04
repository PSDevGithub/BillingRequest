IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [ExchangeRates] (
        [Id] uniqueidentifier NOT NULL,
        [Company] nvarchar(150) NOT NULL,
        [Currency] nvarchar(11) NOT NULL,
        [Date] date NOT NULL,
        [HufPerUnit] decimal(28,8) NOT NULL,
        CONSTRAINT [PK_ExchangeRates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [Forecasts] (
        [Id] uniqueidentifier NOT NULL,
        [Data_Company] nvarchar(150) NOT NULL,
        [Data_JobNumber] nvarchar(20) NOT NULL,
        [Data_ResourceCode] int NOT NULL,
        [Data_Month] date NOT NULL,
        [Data_Currency] nvarchar(11) NOT NULL,
        [Data_Amount] decimal(28,8) NOT NULL,
        [Data_ActualAmount] decimal(28,8) NOT NULL,
        CONSTRAINT [PK_Forecasts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [JobAccess] (
        [Id] uniqueidentifier NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [Company] nvarchar(150) NOT NULL,
        [JobNumber] nvarchar(20) NOT NULL,
        [CanEdit] bit NOT NULL,
        CONSTRAINT [PK_JobAccess] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [MasterData] (
        [Id] uniqueidentifier NOT NULL,
        [Version] bigint NOT NULL,
        [Data_Kind] int NOT NULL,
        [Data_Company] nvarchar(150) NOT NULL,
        [Data_Code] nvarchar(100) NOT NULL,
        [Data_Name] nvarchar(250) NOT NULL,
        [Data_Address] nvarchar(500) NOT NULL,
        [Data_CustomerCode] nvarchar(150) NOT NULL,
        [Data_VatNumber] nvarchar(50) NOT NULL,
        [Data_PaymentTerm] nvarchar(50) NOT NULL,
        [Data_NumericValue] decimal(28,8) NULL,
        [Data_Active] bit NOT NULL,
        CONSTRAINT [PK_MasterData] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [Attachments] (
        [Id] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [FileName] nvarchar(250) NOT NULL,
        [ContentType] nvarchar(max) NOT NULL,
        [Content] varbinary(max) NOT NULL,
        [Length] bigint NOT NULL,
        [Sha256] nvarchar(max) NOT NULL,
        [UploadedAt] datetimeoffset NOT NULL,
        [UploadedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Attachments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [AuditEntry] (
        [Id] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Actor] nvarchar(max) NOT NULL,
        [Action] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Snapshot] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_AuditEntry] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [DispatchMessages] (
        [Id] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [Recipient] nvarchar(max) NOT NULL,
        [Subject] nvarchar(max) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [State] int NOT NULL,
        [Attempts] int NOT NULL,
        [LastError] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [SentAt] datetimeoffset NULL,
        [Version] bigint NOT NULL,
        CONSTRAINT [PK_DispatchMessages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [FixedAdminCosts] (
        [Id] int NOT NULL IDENTITY,
        [JobNumber] nvarchar(20) NOT NULL,
        [BudgetCode] nvarchar(50) NOT NULL,
        [NetAmount] decimal(28,8) NOT NULL,
        [InvoiceInputInvoiceId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_FixedAdminCosts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [InvoiceDetails] (
        [InvoiceId] uniqueidentifier NOT NULL,
        [Name] nvarchar(250) NOT NULL,
        [Company] nvarchar(max) NOT NULL,
        [CustomerCode] nvarchar(150) NOT NULL,
        [CustomerName] nvarchar(250) NOT NULL,
        [InvoiceDate] date NOT NULL,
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
        [AdminVatPercent] decimal(28,8) NOT NULL,
        [AdminVatCode] nvarchar(15) NOT NULL,
        [BlockedExport] bit NOT NULL,
        [SendByPost] bit NOT NULL,
        [RecipientEmail] nvarchar(500) NOT NULL,
        [PostalAddress] nvarchar(500) NOT NULL,
        [Comment] nvarchar(4000) NOT NULL,
        CONSTRAINT [PK_InvoiceDetails] PRIMARY KEY ([InvoiceId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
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
        [InvoiceInputInvoiceId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_InvoiceLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InvoiceLines_InvoiceDetails_InvoiceInputInvoiceId] FOREIGN KEY ([InvoiceInputInvoiceId]) REFERENCES [InvoiceDetails] ([InvoiceId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [InvoiceIdentity] (
        [Number] bigint NOT NULL IDENTITY,
        [InvoiceId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_InvoiceIdentity] PRIMARY KEY ([Number])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [Invoices] (
        [Id] uniqueidentifier NOT NULL,
        [Version] bigint NOT NULL,
        [Name] nvarchar(250) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [CustomerName] nvarchar(max) NOT NULL,
        [Company] nvarchar(150) NOT NULL,
        [InvoiceDate] date NOT NULL,
        [Currency] nvarchar(11) NOT NULL,
        [Status] int NOT NULL,
        [Archived] bit NOT NULL,
        [SendByPost] bit NOT NULL,
        [Posted] bit NOT NULL,
        [RuleId] uniqueidentifier NULL,
        [GenerationKey] nvarchar(128) NOT NULL,
        [Totals] nvarchar(max) NOT NULL,
        [CalculationVersion] nvarchar(max) NOT NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [ExternalId] nvarchar(max) NOT NULL,
        [DocumentNumber] nvarchar(max) NOT NULL,
        [ExportBatchId] uniqueidentifier NULL,
        CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Invoices_ExportBatches_ExportBatchId] FOREIGN KEY ([ExportBatchId]) REFERENCES [ExportBatches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [Rules] (
        [Id] uniqueidentifier NOT NULL,
        [Version] bigint NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [TemplateInvoiceId] uniqueidentifier NOT NULL,
        [Data_Name] nvarchar(200) NOT NULL,
        [Data_TemplateInvoiceId] uniqueidentifier NOT NULL,
        [Data_StartDate] date NOT NULL,
        [Data_EndDate] date NULL,
        [Data_InvoiceDay] int NOT NULL,
        [Data_FrequencyMonths] int NOT NULL,
        [Data_CreateDaysBefore] int NOT NULL,
        [Data_Active] bit NOT NULL,
        [Data_UseLegacyCalendar] bit NOT NULL,
        [Data_LegacyFrequencyId] int NOT NULL,
        [Data_InvoiceMonth] int NOT NULL,
        [Data_DeadlineFlag] int NOT NULL,
        [Archived] bit NOT NULL,
        CONSTRAINT [PK_Rules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Rules_Invoices_TemplateInvoiceId] FOREIGN KEY ([TemplateInvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [RuleHistory] (
        [Id] uniqueidentifier NOT NULL,
        [RuleId] uniqueidentifier NOT NULL,
        [At] datetimeoffset NOT NULL,
        [Actor] nvarchar(max) NOT NULL,
        [Action] nvarchar(max) NOT NULL,
        [Snapshot] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_RuleHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RuleHistory_Rules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [Rules] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE TABLE [RuleStatuses] (
        [Id] uniqueidentifier NOT NULL,
        [RuleId] uniqueidentifier NOT NULL,
        [Active] bit NOT NULL,
        [EffectiveFrom] date NOT NULL,
        [Sequence] bigint NOT NULL,
        [Reason] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_RuleStatuses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RuleStatuses_Rules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [Rules] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_Attachments_InvoiceId] ON [Attachments] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_AuditEntry_InvoiceId] ON [AuditEntry] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DispatchMessages_InvoiceId] ON [DispatchMessages] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ExchangeRates_Company_Currency_Date] ON [ExchangeRates] ([Company], [Currency], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_FixedAdminCosts_InvoiceInputInvoiceId] ON [FixedAdminCosts] ([InvoiceInputInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Forecasts_Data_Company_Data_JobNumber_Data_ResourceCode_Data_Month_Data_Currency] ON [Forecasts] ([Data_Company], [Data_JobNumber], [Data_ResourceCode], [Data_Month], [Data_Currency]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InvoiceIdentity_InvoiceId] ON [InvoiceIdentity] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_InvoiceLines_InvoiceInputInvoiceId] ON [InvoiceLines] ([InvoiceInputInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_Invoices_Archived_InvoiceDate] ON [Invoices] ([Archived], [InvoiceDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Invoices_Company_Name] ON [Invoices] ([Company], [Name]) WHERE [Archived] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_Invoices_ExportBatchId] ON [Invoices] ([ExportBatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Invoices_GenerationKey] ON [Invoices] ([GenerationKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_Invoices_RuleId] ON [Invoices] ([RuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE UNIQUE INDEX [IX_JobAccess_Subject_Company_JobNumber] ON [JobAccess] ([Subject], [Company], [JobNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MasterData_Data_Kind_Data_Company_Data_Code] ON [MasterData] ([Data_Kind], [Data_Company], [Data_Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_RuleHistory_RuleId] ON [RuleHistory] ([RuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE INDEX [IX_Rules_TemplateInvoiceId] ON [Rules] ([TemplateInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RuleStatuses_RuleId_Sequence] ON [RuleStatuses] ([RuleId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    ALTER TABLE [Attachments] ADD CONSTRAINT [FK_Attachments_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    ALTER TABLE [AuditEntry] ADD CONSTRAINT [FK_AuditEntry_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    ALTER TABLE [DispatchMessages] ADD CONSTRAINT [FK_DispatchMessages_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    ALTER TABLE [FixedAdminCosts] ADD CONSTRAINT [FK_FixedAdminCosts_InvoiceDetails_InvoiceInputInvoiceId] FOREIGN KEY ([InvoiceInputInvoiceId]) REFERENCES [InvoiceDetails] ([InvoiceId]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD CONSTRAINT [FK_InvoiceDetails_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    ALTER TABLE [InvoiceIdentity] ADD CONSTRAINT [FK_InvoiceIdentity_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    ALTER TABLE [Invoices] ADD CONSTRAINT [FK_Invoices_Rules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [Rules] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924005912_InitialRefactoring'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260924005912_InitialRefactoring', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [Rules] ADD [Data_FixedInvoice] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_CustomerDimension] nvarchar(50) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_EuVatNumber] nvarchar(50) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_LanguageCode] nvarchar(10) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_PostCode] nvarchar(20) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_VatPostingGroup] nvarchar(50) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [InvoiceDeadline] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [InvoiceType] nvarchar(10) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [PostalCity] nvarchar(150) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [PostalCode] nvarchar(20) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [PostalCountry] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [RecipientName] nvarchar(250) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [RecipientPerson] nvarchar(150) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [RegisteredAddress] nvarchar(500) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [RegisteredPostCode] nvarchar(20) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [VatPostingGroup] nvarchar(50) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    CREATE TABLE [RuleIdentity] (
        [Number] bigint NOT NULL IDENTITY,
        [RuleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RuleIdentity] PRIMARY KEY ([Number]),
        CONSTRAINT [FK_RuleIdentity_Rules_RuleId] FOREIGN KEY ([RuleId]) REFERENCES [Rules] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RuleIdentity_RuleId] ON [RuleIdentity] ([RuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    INSERT INTO [RuleIdentity] ([RuleId]) SELECT [Id] FROM [Rules] ORDER BY [Id]
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924081644_PreserveLegacyScreenFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260924081644_PreserveLegacyScreenFields', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_InvoiceResponsibleId] nvarchar(200) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_InvoiceResponsibleName] nvarchar(250) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_ManagerId] nvarchar(200) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_ManagerName] nvarchar(250) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_RegionalManagerId] nvarchar(200) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_RegionalManagerName] nvarchar(250) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_SeniorId] nvarchar(200) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_SeniorName] nvarchar(250) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260924211245_JobResponsibles'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260924211245_JobResponsibles', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Rules]') AND [c].[name] = N'TemplateInvoiceId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Rules] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Rules] ALTER COLUMN [TemplateInvoiceId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Rules]') AND [c].[name] = N'Name');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Rules] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Rules] ALTER COLUMN [Name] nvarchar(200) COLLATE Latin1_General_100_CI_AS NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Rules]') AND [c].[name] = N'Data_TemplateInvoiceId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Rules] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [Rules] ALTER COLUMN [Data_TemplateInvoiceId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    ALTER TABLE [Rules] ADD [Company] nvarchar(150) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    ALTER TABLE [Rules] ADD [CreatedBy] nvarchar(200) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    CREATE TABLE [RuleInvoiceDetails] (
        [RuleInputBillingRuleId] uniqueidentifier NOT NULL,
        [Name] nvarchar(250) NOT NULL,
        [Company] nvarchar(max) NOT NULL,
        [CustomerCode] nvarchar(150) NOT NULL,
        [CustomerName] nvarchar(250) NOT NULL,
        [InvoiceDate] date NOT NULL,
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
        [PostalCountry] nvarchar(100) NOT NULL,
        [PostalCode] nvarchar(20) NOT NULL,
        [PostalCity] nvarchar(150) NOT NULL,
        [AdminVatPercent] decimal(28,8) NOT NULL,
        [AdminVatCode] nvarchar(15) NOT NULL,
        [BlockedExport] bit NOT NULL,
        [SendByPost] bit NOT NULL,
        [RecipientEmail] nvarchar(500) NOT NULL,
        [PostalAddress] nvarchar(500) NOT NULL,
        [Comment] nvarchar(4000) NOT NULL,
        CONSTRAINT [PK_RuleInvoiceDetails] PRIMARY KEY ([RuleInputBillingRuleId]),
        CONSTRAINT [FK_RuleInvoiceDetails_Rules_RuleInputBillingRuleId] FOREIGN KEY ([RuleInputBillingRuleId]) REFERENCES [Rules] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    CREATE TABLE [RuleFixedAdminCosts] (
        [Id] int NOT NULL IDENTITY,
        [JobNumber] nvarchar(20) NOT NULL,
        [BudgetCode] nvarchar(50) NOT NULL,
        [NetAmount] decimal(28,8) NOT NULL,
        [InvoiceInputRuleInputBillingRuleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RuleFixedAdminCosts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RuleFixedAdminCosts_RuleInvoiceDetails_InvoiceInputRuleInputBillingRuleId] FOREIGN KEY ([InvoiceInputRuleInputBillingRuleId]) REFERENCES [RuleInvoiceDetails] ([RuleInputBillingRuleId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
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
        [InvoiceInputRuleInputBillingRuleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RuleInvoiceLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RuleInvoiceLines_RuleInvoiceDetails_InvoiceInputRuleInputBillingRuleId] FOREIGN KEY ([InvoiceInputRuleInputBillingRuleId]) REFERENCES [RuleInvoiceDetails] ([RuleInputBillingRuleId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    UPDATE r
    SET r.[Company] = COALESCE(i.[Company], ''),
        r.[CreatedBy] = COALESCE(i.[CreatedBy], 'migration:standalone-rules')
    FROM [Rules] r LEFT JOIN [Invoices] i ON i.[Id] = r.[TemplateInvoiceId];

    INSERT INTO [RuleInvoiceDetails] ([RuleInputBillingRuleId], [Name], [Company], [CustomerCode], [CustomerName], [InvoiceDate], [PaymentDays], [FixedDueDate], [PeriodicSettlement], [PeriodStart], [PeriodEnd], [PerformanceDate], [Currency], [AgreementCurrency], [ExchangeRate], [LanguageCode], [HeaderText], [ServiceDescription], [CustomerDimension], [VatNumber], [EuVatNumber], [RegisteredAddress], [RegisteredPostCode], [VatPostingGroup], [InvoiceDeadline], [InvoiceType], [RecipientName], [RecipientPerson], [PostalCountry], [PostalCode], [PostalCity], [AdminVatPercent], [AdminVatCode], [BlockedExport], [SendByPost], [RecipientEmail], [PostalAddress], [Comment])
    SELECT r.[Id], r.[Name], d.[Company], d.[CustomerCode], d.[CustomerName], d.[InvoiceDate], d.[PaymentDays], d.[FixedDueDate], d.[PeriodicSettlement], d.[PeriodStart], d.[PeriodEnd], d.[PerformanceDate], d.[Currency], d.[AgreementCurrency], d.[ExchangeRate], d.[LanguageCode], d.[HeaderText], d.[ServiceDescription], d.[CustomerDimension], d.[VatNumber], d.[EuVatNumber], d.[RegisteredAddress], d.[RegisteredPostCode], d.[VatPostingGroup], d.[InvoiceDeadline], d.[InvoiceType], d.[RecipientName], d.[RecipientPerson], d.[PostalCountry], d.[PostalCode], d.[PostalCity], d.[AdminVatPercent], d.[AdminVatCode], d.[BlockedExport], d.[SendByPost], d.[RecipientEmail], d.[PostalAddress], d.[Comment]
    FROM [Rules] r JOIN [InvoiceDetails] d ON d.[InvoiceId] = r.[TemplateInvoiceId];

    INSERT INTO [RuleInvoiceLines] ([Kind], [JobNumber], [BudgetCode], [ResourceCode], [Description], [Unit], [Quantity], [UnitPrice], [VatPercent], [AdminPercent], [VatCode], [Currency], [ExchangeRate], [MergeGroup], [InvoiceInputRuleInputBillingRuleId])
    SELECT l.[Kind], l.[JobNumber], l.[BudgetCode], l.[ResourceCode], l.[Description], l.[Unit], l.[Quantity], l.[UnitPrice], l.[VatPercent], l.[AdminPercent], l.[VatCode], l.[Currency], l.[ExchangeRate], l.[MergeGroup], r.[Id]
    FROM [Rules] r JOIN [InvoiceLines] l ON l.[InvoiceInputInvoiceId] = r.[TemplateInvoiceId];

    INSERT INTO [RuleFixedAdminCosts] ([JobNumber], [BudgetCode], [NetAmount], [InvoiceInputRuleInputBillingRuleId])
    SELECT c.[JobNumber], c.[BudgetCode], c.[NetAmount], r.[Id]
    FROM [Rules] r JOIN [FixedAdminCosts] c ON c.[InvoiceInputInvoiceId] = r.[TemplateInvoiceId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Rules_Company_Name] ON [Rules] ([Company], [Name]) WHERE [Archived] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    CREATE INDEX [IX_RuleFixedAdminCosts_InvoiceInputRuleInputBillingRuleId] ON [RuleFixedAdminCosts] ([InvoiceInputRuleInputBillingRuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    CREATE INDEX [IX_RuleInvoiceLines_InvoiceInputRuleInputBillingRuleId] ON [RuleInvoiceLines] ([InvoiceInputRuleInputBillingRuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925020558_StandaloneRules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925020558_StandaloneRules', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
    DROP INDEX [IX_Invoices_Company_Name] ON [Invoices];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
    ALTER TABLE [Invoices] ADD [CustomerCode] nvarchar(150) COLLATE Latin1_General_100_CI_AS NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
    ALTER TABLE [Invoices] ADD [PerformanceDate] date NOT NULL DEFAULT '0001-01-01';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
    UPDATE invoice
    SET invoice.CustomerCode = COALESCE(details.CustomerCode, ''),
        invoice.PerformanceDate = COALESCE(details.PerformanceDate, invoice.InvoiceDate)
    FROM Invoices invoice
    LEFT JOIN InvoiceDetails details ON details.InvoiceId = invoice.Id;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Invoices_Company_CustomerCode_Name] ON [Invoices] ([Company], [CustomerCode], [Name]) WHERE [Archived] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
    CREATE INDEX [IX_AttachmentDrafts_ExpiresAt] ON [AttachmentDrafts] ([ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
    CREATE INDEX [IX_AttachmentDrafts_Owner_SetId] ON [AttachmentDrafts] ([Owner], [SetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925082322_InvoiceWorkflowCompletion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925082322_InvoiceWorkflowCompletion', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    ALTER TABLE [MasterData] ADD [LastSyncedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    ALTER TABLE [MasterData] ADD [SourceHash] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    ALTER TABLE [MasterData] ADD [SourceModifiedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    ALTER TABLE [MasterData] ADD [SourceSystem] nvarchar(100) NOT NULL DEFAULT N'Manual';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    ALTER TABLE [ExchangeRates] ADD [LastSyncedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    ALTER TABLE [ExchangeRates] ADD [SourceSystem] nvarchar(100) NOT NULL DEFAULT N'Manual';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    CREATE TABLE [ReferenceSyncErrors] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [Scope] nvarchar(200) NOT NULL,
        [SourceKey] nvarchar(250) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_ReferenceSyncErrors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReferenceSyncErrors_ReferenceSyncRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [ReferenceSyncRuns] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    CREATE INDEX [IX_ReferenceSyncErrors_RunId] ON [ReferenceSyncErrors] ([RunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    CREATE INDEX [IX_ReferenceSyncRuns_StartedAt] ON [ReferenceSyncRuns] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925110851_ReferenceDataSynchronization'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925110851_ReferenceDataSynchronization', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    ALTER TABLE [Forecasts] ADD [ExternalOperationId] nvarchar(200) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    ALTER TABLE [Forecasts] ADD [LastSyncedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    ALTER TABLE [Forecasts] ADD [SourceModifiedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    ALTER TABLE [Forecasts] ADD [SourceSystem] nvarchar(100) NOT NULL DEFAULT N'Manual';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    ALTER TABLE [Attachments] ADD [ExternalOperationId] nvarchar(200) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    ALTER TABLE [Attachments] ADD [SourceSystem] nvarchar(100) NOT NULL DEFAULT N'Manual';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    CREATE TABLE [IntegrationErrors] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [Area] nvarchar(100) NOT NULL,
        [OperationId] nvarchar(200) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        CONSTRAINT [PK_IntegrationErrors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IntegrationErrors_IntegrationRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [IntegrationRuns] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Forecasts_SourceSystem_ExternalOperationId] ON [Forecasts] ([SourceSystem], [ExternalOperationId]) WHERE [ExternalOperationId] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Attachments_SourceSystem_ExternalOperationId] ON [Attachments] ([SourceSystem], [ExternalOperationId]) WHERE [ExternalOperationId] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    CREATE INDEX [IX_IntegrationErrors_RunId] ON [IntegrationErrors] ([RunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    CREATE INDEX [IX_IntegrationRuns_StartedAt] ON [IntegrationRuns] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925135047_ExternalOperationsIntegration'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925135047_ExternalOperationsIntegration', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    DROP INDEX [IX_DispatchMessages_InvoiceId] ON [DispatchMessages];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    ALTER TABLE [DispatchMessages] ADD [IdempotencyKey] nvarchar(200) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    UPDATE [DispatchMessages] SET [IdempotencyKey] = N'legacy:' + replace(convert(nvarchar(36), [Id]), N'-', N'')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    ALTER TABLE [DispatchMessages] ADD [Kind] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    ALTER TABLE [DispatchMessages] ADD [LastAttemptAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    ALTER TABLE [DispatchMessages] ADD [LeaseOwner] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    ALTER TABLE [DispatchMessages] ADD [LeaseUntil] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    ALTER TABLE [DispatchMessages] ADD [NextAttemptAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    ALTER TABLE [DispatchMessages] ADD [ProviderMessageId] nvarchar(250) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DispatchMessages_IdempotencyKey] ON [DispatchMessages] ([IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    CREATE INDEX [IX_DispatchMessages_InvoiceId] ON [DispatchMessages] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    CREATE INDEX [IX_DispatchMessages_State_NextAttemptAt_LeaseUntil] ON [DispatchMessages] ([State], [NextAttemptAt], [LeaseUntil]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140654_ReliableEmailDelivery'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925140654_ReliableEmailDelivery', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140935_BackgroundGenerationLease'
)
BEGIN
    CREATE TABLE [BackgroundLeases] (
        [Name] nvarchar(100) NOT NULL,
        [Owner] nvarchar(100) NULL,
        [LeaseUntil] datetimeoffset NULL,
        CONSTRAINT [PK_BackgroundLeases] PRIMARY KEY ([Name])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140935_BackgroundGenerationLease'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Name', N'LeaseUntil', N'Owner') AND [object_id] = OBJECT_ID(N'[BackgroundLeases]'))
        SET IDENTITY_INSERT [BackgroundLeases] ON;
    EXEC(N'INSERT INTO [BackgroundLeases] ([Name], [LeaseUntil], [Owner])
    VALUES (N''generation'', NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Name', N'LeaseUntil', N'Owner') AND [object_id] = OBJECT_ID(N'[BackgroundLeases]'))
        SET IDENTITY_INSERT [BackgroundLeases] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925140935_BackgroundGenerationLease'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925140935_BackgroundGenerationLease', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
    CREATE TABLE [LegacyImportErrors] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [LegacyId] nvarchar(250) NOT NULL,
        [Message] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_LegacyImportErrors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LegacyImportErrors_LegacyImportRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [LegacyImportRuns] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
    CREATE TABLE [LegacyImportMappings] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [PackageId] nvarchar(200) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [LegacyId] nvarchar(250) NOT NULL,
        [TargetId] uniqueidentifier NOT NULL,
        [SourceHash] nvarchar(64) NOT NULL,
        [ImportedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_LegacyImportMappings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LegacyImportMappings_LegacyImportRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [LegacyImportRuns] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
    CREATE INDEX [IX_LegacyImportErrors_RunId] ON [LegacyImportErrors] ([RunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
    CREATE UNIQUE INDEX [IX_LegacyImportMappings_PackageId_EntityType_LegacyId] ON [LegacyImportMappings] ([PackageId], [EntityType], [LegacyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
    CREATE INDEX [IX_LegacyImportMappings_RunId] ON [LegacyImportMappings] ([RunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
    CREATE INDEX [IX_LegacyImportMappings_TargetId] ON [LegacyImportMappings] ([TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
    CREATE INDEX [IX_LegacyImportRuns_StartedAt] ON [LegacyImportRuns] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925150240_LegacyImportTracking'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925150240_LegacyImportTracking', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DROP INDEX [IX_Rules_Company_Name] ON [Rules];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DROP INDEX [IX_Invoices_Company_CustomerCode_Name] ON [Invoices];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Rules]') AND [c].[name] = N'Name');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Rules] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Rules] ALTER COLUMN [Name] nvarchar(250) COLLATE Latin1_General_100_CI_AS NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Rules]') AND [c].[name] = N'Data_Name');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Rules] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [Rules] ALTER COLUMN [Data_Name] nvarchar(250) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RuleInvoiceDetails]') AND [c].[name] = N'PostalCountry');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [RuleInvoiceDetails] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [RuleInvoiceDetails] ALTER COLUMN [PostalCountry] nvarchar(150) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RuleInvoiceDetails]') AND [c].[name] = N'PostalCode');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [RuleInvoiceDetails] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [RuleInvoiceDetails] ALTER COLUMN [PostalCode] nvarchar(100) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RuleInvoiceDetails]') AND [c].[name] = N'Comment');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [RuleInvoiceDetails] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [RuleInvoiceDetails] ALTER COLUMN [Comment] nvarchar(max) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DECLARE @var8 nvarchar(max);
    SELECT @var8 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[InvoiceDetails]') AND [c].[name] = N'PostalCountry');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [InvoiceDetails] DROP CONSTRAINT ' + @var8 + ';');
    ALTER TABLE [InvoiceDetails] ALTER COLUMN [PostalCountry] nvarchar(150) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DECLARE @var9 nvarchar(max);
    SELECT @var9 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[InvoiceDetails]') AND [c].[name] = N'PostalCode');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [InvoiceDetails] DROP CONSTRAINT ' + @var9 + ';');
    ALTER TABLE [InvoiceDetails] ALTER COLUMN [PostalCode] nvarchar(100) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    DECLARE @var10 nvarchar(max);
    SELECT @var10 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[InvoiceDetails]') AND [c].[name] = N'Comment');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [InvoiceDetails] DROP CONSTRAINT ' + @var10 + ';');
    ALTER TABLE [InvoiceDetails] ALTER COLUMN [Comment] nvarchar(max) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Rules_Company_Name] ON [Rules] ([Company], [Name]) WHERE [Archived] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Invoices_Company_CustomerCode_Name] ON [Invoices] ([Company], [CustomerCode], [Name]) WHERE [Archived] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925152021_LegacyDataCompatibility'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925152021_LegacyDataCompatibility', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925223314_LegacyAuthenticationProfiles'
)
BEGIN
    CREATE TABLE [UserProfiles] (
        [Subject] nvarchar(100) NOT NULL,
        [DisplayName] nvarchar(250) NOT NULL,
        [UserName] nvarchar(150) NOT NULL,
        [Email] nvarchar(250) NOT NULL,
        [Role] int NOT NULL,
        [LegacyUserType] int NOT NULL,
        [LegacyStaffRole] nvarchar(50) NOT NULL,
        [IsRegisteredOverride] bit NOT NULL,
        [LastSyncedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_UserProfiles] PRIMARY KEY ([Subject])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925223314_LegacyAuthenticationProfiles'
)
BEGIN
    CREATE INDEX [IX_UserProfiles_UserName] ON [UserProfiles] ([UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260925223314_LegacyAuthenticationProfiles'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260925223314_LegacyAuthenticationProfiles', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926015913_InvoiceEditorParity'
)
BEGIN
    ALTER TABLE [RuleInvoiceDetails] ADD [AdminMergeGroup] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926015913_InvoiceEditorParity'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [AdminMergeGroup] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926015913_InvoiceEditorParity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260926015913_InvoiceEditorParity', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926225838_BillingDetailsParity'
)
BEGIN
    ALTER TABLE [RuleInvoiceDetails] ADD [PaymentTermCode] nvarchar(50) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926225838_BillingDetailsParity'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [PaymentTermCode] nvarchar(50) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926225838_BillingDetailsParity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260926225838_BillingDetailsParity', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930094336_InvoiceBodyForecastParity'
)
BEGIN
    ALTER TABLE [RuleInvoiceDetails] ADD [ForecastAccepted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930094336_InvoiceBodyForecastParity'
)
BEGIN
    ALTER TABLE [MasterData] ADD [Data_JobCategory] nvarchar(50) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930094336_InvoiceBodyForecastParity'
)
BEGIN
    ALTER TABLE [InvoiceDetails] ADD [ForecastAccepted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930094336_InvoiceBodyForecastParity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260930094336_InvoiceBodyForecastParity', N'10.0.9');
END;

COMMIT;
GO

