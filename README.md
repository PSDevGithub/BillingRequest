# BillingRequest – .NET 10 / Blazor

[Az új architektúra és a régi rendszerhez képesti változások](docs/ARCHITECTURE.md) – magyar nyelvű áttekintés, folyamatábrával, rétegfelelősségekkel és a még nyitott elfogadási pontokkal (2026-10-28).

Egy Visual Studio solution, külön API és Blazor WebAssembly kliens. A képernyők a böngészőben futnak; statikus IIS/nginx webhely szolgálja ki őket, .NET telepítés nélkül. A céges bejelentkezést az API kezeli. Az üzleti szabályok C# alkalmazáskódban vannak; az új adatbázis táblákat, kulcsokat és indexeket tartalmaz.

A teljes régi rendszer éles kiváltása még nincs igazolva. A konkrét hiányokat a [funkciótérkép](docs/MIGRATION.md) és az [UI-azonossági jegyzék](docs/UI-COMPATIBILITY.md) tartalmazza. A Blazor képernyők az eredeti elrendezést, feliratokat és stílusokat követik; a teljes vizuális azonosság még ellenőrzés alatt van.

**A további munka terve:** [teljes átállási terv, BR-01–BR-15](docs/TRANSITION-PLAN.md) · [munkasor és aktuális állapot](docs/WORK-QUEUE.md) · [próbaátállás, élesítés és visszaállás](docs/CUTOVER-RUNBOOK.md). A BR-01 leltár elkészült: [funkciómátrix](docs/BR-01-FUNCTION-MATRIX.md) · [paritási tesztek](docs/BR-01-PARITY-TESTS.md) · [döntési jegyzék](docs/BR-01-DECISIONS.md). A BR-05 eredménye és nyitott elfogadási pontjai: [számlaűrlap-munkafolyamatok](docs/BR-05-INVOICE-WORKFLOWS.md).

## Helyi indítás

A két indítási projekt: **Api + Client.WebAssembly**. A korábbi Client host megszűnt. Helyi fejlesztéshez .NET SDK és Node.js szükséges; a frontend éles kiszolgálásához egyik sem kell. [Publikálás és statikus telepítés](docs/STATIC-CLIENT-DEPLOYMENT.md).

.NET SDK 10.0.400 szükséges. Visual Studióban nyisd meg a `BillingRequest.sln` fájlt és válaszd a `BillingRequest – Dev2 (legacy login)` többprojekt-indítási profilt. Ez a régi `inside2` IdentityServer `billingui` kliensével jelentkeztet be, miközben az API a DPAPI-val védett helyi beállításból a dev2 `BillingRequest_Refactoring` adatbázist használja. PowerShellből:

```powershell
.\tools\Start-LegacyAuth.ps1
```

A hitelesítés nélküli fejlesztői admin profil Visual Studióban `BillingRequest – Dev2 (local admin)` néven, PowerShellben `.\tools\Start-Local.ps1` paranccsal maradt meg automatizált és hibakeresési célra.

- Blazor régi beléptetéssel: http://localhost:4200
- Blazor helyi admin profillal: http://localhost:5181
- API: http://localhost:5180/health
- Adatbázis: dev2 / `BillingRequest_Refactoring`; a kapcsolati titok nem kerül a projektfájlokba.
- Külön SQLite indítás szükség esetén: `.\tools\Start-Local.ps1 -DatabaseProfile Sqlite`, illetve az API `sqlite` launch profile.

A `local admin` profil Development környezetben, rögzített fejlesztői adminnal fut. A `legacy login` profil a régi céges belépést használja. Mindkét alkalmazás csak localhoston figyel; futás közben egyik sem kapcsolódik a régi adatbázishoz.

## Megvalósított folyamatok

- Számlaigény szerkesztése, másolása, archiválása, jóváhagyása, beküldése és visszaküldése; verzióellenőrzés és tranzakciós audit.
- Mentett, verziózott számítási eredmény; tételárfolyam, külön admináfa, fix adminisztrációs díj, negatív egységár.
- Konfigurálható háttérgenerálás budapesti dátummal, külön audit-szereplővel, ismétlésvédelemmel; alapból kikapcsolva.
- Számlázási naptár, régi naptárfüggvény külön kompatibilitási móddal, időzített állapotok, történet, idempotens generálás a legutóbbi igény alapján.
- Törzsadatok és dátumozott árfolyamok kezelése; keresztárfolyam-számítás.
- Mentés előtti, felhasználóhoz kötött és 24 órás csatolmány-draftok atomi számlához rendelése; mentés utáni jogosultságvizsgált csatolmányok, fájlméret-/darabkorlát, SHA-256 és audit.
- Tárolt XLSX/CSV exportcsomag, 62 oszlopos Navision-adatszerkezet, tranzakciós Exported állapot; külön bizonylategyeztetéssel Completed állapot.
- Exportcsomag visszaállítása és szelektív újraexport, eredeti fájl megőrzésével és egy tranzakcióban.
- Postázás jelölése, e-mail várólista és letölthető `.eml` előkészítés. Külső levélküldés nincs bekötve.
- Régi oszloprendű, 32 oszlopos tételes Excel-adatlap, teljesítési esemény/időszak alapú szűréssel; havi tervezési/tényadatok.
- Szerveroldali szerepkör- és jobjogosultság; JWT-hitelesítés, konfigurálható OIDC bejelentkezés az API-ban.

## Felépítés

| Projekt | Feladat |
|---|---|
| Contracts | HTTP-adatkontraktusok |
| Domain | Számítások, naptár, exportleképezés, státuszszabályok |
| Application | Használati esetek, jogosultság, audit és tranzakcióhatár |
| Infrastructure | EF Core, SQLite/SQL Server, külön migrációk |
| Api | HTTP API, OIDC/tokenkezelés, BFF és letöltések, hibakezelés |
| Client.WebAssembly | Böngészőben futó Blazor oldalak, komponensek, UI-állapot, CSS és JavaScript; csak a Contracts projektre hivatkozik |
| Tests | Domain-, API-, jogosultsági, migrációs és tranzakciós tesztek |
| Schema | Offline DDL és a kizárólag engedélyezett dev2 adatbázis kezelése |

## dev2 és hitelesítés

Részletes parancsok: [fejlesztői adatbázis és OIDC](docs/CONFIGURATION.md).

A SQL Server profil az engedélyezett `10.0.1.17\PSDEV2,15001 / BillingRequest_Refactoring` célt és a korábbi dev2 aliasokat engedi. A megadott kapcsolat Windows-védett helyi tárolóból használható a `tools/Use-Dev2.ps1` scripttel. A VPN csatlakoztatása után az összes migráció és a visszagörgetett SQL Server integrációs próba sikeres. Az API dev2 profillal fut; az adatbázis 30 felhasználói táblát tartalmaz. Az egyetlen alkalmazás által hívott adatbázis-eljárás a jóváhagyott `dbo.sendMails` Database Mail adapter.

## Ellenőrzés

```powershell
dotnet build BillingRequest.sln
dotnet test BillingRequest.sln
dotnet run --project tools/BillingRequest.Schema
```

A sémagenerátor paraméter nélkül offline működik. A `docs/database/*-schema.sql` új, üres adatbázisok sémája; a `sqlserver-migrations.sql` idempotens EF-migráció. Ezek nem a régi adatbázist frissítő szkriptek. Ne futtasd őket éles adatbázison.

[Ellenőrzési eredmények](docs/VERIFICATION.md) · [Átállás és hiányok](docs/MIGRATION.md) · [Régi SQL-leltár](docs/legacy-sql-inventory.md)

