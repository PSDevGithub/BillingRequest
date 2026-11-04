# Fejlesztői adatbázis és hitelesítés

## 2026-11-04 – BR-CONFIG-INTRANET, egyesített integrációs konfiguráció

A felhasználó kérésére a három integrációs titok az API egyetlen `appsettings.json` fájljába került: `ReferenceDataSync:Credential`, `DocumentCredential`, `IntranetConnectionString`. A két BC és az Intranet DPAPI-útvonalkulcs az API alapkonfigurációjából eltávolítva. Az Intranet adat a meglévő helyi DPAPI-forrásból átemelve, kimenetbe nem került. A korábbi `appsettings.Credentials.local.json` betöltése és forrásfájlja megszűnt; csomagba nem kerül.

A valódi appsettings.json Gitből kizárt és a Git-indexből eltávolított; a fájl helyben megmarad, publishkor az API-csomagba kerül. Titokmentes `appsettings.example.json` szolgál új checkout beállításához, nem futásidejű konfiguráció és nem publikált fájl. Az API alkalmazásbeállításai továbbra sem olvasnak system environment variable providert. A dev2 SQL korábbi konfigurációja és az offline Schema DPAPI-kompatibilitása változatlan; ez a kérés az integrációs credentialöket érintette.

Ellenőrzés: **11/11** célzott teszt (`tmp/intranet-inline-tests.log`), köztük inline Intranet credential mellett tiltott SQL-cél elutasítása, hálózati kapcsolat és titokkiírás nélkül. API Release publish sikeres: `artifacts/api-consolidated-settings`, napló `tmp/intranet-inline-publish.log`. A publikált appsettings bájtra egyezik, nincs benne a három útvonalkulcs; külön credential és példa nem kerül a csomagba. Git kizárás és titokmentes példa ellenőrizve. Külső Intranet/BC elérés, adatbázis-kapcsolódás és telepítés nem történt, ezek igazolása nyitott.


## Business Central hitelesítés appsettingsből (2026-11-04)

A felhasználó kérésére az API `ReferenceDataSync:Credential` és `ReferenceDataSync:DocumentCredential` szekciókat olvas, mindkettő `TenantId`, `ClientId`, `ClientSecret` mezőkkel. A valódi értékek a Gitből kizárt `src/BillingRequest.Api/appsettings.Credentials.local.json` fájlban vannak, a korábbi helyi DPAPI-adatokból átemelve. Az API minden környezetben betölti, és publikáláskor az API-csomagba másolja. Az alap `appsettings.json` csak üres mezőket tartalmaz. Ez a fájl olvasható titkokat tartalmaz: a szerveroldali API konfigurációja, nem kerülhet a statikus frontendbe vagy Gitbe.

A két Business Central DPAPI-fájl az API-hoz többé nem szükséges. A régi offline Schema eszköz explicit DPAPI-beállításai kompatibilitásként megmaradtak. Az Intranet és a dev2 SQL DPAPI-kezelése változatlan. Hiányosan kitöltött inline credential hibát ad, nem vált vissza csendben DPAPI-ra. A lentebbi korábbi Business Central DPAPI-leírások az offline eszközökre/történeti állapotra vonatkoznak.


## Engedélyezett SQL Server

A megerősített cél: `10.0.1.17\PSDEV2,15001`, adatbázis: `BillingRequest_Refactoring`. Kizárólag ez a pontos cím/instance/port és a korábbi dev2 aliasok engedélyezettek; más adatbázis, attach/failover és TrustServerCertificate továbbra is tiltott. A felhasználó az új címhez kifejezetten `Encrypt=false` beállítást adott: a titkosítási kivétel csak erre az egy végpontra vonatkozik. A dev2 aliasok továbbra is ellenőrzött, titkosított kapcsolatot kérnek.

A megadott kapcsolat Windows DPAPI-val védve, a `.local/dev2.connection.dpapi` fájlban található. Csak ugyanazon Windows-felhasználó tudja visszafejteni. Ez a könyvtár gitignore alatt van; jelszó nincs az appsettings fájlokban, dokumentációban vagy parancssori argumentumban. A segédscript csak a gyermekfolyamat környezetébe adja át a kapcsolatot, majd visszaállítja a környezetet.

