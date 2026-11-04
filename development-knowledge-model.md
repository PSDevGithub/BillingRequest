# Development Knowledge Model — BillingRequest

As of **2026-10-09**. Structure follows Part I of Development Knowledge Model — Information Model & Population Guidance v0.2.

Evidence scope: repository application code, configuration, project manifests, database scripts, tests and executable tooling. Existing prose documentation is not evidence for this model. Paths below are repository-relative. **Observed** means directly supported by inspected artifacts; **Interpreted** means an architectural synthesis of those artifacts. **Unknown / Requires human confirmation** marks facts the permitted sources do not establish. Commands are reproducible guidance, not claims of execution. No application, test suite, database connection or external integration was executed to generate this model.

## 1. System Overview

### 1.1 System identity and purpose

**Interpreted:** BillingRequest manages billing requests from preparation and approval through export, reconciliation with external invoice documents, and dispatch. It also creates recurring requests and reports on billing and planning data. This purpose follows the implemented services and workflows, rather than a confirmed business charter. Evidence: `src/BillingRequest.Application/BillingService.cs`, `src/BillingRequest.Application/OperationsService.Export.cs`, `src/BillingRequest.Application/OperationsService.DispatchPlanning.cs`, `src/BillingRequest.Domain/WorkflowPolicy.cs`.

### 1.2 Business domain and terminology

| Term | Meaning in the implementation | Evidence |
|---|---|---|
| Invoice / form / billing request | Application record with customer, company, lines, calculated totals and workflow status; an external document number is associated later. It is not necessarily an already posted invoice. | `src/BillingRequest.Domain/Entities.cs`; `src/BillingRequest.Application/OperationsService.Export.cs` |
| Rule | Recurring billing definition with invoice input and scheduling information used to generate requests. | `src/BillingRequest.Contracts/BillingContracts.cs`; `src/BillingRequest.Domain/RecurrencePolicy.cs` |
| Job | Work identifier on billing lines and reference data, also used for responsibility and access filtering. | `src/BillingRequest.Application/BillingService.cs`; `src/BillingRequest.Domain/ResponsibilityPolicy.cs` |
| Export batch | Stored XLSX or CSV artifact grouping requests for an issuer and form type, with content hash and associated request status changes. | `src/BillingRequest.Application/OperationsService.Export.cs` |
| Ledger match | Association between an exported request's external identifier and an external document number. | `src/BillingRequest.Application/OperationsService.Export.cs` |
| Storno | Correction form type linked to an original invoice and potentially a replacement form. | `src/BillingRequest.Contracts/BillingContracts.cs`; `src/BillingRequest.Infrastructure/BillingDbContext.cs`; `tests/BillingRequest.Tests/StornoWorkflowTests.cs` |
| Dispatch | Persisted email/postal workflow data; email records have delivery state and retry metadata. | `src/BillingRequest.Domain/OperationsEntities.cs`; `src/BillingRequest.Infrastructure/EmailDelivery.cs` |

### 1.3 Main capabilities and scope

**Observed:** request creation/editing/copying, approval and return transitions, archiving and correction forms; recurring rule maintenance and generation; attachments and staged uploads; financial export/re-export and ledger reconciliation; billing spreadsheets with a Pivot template; reference-data synchronization; planning views; dispatch; and developer-facing user, generation-run and audit administration. Evidence: `src/BillingRequest.Api/Program.cs`, `src/BillingRequest.Api/OperationsEndpoints.cs`, `src/BillingRequest.Client/Components/Pages/`, `src/BillingRequest.Application/BillingReportWriter.cs`.

**Interpreted boundary:** the application prepares requests and export files and reads external accounting results. External accounting posting is not demonstrated by file generation. Current email capability is restricted by the adapter described in §4.2. Implemented functionality does not establish business acceptance.

### 1.4 Users and consumers

**Observed:** role identifiers are Administrator, Assistant, Manager, Senior, Finance, Dispatch, Supervisor and Developer. Role checks govern creation, workflow, finance and administration; these identifiers are not evidence of named organizational owners. Human users interact through the Blazor pages. External accounting consumes exported files, and users consume report/download artifacts. Evidence: `src/BillingRequest.Contracts/BillingContracts.cs`, `src/BillingRequest.Domain/WorkflowPolicy.cs`, `src/BillingRequest.Application/OperationsService.Export.cs`, `src/BillingRequest.Infrastructure/DeveloperAdministrationService.cs`.

### 1.5 Lifecycle and accountability

**Observed:** the repository contains executable applications, migration histories, tests and legacy import utilities in `BillingRequest.sln`. **Unknown / Requires human confirmation:** production deployment status, business acceptance, service criticality, release ownership, business owner, support team and operations accountability. Neither code presence nor a launch profile proves live adoption.

## 2. System & Runtime Architecture

### 2.1 System boundary and context

**Interpreted:** the system comprises the Blazor web host, API host, application persistence, and maintenance executables. The API hosts background work in its own process. Corporate identity, upstream accounting/reference systems, document stores, planning databases and mail delivery facilities remain external. The application database is shown inside a **provisional logical boundary** because this code defines its schema and writes its records; hosting ownership and exclusive write authority are **Unknown / Requires human confirmation**.

Evidence: `src/BillingRequest.Client/Program.cs`, `src/BillingRequest.Api/Program.cs`, `src/BillingRequest.Infrastructure/BillingDbContext.cs`, `tools/BillingRequest.Schema/Program.cs`, `tools/BillingRequest.LegacyImport/Program.cs`.

### 2.2 C4 Level 1 — System Context diagram

Mermaid flowchart representation of C4 L1. Relationships describe supported implementation paths, not confirmed live connectivity. Maintenance source access is a separate tool capability, not an always-running connection.

```mermaid
flowchart LR
    user["Billing staff, approvers, finance and dispatch<br/>Person"]
    maint["Developer / maintenance operator<br/>Person"]
    subgraph boundary["BillingRequest — system boundary"]
        br["BillingRequest<br/>Billing request workflow, generation, export and reconciliation"]
    end
    idp["Corporate identity provider<br/>External system"]
    entra["Microsoft identity platform<br/>External service identity provider"]
    bc["Business Central data via BCSync / Synapse<br/>External source"]
    intranet["PS Intranet and SeniorPlanning<br/>External SQL sources"]
    docs["Azure document storage and legacy file share<br/>External document sources"]
    mail["Database Mail facility<br/>External delivery dependency"]
    accounting["Navision-compatible accounting import<br/>External file consumer"]
    legacy["Legacy BillingRequest database<br/>External maintenance source"]
    user -->|"Prepares, approves, exports and dispatches requests"| br
    maint -->|"Administers users and runs maintenance tools"| br
    br -->|"Authenticates users with OIDC / validates tokens"| idp
    br -->|"Obtains SQL and storage access tokens"| entra
    bc -->|"Supplies reference and ledger data"| br
    intranet -->|"Supplies job responsibilities and planning data"| br
    docs -->|"Supplies invoice PDFs"| br
    br -->|"Submits restricted test email through dbo.sendMails"| mail
    br -->|"Produces XLSX / CSV for user-mediated import"| accounting
    legacy -->|"Supplies data through maintenance export / backfill tools"| br
```

