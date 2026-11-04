-- Generated offline. No connection was opened.
-- New empty database only; NOT an upgrade script for the legacy database.
-- Tables, keys and indexes only. Application code owns all business rules.

CREATE TABLE "ApplicationAuditLogs" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ApplicationAuditLogs" PRIMARY KEY AUTOINCREMENT,
    "At" TEXT NOT NULL,
    "Actor" TEXT NOT NULL,
    "ActorName" TEXT NOT NULL,
    "Method" TEXT NOT NULL,
    "Path" TEXT NOT NULL,
    "Action" TEXT NOT NULL,
    "TargetType" TEXT NOT NULL,
    "TargetId" TEXT NOT NULL,
    "StatusCode" INTEGER NOT NULL,
    "DurationMs" INTEGER NOT NULL
);


CREATE TABLE "AttachmentDrafts" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_AttachmentDrafts" PRIMARY KEY,
    "SetId" TEXT NOT NULL,
    "Owner" TEXT NOT NULL,
    "FileName" TEXT NOT NULL,
    "ContentType" TEXT NOT NULL,
    "Content" BLOB NOT NULL,
    "Length" INTEGER NOT NULL,
    "Sha256" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "ExpiresAt" TEXT NOT NULL
);


CREATE TABLE "BackgroundLeases" (
    "Name" TEXT NOT NULL CONSTRAINT "PK_BackgroundLeases" PRIMARY KEY,
    "Owner" TEXT NULL,
    "LeaseUntil" TEXT NULL
);


CREATE TABLE "ExchangeRates" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_ExchangeRates" PRIMARY KEY,
    "Company" TEXT NOT NULL,
    "Currency" TEXT NOT NULL,
    "Date" TEXT NOT NULL,
    "HufPerUnit" TEXT NOT NULL,
    "SourceSystem" TEXT NOT NULL,
    "LastSyncedAt" TEXT NULL
);


CREATE TABLE "ExportBatches" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_ExportBatches" PRIMARY KEY,
    "FileName" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "Actor" TEXT NOT NULL,
    "InvoiceCount" INTEGER NOT NULL,
    "Sha256" TEXT NOT NULL,
    "Content" BLOB NOT NULL
);


CREATE TABLE "Forecasts" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Forecasts" PRIMARY KEY,
    "Data_Company" TEXT NOT NULL,
    "Data_JobNumber" TEXT NOT NULL,
    "Data_ResourceCode" INTEGER NOT NULL,
    "Data_Month" TEXT NOT NULL,
    "Data_Currency" TEXT NOT NULL,
    "Data_Amount" TEXT NOT NULL,
    "Data_ActualAmount" TEXT NOT NULL,
    "SourceSystem" TEXT NOT NULL,
    "ExternalOperationId" TEXT NOT NULL,
    "SourceModifiedAt" TEXT NULL,
    "LastSyncedAt" TEXT NULL
);


CREATE TABLE "GenerationRuns" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_GenerationRuns" PRIMARY KEY,
    "StartedAt" TEXT NOT NULL,
    "CompletedAt" TEXT NULL,
    "AsOf" TEXT NOT NULL,
    "Trigger" TEXT NOT NULL,
    "Actor" TEXT NOT NULL,
    "Status" INTEGER NOT NULL,
    "GeneratedCount" INTEGER NOT NULL,
    "Error" TEXT NOT NULL
);


CREATE TABLE "IntegrationRuns" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_IntegrationRuns" PRIMARY KEY,
    "SourceSystem" TEXT NOT NULL,
    "Status" INTEGER NOT NULL,
    "StartedAt" TEXT NOT NULL,
    "CompletedAt" TEXT NULL,
    "LedgerCompleted" INTEGER NOT NULL,
    "DocumentsAttached" INTEGER NOT NULL,
    "PlanningUpserted" INTEGER NOT NULL,
    "Unchanged" INTEGER NOT NULL,
    "Errors" INTEGER NOT NULL,
    "Message" TEXT NOT NULL
);


CREATE TABLE "JobAccess" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_JobAccess" PRIMARY KEY,
    "Subject" TEXT NOT NULL,
    "Company" TEXT NOT NULL,
    "JobNumber" TEXT NOT NULL,
    "CanEdit" INTEGER NOT NULL
);


