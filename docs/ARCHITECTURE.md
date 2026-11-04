# BillingRequest – az új rendszer architektúrája és a változások

Állapotkép: **2026. október 28.** · Célközönség: projektgazdák, fejlesztők és üzemeltetők.

Ez a dokumentum a jelenlegi forráskód alapján mutatja be az új rendszer felépítését. A korábbi teszt- és integrációs eredmények a projekt ellenőrzési jegyzőkönyvéből származnak. A 2026-10-28-i frissítés a WebAssembly-átállást tartalmazza; helyi, izolált teszt történt, vállalati integrációs elfogadás nem.

## 1. Mi változott a rendszer egészében?

A BillingRequest korábbi Angular kliensét és WCF szolgáltatását egyetlen Visual Studio solutionben fejlesztett, .NET 10 alapú megoldás váltja fel. A felület Blazor WebAssembly, a kiszolgáló ASP.NET Core HTTP API. A számlázási számítások, állapotváltások, generálási szabályok és exportleképezések C# kódba kerültek. Az adatbázis fő feladata az adatok, kapcsolatok, integritási korlátok és indexek kezelése.

A felhasználói cél a megszokott képernyők és munkafolyamatok megtartása. Az átírás elsősorban a rendszer belső szerkezetét, tesztelhetőségét és üzemeltetési átláthatóságát változtatja meg. A teljes funkcionális és vizuális egyezés, valamint az éles kiváltás még nincs elfogadva.

| Terület | Korábbi rendszer | Új rendszer és következménye |
|---|---|---|
| Fejlesztési egység | Külön Angular kliens és WCF szolgáltatás | Egy solution, hat alkalmazásprojekt, tesztprojekt és két segédprogram |
| Felület | Angular, böngészőben futó alkalmazáslogika | Blazor WebAssembly; a komponensek a böngészőben futnak |
| Szolgáltatási határ | WCF szolgáltatásműveletek | ASP.NET Core HTTP API, közös, típusos adatszerződésekkel |
| Üzleti működés | Kliens-, szolgáltatás- és SQL-objektumok között megosztva | C# Domain és Application réteg; infrastruktúra-adapterekkel |
| Adattárolás | Örökölt séma és üzleti SQL-objektumok | EF Core modell, verziózott SQL Server és SQLite migrációk |
| Számla- és szabályazonosító | Numerikus örökölt ID | A tényleges főkulcs is numerikus; az import megőrzi a régi ID-t |
| Integrációk | Régi service/helper és adatbázis-folyamatok | Elkülönített forrásadapterek, futásnapló, hibalista és ismétlésvédelem |
| Ellenőrizhetőség | A régi működés forrásokból és példákból rekonstruálandó | Automatizált tesztek, megfeleltetési mátrix, migrációs és egyeztetési jegyzőkönyvek |

## 2. Futás közbeni felépítés

A megoldás rétegezett alkalmazás, statikus frontenddel és külön .NET 10 API-val. A frontend webszerverén nincs .NET-függőség; az OIDC/BFF végpontok az API-ban vannak. A Domain, Application és Infrastructure projektek az API által használt könyvtárak; nem külön hálózati szolgáltatások. A háttérfolyamatokat jelenleg szintén az API host futtatja.

```mermaid
flowchart TB
    Browser[Blazor WebAssembly a böngészőben] <-->|HTTP / JSON, azonos eredet| Client[Statikus IIS vagy nginx webhely]
    Client -->|Reverse proxy: bff, login, downloads| Api[ASP.NET Core API és OIDC BFF]
    Api <-->|OIDC bejelentkezés| Identity[Céges IdentityServer]
    Api --> App[Application: használati esetek]
    App --> Domain[Domain: üzleti szabályok]
    App --> Ports[Adattárolási és integrációs interfészek]
    Ports --> Infra[Infrastructure: EF Core és adapterek]
    Infra --> Db[(SQL Server dev2 / helyi SQLite)]
    Infra --> External[BC / Synapse / Intranet / Senior Planning / bizonylattár]
    Infra --> Mail[Database Mail]
    Workers[API háttérfolyamatok] --> App
```