```powershell
# Előbb build; utána csak kapcsolat- és sémaellenőrzés:
.\tools\Use-Dev2.ps1 -Mode Inspect
# A refactoring adatbázis függő EF-migrációi:
.\tools\Use-Dev2.ps1 -Mode Apply
# Teljes SQL munkafolyamat kitalált adatokkal, a végén ROLLBACK:
.\tools\Use-Dev2.ps1 -Mode Smoke
# API a már migrált dev2 adatbázissal; kliens külön indítható:
.\tools\Use-Dev2.ps1 -Mode Api
```

A kapcsolat megnyitása után `SELECT DB_NAME()` ellenőrzés előzi meg a migrációt. A sikeresen lefutott smoke próba: mentés/visszaolvasás, sorszám, jogosultsági lekérdezés, elavult verzió elutasítása, státuszváltás, többcéges export, bizonylategyeztetés, riport, levélelőállítás, ismétlésvédett szabálygenerálás, időzített állapot és törlésvédelem, valamint törzsadat-szinkron beszúrás/módosítás/inaktiválás. A próba minden üzleti adatát tranzakcióval visszagörgeti; SQL Server identity sorszámokban ettől maradhat kihagyás. Külső levélküldés nincs benne.

2026-09-25: a VPN csatlakoztatása után a kapcsolat, az összes migráció és a kibővített smoke próba sikeres. Az adatbázis 25 felhasználói táblát, 0 üzleti nézetet/eljárást/függvényt/triggert tartalmaz; nincs függő migráció. A kitalált smoke adatok visszagördültek.

A régi céges bejelentkezéssel a `./tools/Start-LegacyAuth.ps1`, illetve a Visual Studio `BillingRequest – Dev2 (legacy login)` megoldásprofilja indít. A `billingui` kliens regisztrált helyi callbackje miatt a Blazor címe ebben a profilban `http://localhost:4200`. A `./tools/Start-Local.ps1` és a `BillingRequest – Dev2 (local admin)` profil megmaradt hitelesítés nélküli fejlesztési/automatizált tesztelési célra. A fejlesztői API-profilok a `appsettings.Development*.json` fájlokból olvasnak; a dev2 kapcsolatot továbbra is a `.local/dev2.connection.dpapi` fájlból oldják fel, környezeti változó átadása nélkül. SQLite csak kifejezetten `-DatabaseProfile Sqlite` paraméterrel vagy az API `sqlite` launch profile-jával indul.

A Schema tool külön CLI, továbbra is fogad `BILLINGREQUEST_DEV2_CONNECTION` környezeti változót. Az API-ban a `Database:Provider=Dev2` az `appsettings` része; Production környezetben a `ConnectionStrings:BillingRequest` a Gitből kizárt `appsettings.Production.local.json` fájlban kötelező. Az API alkalmazásbeállításainak környezeti változó forrása eltávolítva. Az induláskori migráció alapból tiltott az `appsettings.Production.json` fájlban. SQLite módban külső connection string nem adható meg.

## Ütemezett generálás

Böngészős exportpróbához külön helyi profil használható: `Database__Provider=Sqlite`, `Database__LocalProfile=ExportQa`. Ez kizárólag a solution `.local/billingrequest.export-qa.db` fájlját használja; a normál `Development` profil továbbra is `.local/billingrequest.v2.dev.db`. Egyéb profil vagy külső SQLite connection string nem engedélyezett. A QA fájl kitalált tesztszámlákat tartalmaz, nem importált céges adatot. A két profilt ugyanazon port miatt egymás után indítsd; teszt után a szokásos dev2 indítással térj vissza.