CREATE TABLE "LegacyImportRuns" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_LegacyImportRuns" PRIMARY KEY,
    "PackageId" TEXT NOT NULL,
    "PackageHash" TEXT NOT NULL,
    "Status" INTEGER NOT NULL,
    "StartedAt" TEXT NOT NULL,
    "CompletedAt" TEXT NULL,
    "Imported" INTEGER NOT NULL,
    "Unchanged" INTEGER NOT NULL,
    "Errors" INTEGER NOT NULL,
    "Checkpoint" TEXT NOT NULL,
    "Message" TEXT NOT NULL
);


CREATE TABLE "MasterData" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_MasterData" PRIMARY KEY,
    "Version" INTEGER NOT NULL,
    "Data_Kind" INTEGER NOT NULL,
    "Data_Company" TEXT NOT NULL,
    "Data_Code" TEXT NOT NULL,
    "Data_Name" TEXT NOT NULL,
    "Data_Address" TEXT NOT NULL,
    "Data_CustomerCode" TEXT NOT NULL,
    "Data_JobCategory" TEXT NOT NULL,
    "Data_VatNumber" TEXT NOT NULL,
    "Data_EuVatNumber" TEXT NOT NULL,
    "Data_PostCode" TEXT NOT NULL,
    "Data_LanguageCode" TEXT NOT NULL,
    "Data_VatPostingGroup" TEXT NOT NULL,
    "Data_CustomerDimension" TEXT NOT NULL,
    "Data_PaymentTerm" TEXT NOT NULL,
    "Data_NumericValue" TEXT NULL,
    "Data_Active" INTEGER NOT NULL,
    "Data_ManagerId" TEXT NOT NULL,
    "Data_ManagerName" TEXT NOT NULL,
    "Data_RegionalManagerId" TEXT NOT NULL,
    "Data_RegionalManagerName" TEXT NOT NULL,
    "Data_SeniorId" TEXT NOT NULL,
    "Data_SeniorName" TEXT NOT NULL,
    "Data_InvoiceResponsibleId" TEXT NOT NULL,
    "Data_InvoiceResponsibleName" TEXT NOT NULL,
    "SourceSystem" TEXT NOT NULL,
    "SourceHash" TEXT NOT NULL,
    "SourceModifiedAt" TEXT NULL,
    "LastSyncedAt" TEXT NULL
);


CREATE TABLE "ReferenceSyncRuns" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_ReferenceSyncRuns" PRIMARY KEY,
    "SourceSystem" TEXT NOT NULL,
    "Status" INTEGER NOT NULL,
    "StartedAt" TEXT NOT NULL,
    "CompletedAt" TEXT NULL,
    "Inserted" INTEGER NOT NULL,
    "Updated" INTEGER NOT NULL,
    "Inactivated" INTEGER NOT NULL,
    "Unchanged" INTEGER NOT NULL,
    "Errors" INTEGER NOT NULL,
    "Message" TEXT NOT NULL
);


CREATE TABLE "UserProfiles" (
    "Subject" TEXT NOT NULL CONSTRAINT "PK_UserProfiles" PRIMARY KEY,
    "DisplayName" TEXT NOT NULL,
    "UserName" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "Role" INTEGER NOT NULL,
    "LegacyUserType" INTEGER NOT NULL,
    "LegacyStaffRole" TEXT NOT NULL,
    "IsRegisteredOverride" INTEGER NOT NULL,
    "RoleManagedManually" INTEGER NOT NULL,
    "LastSyncedAt" TEXT NOT NULL
);


CREATE TABLE "IntegrationErrors" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_IntegrationErrors" PRIMARY KEY,
    "RunId" TEXT NOT NULL,
    "Area" TEXT NOT NULL,
    "OperationId" TEXT NOT NULL,
    "Message" TEXT NOT NULL,
    CONSTRAINT "FK_IntegrationErrors_IntegrationRuns_RunId" FOREIGN KEY ("RunId") REFERENCES "IntegrationRuns" ("Id") ON DELETE CASCADE
);