A rajz logikai hívási útvonalat mutat. A konkrét adaptereket az API induláskor rendeli az interfészekhez függőséginjektálással. A böngésző nem kapcsolódik közvetlenül az adatbázishoz; a böngésző BillingApi kliense az azonos eredetű `/bff/api` útvonalat hívja, amelyet a statikus webszerver az API-hoz továbbít. Az API BFF rétege a szerveroldali bearer tokennel hívja a normál JWT-védett végpontokat.

A felülethez nem tartozik szerveroldali Blazor circuit vagy SignalR kapcsolat. A komponensek és a szerkesztőállapot a böngészőben élnek; az adatlekérés, mentés és üzleti számítás HTTP-kérést igényel. A BFF módosító kérései antiforgery védelmet kapnak. Több hostpéldány telepítése továbbra is megosztott OIDC munkamenet- és kulcstár-ellenőrzést igényel.

## 3. A projektek felelőssége

| Projekt | Felelősség és jellemző elemek |
|---|---|
| `BillingRequest.Contracts` | Közös kérés- és válaszmodellek, számla-, szabály-, műveleti és Developer adatszerződések. A kliens és a szerver ugyanazokat a típusokat használja. |
| `BillingRequest.Domain` | Üzleti entitások és szabályok: `InvoicePolicy`, `WorkflowPolicy`, `RecurrencePolicy`, `CurrencyPolicy`, `NavisionExportPolicy`. Számítás, naptár, státusz és exportmező-leképezés. |
| `BillingRequest.Application` | Használati esetek összehangolása: `BillingService`, `OperationsService`, törzsadat- és külsőművelet-szinkron. Jogosultság, validáció, tárolás és üzleti audit szervezése; XLSX/Pivot előállítás. |
| `BillingRequest.Infrastructure` | `BillingDbContext`, EF Core tárolók, providerfüggő migrációk, külső források, levelezés, háttérfutások és Developer adminisztráció megvalósítása. |
| `BillingRequest.Api` | HTTP végpontok, hitelesítés, hibakezelés, szolgáltatásregisztráció, audit middleware és háttérworkerek. |
| `BillingRequest.Client.WebAssembly` | Böngészőben futó oldalak, komponensek, szerkesztőállapot, keresők, HTTP-kliens, CSS és JavaScript. |
| `BillingRequest.Tests` | Domain-, API-, jogosultsági, migrációs, integrációs adapter- és regressziós tesztek. |
| `BillingRequest.Schema` | Offline DDL előállítás és a korlátozott dev2 cél sémájának ellenőrzési/kezelési segédprogramja. |
| `BillingRequest.LegacyImport` | Offline migrációs csomagok feldolgozása, azonosító-megfeleltetés, egyeztetés és célzott migrációs segédműveletek. |

A jelenlegi közvetlen projektfüggőségek:

```text
Client.WebAssembly → Contracts
Api            → Infrastructure
Infrastructure → Application
Application    → Domain, Contracts
Domain         → Contracts
Contracts      → nincs másik BillingRequest projekt
```

Az API a tranzitív függőségeken keresztül használja az alkalmazási és domain típusokat is. A Domain a közös Contracts projektre épül. A rétegezés gyakorlati: például a Developer adminisztráció és a generálási futások infrastruktúrához kötött szervezése az Infrastructure projektben található. Egy ilyen komponens módosításakor ezt a tényleges elhelyezést kell követni.

## 4. Üzleti folyamatok az új architektúrában

### Számla mentése és állapotváltása

1. A Blazor szerkesztő összeállítja a közös szerződés szerinti kérést.
2. A WebAssembly kliens azonos eredetű HTTP-kérést küld a BFF-nek; az ellenőrzi a munkamenetet és az antiforgery tokent, majd továbbít az API-nak.
3. Az API azonosítja a felhasználót; a szolgáltatás ellenőrzi a műveleti, cég- és jobjogosultságot, valamint a rekord állapotát/verzióját.
4. A Domain szabályai validálják és kiszámítják a mentendő adatokat.
5. Az EF Core tároló perzisztálja az adatokat és az üzleti történetet; a verzióütközés véd a párhuzamos felülírástól.
6. A kliens a szerver által visszaadott eredményt jeleníti meg.

A pénzügyi eredmény mentett pillanatkép, számításverzióval. Egy lekérdezés vagy egyszerű állapotváltás nem számolja újra észrevétlenül a történeti összegeket. Az exportált és teljesített állapotot külön export-, illetve bizonylategyeztetési folyamat állítja be.