Az API `Generation` konfigurációja: `Enabled` (alapból true), `IntervalMinutes` (1–1440, alapból 15), `TimeZone` (alapból Europe/Budapest). Induláskor, majd a megadott időközönként fut, minden alkalommal új DI-scope/adatbáziskontextus alatt. A műveletek audit-szereplője `system:billing-generation`; ez nem HTTP-bejelentkezési szerepkör. A többpéldányos lease megakadályozza a párhuzamos batch-et, a rule+dátum idempotenciakulcs és a régi névazonosság pedig az ismételt számlalétrehozást. Egy hibás rule a futásnaplóba kerül, a többi rule generálása folytatódik.

A generálási kulcs, valamint a rule ID + számladátum egyezés megakadályozza a dupla számlákat a natív és a migrált adatokon is. Sikertelen szabályt a futás hibaként naplóz, majd folytatja a többi szabállyal. A korábbi 9 napos visszapótlási ablak megmaradt; hosszabb leállás külön kezelést igényel. Az ütemező be van kapcsolva. Több alkalmazáspéldányos terheléspróba még szükséges.

## Vállalati bejelentkezés

API-beállítások: `Authentication:Mode=Bearer`, HTTPS `Authentication:Authority`, `Authentication:Audience` az `appsettings.Production.json` fájlban. A token aláírása, kibocsátója, címzettje és lejárata ellenőrzött. A régi BillingRequest-kompatibilis profil `Authentication:Identity:UseLegacyUserProfiles=true` mellett a numerikus `sub` claimet a migrált `UserProfiles` táblához rendeli. Az inside2 IdP jelenlegi, lejárt X.509 aláíró tanúsítványához a Production és a legacy Development appsettings fájlban az `Authentication:Compatibility:AllowExpiredSigningCertificate=true` célzott átmeneti kapcsoló aktív; ez csak a tanúsítvány időablakát kerüli meg, az RS256 aláírás és a többi tokenellenőrzés megmarad. Az IdP tanúsítványcseréje után a kapcsolót el kell távolítani. A felhasználócsomag frissítése: `Invoke-LegacyImport.ps1 -Mode ExportUsers`, majd `-Mode ApplyUsers`; a forrás csak olvasható kapcsolatot kap. Az általános csoportos mód továbbra is konfigurálható a `GroupRoles` beállítással.

A böngészős OIDC-bejelentkezés a Client.WebAssembly `wwwroot/appsettings*.json` fájljainak `Authentication` szekcióját használja, a közvetlen API-cím a `BillingApi:BaseUrl`. A `billingui` kliens `openid profile authorization billing` scope-okat kér. Az API JWT-ellenőrzése a saját `Authentication` szekciójából olvas; a frontend origineket a `BrowserClients:AllowedOrigins` sorolja fel. BFF és szerveroldali böngészős tokentár nincs.

## WebAssembly kliens (2026-10-28)

A `BillingRequest.Client.WebAssembly` önálló, statikusan publikálható kliens. A frontend webszerverén nem kell .NET runtime vagy Hosting Bundle. A .NET WebAssembly runtime a böngészőben fut, az alkalmazás fájljaival együtt töltődik le.

Publikálás: a Client.WebAssembly `Test`/`Production` profiljával vagy `dotnet publish` paranccsal, külön publikáló PowerShell nélkül. A kliens publikus konfigurációja a `wwwroot/appsettings*.json` fájlokban van. Részletek: [STATIC-CLIENT-DEPLOYMENT](STATIC-CLIENT-DEPLOYMENT.md). A kliens és az API külön publikálható. A VS solution profilok Api + Client.WebAssembly indításúak, a helyi statikus fejlesztői szerverhez Node.js szükséges.

A statikus kiszolgálás, közvetlen API-cím, OIDC callback, CORS és publikálás részletei: [telepítési leírás](STATIC-CLIENT-DEPLOYMENT.md).

A vállalati callback/logout, IIS/ARR és Visual Studio F5 ellenőrzése külön külső elfogadási pont. A korábbi BR-WASM-01 hostos publikálási utasítását ez a változás felváltja.

## Integrációk