CREATE TABLE "LegacyImportErrors" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_LegacyImportErrors" PRIMARY KEY,
    "RunId" TEXT NOT NULL,
    "EntityType" TEXT NOT NULL,
    "LegacyId" TEXT NOT NULL,
    "Message" TEXT NOT NULL,
    CONSTRAINT "FK_LegacyImportErrors_LegacyImportRuns_RunId" FOREIGN KEY ("RunId") REFERENCES "LegacyImportRuns" ("Id") ON DELETE CASCADE
);


CREATE TABLE "LegacyImportMappings" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_LegacyImportMappings" PRIMARY KEY,
    "RunId" TEXT NOT NULL,
    "PackageId" TEXT NOT NULL,
    "EntityType" TEXT NOT NULL,
    "LegacyId" TEXT NOT NULL,
    "TargetId" TEXT NOT NULL,
    "TargetLegacyId" INTEGER NULL,
    "SourceHash" TEXT NOT NULL,
    "ImportedAt" TEXT NOT NULL,
    CONSTRAINT "FK_LegacyImportMappings_LegacyImportRuns_RunId" FOREIGN KEY ("RunId") REFERENCES "LegacyImportRuns" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "ReferenceSyncErrors" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_ReferenceSyncErrors" PRIMARY KEY,
    "RunId" TEXT NOT NULL,
    "Scope" TEXT NOT NULL,
    "SourceKey" TEXT NOT NULL,
    "Message" TEXT NOT NULL,
    CONSTRAINT "FK_ReferenceSyncErrors_ReferenceSyncRuns_RunId" FOREIGN KEY ("RunId") REFERENCES "ReferenceSyncRuns" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Attachments" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Attachments" PRIMARY KEY,
    "InvoiceId" INTEGER NOT NULL,
    "FileName" TEXT NOT NULL,
    "ContentType" TEXT NOT NULL,
    "Content" BLOB NOT NULL,
    "Length" INTEGER NOT NULL,
    "Sha256" TEXT NOT NULL,
    "UploadedAt" TEXT NOT NULL,
    "UploadedBy" TEXT NOT NULL,
    "SourceSystem" TEXT NOT NULL,
    "ExternalOperationId" TEXT NOT NULL,
    CONSTRAINT "FK_Attachments_Invoices_InvoiceId" FOREIGN KEY ("InvoiceId") REFERENCES "Invoices" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "AuditEntry" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_AuditEntry" PRIMARY KEY,
    "InvoiceId" INTEGER NOT NULL,
    "At" TEXT NOT NULL,
    "Actor" TEXT NOT NULL,
    "Action" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Snapshot" TEXT NOT NULL,
    CONSTRAINT "FK_AuditEntry_Invoices_InvoiceId" FOREIGN KEY ("InvoiceId") REFERENCES "Invoices" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "DispatchMessages" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_DispatchMessages" PRIMARY KEY,
    "InvoiceId" INTEGER NOT NULL,
    "Recipient" TEXT NOT NULL,
    "Subject" TEXT NOT NULL,
    "Body" TEXT NOT NULL,
    "Kind" INTEGER NOT NULL,
    "IdempotencyKey" TEXT NOT NULL,
    "State" INTEGER NOT NULL,
    "Attempts" INTEGER NOT NULL,
    "LastError" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "LastAttemptAt" TEXT NULL,
    "NextAttemptAt" TEXT NULL,
    "LeaseOwner" TEXT NULL,
    "LeaseUntil" TEXT NULL,
    "ProviderMessageId" TEXT NULL,
    "SentAt" TEXT NULL,
    "Version" INTEGER NOT NULL,
    CONSTRAINT "FK_DispatchMessages_Invoices_InvoiceId" FOREIGN KEY ("InvoiceId") REFERENCES "Invoices" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "FixedAdminCosts" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_FixedAdminCosts" PRIMARY KEY AUTOINCREMENT,
    "JobNumber" TEXT NOT NULL,
    "BudgetCode" TEXT NOT NULL,
    "NetAmount" TEXT NOT NULL,
    "InvoiceInputInvoiceId" INTEGER NOT NULL,
    CONSTRAINT "FK_FixedAdminCosts_InvoiceDetails_InvoiceInputInvoiceId" FOREIGN KEY ("InvoiceInputInvoiceId") REFERENCES "InvoiceDetails" ("InvoiceId") ON DELETE CASCADE
);