Evidence for external relationships: `src/BillingRequest.Client/Services/ClientAuthentication.cs`, `src/BillingRequest.Api/AuthenticationSetup.cs`, `src/BillingRequest.Infrastructure/BusinessCentralReferenceDataSource.cs`, `src/BillingRequest.Infrastructure/BusinessCentralExternalOperationsSource.cs`, `src/BillingRequest.Infrastructure/BusinessCentralDocumentSource.cs`, `src/BillingRequest.Infrastructure/SqlSeniorPlanningSource.cs`, `src/BillingRequest.Infrastructure/EmailDelivery.cs`, `src/BillingRequest.Application/OperationsService.Export.cs`, `tools/BillingRequest.LegacyImport/Program.cs`.

### 2.3 C4 Level 2 — Container diagram

Mermaid flowchart representation of C4 L2. Libraries and workers are not represented as independent containers. SQL Server and SQLite are alternative application database profiles.

```mermaid
flowchart TB
    browser["User browser<br/>HTML, CSS and JavaScript"]
    operator["Maintenance operator"]
    subgraph br["BillingRequest — provisional logical boundary"]
        ui["Blazor web host<br/>ASP.NET Core / .NET 10<br/>Server-side interactive UI and download proxy"]
        api["API host<br/>ASP.NET Core / .NET 10<br/>HTTP services, business workflows and hosted workers"]
        db[("Application database<br/>SQL Server or SQLite / EF Core 10<br/>Requests, rules, attachments, exports, queues and audit")]
        tokens[("Optional protected session files and key ring<br/>Filesystem / ASP.NET Data Protection<br/>OIDC session persistence")]
        importer["LegacyImport CLI<br/>.NET 10<br/>Validate, import and reconcile historical data"]
        schema["Schema CLI<br/>.NET 10 / EF Core<br/>Offline DDL and explicit dev2 maintenance modes"]
    end
    idp["Corporate OIDC provider<br/>External"]
    entra["Microsoft identity platform<br/>External OAuth2 service"]
    bc["BCSync / Synapse SQL<br/>External reference and ledger source"]
    planning["Intranet / SeniorPlanning SQL<br/>External job and planning sources"]
    files["Azure storage / legacy share<br/>External PDFs"]
    mail["Database Mail facility<br/>dbo.sendMails dependency"]
    legacy["Legacy SQL database / JSON package<br/>External import source"]
    accounting["Accounting import<br/>External file consumer"]
    browser <-->|"HTTP + Blazor interactive circuit"| ui
    ui -->|"HTTP JSON / binary; Bearer token in OIDC mode"| api
    ui <-->|"OIDC login and token refresh"| idp
    api -->|"HTTPS metadata / signing keys"| idp
    ui -->|"Protected session and key files when configured"| tokens
    api <-->|"EF Core reads and writes"| db
    api -->|"OAuth2 client credentials for SQL / storage"| entra
    api -->|"SQL reads"| bc
    api -->|"SQL reads"| planning
    api -->|"HTTPS / filesystem reads"| files
    api -->|"SQL stored procedure submission"| mail
    operator -->|"Invokes"| importer
    operator -->|"Invokes"| schema
    importer -->|"Reads source / package"| legacy
    importer -->|"Validated historical writes"| db
    schema -->|"Explicit database modes; default is offline DDL"| db
    schema -->|"Explicit inspection / synchronization modes"| bc
    schema -->|"Explicit inspection mode"| planning
    browser -->|"User transfers downloaded XLSX / CSV"| accounting
```

The mail procedure executes against the configured application SQL database; the diagram separates the delivery facility's responsibility, not a proven separate host. Offline schema output and import packages are artifacts, not long-running services. Evidence: entry points cited in §2.1, `src/BillingRequest.Client/Services/ServerTokens.cs`, and integration sources cited in §2.2.

### 2.4 Runtime and platform units

| Unit | Kind and boundary | Evidence |
|---|---|---|
| Client | Independently executable web host; system-owned code | `src/BillingRequest.Client/Program.cs` |
| API | Independently executable web host with generation, reference-sync and mail workers | `src/BillingRequest.Api/Program.cs` |
| Application database | Significant persistent store; local SQLite or restricted SQL Server target; administrative ownership unconfirmed | `src/BillingRequest.Api/DatabaseSetup.cs` |
| Session/key files | Optional in development OIDC mode; required configured paths outside Development; infrastructure ownership unconfirmed | `src/BillingRequest.Client/Services/ClientAuthentication.cs`; `src/BillingRequest.Client/Services/ServerTokens.cs` |
| Schema and LegacyImport | On-demand console processes, not web services | `tools/BillingRequest.Schema/BillingRequest.Schema.csproj`; `tools/BillingRequest.LegacyImport/BillingRequest.LegacyImport.csproj` |
| Upstream SQL, identity, documents and mail | External/shared platform dependencies | Integration source files in §2.2 |

### 2.5 Runtime responsibilities

**Observed:** the client renders interactive pages, holds server-side authentication tokens and forwards requests/downloads to the API. The API composes services, authenticates HTTP calls, manages persistence initialization, and runs workers. Persistence stores both business records and operational state. Maintenance CLIs handle offline schema production and explicit import/inspection/mutation modes. Evidence: `src/BillingRequest.Client/Program.cs`, `src/BillingRequest.Client/Services/BillingApi.cs`, `src/BillingRequest.Api/Program.cs`, `tools/BillingRequest.Schema/Program.cs`, `tools/BillingRequest.LegacyImport/Program.cs`.

### 2.6 Technology stack and significant versions

