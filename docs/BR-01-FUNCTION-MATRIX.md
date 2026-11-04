# BR-01 funkció- és függőségi mátrix

Frissítve: 2026-09-25. A leltár statikus forráselemzésen alapul; a régi service-t és a régi SQL-t nem futtattuk. Az **Átvezetve** azt jelenti, hogy az új alkalmazásban van megfelelő viselkedés és automatizált bizonyíték. A **Részleges** működő részmegoldást jelöl, de a régi szerződés valamely ága vagy külső igazolása hiányzik. A **Hiányzik** fejlesztési feladat. Az **Elhagyásra javasolt** csak üzleti/üzemeltetési döntés után tekinthető lezártnak.

Az új megoldás fő belépési pontjai: [API](../src/BillingRequest.Api/Program.cs), [operációs API](../src/BillingRequest.Api/OperationsEndpoints.cs), [számlázási alkalmazásréteg](../src/BillingRequest.Application/BillingService.cs), [operációs alkalmazásréteg](../src/BillingRequest.Application/OperationsService.cs). Az endpoint puszta léte nem volt elég az „Átvezetve” besoroláshoz.

## A 58 nyilvántartott service/helper művelet

| ID | Régi művelet | Státusz | Új gazda / bizonyíték | Nyitott eltérés, következő csomag |
|---|---|---|---|---|
| OP-001 | [GetOptions](../../BillingRequestService/Server/SAjax.svc.cs#L83) | Átvezetve | ASP.NET CORS és origin-védelem; `ApiTests.RejectsForeignBrowserOrigin` | A célkörnyezeti origin lista BR-13 konfiguráció. |
| OP-002 | [GetAccessToken](../../BillingRequestService/Server/SAjax.svc.cs#L92) | Részleges | [AuthenticationSetup](../src/BillingRequest.Api/AuthenticationSetup.cs), OIDC code+PKCE, csoportmapping, aktív státusz, szerveroldali refresh és közös titkosított session/key tár | Céges teszt IdP-vel élő login/logout/refresh bizonyíték kell. |
| OP-003 | [GetAllPaymentTerms](../../BillingRequestService/Server/SAjax.svc.cs#L111) | Részleges | `MasterDataKind.PaymentTerm`, céges kulcs, szinkron/inaktiválás és `/api/master-data` | Valós forráspróba és nem támogatott kódok döntése IN-04/DEC-006. |
| OP-004 | [GetCustomers](../../BillingRequestService/Server/SAjax.svc.cs#L135) | Részleges | Ügyféltörzs, klienskereső, céges forráskulcs, változáskövetés és inaktiválás | Valós céges forráspróba IN-04. |
| OP-005 | [GetJobNumbers](../../BillingRequestService/Server/SAjax.svc.cs#L161) | Részleges | Job törzs, hozzáférési grant, felelősmezők és szinkron | „Bármely/minden job” szemantika DEC-002; PS Intranet forráspróba IN-04. |
| OP-006 | [GetCountries](../../BillingRequestService/Server/SAjax.svc.cs#L210) | Részleges | `MasterDataKind.Country` | Forrás- és frissítési szerződés BR-08. |
| OP-007 | [GetMatchingJobs](../../BillingRequestService/Server/SAjax.svc.cs#L229) | Részleges | Kereshető job törzs | A régi ügyfél/állapot/hozzáférés kombinált egyezése referenciaadattal igazolandó BR-08. |
| OP-008 | [CheckFormName](../../BillingRequestService/Server/SAjax.svc.cs#L275) | Átvezetve | Aktív cég + ügyfél + normalizált név, archivált név újrahasználata; `Br05WorkflowTests.NameUniquenessMatchesCustomerScopeAndIgnoresArchivedRows` | A forrásalapú hatókör üzleti elfogadása és valós ütközésriport DEC-003/BR-12. |
| OP-009 | [GetFormListHandler](../../BillingRequestService/Server/SAjax.svc.cs#L308) | Részleges | `/api/invoices`, lapozás, keresés, státusz- és felelősszűrés | Teljes szerepkör/státusz/listarendezés és Other referencia BR-05/07/11. |
| OP-010 | [GetFormsByFilename](../../BillingRequestService/Server/SAjax.svc.cs#L342) | Részleges | Exportcsomag és csomagtételek lekérdezése | Régi fájlnév-normalizálás és visszaállítási esetek BR-04. |
| OP-011 | [GetAllResponsibles](../../BillingRequestService/Server/SAjax.svc.cs#L362) | Részleges | Jobfelelősök és [ResponsibilityPolicy](../src/BillingRequest.Domain/ResponsibilityPolicy.cs) | Kilépett személyek, ID_Type/PMSA és Other BR-07/08. |
| OP-012 | [GetSimilarForms](../../BillingRequestService/Server/SAjax.svc.cs#L380) | Átvezetve | `/api/invoices/similar`; régi ügyfél + teljesítési dátum, illetve ügyfél + időszakkezdés/-vég kulcs; nem blokkoló régi figyelmeztetésszöveg | Anonimizált referencia és DEC-004 üzleti elfogadás kell. |
| OP-013 | [GetFormbyID](../../BillingRequestService/Server/SAjax.svc.cs#L424) | Átvezetve | `GET /api/invoices/{id}`, jogosultság, tételek, mentett számítás | Történeti import után referenciaellenőrzés BR-12. |
| OP-014 | [GetAllResources](../../BillingRequestService/Server/SAjax.svc.cs#L639) | Részleges | `MasterDataKind.Resource`, céges kulcs, szinkron és inaktiválás | Valós külső forráspróba IN-04. |
| OP-015 | [GetAllCurrency](../../BillingRequestService/Server/SAjax.svc.cs#L665) | Részleges | Cégenkénti, dátumozott árfolyam; szinkronfrissesség és hibajegyzék | Valós árfolyamforrás IN-04. |
| OP-016 | [GetCurrencyRatebyDateandCurrency](../../BillingRequestService/Server/SAjax.svc.cs#L694) | Részleges | `/api/exchange-rates/quote`, utolsó ismert és változtathatatlan historikus árfolyam tesztelve | Valós forrás és régi dátumhatár-egyezés IN-04/BR-03. |
| OP-017 | [GetVATCode](../../BillingRequestService/Server/SAjax.svc.cs#L720) | Részleges | VAT törzs és számlaszámítás | Ügyfél/cég szerinti alapértelmezés BR-03/08. |
| OP-018 | [GetCitybyZipCode](../../BillingRequestService/Server/SAjax.svc.cs#L784) | Hiányzik | Nincs irányítószám–város adapter | BR-08; dönteni kell a forrásról. |
| OP-019 | [TRS_GetWebLocalStorage_ByID](../../BillingRequestService/Server/SAjax.svc.cs#L816) | Elhagyásra javasolt | Blazor szerveroldali munkamenet és biztonságos konfiguráció váltja | Megőrzendő felhasználói preferenciák köre DEC-009. |
| OP-020 | [GetResCodes](../../BillingRequestService/Server/SAjax.svc.cs#L906) | Részleges | Resource törzs | Forrásmezők és inaktiválás BR-08. |
| OP-021 | [GetAllVatCode](../../BillingRequestService/Server/SAjax.svc.cs#L934) | Részleges | VAT törzs, céges szinkron és inaktiválás | Valós forráspróba IN-04. |
| OP-022 | [GetVATPercentbyCode](../../BillingRequestService/Server/SAjax.svc.cs#L961) | Részleges | Szerveroldali VAT-számítás | Régi kód/időbeli érvényesség referencia BR-03/08. |
| OP-023 | [GetAllMeasure](../../BillingRequestService/Server/SAjax.svc.cs#L987) | Részleges | Unit törzs, céges szinkron és inaktiválás | Valós forráspróba IN-04. |
| OP-024 | [GetNavisionImportData](../../BillingRequestService/Server/SAjax.svc.cs#L1007) | Részleges | 62 oszlopos export, tranzakció és fájlletöltés | Összevonás, formátum és tesztimport BR-04; exportdátum DEC-001. |
| OP-025 | [GetStatuses](../../BillingRequestService/Server/SAjax.svc.cs#L1034) | Átvezetve | Erősen típusos `RequestStatus`, workflow-policy és UI-feliratok | Importkód-megfeleltetés BR-12. |
| OP-026 | [GetInvoiceCalendarJobsbyPerson](../../BillingRequestService/Server/SAjax.svc.cs#L1061) | Hiányzik | Nincs külön hiányzó-szabály figyelmeztetés | BR-02/10, értesítési gazda DEC-011. |
| OP-027 | [GetAllRules](../../BillingRequestService/Server/SAjax.svc.cs#L1114) | Részleges | `/api/rules`, szabálylista és editor | Önálló szabálymodell, teljes szűrés és jogosultság BR-02. |
| OP-028 | [GetRuleByRuleHeaderID](../../BillingRequestService/Server/SAjax.svc.cs#L1153) | Részleges | Szabálylista elemének szerkesztése | A teljes régi fejléc/tételmodell BR-02. |
| OP-029 | [GetRuleProperties](../../BillingRequestService/Server/SAjax.svc.cs#L1403) | Részleges | Gyakoriság/állapot/határidő a contracts és editor része | Régi kódtáblák és feliratok referenciaellenőrzése BR-02/11. |
| OP-030 | [GetGeneratedRuleByInvoiceHeader](../../BillingRequestService/Server/SAjax.svc.cs#L1447) | Részleges | Szabály–sablonszámla kapcsolat és generált számla audit | Önálló/másolt szabály teljes szerződése BR-02. |
| OP-031 | [CheckRuleName](../../BillingRequestService/Server/SAjax.svc.cs#L1499) | Részleges | Mentéskori szabályvalidáció | Névhatókör DEC-003, teljes duplikációs teszt BR-02. |
| OP-032 | [GetGeneratedDatesfromEnableDateToToday](../../BillingRequestService/Server/SAjax.svc.cs#L1532) | Részleges | [RecurrencePolicy](../src/BillingRequest.Domain/RecurrencePolicy.cs) és generálás | Engedélyezési kezdőnap, szolgáltatási időszak és visszapótlás DEC-007/008, BR-03. |
| OP-033 | [GetNextGeneratedDates](../../BillingRequestService/Server/SAjax.svc.cs#L1611) | Átvezetve | `POST /api/rules/preview`; hóvége/szökőév/negyedév tesztek | Üzleti referencia még kell a pénzügyi elfogadáshoz. |
| OP-034 | [GetSeniorPlanningDataWithResurce](../../BillingRequestService/Server/SAjax.svc.cs#L1650) | Részleges | Forecast számítás/UI, stabil azonosítós SeniorPlanning adapter, audit, részhiba és retry | Valós IN-04 végpont és régi képlet-referencia kell. |
| OP-035 | [GetRuleHeaderHistory](../../BillingRequestService/Server/SAjax.svc.cs#L1716) | Részleges | Egyesített szabályaudit `/api/rules/{id}/history` | Régi fejlécmezők és importált audit eredete BR-02/12. |
| OP-036 | [GetRuleBodyHistory](../../BillingRequestService/Server/SAjax.svc.cs#L1740) | Részleges | Egyesített szabályaudit | Tételszintű történeti paritás BR-02/12. |
| OP-037 | [GetHUFValueFromOtherCurrency](../../BillingRequestService/Server/SAjax.svc.cs#L1762) | Részleges | Árfolyamquote, szerveroldali pénznempolicy és ellenőrzött árfolyamszinkron | Valós árfolyamforrás és referenciaösszegek IN-04/BR-03. |
| OP-038 | [isPropertySameOnRuleAndBaseInvoice](../../BillingRequestService/Server/SAjax.svc.cs#L1819) | Hiányzik | Nincs külön eltérésvizsgálat | A szabály és sablon közti mezőlista/reakció BR-02/DEC-010. |
| OP-039 | [GetBillingFormReport](../../BillingRequestService/Server/SAjax.svc.cs#L1858) | Részleges | 32 oszlopos Data munkalap, dátum- és összegcellák tesztelve | Pivot, KPI és referenciafájl BR-06. |
| OP-040 | [ResetFormStatus](../../BillingRequestService/Server/SAjax.svc.cs#L1913) | Részleges | Verziózott workflow-átmenetek, kötelező indok, audit, adminisztrátori Submitted → Reverted és vezetői Approved → Created | Céges szerepkörmapping BR-07; automatikus értesítés BR-10. |
| OP-041 | [ResetRevertedForms](../../BillingRequestService/Server/SAjax.svc.cs#L1954) | Részleges | Atomi újraexport-visszaállítás és audit | Régi fájlnév/batch szemantika BR-04. |
| OP-042 | [DeleteForm](../../BillingRequestService/Server/SAjax.svc.cs#L2019) | Részleges | Csak kézi Created igény soft archive-ja, sablonvédelem, verzió- és írásjog-ellenőrzés | Megőrzési idő és végleges adminisztratív törlés BR-13. |
| OP-043 | [SaveForm](../../BillingRequestService/Server/SAjax.svc.cs#L2048) | Átvezetve | Create/update, szerveroldali validáció/számítás, optimistic concurrency és audit | Pénzügyi paritás referencia nélkül nem igazolt; BR-03. |
| OP-044 | [UploadFile](../../BillingRequestService/Server/SAjax.svc.cs#L2401) | Átvezetve | Mentés előtti felhasználóhoz kötött 24 órás draft, atomi számlához rendelés; mentés utáni verziózott feltöltés; 10 MB/20 fájl, típus- és fájlnévvédelem, SHA-256 | Régi állományok importja BR-12, külső bizonylattár BR-09. |
| OP-045 | [DownloadFile](../../BillingRequestService/Server/SAjax.svc.cs#L2444) | Átvezetve | Jogosultságvizsgált attachment download és `nosniff` | Importált fájlhash/útvonal BR-09/12. |
| OP-046 | [SetExportStatus](../../BillingRequestService/Server/SAjax.svc.cs#L2476) | Részleges | Exportállapot, batch, audit és visszaállítás egy tranzakcióban | A régi exportdátum átírásának megtartása DEC-001/BR-04. |
| OP-047 | [CompleteForm](../../BillingRequestService/Server/SAjax.svc.cs#L2554) | Részleges | A Form List Load ledger/PDF/SeniorPlanning adaptert futtat; idempotens könyvelés, audit és részhiba automatizált/dev2 | Valós Synapse/Navision IN-04 oda-vissza próba kell. |
| OP-048 | [PostForm](../../BillingRequestService/Server/SAjax.svc.cs#L2593) | Részleges | Postázási sor és `MarkPosted` | Tényleges kézbesítés/bizonylat és retry BR-09/10. |
| OP-049 | [SendMails](../../BillingRequestService/Server/SAjax.svc.cs#L2643) | Részleges | Outbox-szerű queue és letölthető `.eml` | Valódi küldő, lease/retry és szolgáltatói azonosító BR-10. |
| OP-050 | [SaveRule](../../BillingRequestService/Server/SAjax.svc.cs#L2742) | Részleges | Mentés, időzített állapot és konkurenciavédelem | Önálló teljes szabályadat BR-02. |
| OP-051 | [DeleteRule](../../BillingRequestService/Server/SAjax.svc.cs#L3049) | Részleges | Soft archive, generált szabály törlésvédelme | Régi státusz/jogosultság teljes mátrixa BR-02/07. |
| OP-052 | [SendRevertNotification](../../BillingRequestService/Server/SAjax.svc.cs#L3770) | Hiányzik | A leltározott elem belső helper, nem WCF endpoint | Revert eseményből outbox üzenet BR-10. |
| OP-053 | [GetBudgets](../../BillingRequestService/Server/SAjax.svc.cs#L4653) | Részleges | `MasterDataKind.Budget` | Külső budget forrás és képlet BR-06/08. |
| OP-054 | [CreateFileToken](../../BillingRequestService/Server/SAjax.svc.cs#L4699) | Részleges | Ledgerhez rendelt PDF stabil forrásazonosítóval, hash-sel és hitelesített csatolmány-URL-lel | Valós bizonylattár-feloldás IN-04. |
| OP-055 | [DownloadDocument](../../BillingRequestService/Server/SAjax.svc.cs#L4746) | Részleges | Jogosultságvizsgált PDF-letöltés; idegen cég/igény és stabil ID-ütközés tiltott | Valós bizonylattár letöltési próba IN-04. |
| OP-056 | [GenerateInvoicesFromRuleDaily](../../BillingRequestService/Server/SAjax.svc.cs#L4801) | Részleges | [GenerationWorker](../src/BillingRequest.Api/GenerationWorker.cs), Budapest-nap és idempotencia | Alapból kikapcsolt; több példány, hiba és hosszú kiesés BR-10/DEC-008. |
| OP-057 | [GenerateInvoicesFromRuleByDate](../../BillingRequestService/Server/SAjax.svc.cs#L4847) | Részleges | `POST /api/rules/generate` és tranzakciós batch | Hozzáférés, szolgáltatási időszak és backfill-határ BR-02/03. |
| OP-058 | [DeleteKurvasokSzamla](../../BillingRequestService/Server/SAjax.svc.cs#L4882) | Elhagyásra javasolt | Nincs romboló HTTP-végpont | Retenció/takarítás csak adminisztratív runbook szerint, DEC-012/BR-13. |

Összesítés: **10 átvezetve, 42 részleges, 4 hiányzik, 2 elhagyásra javasolt**. OP-052 belső helperként leltározott hiányzó viselkedés. A 58 sor teljességét a `tools/Verify-Br01.ps1` ellenőrzi az automatikusan kinyert service-leltárhoz képest.

## Kliensszerződés és gazdátlan hívások

A régi Angular kliens 52 egyedi, statikusan felismerhető service URL-t használ a service-fájlokból és közvetlen komponenshívásokból. Források: [billing-form.service.ts](../../BillingRequestFormClient/src/app/billing-form/billing-form.service.ts), [data-collector.service.ts](../../BillingRequestFormClient/src/app/data-collector.service.ts), [request-list.service.ts](../../BillingRequestFormClient/src/app/request-list/request-list.service.ts), [rule-editor.service.ts](../../BillingRequestFormClient/src/app/rule-editor/rule-editor.service.ts), [global.service.ts](../../BillingRequestFormClient/src/app/global.service.ts).

- `GetSeniorPlanningData` és `GetSeniorPlanningDataWithCurrency` klienshívás létezik, de a `SAjax.svc.cs` fájlban nincs azonos nevű publikus művelet. Ezek hibás vagy már elhalt szerződések; funkcionális igényüket BR-06/09 alatt a képernyő és referenciaadat alapján kell eldönteni.
- `GetAllFormsTest` klienshívás létezik, publikus service-művelet nincs; elhagyásra javasolt fejlesztői maradvány, üzleti döntés: DEC-013.
- `SendRevertNotification` szerepel az 58-as regex-leltárban, de belső `void` helper, nem `[OperationContract]`. A visszaküldési értesítés maga valós üzleti viselkedés, ezért BR-10 gazdát kapott.
- `DownloadFile`, `GetAllResources` és `GetHUFValueFromOtherCurrency` publikus régi műveletek, de a jelenlegi Angular service-fájlokból nem találtunk aktív közvetlen hívást. Nem tekintjük automatikusan elhagyhatónak, mert lehet külső hívó vagy dinamikus útvonal.

## SQL üzleti elemek

A [tételes SQL-mátrix](legacy-sql-inventory.md) mind a **191** deklarált objektumot forrássorral, státusszal és alkalmazásrétegbeli gazdával tartalmazza: 48 függvény, 30 eljárás, 36 tábla és 77 nézet. A gépi változat: [legacy-sql-inventory.json](legacy-sql-inventory.json).

| Besorolás | Darab | Gazda |
|---|---:|---|
| Átvezetve | 1 | Új sémán működő névütközés-védelem |
| Részleges | 28 | Recurrence/generálás és alap riport, referenciaazonosság nélkül |
| Hiányzik | 160 | Lekérdezési policy, importmapping, master data, jogosultság, dispatch, SeniorPlanning, riport és árfolyam |
| Elhagyásra javasolt | 2 | `clearBillingData`, `removeOldHistories`; helyettük jóváhagyott retenciós eljárás kell |

A 36 régi tábla közül 28 kifejezetten offline adatmapping-feladat. Ezeket nem kell az új sémában név szerint újrateremteni; BR-12-ben minden forrásmezőnek, kapcsolatnak és történeti jelentésnek kell új cél vagy dokumentált elhagyási döntés. A dev2 új adatbázisában továbbra sincs üzleti view, function, procedure vagy trigger.

## Konfigurációk, időzítések és külső függőségek

| ID | Régi függőség | Forrás | Új állapot és gazda |
|---|---|---|---|
| DEP-001 | Angular service URL és környezeti build | [global.service.ts](../../BillingRequestFormClient/src/app/global.service.ts), `src/environments` | Új `ApiBaseUrl`; telepítési érték BR-13. |
| DEP-002 | Saját tokenkiadás és régi user mapping | [AuthManager.cs](../../BillingRequestService/Server/Features/AuthManager.cs) | OIDC/Bearer részleges; céges IdP BR-07. |
| DEP-003 | BillingRequest régi adatbázis | [Web.config](../../BillingRequestService/Server/Web.config) | Csak offline forrás/export lehet BR-12-ben; az új alkalmazás nem csatlakozhat hozzá. |
| DEP-004 | PS Intranet job- és személyadat | [PSIntranet model](../../BillingRequestService/Server/PSIntranet_Model.Context.cs) | Forrásfüggetlen szinkronmag és felelősmezők kész; valós PS Intranet adapter/szerződés IN-04, jogosultság BR-07. |
| DEP-005 | Azure Synapse ügyfél, törzs, ledger, budget | [AzureSynapseHandler.cs](../../BillingRequestService/Server/HelperClasses/Azure/AzureSynapseHandler.cs) | Törzs- és ledger snapshot szerződés, idempotencia és audit kész; valós tesztvégpont IN-04 nincs bekötve. |
| DEP-006 | Navision import/export | [GetNavisionImportData](../../BillingRequestService/Server/SAjax.svc.cs#L1007) | Fájl előállítás részleges; tesztimport BR-04. |
| DEP-007 | SeniorPlanning | [SeniorPlanningConnection.cs](../../BillingRequestService/Server/HelperClasses/SeniorPlanning/SeniorPlanningConnection.cs) | Forecast és külső snapshot adapter kész; valós IN-04 végpont és referencia hiányzik. |
| DEP-008 | Hálózati PDF/bizonylattár | [CreateFileToken](../../BillingRequestService/Server/SAjax.svc.cs#L4699) | Stabil ID/hash/cég alapján hozzárendelt, jogosultságvédett PDF kész; valós táradapter IN-04. |
| DEP-009 | Régi levélküldő `sendMails` | [SendMails](../../BillingRequestService/Server/SAjax.svc.cs#L2643) | Queue és `.eml` részleges; küldő/retry BR-10. |
| DEP-010 | Napi szabálygenerálás külső hívással | [GenerateInvoicesFromRuleDaily](../../BillingRequestService/Server/SAjax.svc.cs#L4801) | Belső worker elkészült, alapból tiltott; production scheduling BR-10/13. |
| DEP-011 | Történettakarítás és destruktív SQL | [SQL leltár](legacy-sql-inventory.md) | Nincs automatikus törlés; retenció és jóváhagyott runbook BR-13. |
| DEP-012 | Felhasználói kézikönyv és dashboard link | [global.service.ts](../../BillingRequestFormClient/src/app/global.service.ts) | Statikus asset és menü részben átvezetve; cél-URL/UI BR-11/13. |

Titkot, régi connection string értéket vagy éles címet ez a leltár nem másol át. A fejlesztési adatbázis korlátozását a [CONFIGURATION](CONFIGURATION.md) és automatizált policy-tesztek rögzítik.