CREATE TABLE "InvoiceCorrections" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_InvoiceCorrections" PRIMARY KEY,
    "OriginalInvoiceId" INTEGER NOT NULL,
    "StornoInvoiceId" INTEGER NOT NULL,
    "NewInvoiceId" INTEGER NULL,
    CONSTRAINT "FK_InvoiceCorrections_Invoices_NewInvoiceId" FOREIGN KEY ("NewInvoiceId") REFERENCES "Invoices" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_InvoiceCorrections_Invoices_OriginalInvoiceId" FOREIGN KEY ("OriginalInvoiceId") REFERENCES "Invoices" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_InvoiceCorrections_Invoices_StornoInvoiceId" FOREIGN KEY ("StornoInvoiceId") REFERENCES "Invoices" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "InvoiceDetails" (
    "InvoiceId" INTEGER NOT NULL CONSTRAINT "PK_InvoiceDetails" PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "Company" TEXT NOT NULL,
    "CustomerCode" TEXT NOT NULL,
    "CustomerName" TEXT NOT NULL,
    "InvoiceDate" TEXT NOT NULL,
    "PaymentTermCode" TEXT NOT NULL,
    "PaymentDays" INTEGER NOT NULL,
    "FixedDueDate" TEXT NULL,
    "PeriodicSettlement" INTEGER NOT NULL,
    "PeriodStart" TEXT NULL,
    "PeriodEnd" TEXT NULL,
    "PerformanceDate" TEXT NULL,
    "Currency" TEXT NOT NULL,
    "AgreementCurrency" TEXT NOT NULL,
    "ExchangeRate" TEXT NOT NULL,
    "LanguageCode" TEXT NOT NULL,
    "HeaderText" TEXT NOT NULL,
    "ServiceDescription" TEXT NOT NULL,
    "CustomerDimension" TEXT NOT NULL,
    "VatNumber" TEXT NOT NULL,
    "EuVatNumber" TEXT NOT NULL,
    "RegisteredAddress" TEXT NOT NULL,
    "RegisteredPostCode" TEXT NOT NULL,
    "VatPostingGroup" TEXT NOT NULL,
    "InvoiceDeadline" TEXT NULL,
    "InvoiceType" TEXT NOT NULL,
    "RecipientName" TEXT NOT NULL,
    "RecipientPerson" TEXT NOT NULL,
    "PostalCountry" TEXT NOT NULL,
    "PostalCode" TEXT NOT NULL,
    "PostalCity" TEXT NOT NULL,
    "AdminVatPercent" TEXT NOT NULL,
    "AdminVatCode" TEXT NOT NULL,
    "AdminMergeGroup" INTEGER NOT NULL,
    "BlockedExport" INTEGER NOT NULL,
    "ForecastAccepted" INTEGER NOT NULL,
    "SendByPost" INTEGER NOT NULL,
    "SendEmailCentrally" INTEGER NOT NULL,
    "RecipientEmail" TEXT NOT NULL,
    "PostalAddress" TEXT NOT NULL,
    "Comment" TEXT NOT NULL,
    CONSTRAINT "FK_InvoiceDetails_Invoices_InvoiceId" FOREIGN KEY ("InvoiceId") REFERENCES "Invoices" ("Id") ON DELETE CASCADE
);


CREATE TABLE "InvoiceLines" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_InvoiceLines" PRIMARY KEY AUTOINCREMENT,
    "Kind" INTEGER NOT NULL,
    "JobNumber" TEXT NOT NULL,
    "BudgetCode" TEXT NOT NULL,
    "ResourceCode" INTEGER NOT NULL,
    "Description" TEXT NOT NULL,
    "Unit" TEXT NOT NULL,
    "Quantity" TEXT NOT NULL,
    "UnitPrice" TEXT NOT NULL,
    "VatPercent" TEXT NOT NULL,
    "AdminPercent" TEXT NOT NULL,
    "VatCode" TEXT NOT NULL,
    "Currency" TEXT NULL,
    "ExchangeRate" TEXT NULL,
    "MergeGroup" INTEGER NOT NULL,
    "InvoiceInputInvoiceId" INTEGER NOT NULL,
    CONSTRAINT "FK_InvoiceLines_InvoiceDetails_InvoiceInputInvoiceId" FOREIGN KEY ("InvoiceInputInvoiceId") REFERENCES "InvoiceDetails" ("InvoiceId") ON DELETE CASCADE
);