### Szabályok és számlagenerálás

A szabály önálló üzleti adat saját számlasablonnal, jobkapcsolatokkal, állapot- és változástörténettel. Kézi generálás és API-ban futó időzített generálás is rendelkezésre áll. A dátumszámítás C# naptárszabályokat használ; az időzítés budapesti időzónára konfigurált.

A folyamat adatbázisban tárolt időleges foglalással védi a háttérmunkát. Az ismételt létrehozás elkerüléséhez generálási kulcsot használ, és a migrált adatoknál a szabályazonosító + tényleges számladátum alapján is keres meglévő számlát. Egy hibás szabály részhibaként rögzíthető, a futás eredménye a generálási naplóban látható.

### Export, bizonylategyeztetés és storno

A Navision export 62 oszlopos adatszerkezetet képez. A fájl és az exportcsomag megmarad; az újraexport és visszaállítás külön használati eset. A külső ledger-visszaigazolás a létrejött bizonylatot egyezteti a számlaigénnyel. A fájl előállítása és a külső rendszer sikeres importja külön ellenőrzési lépés.

A 2026. október 7-i bővítés kezeli a normál, Storno és New formokat, az eredeti–storno–új kapcsolatot, az összegek előjelét és a kapcsolt állapotműveleteket. Az export cég és formtípus szerint különül el. A teljes Navision-kompatibilitási csomag és a külső tesztimport lezárása ettől még nyitott.

### Csatolmányok és riportok

A mentés előtti csatolmány felhasználóhoz kötött, lejáró draftként tárolható, majd a mentéskor a számlához rendelhető. A hozzáférés, fájlkorlátok, hash és audit szerveroldali ellenőrzést kapnak. A bizonylat-PDF lekérése a már tárolt csatolmány mellett külső dokumentumforrást is használhat.

A riport C# alkalmazáskódból készülő, 32 oszlopos XLSX adatlapot és Pivot munkalapot ad. A Senior Planning összehasonlítás külön forrásadapterrel olvas terv- és tényadatokat; a számítás és elfogadási kapu alkalmazásoldali.

## 5. Adatbázis és történeti adatok

Az alkalmazás EF Core 10-et használ. Külön SQL Server és SQLite migrációk tartoznak ugyanahhoz az üzleti modellhez. SQL Server oldalon a jelenlegi engedélyezett cél a dev2 `BillingRequest_Refactoring`; a SQLite helyi és automatizált tesztelési célokat szolgál. A két provider tesztje nem helyettesíti egymást.

| Adatcsoport | Fő elemek |
|---|---|
| Számla | Fejléc, részletek, tételek, fix admin díjak, mentett összesítések, változástörténet |
| Szabály | Saját számlaadatok, tételek, jobkapcsolatok, jobtörténet, állapotok |
| Korrekció | Eredeti, storno és új számla kapcsolata |
| Törzs és jog | Törzsadatok, árfolyamok, profilok, jobhozzáférések |
| Művelet | Exportcsomagok, küldési sor, csatolmányok, háttérfoglalások |
| Ellenőrzés | Generálási, szinkron-, integrációs és importfutások; hibák és API-audit |

A számlák és szabályok főkulcsa SQL Serveren `int IDENTITY`. A 2026. október 5-i átalakítás megszüntette az ezekhez használt külön GUID főkulcsot és köztes identitástáblákat. Az offline import a régi számla- és szabály-ID-t a tényleges főkulcsba tölti; a felület és az API ugyanezt az azonosítót használja. Más entitások továbbra is használhatnak GUID azonosítót.

A történeti migráció stabil megfeleltetést, rekordhash-t, checkpointot és hibanaplót vezet. A mentett pénzügyi összegeket nem újraszámítással állítja elő. A korábban elküldött levelek nem kerülnek új küldési feladatként a sorba. A hibás forráshivatkozások egyeztetendő hiányként maradnak láthatók.

Az új séma nem tartalmaz üzleti számításokat végző SQL-eljárásokat, függvényeket vagy triggereket. A Database Mailhez használt `dbo.sendMails` infrastruktúra-eljárás külön kivétel: levélküldési adapter, nem számlázási szabálymotor.