| Area | Declared technology/version | Evidence |
|---|---|---|
| SDK | .NET SDK 10.0.400, `latestPatch` roll-forward | `global.json` |
| Projects | `net10.0`, nullable references, implicit usings; warnings treated as errors | `Directory.Build.props`; project manifests under `src/` |
| Web and identity | ASP.NET Core / Blazor Interactive Server; OIDC and JWT packages 10.0.9 | Client/API `.csproj`; respective `Program.cs` files |
| Persistence | EF Core SQL Server, SQLite and Design 10.0.9; SQLite native bundle 3.0.5 | `src/BillingRequest.Infrastructure/BillingRequest.Infrastructure.csproj` |
| EF tooling | `dotnet-ef` 10.0.9, tool roll-forward disabled | `dotnet-tools.json` |
| Automated checks | xUnit 2.9.3, Test SDK 17.14.1, MVC Testing 10.0.9; separate Node JavaScript test | `tests/BillingRequest.Tests/BillingRequest.Tests.csproj`; `tests/export-downloads.test.mjs` |
| Reports | XLSX generation and embedded Pivot template | `src/BillingRequest.Application/SpreadsheetWriter.cs`; `src/BillingRequest.Application/BillingRequest.Application.csproj` |

Actually installed and deployed versions, SQL Server edition/version, Node compatibility range and supported browser versions: **Unknown / Requires human confirmation**.

### 2.7 Major runtime connections

**Observed:** browser interaction terminates at the Blazor host; server-side `BillingApi` uses HTTP JSON and binary downloads to the API. OIDC mode attaches an access token. The API authenticates its `/api` group, while application/store logic provides resource-level checks. SQL/HTTPS/file integrations originate on the server. Evidence: `src/BillingRequest.Client/Services/BillingApi.cs`, `src/BillingRequest.Api/Program.cs`, `src/BillingRequest.Infrastructure/EfBillingStore.cs`.

Corporate OIDC and Microsoft client-credential token acquisition are distinct authentication paths. Token/key persistence is a client-host concern; business data persistence is an API concern. Evidence: `src/BillingRequest.Client/Services/ServerTokens.cs`, `src/BillingRequest.Infrastructure/BusinessCentralReferenceDataSource.cs`.

### 2.8 Hosting and environment topology

**Observed:** API Kestrel binds explicitly to localhost:5180 and rejects non-loopback remote addresses and unlisted browser origins. Standard client launch uses localhost:5181; legacy-auth client launch uses localhost:4200. The API's `http` launch profile selects Dev2 and enables reference synchronization, overriding the base JSON value. Base JSON enables generation every 15 minutes in Europe/Budapest and disables email delivery. Evidence: `src/BillingRequest.Api/Program.cs`, both `Properties/launchSettings.json` files, `src/BillingRequest.Api/appsettings.json`.

**Unknown / Requires human confirmation:** actual process locations, production ingress/proxy, TLS termination, deployment pipeline, replicas, storage provisioning and backups. These source settings describe development-oriented topology, not a verified production design. In particular, the API origin allowlist does not include the legacy client's 4200 origin; server-side client-to-API requests and direct browser calls have different paths.

## 3. Component & Responsibility Model

### 3.1 Decomposition approach

**Interpreted:** a layered C# implementation with domain policies, application orchestration, infrastructure adapters and two presentation/transport hosts. Contracts are shared by both sides. This is an observed decomposition, not proof of an approved architecture policy. Evidence: project references in the six `src/*/*.csproj` manifests and composition in `src/BillingRequest.Api/Program.cs`.

### 3.2 Significant internal units

| Unit | Main responsibility | Representative source |
|---|---|---|
| Domain policies and entities | Monetary/calendar/recurrence/workflow rules and persisted business concepts | `src/BillingRequest.Domain/InvoicePolicy.cs`; `src/BillingRequest.Domain/WorkflowPolicy.cs`; `src/BillingRequest.Domain/Entities.cs` |
| Billing application service | Request and rule use cases, validation, generation and orchestration | `src/BillingRequest.Application/BillingService.cs` |
| Operations and reporting | Export, attachments, dispatch/planning, sync orchestration and workbook creation | `src/BillingRequest.Application/OperationsService.cs`; `src/BillingRequest.Application/OperationsService.Export.cs`; `src/BillingRequest.Application/BillingReportWriter.cs` |
| Persistence and adapters | EF mapping, filtered stores, external SQL/HTTP/file access, delivery and database coordination | `src/BillingRequest.Infrastructure/BillingDbContext.cs`; `src/BillingRequest.Infrastructure/EfBillingStore.cs`; `src/BillingRequest.Infrastructure/EmailDelivery.cs` |
| API composition and transport | Routes, dependency injection, authentication, error/audit middleware and worker lifetime | `src/BillingRequest.Api/Program.cs`; `src/BillingRequest.Api/OperationsEndpoints.cs` |
| Client presentation | Pages, reusable editors/lookups, HTTP façade and server token handling | `src/BillingRequest.Client/Components/Pages/InvoiceEditor.razor`; `src/BillingRequest.Client/Services/BillingApi.cs` |
| Shared contracts | DTOs, request inputs, enums and selected role helpers | `src/BillingRequest.Contracts/BillingContracts.cs`; `src/BillingRequest.Contracts/OperationsContracts.cs` |

### 3.3 Logical layers and grouping

**Observed project graph:** API → Infrastructure → Application → Domain → Contracts; Application also directly references Contracts; Client → Contracts. These arrows are compile-time project references, not network connections. Tests reference Infrastructure, API, Client and LegacyImport. Evidence: respective `.csproj` files, particularly `src/BillingRequest.Domain/BillingRequest.Domain.csproj` and `tests/BillingRequest.Tests/BillingRequest.Tests.csproj`.

### 3.4 Responsibilities and boundaries

**Observed:** domain policies perform calculations and state permission checks; application services orchestrate stores and integration ports; infrastructure implements storage and external access. Some orchestration lives in Infrastructure (`ScheduledGenerationJob`, `DispatchDeliveryService`, developer administration), so “all application behavior is in Application” would be inaccurate. UI permission/state helpers supplement server checks. Evidence: `src/BillingRequest.Domain/WorkflowPolicy.cs`, `src/BillingRequest.Application/Ports.cs`, `src/BillingRequest.Infrastructure/ScheduledGenerationJob.cs`, `src/BillingRequest.Infrastructure/DeveloperAdministrationService.cs`, `src/BillingRequest.Client/Services/UiAuthorization.cs`.

### 3.5 Internal dependencies and interaction

Application services depend on `IBillingStore`, `IOperationsStore`, `ICurrentUser`, integration source interfaces and `TimeProvider`; the API registers concrete implementations. Stores share a scoped `BillingDbContext`. Background generation constructs services with an internal worker identity. Evidence: `src/BillingRequest.Application/Ports.cs`, `src/BillingRequest.Application/OperationsPorts.cs`, `src/BillingRequest.Api/Program.cs`, `src/BillingRequest.Infrastructure/ScheduledGenerationJob.cs`. This describes current dependencies; forbidden future dependencies are not established.