CREATE TABLE "Invoices" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Invoices" PRIMARY KEY AUTOINCREMENT,
    "Version" INTEGER NOT NULL,
    "Name" TEXT COLLATE NOCASE NOT NULL,
    "CustomerName" TEXT NOT NULL,
    "CustomerCode" TEXT COLLATE NOCASE NOT NULL,
    "Company" TEXT NOT NULL,
    "InvoiceDate" TEXT NOT NULL,
    "PerformanceDate" TEXT NOT NULL,
    "Currency" TEXT NOT NULL,
    "Status" INTEGER NOT NULL,
    "Archived" INTEGER NOT NULL,
    "SendByPost" INTEGER NOT NULL,
    "Posted" INTEGER NOT NULL,
    "RuleId" INTEGER NULL,
    "GenerationKey" TEXT NOT NULL,
    "Totals" TEXT NOT NULL,
    "CalculationVersion" TEXT NOT NULL,
    "CreatedBy" TEXT NOT NULL,
    "ExternalId" TEXT NOT NULL,
    "DocumentNumber" TEXT NOT NULL,
    "FormType" INTEGER NOT NULL,
    "OriginalInvoiceNumber" TEXT NOT NULL,
    "InvoiceReceivedByCustomer" INTEGER NULL,
    "ReasonOfModification" TEXT NOT NULL,
    "ExportBatchId" TEXT NULL,
    CONSTRAINT "FK_Invoices_ExportBatches_ExportBatchId" FOREIGN KEY ("ExportBatchId") REFERENCES "ExportBatches" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Invoices_Rules_RuleId" FOREIGN KEY ("RuleId") REFERENCES "Rules" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "Rules" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Rules" PRIMARY KEY AUTOINCREMENT,
    "Version" INTEGER NOT NULL,
    "Name" TEXT COLLATE NOCASE NOT NULL,
    "Company" TEXT NOT NULL,
    "CreatedBy" TEXT NOT NULL,
    "TemplateInvoiceId" INTEGER NULL,
    "Data_Name" TEXT NOT NULL,
    "Data_TemplateInvoiceId" INTEGER NULL,
    "Data_StartDate" TEXT NOT NULL,
    "Data_EndDate" TEXT NULL,
    "Data_InvoiceDay" INTEGER NOT NULL,
    "Data_FrequencyMonths" INTEGER NOT NULL,
    "Data_CreateDaysBefore" INTEGER NOT NULL,
    "Data_Active" INTEGER NOT NULL,
    "Data_UseLegacyCalendar" INTEGER NOT NULL,
    "Data_FixedInvoice" INTEGER NOT NULL,
    "Data_LegacyFrequencyId" INTEGER NOT NULL,
    "Data_InvoiceMonth" INTEGER NOT NULL,
    "Data_DeadlineFlag" INTEGER NOT NULL,
    "Archived" INTEGER NOT NULL,
    CONSTRAINT "FK_Rules_Invoices_TemplateInvoiceId" FOREIGN KEY ("TemplateInvoiceId") REFERENCES "Invoices" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "RuleHistory" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_RuleHistory" PRIMARY KEY,
    "RuleId" INTEGER NOT NULL,
    "At" TEXT NOT NULL,
    "Actor" TEXT NOT NULL,
    "Action" TEXT NOT NULL,
    "Snapshot" TEXT NOT NULL,
    CONSTRAINT "FK_RuleHistory_Rules_RuleId" FOREIGN KEY ("RuleId") REFERENCES "Rules" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "RuleInvoiceDetails" (
    "RuleInputBillingRuleId" INTEGER NOT NULL CONSTRAINT "PK_RuleInvoiceDetails" PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "Company" TEXT NOT NULL,
    "CustomerCode" TEXT NOT NULL,
    "CustomerName" TEXT NOT NULL,
    "InvoiceDate" TEXT NOT NULL,
    "PaymentTermCode" TEXT NOT NULL,
    "PaymentDays" INTEGER NOT NULL,
    "FixedDueDate" TEXT NULL,
    "PeriodicSettlement" INTEGER NOT NULL,
    "PeriodStart" TEXT NULL,
    "PeriodEnd" TEXT NULL,
    "PerformanceDate" TEXT NULL,
    "Currency" TEXT NOT NULL,
    "AgreementCurrency" TEXT NOT NULL,
    "ExchangeRate" TEXT NOT NULL,
    "LanguageCode" TEXT NOT NULL,
    "HeaderText" TEXT NOT NULL,
    "ServiceDescription" TEXT NOT NULL,
    "CustomerDimension" TEXT NOT NULL,
    "VatNumber" TEXT NOT NULL,
    "EuVatNumber" TEXT NOT NULL,
    "RegisteredAddress" TEXT NOT NULL,
    "RegisteredPostCode" TEXT NOT NULL,
    "VatPostingGroup" TEXT NOT NULL,
    "InvoiceDeadline" TEXT NULL,
    "InvoiceType" TEXT NOT NULL,
    "RecipientName" TEXT NOT NULL,
    "RecipientPerson" TEXT NOT NULL,
    "PostalCountry" TEXT NOT NULL,
    "PostalCode" TEXT NOT NULL,
    "PostalCity" TEXT NOT NULL,
    "AdminVatPercent" TEXT NOT NULL,
    "AdminVatCode" TEXT NOT NULL,
    "AdminMergeGroup" INTEGER NOT NULL,
    "BlockedExport" INTEGER NOT NULL,
    "ForecastAccepted" INTEGER NOT NULL,
    "SendByPost" INTEGER NOT NULL,
    "SendEmailCentrally" INTEGER NOT NULL,
    "RecipientEmail" TEXT NOT NULL,
    "PostalAddress" TEXT NOT NULL,
    "Comment" TEXT NOT NULL,
    CONSTRAINT "FK_RuleInvoiceDetails_Rules_RuleInputBillingRuleId" FOREIGN KEY ("RuleInputBillingRuleId") REFERENCES "Rules" ("Id") ON DELETE CASCADE
);