## 6. Integrációk és háttérmunka

| Kapcsolat | Megvalósítás | Igazolás és nyitott rész |
|---|---|---|
| BC / Synapse és Intranet | Törzsadat-, árfolyam- és jobforrás, külön adapterrel | Valós forrásos technikai próba dokumentált; üzleti adatgazdai átvétel nyitott |
| BC / Synapse ledger | Load és bizonylategyeztetés, ismételhető feldolgozás | Dev2 futás és változtatás nélküli ismétlés dokumentált; böngészős üzleti mintavétel nyitott |
| Bizonylattár | Business Central Data Lake PDF-olvasás, korlátozott fájlmegosztási tartalék | Valós Data Lake PDF igazolt; a fájlmegosztási ág jogosultsági igazolása hiányzik |
| Senior Planning | SQL-forrásadapter, terv/tény és havi árfolyam olvasása | Valós olvasás dokumentált; pénzügyi mintaegyezés és teljes képi átvétel nyitott |
| Levelezés | Küldési sor, Database Mail adapter, foglalás, retry/backoff és bizonytalan kimenetel kezelése | Egy korábbi engedélyezett tesztküldés igazolt; végleges üzleti címzés nyitott |
| Offline adatcsomag | JSON migrációs és alternatív integrációs források | Ellenőrizhető, újrafuttatható feldolgozás; teljes történeti fájltartalom még hiányos |

A generálás, törzsfrissítés és levélküldés `HostedService` háttérfolyamatként fut az API-ban. Az API leállítása ezeket is érinti. A levélküldésnél az ismétlésvédelem és az `Uncertain` állapot kezeli a bizonytalan szolgáltatói eredményt; általános, pontosan egyszeri kézbesítési garancia nincs.

**Aktuális konfigurációs különbség a korai tervhez képest:** a forrásban lévő API `appsettings.json` fájlban a `Generation.Enabled` már `true`, az `EmailDelivery.Enabled` és a `ReferenceDataSync.Enabled` `false`. A dev2 launch profilok a törzsszinkront bekapcsolják. A tényleges futási beállítást a kiválasztott profil és környezeti felülírások együtt adják; a korábbi „generálás alapból kikapcsolva” leírás nem tekinthető a jelenlegi kód pontos leírásának.

## 7. Hitelesítés, jogosultság és naplózás

A kliens OIDC-bejelentkezést használhat a régi céges IdentityServerrel. Az access és refresh tokenek az API szerverén maradnak; a böngésző titkosított munkamenetsütit kap. Az API ellenőrzi a bearer tokent és a belső felhasználói megfeleltetést. A fejlesztői helyi admin mód külön konfiguráció; Development környezeten kívül az API Bearer módot követel meg.

A jogosultságot több helyen ellenőrzi a rendszer: a felület elérhető műveleteinél, a szolgáltatásban és az adatelérés szűrésénél. A cég-, job-, szerepkör- és állapotkorlátot a menüpont elrejtése önmagában nem helyettesíti.

A Developer szerepkör az adminműveleteken túl a felhasználói jogosultságkezelést, a generálási futásnaplót és az alkalmazásauditot is eléri. Ezek külön API-védelemmel rendelkeznek.

Két naplózási cél különül el: az üzleti történet a számla/szabály változását őrzi; az API middleware a hitelesített kérések műveleti adatait rögzíti. Az utóbbi külön mentés, hibáját a kód technikai naplóba írja, ezért nem azonos az üzleti módosítással közös tranzakciós audittal.

A helyi kapcsolati titkok DPAPI-védett tárolóból használhatók. A SQL-cél ellenőrzését az alkalmazás és a segédprogramok végzik. A dokumentum készítése nem nyitott kapcsolatot sem dev2-re, sem éles rendszerre.

## 8. Teljesítmény és üzemeltetési következmények

A Form List szerveroldali lapozást, rendezést és szűrést használ. A böngésző az aktuális oldalt kapja meg; a felelősopciókhoz külön lekérdezés tartozik. A sablon- és törzsadat-keresők korlátozott találatlistákat kérnek, a számlaeditor független induló hívásai párhuzamosak. Ez csökkenti a kliensnek átadott adatmennyiséget, de nem bizonyítja önmagában a teljes rendszer terhelhetőségét.