### 3.6 Repository mapping and change locations

| Change | Primary location and coupled areas |
|---|---|
| Calculation, calendar or transition semantics | `src/BillingRequest.Domain/`; related service handling and domain/parity tests |
| API shape or shared input | `src/BillingRequest.Contracts/`; API routes and client call sites |
| Request/rule lifecycle | `src/BillingRequest.Application/BillingService.cs`; corresponding Client pages and persistence |
| Database shape | `src/BillingRequest.Infrastructure/BillingDbContext.cs`; active migrations under `FreshMigrations/` and model snapshots under `Migrations/` |
| External source or delivery behavior | Adapter files under `src/BillingRequest.Infrastructure/`, port definitions, API registrations and configuration |
| Layout, editor state or downloads | `src/BillingRequest.Client/Components/`, `Services/`, `Styles/`, `wwwroot/` |
| Import semantics | `tools/BillingRequest.LegacyImport/`; `tests/BillingRequest.Tests/Br12LegacyImportTests.cs` |

The table is an **interpreted navigation guide** grounded in the implementations above, not team ownership assignment.

### 3.7 Extension points and uncertainty

**Observed extension points:** store/source interfaces and dependency-injection bindings; configurable JSON versus BusinessCentralSynapse sources; `IInvoiceDocumentSource`, `ISeniorPlanningSource` and `IEmailSender`; provider-specific EF contexts. Evidence: `src/BillingRequest.Application/OperationsPorts.cs`, `src/BillingRequest.Infrastructure/EmailDelivery.cs`, `src/BillingRequest.Api/Program.cs`, `src/BillingRequest.Infrastructure/DatabaseTargets.cs`.

**Unknown / Requires human confirmation:** intended long-term component ownership and whether infrastructure-resident orchestration or domain dependency on Contracts are deliberate durable rules. No plugin discovery framework is established by the inspected composition root.

## 4. Integration & Data Flow Model

### 4.1 Integration inventory

| External party/source | Direction and data | Interface and trigger | Contract/ownership limits |
|---|---|---|---|
| Corporate identity provider | Login, tokens, signing metadata | OIDC/Bearer; login, refresh and API authentication | Runtime registration and identity administration unknown; `ClientAuthentication.cs`, `AuthenticationSetup.cs` |
| Microsoft identity platform | Service access tokens | OAuth2 client credentials for SQL/storage adapters | Provisioned permissions unknown; `BusinessCentralReferenceDataSource.cs`, `BusinessCentralDocumentSource.cs` |
| BCSync / Synapse | Inbound customers, resources, terms, dimensions, rates and ledger references | SQL with OAuth token; sync worker/manual sync and external-operation loading | External data ownership unknown; `BusinessCentralReferenceDataSource.cs`, `BusinessCentralExternalOperationsSource.cs` |
| PS Intranet / SeniorPlanning | Inbound job responsibilities and planning/actual/rate rows | SQL reads on synchronization and planning requests | Cross-database permissions required; `SqlSeniorPlanningSource.cs`, `BusinessCentralReferenceDataSource.cs` |
| Azure document storage / legacy share | Inbound invoice PDF | HTTPS then file fallback on not-found | External store ownership unknown; `BusinessCentralDocumentSource.cs` |
| Accounting import | Outbound XLSX/CSV | User downloads file; external import is outside the shown transaction | Accepted external contract unknown; `OperationsService.Export.cs`, `NavisionExportPolicy.Columns.cs` |
| Database Mail | Outbound email submission | `dbo.sendMails`, initiated by enabled worker | Test-only recipient restriction and provider limitations; `EmailDelivery.cs` |
| Legacy database / package | Inbound historical records and attachments | CLI SQL reads, JSON serialization/validation/import | Tool capability does not imply authorization to connect; `tools/BillingRequest.LegacyImport/Program.cs` |

Unqualified filenames in this table refer to their full source paths in §§2–3; adapter files are under `src/BillingRequest.Infrastructure/`, export orchestration under `src/BillingRequest.Application/` and export columns under `src/BillingRequest.Domain/`.

### 4.2 Interfaces and exchange mechanisms

**Observed:** HTTP contracts are C# DTOs under `src/BillingRequest.Contracts/`; route definitions are in `src/BillingRequest.Api/Program.cs` and `OperationsEndpoints.cs`. Uploads include binary bodies; downloads return stored/generated bytes. JSON snapshot sources require configured absolute paths and deserialize typed snapshots. Evidence: `src/BillingRequest.Client/Services/BillingApi.cs`, `src/BillingRequest.Infrastructure/JsonReferenceDataSource.cs`, `src/BillingRequest.Infrastructure/JsonExternalOperationsSource.cs`.

Export columns are fixed by `src/BillingRequest.Domain/NavisionExportPolicy.Columns.cs`. CSV uses semicolon separators, CRLF and Windows-1250 with exception fallback; embedded semicolons/newlines are rejected. XLSX is the alternative. The export service preserves a SHA-256 hash with each artifact. Evidence: `src/BillingRequest.Application/OperationsService.Export.cs`.

The mail sender invokes `dbo.sendMails` in the application database, restricts recipients to one configured test address, passes no attachment path, and synthesizes a `dbmail:` tracking value from the outbox key because the procedure does not expose the provider mail item ID. Submission success is not proof of inbox receipt or binary attachment delivery. Evidence: `src/BillingRequest.Infrastructure/EmailDelivery.cs`.

### 4.3 Main request and data flows

1. **Request editing:** browser event → Blazor page → `BillingApi` HTTP call → API route → billing service → policy/access/version checks → EF persistence and audit → returned DTO. Evidence: `src/BillingRequest.Client/Components/Pages/InvoiceEditor.razor`, `src/BillingRequest.Client/Services/BillingApi.cs`, `src/BillingRequest.Application/BillingService.cs`, `src/BillingRequest.Infrastructure/EfBillingStore.cs`.
2. **Export and reconciliation:** submitted, unblocked requests → finance validation → issuer/form-type grouping → Navision rows → persisted export bytes and Exported status → download → external import outside this application → ledger match → Completed status and document reference. Evidence: `src/BillingRequest.Application/OperationsService.Export.cs`, `src/BillingRequest.Infrastructure/BusinessCentralExternalOperationsSource.cs`.
3. **Reference synchronization:** source adapter reads external data or a JSON snapshot → synchronization service validates/maps records → local master/rate updates and run/error history. Invoice snapshots are separate from reference records; successful synchronization alone does not establish historical financial parity. Evidence: `src/BillingRequest.Application/ReferenceDataSyncService.cs`, `src/BillingRequest.Infrastructure/BillingDbContext.cs`.
4. **Recurring generation:** worker obtains database lease → selects current Budapest date → billing generation applies recurrence and business rules → generated requests plus generation-run evidence → releases lease. Evidence: `src/BillingRequest.Api/GenerationWorker.cs`, `src/BillingRequest.Infrastructure/ScheduledGenerationJob.cs`, `src/BillingRequest.Application/BillingService.cs`.
5. **Historical import:** package validation → staged entity/mapping writes within import transaction → reconciliation/run status; separate CLI modes can produce packages or backfill selected data. Evidence: `tools/BillingRequest.LegacyImport/LegacyImporter.cs`, `tools/BillingRequest.LegacyImport/LegacyPackageCodec.cs`, `tools/BillingRequest.LegacyImport/Program.cs`.