CREATE TABLE "RuleJobs" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_RuleJobs" PRIMARY KEY,
    "RuleId" INTEGER NOT NULL,
    "JobNumber" TEXT NOT NULL,
    "LegacyJobId" INTEGER NULL,
    "Obsolete" INTEGER NOT NULL,
    "ValidFrom" TEXT NOT NULL,
    "ValidTo" TEXT NULL,
    "CreatedBy" TEXT NOT NULL,
    "ModifiedBy" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "ModifiedAt" TEXT NOT NULL,
    CONSTRAINT "FK_RuleJobs_Rules_RuleId" FOREIGN KEY ("RuleId") REFERENCES "Rules" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "RuleStatuses" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_RuleStatuses" PRIMARY KEY,
    "RuleId" INTEGER NOT NULL,
    "Active" INTEGER NOT NULL,
    "EffectiveFrom" TEXT NOT NULL,
    "Sequence" INTEGER NOT NULL,
    "Reason" TEXT NOT NULL,
    CONSTRAINT "FK_RuleStatuses_Rules_RuleId" FOREIGN KEY ("RuleId") REFERENCES "Rules" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "RuleFixedAdminCosts" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_RuleFixedAdminCosts" PRIMARY KEY AUTOINCREMENT,
    "JobNumber" TEXT NOT NULL,
    "BudgetCode" TEXT NOT NULL,
    "NetAmount" TEXT NOT NULL,
    "InvoiceInputRuleInputBillingRuleId" INTEGER NOT NULL,
    CONSTRAINT "FK_RuleFixedAdminCosts_RuleInvoiceDetails_InvoiceInputRuleInputBillingRuleId" FOREIGN KEY ("InvoiceInputRuleInputBillingRuleId") REFERENCES "RuleInvoiceDetails" ("RuleInputBillingRuleId") ON DELETE CASCADE
);