Az API alapértelmezett listen címe localhost:5180; konfigurálható privát cím és explicit KnownProxies lista mellett külön frontend gép is használható. A KnownProxies csak a továbbított fejlécek bizalmi listája; a hálózati elérést a tűzfal/IIS, az API-műveleteket a hitelesítés és az origin-ellenőrzés korlátozza. Lásd a [statikus telepítést](STATIC-CLIENT-DEPLOYMENT.md). Az éles hostolás, HTTPS/proxy, munkamenetek, mentés/visszaállítás és felügyelet végleges kialakítása BR-13 feladat. A `/health` egyszerű állapotvégpont; a válasza nem ellenőrzi végig az adatbázis és minden külső integráció elérhetőségét.

## 9. Mi tekinthető késznek, és mi maradt nyitva?

A 2026. október 7-i legutóbbi storno-bejegyzés **237 sikeres tesztet**, hibamentes Release buildet, dev2-n **33 alkalmazástáblát** és **0 függő migrációt** rögzít. Ezek korábbi dokumentált eredmények, nem e dokumentum készítése során megismételt mérések. A jegyzőkönyvek korábbi összefoglalói eltérő, régebbi darabszámokat is tartalmaznak; az adott változás dátumozott bejegyzése az irányadó.

| Szint | Jelentés | Jelenlegi helyzet |
|---|---|---|
| Megvalósított | A funkció kódja és szükséges modellje létezik | A fő rétegek és számos üzleti folyamat elkészült |
| Automatizáltan ellenőrzött | Tesztekkel vizsgált viselkedés | Széles regressziós lefedettség, a rögzített tesztesetek körében |
| Külső rendszerrel igazolt | Konkrét környezetben lefutott próba | Több integrációnál van részleges vagy célzott bizonyíték |
| Üzletileg elfogadott | A kijelölt gazda elfogadta az eredményt | A teljes rendszerre még nincs lezárt átvétel |

Fő nyitott feladatok:

- Navision export teljes kompatibilitása és tesztimportja, Excel desktop/Pivot és pénzügyi referenciaminták elfogadása.
- Céges bejelentkezés teljes callback/logout/refresh próbája.
- Form és Rule Editor további auditkorrekciói, teljes böngészős és vizuális átvétel.
- Történeti csatolmányok fájltartalma, a hiányos régi szabály–job adatok forráshű rendezése.
- Végleges levélcímzés, teljes terhelési és többpéldányos próba, mentés/visszaállítás.
- Próbaátállás, üzleti döntés és az üzemeltetők által végrehajtandó éles átállás.

Az új architektúra már konkrét, működő kódban áll rendelkezésre. A további munka súlypontja a fennmaradó kompatibilitási eltérések lezárása és a teljes működés bizonyítása.

## 10. Források és kapcsolódó dokumentumok

- [Solution és projektstruktúra](../BillingRequest.sln), [API összeállítása és végpontjai](../src/BillingRequest.Api/Program.cs), [Blazor indítása](../src/BillingRequest.Client.WebAssembly/Program.cs).
- [Tárolási interfészek](../src/BillingRequest.Application/Ports.cs), [EF Core adatmodell](../src/BillingRequest.Infrastructure/BillingDbContext.cs), [adatbázisprofil és célvédelem](../src/BillingRequest.Api/DatabaseSetup.cs).
- [Szerveroldali tokenkezelés](../src/BillingRequest.Api/Browser/ServerTokens.cs), [API-audit](../src/BillingRequest.Api/ApplicationAuditMiddleware.cs), [aktuális API alapkonfiguráció](../src/BillingRequest.Api/appsettings.json).
- [Aktuális munkasor](WORK-QUEUE.md), [ellenőrzési jegyzőkönyv](VERIFICATION.md), [konfiguráció](CONFIGURATION.md).
- [Régi–új funkciómátrix](BR-01-FUNCTION-MATRIX.md), [nyitott üzleti döntések](BR-01-DECISIONS.md), [Form Editor audit](FORM-EDITOR-GAP-AUDIT.md), [Rule Editor audit](RULE-EDITOR-GAP-AUDIT.md).
- [Teljes átállási terv](TRANSITION-PLAN.md), [átállási és visszaállási forgatókönyv](CUTOVER-RUNBOOK.md).