### 4.4 Data stores, sources and destinations

The EF database contains requests/lines/corrections, rules, reference data, attachment bytes and drafts, export artifacts, dispatch records, access profiles, forecasts, leases, and audit/sync/import evidence. Local SQLite files reside under `.local/`; SQL Server uses the restricted refactoring database. Server authentication tokens may be protected in configured filesystem storage, independently of business data. External SQL/PDF sources remain outside application ownership. Evidence: `src/BillingRequest.Infrastructure/BillingDbContext.cs`, `src/BillingRequest.Domain/OperationsEntities.cs`, `src/BillingRequest.Infrastructure/LocalDatabase.cs`, `src/BillingRequest.Client/Services/ServerTokens.cs`.

### 4.5 Data ownership and write boundaries

**Observed writers:** API services, hosted workers and maintenance tools can mutate the application database. Source adapters shown here issue external SQL reads; mail submission is an external side effect. Exported files may be transferred and processed beyond the application's control. `ApplicationIntent.ReadOnly` is a connection setting, not proof of database-enforced read-only permissions. Evidence: `src/BillingRequest.Api/Program.cs`, `tools/BillingRequest.LegacyImport/Program.cs`, `src/BillingRequest.Infrastructure/DatabaseTargets.cs`, `src/BillingRequest.Infrastructure/EmailDelivery.cs`.

**Unknown / Requires human confirmation:** authoritative business data owners, external writers to the application database, and external database permission enforcement. Technical access does not establish ownership.

### 4.6 Processing, orchestration and triggers

Generation, reference synchronization and email delivery use ASP.NET hosted services, not an independent scheduler deployment. Generation runs immediately then at its configured interval; reference sync has an initial delay and interval retry; email polls batches. Manual generation and integration routes coexist with workers, and CLI modes provide explicit maintenance operations. Evidence: `src/BillingRequest.Api/GenerationWorker.cs`, `ReferenceDataSyncWorker.cs`, `EmailDeliveryWorker.cs`, `OperationsEndpoints.cs`, `tools/Use-Dev2.ps1`. Effective enabling depends on configuration layers (§2.8), not merely options-class defaults.

### 4.7 Failure and consistency behavior

| Boundary | Observed behavior and practical limit | Evidence |
|---|---|---|
| Concurrent edits | Version concurrency tokens and conflict translation to HTTP 409; uniqueness constraints for generation and other stable keys | `src/BillingRequest.Infrastructure/BillingDbContext.cs`; `EfBillingStore.cs` |
| Export | All grouped artifact/status changes are staged before one store save; external accounting import is a later boundary | `src/BillingRequest.Application/OperationsService.Export.cs` |
| External load | Stable operation identities, document hash checks, row-level errors and incremental saves; a run can make partial progress | `src/BillingRequest.Application/ExternalOperationsSyncService.cs` |
| Generation | Database lease, unique generation key and run/error logging; worker retries on subsequent intervals | `src/BillingRequest.Infrastructure/ScheduledGenerationJob.cs`; `BillingDbContext.cs`; `src/BillingRequest.Api/GenerationWorker.cs` |
| Email | Conditional claim/lease, bounded exponential retry for known failures; expired processing leases or ambiguous outcomes become Uncertain | `src/BillingRequest.Infrastructure/EmailDelivery.cs` |
| Import | Owned transaction when needed, stable mappings, package hash/run checkpoints and failure recording | `tools/BillingRequest.LegacyImport/LegacyImporter.cs` |
| HTTP errors | Business errors preserve their status/message; unexpected errors log a trace identifier and return generic ProblemDetails | `src/BillingRequest.Api/ApiExceptionHandler.cs` |

**Interpreted:** these mechanisms provide local coordination and repeatability; they do not establish an end-to-end exactly-once guarantee across databases, downloads and mail delivery. Production recovery behavior is **Unknown / Requires human confirmation**.

## 5. Development Environment

### 5.1 Prerequisites and access

**Observed requirements:** .NET SDK matching `global.json`, package restore access and writable workspace build directories. Windows/PowerShell and the appropriate user-bound DPAPI material are needed for the provided protected-credential paths. Node is needed for the standalone download test. External modes additionally need provisioned SQL, identity and document access. Evidence: `global.json`, `tools/Use-Dev2.ps1`, `src/BillingRequest.Infrastructure/BusinessCentralReferenceDataSource.cs`, `tests/export-downloads.test.mjs`.

No credential values are included here. Provisioning responsibility and actual access availability are **Unknown / Requires human confirmation**.

### 5.2 Toolchain and compatibility

Use declared versions in §2.6. `dotnet-tools.json` is at the repository root, so an explicit tool-manifest argument makes restoration unambiguous. PowerShell helpers and DPAPI paths are Windows-specific; cross-platform core build/run compatibility has not been executed for this model. A supported Node version, Visual Studio version and stylesheet compiler command are **Unknown / Requires human confirmation** from the inspected technical artifacts.

### 5.3 Configuration model

`WebApplication.CreateBuilder` supplies the ASP.NET configuration pipeline; application JSON, environment-specific JSON, launch profiles and environment variables affect effective settings. The code binds and validates grouped options at startup. Evidence: both web `Program.cs` files, `src/BillingRequest.Api/AuthenticationSetup.cs`, `src/BillingRequest.Api/DatabaseSetup.cs`.