CREATE TABLE "RuleInvoiceLines" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_RuleInvoiceLines" PRIMARY KEY AUTOINCREMENT,
    "Kind" INTEGER NOT NULL,
    "JobNumber" TEXT NOT NULL,
    "BudgetCode" TEXT NOT NULL,
    "ResourceCode" INTEGER NOT NULL,
    "Description" TEXT NOT NULL,
    "Unit" TEXT NOT NULL,
    "Quantity" TEXT NOT NULL,
    "UnitPrice" TEXT NOT NULL,
    "VatPercent" TEXT NOT NULL,
    "AdminPercent" TEXT NOT NULL,
    "VatCode" TEXT NOT NULL,
    "Currency" TEXT NULL,
    "ExchangeRate" TEXT NULL,
    "MergeGroup" INTEGER NOT NULL,
    "InvoiceInputRuleInputBillingRuleId" INTEGER NOT NULL,
    CONSTRAINT "FK_RuleInvoiceLines_RuleInvoiceDetails_InvoiceInputRuleInputBillingRuleId" FOREIGN KEY ("InvoiceInputRuleInputBillingRuleId") REFERENCES "RuleInvoiceDetails" ("RuleInputBillingRuleId") ON DELETE CASCADE
);


CREATE TABLE "RuleJobHistory" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_RuleJobHistory" PRIMARY KEY,
    "RuleJobId" TEXT NOT NULL,
    "RuleId" INTEGER NOT NULL,
    "JobNumber" TEXT NOT NULL,
    "Obsolete" INTEGER NOT NULL,
    "ValidFrom" TEXT NOT NULL,
    "ValidTo" TEXT NULL,
    "Actor" TEXT NOT NULL,
    "At" TEXT NOT NULL,
    CONSTRAINT "FK_RuleJobHistory_RuleJobs_RuleJobId" FOREIGN KEY ("RuleJobId") REFERENCES "RuleJobs" ("Id") ON DELETE RESTRICT
);


INSERT INTO "BackgroundLeases" ("Name", "LeaseUntil", "Owner")
VALUES ('generation', NULL, NULL);
SELECT changes();



CREATE INDEX "IX_ApplicationAuditLogs_At" ON "ApplicationAuditLogs" ("At");


CREATE INDEX "IX_ApplicationAuditLogs_TargetType_TargetId_At" ON "ApplicationAuditLogs" ("TargetType", "TargetId", "At");


CREATE INDEX "IX_AttachmentDrafts_ExpiresAt" ON "AttachmentDrafts" ("ExpiresAt");


CREATE INDEX "IX_AttachmentDrafts_Owner_SetId" ON "AttachmentDrafts" ("Owner", "SetId");


CREATE INDEX "IX_Attachments_InvoiceId" ON "Attachments" ("InvoiceId");


CREATE UNIQUE INDEX "IX_Attachments_SourceSystem_ExternalOperationId" ON "Attachments" ("SourceSystem", "ExternalOperationId") WHERE "ExternalOperationId" <> '';


CREATE INDEX "IX_AuditEntry_InvoiceId" ON "AuditEntry" ("InvoiceId");


CREATE UNIQUE INDEX "IX_DispatchMessages_IdempotencyKey" ON "DispatchMessages" ("IdempotencyKey");


CREATE INDEX "IX_DispatchMessages_InvoiceId" ON "DispatchMessages" ("InvoiceId");


CREATE INDEX "IX_DispatchMessages_State_NextAttemptAt_LeaseUntil" ON "DispatchMessages" ("State", "NextAttemptAt", "LeaseUntil");


CREATE UNIQUE INDEX "IX_ExchangeRates_Company_Currency_Date" ON "ExchangeRates" ("Company", "Currency", "Date");


CREATE INDEX "IX_FixedAdminCosts_InvoiceInputInvoiceId" ON "FixedAdminCosts" ("InvoiceInputInvoiceId");


CREATE UNIQUE INDEX "IX_Forecasts_Data_Company_Data_JobNumber_Data_ResourceCode_Data_Month_Data_Currency" ON "Forecasts" ("Data_Company", "Data_JobNumber", "Data_ResourceCode", "Data_Month", "Data_Currency");


CREATE UNIQUE INDEX "IX_Forecasts_SourceSystem_ExternalOperationId" ON "Forecasts" ("SourceSystem", "ExternalOperationId") WHERE "ExternalOperationId" <> '';


CREATE INDEX "IX_GenerationRuns_StartedAt" ON "GenerationRuns" ("StartedAt");