A BR-08 alapértelmezett `BusinessCentralSynapse` adaptere a régi alkalmazás Azure Synapse `BCSync` Business Central olvasási modelljét, valamint a `PS_Intranet_Latest` jobnézetét olvassa. Az engedélyezett forráscímek fixen korlátozottak, a kapcsolatok `ApplicationIntent=ReadOnly` módban nyílnak. A hitelesítés a gitből kizárt `.local/business-central-reference.dpapi` és `.local/intranet-reference.dpapi` fájlban van; létrehozásukhoz a `tools/Configure-BusinessCentralReference.ps1` és `tools/Configure-IntranetReference.ps1` használható. A Visual Studio dev2 profilok óránként futtatják a szinkront. Kézi dev2 futás: `tools/Use-Dev2.ps1 -Mode Reference`.

A Form List bizonylatletöltése a Business Central Data Lake külön szolgáltatásazonosítóját használja. Ezt a gitből kizárt `.local/business-central-document.dpapi` fájl tárolja Windows DPAPI-védelemmel; beállítása a `tools/Configure-BusinessCentralDocument.ps1` scripttel történik. A kapcsolat read-only, a tárhelyfiók, fájlrendszer és engedélyezett cégek kódban korlátozottak. Ha a dokumentum még nem található a Data Lake-ben, a `ReferenceDataSync:DocumentLegacyRoot` alatti régi, csak olvasható fájlmegosztás következik; az útvonal cégenként és biztonságos PDF-fájlnévre korlátozott. Kézi dev2 Data Lake olvasási próba: `tools/Use-Dev2.ps1 -Mode Document`.

Az offline JSON adapterhez `ReferenceDataSync__Provider=Json` és abszolút `ReferenceDataSync__SnapshotPath` szükséges. A fájl szerződését és a `completeScopes` inaktiválási szabályát a [BR-08 jegyzőkönyv](BR-08-REFERENCE-SYNC.md) rögzíti. Az admin API `POST /api/reference-sync`, `GET /api/reference-sync` és `GET /api/reference-sync/{id}` végpontjai indítják és mutatják a futásokat. Titok vagy connection string nem kerülhet JSON snapshotba.

A BR-09 Load alapértelmezett `ExternalOperations__Provider=BusinessCentralSynapse` adaptere a BR-08 DPAPI-védett Business Central hitelesítésével, read-only kapcsolaton olvassa az exportált űrlapokhoz tartozó customer ledger bizonylatszámokat. Ennél a providernél `SnapshotPath` nem kell. Az izolált tesztadapterhez `ExternalOperations__Provider=Json` és abszolút `ExternalOperations__SnapshotPath` szükséges. Az `ExternalOperations__TimeoutSeconds` 1–300 másodperc; az alapértelmezett valós adapter 120 másodpercet kap. A szerződést a [BR-09 jegyzőkönyv](BR-09-EXTERNAL-OPERATIONS.md) tartalmazza. A `POST /api/external-operations/load` indítja a betöltést; a `/api/external-operations/runs` végpontok adják a futás- és hibajegyzéket. Csak Administrator és Finance használhatja.

A felelősszűrés régi besorolásának megőrzéséhez két opcionális, hitelesített tokenclaim használható: `billing_legacy_user_type` (régi ID_Type egész szám) és `billing_legacy_pmsa` (régi PMSA, például Manager vagy Assistant). Ezek csak a felelősszűrő személylistáját és Other ágát befolyásolják; hozzáférési jogosultságot nem adnak. Claim nélkül Manager/Assistant esetén Senior/Invoice Responsible, más szerepkörnél Manager/Regional Manager az alapértelmezés. Éles megfeleltetéshez a tényleges régi besorolás importja kell. A jobtörzsben a négy felelős azonosítója és neve külön mező; az adminfelületen/API-n rögzíthető. Azonos nevű személyek külön azonosítóval külön választhatók.

A Navision export letölthető fájl; nem küld automatikusan külső rendszerbe. A ledger/import API kézi vagy későbbi adapterből érkező egyeztetést fogad. Az e-mail várólista és `.eml` nem küld levelet, a Pending állapot letöltéskor megmarad. Az új kód nem használja a régi konfigurációkban talált hitelesítési adatokat vagy szervereket.