| Category | Relevant settings and behavior |
|---|---|
| Database | `Database:Provider` = Sqlite or Dev2; `Database:LocalProfile`; `Database:ApplyMigrations`; `ConnectionStrings:BillingRequest`. SQLite rejects external connection strings. |
| Authentication | API Local/Bearer; client Oidc or development-local; authority/audience/client details, identity mapping, shared key/session paths and public origin. |
| Client API address | `BillingApi:BaseAddress`, default `http://localhost:5180/api/`. |
| Reference / external data | `ReferenceDataSync`, `ExternalOperations`: provider, snapshots, credentials, source targeting and timeout/interval settings. |
| Background work | `Generation` and `EmailDelivery`: enabling, intervals, timezone, delivery lease/retry limits and test recipient. |

Sources: `src/BillingRequest.Api/appsettings.json`, `src/BillingRequest.Api/DatabaseSetup.cs`, `src/BillingRequest.Client/Services/ClientAuthentication.cs`, `src/BillingRequest.Client/Program.cs`, `src/BillingRequest.Infrastructure/JsonReferenceDataSource.cs`, `JsonExternalOperationsSource.cs`, `EmailDelivery.cs`. Protected files under `.local/` are excluded by `.gitignore`; their existence is not assumed.

### 5.4 Environment setup

**Interpreted minimal local recipe**, based on project manifests and startup code; working directory is the repository root:

```powershell
dotnet --version
dotnet restore BillingRequest.sln
dotnet tool restore --tool-manifest dotnet-tools.json
dotnet build BillingRequest.sln --no-restore
```

For a credential-free local path, use SQLite and disable generation/reference/email background work explicitly before starting the API. This creates/migrates the workspace-local database; it does not populate real master data. Start from a shell without inherited external connection strings. Evidence: `src/BillingRequest.Api/DatabaseSetup.cs`, `src/BillingRequest.Infrastructure/LocalDatabase.cs`. Provisioned Dev2 and external-source setup is a separate path (§5.7).

### 5.5 Local or non-production execution