CREATE INDEX "IX_IntegrationErrors_RunId" ON "IntegrationErrors" ("RunId");


CREATE INDEX "IX_IntegrationRuns_StartedAt" ON "IntegrationRuns" ("StartedAt");


CREATE UNIQUE INDEX "IX_InvoiceCorrections_NewInvoiceId" ON "InvoiceCorrections" ("NewInvoiceId");


CREATE UNIQUE INDEX "IX_InvoiceCorrections_OriginalInvoiceId" ON "InvoiceCorrections" ("OriginalInvoiceId");


CREATE UNIQUE INDEX "IX_InvoiceCorrections_StornoInvoiceId" ON "InvoiceCorrections" ("StornoInvoiceId");


CREATE INDEX "IX_InvoiceLines_InvoiceInputInvoiceId" ON "InvoiceLines" ("InvoiceInputInvoiceId");


CREATE INDEX "IX_Invoices_Archived_InvoiceDate" ON "Invoices" ("Archived", "InvoiceDate");


CREATE INDEX "IX_Invoices_Company_CustomerCode_Name" ON "Invoices" ("Company", "CustomerCode", "Name") WHERE "Archived" = 0;


CREATE INDEX "IX_Invoices_ExportBatchId" ON "Invoices" ("ExportBatchId");


CREATE UNIQUE INDEX "IX_Invoices_GenerationKey" ON "Invoices" ("GenerationKey");


CREATE INDEX "IX_Invoices_RuleId" ON "Invoices" ("RuleId");


CREATE UNIQUE INDEX "IX_JobAccess_Subject_Company_JobNumber" ON "JobAccess" ("Subject", "Company", "JobNumber");


CREATE INDEX "IX_LegacyImportErrors_RunId" ON "LegacyImportErrors" ("RunId");


CREATE UNIQUE INDEX "IX_LegacyImportMappings_PackageId_EntityType_LegacyId" ON "LegacyImportMappings" ("PackageId", "EntityType", "LegacyId");


CREATE INDEX "IX_LegacyImportMappings_RunId" ON "LegacyImportMappings" ("RunId");


CREATE INDEX "IX_LegacyImportMappings_TargetId" ON "LegacyImportMappings" ("TargetId");


CREATE INDEX "IX_LegacyImportRuns_StartedAt" ON "LegacyImportRuns" ("StartedAt");


CREATE UNIQUE INDEX "IX_MasterData_Data_Kind_Data_Company_Data_Code" ON "MasterData" ("Data_Kind", "Data_Company", "Data_Code");


CREATE INDEX "IX_ReferenceSyncErrors_RunId" ON "ReferenceSyncErrors" ("RunId");


CREATE INDEX "IX_ReferenceSyncRuns_StartedAt" ON "ReferenceSyncRuns" ("StartedAt");


CREATE INDEX "IX_RuleFixedAdminCosts_InvoiceInputRuleInputBillingRuleId" ON "RuleFixedAdminCosts" ("InvoiceInputRuleInputBillingRuleId");


CREATE INDEX "IX_RuleHistory_RuleId" ON "RuleHistory" ("RuleId");


CREATE INDEX "IX_RuleInvoiceLines_InvoiceInputRuleInputBillingRuleId" ON "RuleInvoiceLines" ("InvoiceInputRuleInputBillingRuleId");


CREATE INDEX "IX_RuleJobHistory_RuleId_At" ON "RuleJobHistory" ("RuleId", "At");


CREATE INDEX "IX_RuleJobHistory_RuleJobId" ON "RuleJobHistory" ("RuleJobId");


CREATE UNIQUE INDEX "IX_RuleJobs_RuleId_JobNumber" ON "RuleJobs" ("RuleId", "JobNumber");


CREATE INDEX "IX_Rules_Company_Name" ON "Rules" ("Company", "Name") WHERE "Archived" = 0;


CREATE INDEX "IX_Rules_TemplateInvoiceId" ON "Rules" ("TemplateInvoiceId");


CREATE UNIQUE INDEX "IX_RuleStatuses_RuleId_Sequence" ON "RuleStatuses" ("RuleId", "Sequence");


CREATE INDEX "IX_UserProfiles_UserName" ON "UserProfiles" ("UserName");