In an API PowerShell terminal at the repository root:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Database__Provider = 'Sqlite'
$env:Authentication__Mode = 'Local'
$env:Generation__Enabled = 'false'
$env:ReferenceDataSync__Enabled = 'false'
$env:EmailDelivery__Enabled = 'false'
dotnet run --project src/BillingRequest.Api --no-build --no-launch-profile
```

In a second terminal at the repository root:

```powershell
dotnet run --project src/BillingRequest.Client --no-build --launch-profile http
```

Expected configured endpoints: API localhost:5180 and client localhost:5181. The API command deliberately bypasses the `http` launch profile because that profile selects Dev2 and enables reference synchronization. The client command assumes no inherited authentication/API-address overrides. Evidence: both `Program.cs` and `Properties/launchSettings.json` files.

### 5.6 Setup and connectivity verification

```powershell
Invoke-RestMethod http://localhost:5180/health
Invoke-RestMethod http://localhost:5180/api/session
```

These checks require the newly started local process. `/health` reports static status/authentication/provider settings; it is not a dependency health probe. Database initialization precedes `app.Run`, but that does not prove ongoing database availability. Load the client and verify API-backed interaction separately. Evidence: `src/BillingRequest.Api/Program.cs`, `src/BillingRequest.Api/DatabaseSetup.cs`. No currently running endpoint was assumed or checked during this model generation.

### 5.7 Known setup limitations

- `tools/Start-Local.ps1` defaults to Dev2 and launches the API's `http` profile even when its own parameter is Sqlite. That profile declares Dev2 and reference-sync overrides; use the explicit no-profile recipe above for deterministic isolation.
- Dev2 startup requires the protected connection or supplied connection configuration, passes target checks, and may refuse pending migrations when automatic application is disabled. Evidence: `tools/Use-Dev2.ps1`, `src/BillingRequest.Api/DatabaseSetup.cs`.
- SQLite does not provide the SQL Server `dbo.sendMails` dependency. External source providers remain configured even when scheduled sync is disabled; manually invoking those features can still require external credentials. Evidence: `src/BillingRequest.Infrastructure/EmailDelivery.cs`, `src/BillingRequest.Api/Program.cs`.
- JSON source options enable offline snapshots for selected integrations, but document and SeniorPlanning adapters are registered separately. A fully populated offline demo setup is **Unknown / Requires human confirmation**.

## 6. Development Workflow

### 6.1 Repository working areas

`src/` holds application sources and assets; `tests/` holds automated checks; `tools/` holds helper scripts and maintenance executables; `docs/database/` contains technical SQL artifacts. `BillingRequest.sln` groups the application, test and tool projects. Use §3.6 to locate changes. This classification comes from those files and manifests, not from existing repository guides.

### 6.2 Source-of-truth and generated artifacts

**Observed:** EF mappings are in `src/BillingRequest.Infrastructure/BillingDbContext.cs`; offline CREATE scripts are generated by the Schema tool. Infrastructure's project manifest excludes historical `Migrations/**/*.cs` except the two model snapshots, while `FreshMigrations/` contains compiled migration code. Folder age or name alone is not enough to choose the active migration history. Evidence: `src/BillingRequest.Infrastructure/BillingRequest.Infrastructure.csproj`, `tools/BillingRequest.Schema/Program.cs`.

`bin/`, `obj/`, `.vs/`, `.local/`, test results and database files are ignored by `.gitignore`. The Pivot XLSX is an embedded resource; `tools/Build-Br06PivotTemplate.ps1` produces its default path. **Interpreted workflow:** change generators/models and regenerate corresponding outputs, then inspect the result; do not treat build outputs as authoritative sources. The inspected artifacts do not establish an enforced general ban on editing generated files.

### 6.3 Change workflow

**Interpreted from the code/test organization:** locate the responsibility in §3; trace affected contracts and provider mappings; change authoritative source; run the narrow behavior checks in §7; build and run the relevant wider suite; review generated artifacts if affected. For integration changes, distinguish adapter/unit evidence from a real external-system check. Branching, review approvals, release gates and team procedures are **Unknown / Requires human confirmation**.

### 6.4 Build and artifact creation

From the repository root, `dotnet build BillingRequest.sln -c Release` builds the solution. `dotnet run --project tools/BillingRequest.Schema -c Release` with **no application arguments** generates SQLite and SQL Server CREATE scripts under `docs/database/` without opening a database connection. It overwrites those technical outputs; it is not a read-only validation command. Evidence: `BillingRequest.sln`, `tools/BillingRequest.Schema/Program.cs`.

EF tool version is pinned in `dotnet-tools.json`; design factories exist for both providers in `src/BillingRequest.Infrastructure/DatabaseTargets.cs`. Migration additions must target the intended context and active compiled history. A complete release packaging/publishing pipeline is **Unknown / Requires human confirmation**. No artifact regeneration was performed for this document.

### 6.5 Environment-specific development paths

SQLite supports isolated local persistence and many tests; SQL Server-specific schema/identity/permission behavior requires its own evidence. `tools/Use-Dev2.ps1` wraps protected connection handling and exposes inspection, migration, reset, synchronization, mail and other modes with substantially different side effects. LegacyImport likewise separates validation, source export and target writes. Their existence does not authorize execution. Evidence: `tools/Use-Dev2.ps1`, `tools/BillingRequest.LegacyImport/Program.cs`, `src/BillingRequest.Infrastructure/DatabaseTargets.cs`.

### 6.6 Change-related knowledge maintenance

**Interpreted impact map:** contract changes require revisiting flows/consumers; dependency or host changes require revisiting runtime/component boundaries; data-model changes require reviewing migration/provider assumptions and ownership; integration changes require updating failure/consistency and external validation limits; configuration changes require updating startup recipes and effective defaults; test changes require updating the claims each check can support. These are technical review categories, not evidence of an established documentation-maintenance policy.

## 7. Validation Model

### 7.1 Validation levels and coverage

| Level | Observed checks | What they do not establish |
|---|---|---|
| Build | Solution compilation; warnings treated as errors | Runtime connectivity or business correctness |
| Domain | `DomainTests.cs`, `Br03ParityTests.cs`, `RuleJobLifecycleTests.cs` | Completeness against independently accepted business reference cases |
| API and persistence | `ApiTests.cs`, `PersistenceTests.cs`, `MigrationAndPolicyTests.cs` | Full SQL Server behavior when running SQLite fixtures |
| Security | `AuthenticationTests.cs`, `Br07AuthorizationTests.cs`, `Br07UiAuthorizationTests.cs`, `ServerTokenVaultTests.cs` | Real corporate login, actual provisioning or deployed proxy configuration |
| Integrations/workers/import | `Br08ReferenceSyncTests.cs`, `Br09ExternalOperationsTests.cs`, `Br10EmailDeliveryTests.cs`, `ScheduledGenerationTests.cs`, `Br12LegacyImportTests.cs` | Real external acceptance, delivery or source completeness |
| UI-related behavior | `Br11UiParityTests.cs`, `ClientRouteTests.cs`, `InvoiceEditorStatePolicyTests.cs`; Node download test | Full visual parity or browser download-policy compatibility |
| Reports | `BillingReportTests.cs` checks workbook/Pivot structure and values | Excel desktop opening/refresh and finance sign-off |

All C# test references above are under `tests/BillingRequest.Tests/`; the JavaScript check is `tests/export-downloads.test.mjs`. `ApiFactory` uses in-memory SQLite, disables generation and can substitute integration sources (`ApiTests.cs`). Test names indicate intended coverage, not a recorded passing result.

### 7.2 Change-to-check mapping

| Changed area | Relevant initial checks | Broader boundary to verify |
|---|---|---|
| Money, dates, export columns | Domain/parity, migration/policy and operations tests | Accepted accounting samples and external file import |
| Request/rule/storno workflow | API, Br05Workflow, RuleJobLifecycle and StornoWorkflow tests | Actual editor actions and role-dependent transitions |
| Identity/access/session | Authentication, Br07 authorization, ServerTokenVault tests | Corporate OIDC and configured deployment topology |
| EF mappings/migrations | Persistence, MigrationAndPolicy and Br12LegacyImport tests | SQL Server generated DDL and explicitly scoped non-production checks |
| Sync, delivery, generation | Br08, Br09, Br10 and ScheduledGeneration tests | Provisioned source/provider behavior and recovery scenarios |
| UI/downloads/reports | UI state/route tests, Node test, BillingReport tests | Browser and Excel checks with representative artifacts |

This mapping is **interpreted guidance** from the test sources, not a demonstrated CI gate configuration.

### 7.3 Commands and execution context

From the repository root, after restore and with an isolated development configuration:

```powershell
dotnet build BillingRequest.sln -c Release
dotnet test tests/BillingRequest.Tests/BillingRequest.Tests.csproj -c Release --no-build
dotnet test tests/BillingRequest.Tests/BillingRequest.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~Br03ParityTests'
node tests/export-downloads.test.mjs
```

These commands follow the solution/test manifest, xUnit class and standalone `.mjs` entry point. The filtered invocation is a narrower alternative during financial changes, not an additional mandatory repeat after a full pass. The Node test uses mocked browser/fetch behavior.

`tools/Use-Dev2.ps1 -Mode Inspect` and `-Mode Smoke` are distinct non-production tool paths; inspection reads the target, while smoke code exercises database behavior. Neither was executed. Review `tools/BillingRequest.Schema/Program.cs` and `Dev2Smoke.cs` before selecting a database mode; reset, generation, source sync, user promotion and email modes are not general-purpose checks.

### 7.4 Success criteria and interpretation

A build succeeds with zero compilation failures under warnings-as-errors. A test invocation succeeds when its assertions pass and the runner exits successfully; record skipped/failed cases separately. An HTTP 200 from `/health` proves only that handler's response at that moment. A generated workbook or export passing structural tests does not prove downstream application acceptance. Evidence: `Directory.Build.props`, `tests/BillingRequest.Tests/BillingRequest.Tests.csproj`, `src/BillingRequest.Api/Program.cs`, `tests/BillingRequest.Tests/BillingReportTests.cs`.

### 7.5 Validation constraints and gaps

**Unknown / Requires human confirmation:** current suite outcome, measured coverage, accepted financial samples, supported browser/Excel matrix, external identity/source connectivity, provider receipt, production load limits and restore results. Technical tests and business acceptance are separate evidence levels. No test counts or historic success claims were imported from documentation.

`tools/Verify-Br01.ps1` reads Markdown catalogs and out-of-repository legacy sources. It is therefore outside this model's permitted evidence basis and was not run. Current-source UI/API tests remain useful but do not substitute for browser visual verification.

### 7.6 Evidence and reporting

**Current generation record, 2026-10-09:** source/configuration/test/script inspection only; no runtime, build, automated test, database, browser, Excel or external acceptance result claimed. The document's headings and referenced paths were checked locally after creation.

For future execution evidence, record revision or source snapshot, date, command, working directory, effective non-secret environment, target/provider, exit status, test totals and failures/skips. Mark unrun checks and external blockers separately. This is an **interpreted reporting recommendation**, not an observed organizational policy.

## 8. Architectural Rules & Constraints

### 8.1 Architectural principles

**Observed implementation:** business calculations and workflow policies live in C#; the offline schema generator describes its output as tables, keys and indexes. **Interpreted principle:** keep business behavior testable outside database routines. This is not a universal claim that no external stored procedure exists: mail explicitly depends on `dbo.sendMails`. Evidence: `src/BillingRequest.Domain/InvoicePolicy.cs`, `WorkflowPolicy.cs`, `tools/BillingRequest.Schema/Program.cs`, `src/BillingRequest.Infrastructure/EmailDelivery.cs`.

Formally approved architecture principles: **Unknown / Requires human confirmation** under the allowed evidence scope.

### 8.2 Structural and dependency rules

The compile-time dependency graph is recorded in §3.3. It is **observed**, not automatically a normative prohibition on other references. Ports and DI separate application use cases from concrete adapters, but Infrastructure also contains operational orchestration. Architecture-enforcement tooling or an approved dependency policy is **Unknown / Requires human confirmation**. Evidence: project manifests and `src/BillingRequest.Api/Program.cs`.

### 8.3 Technology and compatibility constraints

**Enforced/declared:** .NET 10 project targets, SDK/tool pins and warnings-as-errors (§2.6); provider-specific EF mappings/migrations; Windows DPAPI dependencies for supplied external adapters; fixed external export shape and strict CSV encoding (§4.2). Public invoice/rule identities use integer keys, with explicit migration/import handling. Evidence: `Directory.Build.props`, `src/BillingRequest.Infrastructure/BillingDbContext.cs`, `src/BillingRequest.Infrastructure/BillingRequest.Infrastructure.csproj`, `tests/BillingRequest.Tests/MigrationAndPolicyTests.cs`, `tools/BillingRequest.LegacyImport/LegacyImporter.cs`.

External accounting contract approval and a cross-platform support commitment are **Unknown / Requires human confirmation**.

### 8.4 Security and trust constraints

**Enforced behavior:** local API identity is permitted only in Development; non-Development API startup requires Bearer. OIDC client startup validates authority/configuration and requires shared key/session paths and a public origin outside Development. Tokens are retained server-side; cookie session identifiers reference the vault. API authorization, store access filtering and version/state checks must be considered together. Evidence: `src/BillingRequest.Api/AuthenticationSetup.cs`, `Program.cs`, `src/BillingRequest.Client/Services/ClientAuthentication.cs`, `ServerTokens.cs`, `src/BillingRequest.Infrastructure/EfBillingStore.cs`.

**Observed compatibility exceptions, not general security precedents:** the legacy-auth profile enables expired-signing-certificate compatibility and legacy profile mapping; the client legacy profile requests `id_token token`. Synapse adapters enable certificate trust bypass; the SeniorPlanning SQL adapter sets encryption false. Their presence is not evidence of approved policy or current risk acceptance. Evidence: both `Properties/launchSettings.json` files, `src/BillingRequest.Api/AuthenticationSetup.cs`, `src/BillingRequest.Infrastructure/BusinessCentralExternalOperationsSource.cs`, `BusinessCentralReferenceDataSource.cs`, `SqlSeniorPlanningSource.cs`.

The legacy profile resolver maps an existing database profile; it does not follow the separate group mapper's active-claim check. Intended deactivation semantics require confirmation. Evidence: `src/BillingRequest.Api/EnterpriseIdentity.cs`.

### 8.5 Data and operational constraints

**Enforced behavior:** SQL application targeting is restricted to the named dev2 refactoring database, rejects redirection/attachment options and generally requires validated encryption, with an exact development-endpoint exception. Startup checks server-reported database identity. Local database paths reject filesystem reparse-point redirection. Evidence: `src/BillingRequest.Infrastructure/DatabaseTargets.cs`, `LocalDatabase.cs`, `src/BillingRequest.Api/DatabaseSetup.cs`.

Uniqueness/concurrency constraints, staged export persistence and uncertain mail outcomes are described in §4.7. These are technical safeguards, not proof of production operating procedures. The legacy read-only helper and destructive maintenance modes are capabilities, not permission grants. **Unknown / Requires human confirmation:** retention, deletion policy, RPO/RTO, backup ownership and approval process for operational changes.

### 8.6 Significant architectural decisions

| Evidenced implementation choice | Classification | Evidence |
|---|---|---|
| Separate server-rendered client and HTTP API | Observed structure; decision record not established | Both web `Program.cs` files |
| EF Core with SQLite and restricted SQL Server profiles | Observed implementation and enforced target constraint | `src/BillingRequest.Api/DatabaseSetup.cs`; `src/BillingRequest.Infrastructure/DatabaseTargets.cs` |
| Compiled fresh migration baseline while retaining old files and snapshots | Explicit build configuration with an explanatory source comment | `src/BillingRequest.Infrastructure/BillingRequest.Infrastructure.csproj` |
| Stored export bytes and database-backed dispatch/leases | Observed persistence design | `src/BillingRequest.Infrastructure/BillingDbContext.cs`; `src/BillingRequest.Application/OperationsService.Export.cs` |
| Server-side token storage and opaque browser session reference | Explicit source intent and implementation | `src/BillingRequest.Client/Services/ServerTokens.cs`; `ClientAuthentication.cs` |

Approved decision dates, decision makers and alternatives are **Unknown / Requires human confirmation**. Existing ADRs/prose architecture documents were not used as evidence.

### 8.7 Rationale and trade-offs

**Source-supported rationale:** a fresh DI scope per generation attempt prevents failed tracked changes from leaking into the next run (`src/BillingRequest.Api/GenerationWorker.cs`); ambiguous email outcomes are retained for reconciliation rather than assuming safe resend (`src/BillingRequest.Infrastructure/EmailDelivery.cs`); tokens remain on the server (`src/BillingRequest.Client/Services/ServerTokens.cs`).

**Interpreted trade-offs:** SQLite simplifies isolation but cannot demonstrate SQL Server/mail-provider equivalence; database-backed coordination couples workers to application persistence; stored binary artifacts make download state durable while potentially increasing database/storage pressure. These are implications, not documented reasons for the original choices. Alternative designs and accepted capacity limits are **Unknown / Requires human confirmation**.

### 8.8 Exceptions, deprecated patterns and open questions

The old migration folder is mostly excluded from compilation; it must not be mistaken for the active chain (§6.2). Identity/SQL compatibility exceptions and mail delivery limits are observations (§§8.4 and 4.2), not blanket permission to extend them.

**Unknown / Requires human confirmation:** which compatibility paths are intended for retirement; approval and expiry of security exceptions; actual ownership/shared writers of application storage; production ingress and scaling model; external import and email acceptance; authoritative business terminology/owners; and operational recovery/retention objectives. None can be resolved by inferring intent from current code alone.
