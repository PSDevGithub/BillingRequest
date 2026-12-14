# Ellenőrzési jegyzőkönyv

## 2026-12-12 – BR-04 Navision-export

A régi WCF a tételsorrendet megtartotta, a Merge mező fájlba írása ki volt kapcsolva. A százalékos díjakat tételenként kerekítette, majd a fix díjakkal együtt munkaszám és budget szerint összegezte. A díjsorok sorrendjét az első nem nulla hozzájárulás adta. Az utólag nullára kiegyenlített csoportnak volt díjsora. Az Angular CSV és XLSX ugyanebben a sorrendben írta ki az oszlopokat. [WCF](../../BillingRequestService/Server/SAjax.svc.cs#L3643) · [Angular](../../BillingRequestFormClient/src/app/request-list/request-list.component.ts#L845)

- Release build 0 hibával és 0 figyelmeztetéssel. A teljes tesztprojekt 251/251 sikeres, a két Node-tesztfájlban 4/4 sikeres. A teszt API gazdafolyamata a fejlesztői SQLite-profilt választja. Parancsok: `dotnet build BillingRequest.sln -c Release --no-restore`, `dotnet test tests/BillingRequest.Tests -c Release --no-build --no-restore`, `node --test tests/export-downloads.test.mjs tools/static-client.test.mjs`.
- Az API-próba mentett, jóváhagyott és beküldött számlából tölt le CSV-t és XLSX-et. Mindkét fájlban 62 oszlop és hat sor keletkezik. A három tétel Merge-sorozata 1, 1, 2. A B/X, B/Y és A/X díjsor összege rendre 10, 0 és 3 HUF. Az ellenőrzés kiterjed a sorrendre, leírásra, resource-ra, árra és a dimenziókra. Külön eset fedi az EUR félérték-kerekítést, a két nyelvet és a sztornó előjeleit. A meglévő próbák lefedik a többcéges visszagörgetést, újraexportot és az eredeti fájl megőrzését.
- Az eredeti Angular karaktertábla szerint az „ő” bájtja 0x8B. A CSV-teszt a tényleges fájlbájtokat is ellenőrzi. Nem ábrázolható mezőnél az API XLSX-et ajánl. A WCF egységár-kerekítése miatt lehet eltérés a mennyiség és exportált egységár szorzata, illetve a mentett nettó között. A pénzügyi összevetéshez mindkettőt rögzíteni kell.
- Helyi headless Edge 159.0.4402.55 a tényleges letöltőmodullal egy, majd egy kattintásból két külön fájlt kapott. A fájlnevek és bájtok egyeztek. Ez szintetikus fájlokkal végzett modulpróba. A teljes alkalmazás vállalati böngészőházirenddel végzett próbája nyitott. Naplók a projektben: `tmp/br04-release.log`, `tmp/br04-final-tests.log`, `tmp/br04-edge.log`.
- A korábbi offline forráskivonat készítője a tétel adminszázalékát és admindíját nullázta. A v2 kivonat a forrásmezőkből képezi a díjakat. A még v1 számításverziójú számlákhoz az új export előbb forrásegyeztetést kér (422). Tényleges történeti visszatöltés és adatbázis-módosítás ebben a csomagban nem történt.
- A tényleges Navision-tesztimport, külső bizonylatszám és könyvelt összeg egyeztetése jóváhagyott fogadó tesztkörnyezetet és azonos bemenethez tartozó referenciafájlt igényel. A dátumkezelés üzleti döntése (DEC-001), a fájlformátum vállalati elfogadása (DEC-014) és a történeti egyeztetés nyitott.

## 2026-11-04 – BR-WASM-07, Production profil alútvonal javítása

A felhasználói DevTools-képen a `/BillingRequestTest/` HTML 200, a CSS/JS kérések 404 választ adnak; a látható script-URL-ekből hiányzik az alkalmazáselőtag. A jelenlegi Production profil ugyanabba a BillingRequestTest hálózati célba publikál, mint a Test, de `AppBasePath=/` értékkel. Javítva `/BillingRequestTest/` értékre; a fejlesztői index gyökérútvonala megmaradt. A MIME-hiba a sikertelen scriptkérés HTML-válaszának következménye.

Megvalósítva és helyileg automatizáltan ellenőrizve: Production Release publish sikeres, mindkét kiadási cél repo alá felülírva (`artifacts/client-basepath-fixed`, napló: `tmp/client-basepath-publish.log`). A csomagellenőrző opcionális Test/Production környezetet fogad; Production HTTP-próba **127/127 fájl**, kezdőoldal, mélylinkek, auth callback, CSS/JS/WASM, tömörített index és IIS-konfiguráció sikeres (`tmp/client-basepath-verify.log`). A PATH első Node-verziója túl régi volt; a sikeres próba a Codex runtime Node-jával futott.

Megszűnt hiány: a Production profil rossz alapútvonallal előállított statikus csomagja. Külső IIS-telepítés, VS Publish gomb, vállalati login és üzleti elfogadás továbbra is nyitott. Hálózati írás és adatbázis-kapcsolódás nem történt. A javítás érvényesítéséhez a kliens újrapublikálása és a böngésző teljes frissítése szükséges.

## 2026-11-04 – BR-WASM-06, Visual Studio Publish workload/restore javítás

A felhasználó képe szerint a Production publish `obj/publish/browser-wasm/project.assets.json` hiányt és NETSDK1147 wasm-tools hibát adott. Explicit `-r browser-wasm --self-contained true` parancssori reprodukcióban a workloadot a **BillingRequest.Contracts** kérte, nem a Blazor kliens. A VS globális RID/SelfContained paraméterei a megosztott DTO-projekt restore-gráfjára is átkerültek.

Javítás: a kliens ProjectReference nem továbbítja ezeket a globális tulajdonságokat; a Contracts a saját SDK-importja előtt lokálisan üres RID-et és SelfContained=false értéket állít be. Ez a restore-gráf közvetlen projektértékelését is kezeli. A kliens továbbra is szabványos browser-wasm célú statikus Blazor; nem történt workloadtelepítés vagy technológiaváltás.

Bizonyíték: reprodukció `tmp/vs-runtime-repro.log` NETSDK1147; javítás után ugyanaz az explicit RID-es Production publish sikeres (`tmp/vs-runtime-fixed.log`, `artifacts/vs-runtime-fixed`). VS-szerű ProjectToOverrideProjectExtensionsPath/ProjectExtensionsPathForSpecifiedProject paraméterekkel a hiányzó `obj/publish/browser-wasm/project.assets.json` létrejött, a helyi publish sikeres (`tmp/vs-assets-fixed.log`, `artifacts/vs-assets-fixed`). Teljes solution Release build 0 hiba/0 figyelmeztetés (`tmp/vs-publish-solution-build.log`). Minden publikálási cél és PublishUrl helyi repo alatti mappára felülírva a próbákhoz; hálózati írás nem történt.

A Visual Studio Publish gomb tényleges újrafuttatása és a hálózati másolás még felhasználói/külső ellenőrzésre vár. A browser-wasm kijelzés önmagában nem hiba; a javítás a megosztott projektbe tévesen átadott fordítási beállításokat szünteti meg.


## 2026-11-04 – BR-CONFIG-INTRANET, egyesített integrációs konfiguráció

A felhasználó kérésére a három integrációs titok az API egyetlen `appsettings.json` fájljába került: `ReferenceDataSync:Credential`, `DocumentCredential`, `IntranetConnectionString`. A két BC és az Intranet DPAPI-útvonalkulcs az API alapkonfigurációjából eltávolítva. Az Intranet adat a meglévő helyi DPAPI-forrásból átemelve, kimenetbe nem került. A korábbi `appsettings.Credentials.local.json` betöltése és forrásfájlja megszűnt; csomagba nem kerül.

A valódi appsettings.json Gitből kizárt és a Git-indexből eltávolított; a fájl helyben megmarad, publishkor az API-csomagba kerül. Titokmentes `appsettings.example.json` szolgál új checkout beállításához, nem futásidejű konfiguráció és nem publikált fájl. Az API alkalmazásbeállításai továbbra sem olvasnak system environment variable providert. A dev2 SQL korábbi konfigurációja és az offline Schema DPAPI-kompatibilitása változatlan; ez a kérés az integrációs credentialöket érintette.

Ellenőrzés: **11/11** célzott teszt (`tmp/intranet-inline-tests.log`), köztük inline Intranet credential mellett tiltott SQL-cél elutasítása, hálózati kapcsolat és titokkiírás nélkül. API Release publish sikeres: `artifacts/api-consolidated-settings`, napló `tmp/intranet-inline-publish.log`. A publikált appsettings bájtra egyezik, nincs benne a három útvonalkulcs; külön credential és példa nem kerül a csomagba. Git kizárás és titokmentes példa ellenőrizve. Külső Intranet/BC elérés, adatbázis-kapcsolódás és telepítés nem történt, ezek igazolása nyitott.


## 2026-11-04 – BR-CONFIG-BC, inline API credentials

- A két meglévő BC DPAPI-fájl helyi visszafejtése után a TenantId/ClientId/ClientSecret értékek közvetlenül az API Gitből kizárt `appsettings.Credentials.local.json` fájljába kerültek; értékek nem kerültek naplóba vagy dokumentációba. Az alap appsettings két útvonalkulcsa megszűnt. Mindhárom BC adapter inline credentialt olvas; a Schema eszköz DPAPI-kompatibilitása megmaradt.
- `dotnet test tests/BillingRequest.Tests -c Release --filter 'FullyQualifiedName~BusinessCentralCredentialTests|FullyQualifiedName~Br08ReferenceSyncTests'`: **10/10** sikeres (`tmp/inline-credential-tests.log`). Fake HTTP igazolja az inline dokumentumtoken-kérést és PDF-et, a storage/database scope elkülönítését, a hiányos credential elutasítását titokszivárgás nélkül, a törzsadat tokenkérését adatbázis-kapcsolódás előtt. A meglévő célkorlátozási teszt is zöld.
- `dotnet publish src/BillingRequest.Api -c Release -o artifacts/api-inline-credentials`: sikeres (`tmp/inline-credential-publish.log`). Mindkét credential teljes, az API publish konfiguráció bájtra egyezik a forrással; Git ignore aktív, a fájl nem követett. A kliens appsettings fájlokban nincs átemelt ClientSecret. Titkos értékek kiírása nélkül ellenőrizve.
- Megszűnt: az API BC-hitelesítésének az eredeti Windows-felhasználó DPAPI-kulcsától való függése. Intranet/dev2 SQL és offline Schema DPAPI-kezelés változatlan. Valódi tokenkérés, külső BC/SQL/PDF elérés és telepítés nem történt; ezek nem jelölhetők újra igazoltnak e helyi próbával.


- 2026-11-04, VS Target Runtime: a Test.pubxml fájlból eltávolítva a VS által visszaírt explicit `RuntimeIdentifier=browser-wasm` és `SelfContained=true`. A felhasználó által beállított publikálási cél változatlan. MSBuild property-lekérdezés szerint a Blazor WebAssembly SDK továbbra is ezeket az alapértékeket adja; ezért a VS mező eltűnése nem igazolt és ettől a módosítástól nem garantálható. Publikálás/hálózati írás nem történt.

## 2026-11-04 – BR-WASM-05, közvetlen bearer kliens

- PSApps forrásminta: böngészős OIDC, AuthorizationMessageHandler, `appsettings` API/Authentication szekció. BillingRequest saját kliensazonosítója/scope-jai és szerveroldali profiljogai maradtak. BFF és a hozzá tartozó cookie/tokentár kikerült; régi végpontjai 404-et adnak.
- `dotnet test tests/BillingRequest.Tests -c Release --nologo -v minimal`: **242/242**, `tmp/direct-api-tests.log`. Az új klienshandler-tesztek a token célhoz kötését, idegen URL-re nem küldését, hiányzó tokennél redirectet hálózati küldés nélkül, bináris tartalmat és Unicode fájlnevet ellenőrzik. API-integráció: CORS preflight, névfejléc láthatósága, cookie önmagában 401, valódi teszt-JWT-vel riport 200; a meglévő token/jogosultsági mátrix is sikeres. A megszűnt BFF/tokentár tesztjeit az új működés tesztjei váltják fel.
- `dotnet build BillingRequest.sln -c Release --no-restore`: **0 hiba, 0 figyelmeztetés**, `tmp/direct-solution-build.log`.
- Test és Production Release publish sikeres (`artifacts/direct-client-test`, `artifacts/direct-client-production`). Production runtime/base és mindkét proxy nélküli IIS XML külön ellenőrizve; napló `tmp/direct-production-publish.log`. Test: `tmp/direct-client-publish.log`. `tools/verify-static-package.mjs artifacts/direct-client-test`: **127 fájl**, Test runtime, közvetlen gateway/API cím, auth callback/deep link, asset/WASM és tömörített index sikeres. A statikus XML-ben nincs BFF/API-proxy.
- Node 24 `--test tools/static-client.test.mjs tests/export-downloads.test.mjs`: **4/4** sikeres. Statikus callback két base útvonalon; bináris Blob, fájlnév, objektum-URL felszabadítás, PDF ablak és hibás letöltés ablakának lezárása.
- `tests/direct-client-browser.mjs <publish/wwwroot>`: Playwright + Edge headless, kizárólag szimulált IdentityServer és API. OIDC implicit login/callback, közvetlen Authorization bearer session/lista, riport letöltése `BillingReport.xlsx` névvel és egyező bájtokkal; logout a mock IdP végpontján át a frontend gyökeréig, majd új mock bejelentkezéssel sikeres. **0 pageerror, 0 BFF-kérés**. Kép: `tmp/direct-client-browser.png`; eredmény: `tmp/direct-browser-result.log`. A frontend gyökere védett, ezért visszatérés után új OIDC-belépést kezdeményez; a mock provider ezt automatikusan teljesíti. Ez nem bizonyítja a valódi céges SSO-munkamenet megszűnését. Futtatáshoz Playwright szükséges; helyi modulútvonal a `PLAYWRIGHT_MODULE` változóval adható meg.
- Az első mock IdP-próba hiányos JWKS-válasz, majd hiányzó CORS expose fejléc miatt elbukott; a szimulátor javítása után sikeres. Ezek nem az éles IdP-re vonatkozó megállapítások.
- A `deploy/nginx-client.conf` mintából is kikerült a régi BFF/auth proxy; az OIDC callback statikus SPA route. Nginx tényleges futtatási próba nem történt.
- Nyitott: valós IdP SPA-regisztráció/CORS/HTTPS és login/logout, VS Publish felület, valódi IIS, nagyfájl-memóriahasználat és üzleti átvétel. A letöltés kliensmemóriát használ. Külső adatbázishoz nem kapcsolódtunk, hálózati telepítés nem történt.


## 2026-11-04 – BR-WASM-04, PSApps mintájú WebAssembly publikálás

- A PSApps.BlazorUI csproj/Program/publish profiljai csak olvasható referenciaként szolgáltak. Client appsettings és környezeti profilok elkészültek; a BFF biztonsági modell változatlan. A `BillingApi:BaseUrl` konfigurációból jön, idegen eredet tiltott.
- `dotnet publish src/BillingRequest.Client.WebAssembly -c Release -p:PublishProfile=Test -o artifacts/client-test-verified`: sikeres. Production megfelelője `artifacts/client-production-verified`: sikeres. A Production után futó `-p:PublishProfile=FolderProfile` ismét Test környezetű helyes csomagot adott az `artifacts/client-test` mappába, ezzel a növekményes környezetváltást is ellenőriztük. Logok: `tmp/client-settings-publish.log`, `tmp/client-production-publish.log`, `tmp/client-folderprofile-publish.log`.
- Node 24: `tools/verify-static-package.mjs artifacts/client-test-verified`, majd `artifacts/client-test`: 117 fájl, belépési és deep-link HTML, WASM MIME, fake API proxy sikeres. Mindkét IIS XML-ben a belső cél `https://10.0.155.10/gateway/BillingRequestTest/`; a runtime környezete Test; az appsettings BFF-címe és a tömörített index tartalma helyes. A Production XML-parszolás, `/` base, localhost proxy és Production runtime-beállítás külön ellenőrizve.
- Node 24 `--test tools/static-client.test.mjs`: **7/7** sikeres. `dotnet test tests/BillingRequest.Tests -c Release --filter FullyQualifiedName~WebAssemblyHostTests`: **20/20** sikeres, napló `tmp/client-settings-tests.log`. Ezek célzott regressziók, nem teljes üzleti átvétel.
- Megszűnt: külső PowerShell-publikálási függőség, utólagos indexátírás/tömörítettindex-törlés, a forrásprojekt korábbi `tmp` kiadási maradványainak becsomagolása. Az eltávolított scriptek munkamenet eleji tartalma a `tmp/retired-client-publish-scripts-20261104` mentésben maradt.
- Nyitott: Visual Studio felületi Publish, valódi IIS Rewrite/ARR és belső TLS, céges login/logout, böngészős és üzleti elfogadás. Az XML és Node fake proxy nem bizonyítja az IIS működését. Nincs hálózati telepítés, éles vagy dev2 adatbázis-hozzáférés. A korábbi bejegyzések scriptes publikálása történeti állapot.


## BR-WASM-03 – inside2 BillingRequestTest alapútvonal (2026-10-30)

- 2026-11-04 helyesbítés a felhasználó által megadott belső proxycímre: `Prepare-StaticClient.ps1`, `Prepare-Inside2Wrapper.ps1` és `Publish-StaticClientToInside2.ps1` egységesen `https://10.0.155.10/gateway/BillingRequestTest/` címet használ. A meglévő VS `PubTmp/Out` csomag `Prepare-Inside2Wrapper.ps1` újraelőkészítése, majd Windows PowerShell `Publish-StaticClientToInside2.ps1 -ValidateOnly` futása exit 0. Ez felváltja a lentebbi hostname-visszaállítást; hálózati másolás és IIS/TLS futási próba nem történt.

- 2026-11-04 VS publish validáció: a `Publish-StaticClientToInside2.ps1` eltérő IP-alapú elvárása nem egyezett a `Prepare-StaticClient.ps1`, `Prepare-Inside2Wrapper.ps1` és a tényleges `obj/Release/net10.0/browser-wasm/PubTmp/Out` két web.config fájljának inside2:10443 gatewayével. A validátor összehangolva a csomagolóval. Windows PowerShell `-NoProfile -ExecutionPolicy Bypass -File tools/Publish-StaticClientToInside2.ps1 -SourceDirectory <repo>/src/BillingRequest.Client.WebAssembly/obj/Release/net10.0/browser-wasm/PubTmp/Out/. -ValidateOnly`: exit 0. A kapcsoló a hálózati cél ellenőrzése, mentése és írása előtt visszatér. Ez helyi csomagellenőrzés; a teljes VS/hálózati publikálás és IIS működés nincs ezzel igazolva.

- 2026-11-04 csak olvasási publikus mérés: `GET https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/health` HTTP 200 `{"status":"healthy","authentication":"Bearer","database":"Dev2"}`; a gateway közvetlen `/bff/bootstrap` HTTP 401 `application/problem+json` (hitelesítetlenül elvárt). A frontend `/BillingRequestTest/bff/bootstrap` és `/login` HTTP 404 IIS HTML; a kliensgyökér és mélylink HTTP 200. A hálózati publikáció külső és `wwwroot/web.config` fájlja is megvan, 2026-11-03 19:50 időbélyeggel; a publikus `index.html` és `legacy.css` SHA-256 szerint azonos a hálózati `wwwroot` másolattal. Következtetés: az API HTTP-folyamata és BFF route-ja elérhető, de a frontend IIS útvonalon a BFF proxy nem fut. A tényleges IIS fizikai webgyökér és hatályos Rewrite/ARR konfiguráció innen nem olvasható; a 404 pontos IIS-alokát nem állítjuk bizonyítottnak. A `/health` nem végez teljes SQL/külső integrációs állapotellenőrzést.

- 2026-11-03 bootstrap 404: a publikus `/BillingRequestTest/bff/bootstrap` HTTP 404 IIS HTML-t, a gateway közvetlen `/bff/bootstrap` üres 403-at adott. A PSApps BlazorUI forrásában nincs bootstrap hívás; a böngészős OIDC közvetlen API-hívást használ. A BillingRequest BFF útvonalának IIS proxyszabálya korábban csak a publikált csomag külső `web.config` fájljában volt; a hálózati csomag `wwwroot/web.config` fájlja hiányzott, noha a publikus HTML a `wwwroot/index.html` tartalmának felel meg. A `Prepare-Inside2Wrapper.ps1` most megtartja a belső konfigurációt, a másoló validálja és ellenőrzi, a belső rewrite-szabályok `<clear />` elemmel kezelik a külső szabályok öröklését. A helyi, hálózati másolás nélküli Release WASM publish és előkészítés sikeres: a két XML-konfigurációban ugyanaz a gateway-proxy URL; `verify-static-package.mjs` 113 fájlt és fake API-proxyt igazolt; `static-client.test.mjs` 7/7 sikeres; három PowerShell-script parserhibája 0. A helyi Node 14 helyett a munkaterület Node 24 runtime-ját használtuk. Valódi IIS Rewrite/ARR működési bizonyíték és távoli újramérés még hiányzik.

- 2026-11-03 gateway health 403: a publikus `https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/health` üres HTTP 403-at ad; ugyanez a válasz a `/health/` és egy nem létező API-útvonalon is. A kliens `/BillingRequestTest/` gyökere 200. Az API `Program.cs` kódjában a KnownProxies listát általános bejövő IP-szűrőként alkalmazó middleware-t eltávolítottuk, mert a továbbított fejlécek bizalmi listája nem használható a gateway tényleges forráscímének ismerete nélkül minden kérés tiltására. A forwarded-header middleware a kérés elejére került; az origin-ellenőrzés és az API-hitelesítés megmaradt. Új regresszió nem loopback kliens-IP-vel: `/health` 200 és hitelesítetlen `/api/session` 401. Teljes .NET Release teszt: **258/258 sikeres**; API `FolderProfile1` Release publish sikeres. A távoli 403 eredete IIS-napló nélkül nem bizonyított, a javított csomag telepítése és a távoli újramérés nyitott.

- 2026-11-03 appsettings-konfiguráció: az API alkalmazáskonfigurációjából az `EnvironmentVariablesConfigurationSource` eltávolítva. A közzétett `appsettings.Production.json` tartalmazza a Bearer/OIDC módot, inside2/gateway URL-eket, `Dev2` profilt és a tartós kulcs/munkamenet helyét; a Gitből kizárt `appsettings.Production.local.json` tartalmazza a dev2 SQL-kapcsolatot. A kapcsolat formátuma és engedélyezett célja offline ellenőrzött. A három Development profil külön appsettings fájlba került; a helyi indítóscriptek az API beállításait már nem adják át processzkörnyezettel, és a launch profilok sem tartalmaznak `environmentVariables` blokkot. A `dotnet run -c Release --no-build --launch-profile http -- --BillingRequest:SettingsProfile=Invalid` a várt fejlesztői profil-validációs hibáig jutott, így a CLI Development-kiválasztás működik. `dotnet test tests/BillingRequest.Tests/BillingRequest.Tests.csproj -c Release`: 257/257 sikeres. `dotnet build BillingRequest.sln -c Release --no-restore`: 0 hiba/0 figyelmeztetés. `dotnet publish src/BillingRequest.Api/BillingRequest.Api.csproj -c Release -p:PublishProfile=FolderProfile1`: sikeres; a publikált könyvtárban mindkét Production appsettings jelen van, a titkos fájl nincs a statikus kliens `wwwroot` alatt. A kiadott API-t helyben Production módban, letiltott háttérmunkákkal és repo alatti ideiglenes kulcstárral indítva a dev2 migráció-ellenőrzés után a `GET http://127.0.0.1:5199/health` HTTP 200-at adott (`Bearer`, `Dev2`); a folyamat leállítva. Az EF naplóban csak SELECT műveletek szerepeltek. Ez helyi bizonyíték, nem igazolja az IIS telepítést vagy a gateway `/health` működését.

- 2026-11-03 helyi startup reprodukció: a `FolderProfile1` Release-csomagját `ASPNETCORE_ENVIRONMENT=Production` mellett külön hitelesítési beállítás nélkül indítva `Program.cs:12` `Development környezeten kívül Bearer hitelesítés szükséges` kivétellel, exit code 1-gyel áll le. Csak teszt Authority/Audience és `Authentication__Mode=Bearer` megadásával a következő kivétel `ClientAuthentication.cs:22`: `Helyi kliens csak Development környezetben indítható`, mert `BrowserAuthentication__Mode=Oidc` hiányzik. A ps-intraws teszt-publikáció olvasható `web.config` fájlja nem tartalmaz `environmentVariables` blokkot, a közzétett `appsettings.json` nem tartalmaz Authentication/BrowserAuthentication/Database profilt, `appsettings.Production.json` nincs. Külső IIS- vagy gépszintű beállítás ettől még létezhet; a gateway tényleges telepítése és pontos kivétele nincs bizonyítva. Az adatbázis alapértelmezett SQLite profilja egy solutionön kívüli publikációban szintén nem használható (`LocalDatabase.ConnectionString` gyökér-ellenőrzés); a megfelelő tesztadatbázis-beállítás meglétét is ellenőrizni kell. Sem éles, sem dev2 adatbázishoz nem kapcsolódtunk e vizsgálatban.

- 2026-11-03, API-publikálás javítása: a `BillingRequest.Infrastructure` transitív `Microsoft.Data.SqlClient` függősége `System.Security.Cryptography.Pkcs` 9.0.4-et állított helyre, amely NU1902/NU1903 hibát okozott a `TreatWarningsAsErrors=true` mellett. Közvetlen 10.0.13-as Infrastructure-referencia után `dotnet publish src/BillingRequest.Api/BillingRequest.Api.csproj -c Release -p:PublishProfile=FolderProfile1` sikeres; `dotnet restore BillingRequest.sln` sikeres; `dotnet build BillingRequest.sln -c Release --no-restore` 0 hiba/0 figyelmeztetés; `dotnet list src/BillingRequest.Api/BillingRequest.Api.csproj package --vulnerable --include-transitive --no-restore` nem jelzett sérülékeny csomagot. A szerveres API-indulás, a Visual Studio Publish gomb és a vállalati végpont továbbra is külső bizonyítékra vár.

- Újabb éles tesztwebhely-ellenőrzés a frontend publikálása után: a publikus `/BillingRequestTest/` HTML byte-hossza (885) és SHA-256 lenyomata megegyezik a hálózati csomag `wwwroot/index.html` fájljával. A Blazor JS és mély kliensútvonal HTTP 200; `/BillingRequestTest/bff/bootstrap` és `/login` továbbra is IIS HTML 404. A közvetlen `https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/health` és `/bff/bootstrap` HTTP 500.30, tehát a gateway API sem indul. A frontend hálózati `web.config` gatewayre mutat, de a futó IIS effektív konfigurációja és a 404 alstátusza nem érhető el ebből a környezetből. A gateway API indítási okához szerver Application Event Log vagy ANCM stdout napló kell. Az API projekt `FolderProfile.pubxml` továbbra is a régi ps-intraws publikálási mappára mutat; a gateway tényleges telepítési forrása nem ismert, ezért nem állítható, hogy az aktuális API-csomag oda került.

- A felhasználó pontosította: a tényleges API URL `https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/`. A korábban beállított `http://ps-intraws/ps_dev_team_solutions/BillingRequestServiceTest/` hibás cél volt. A gateway `/health` és `/bff/bootstrap` közvetlen HTTP-próbája 500.30 ASP.NET Core indulási hibát mutatott. A frontend proxy célját és a publikálási dokumentációt a gateway címre javítottuk. Az új hálózati csomag `web.config` fájljában a gateway rewrite URL szerepel; a 113 fájlos helyi HTTP-próba, deep linkek, WASM és fake API-alútvonal sikeres. A tényleges IIS/ARR érvényesülése továbbra sem igazolt, a gateway `/health` az ismételt közvetlen próbán is HTTP 500-at adott. A 500.30 konkrét oka a szerver startup naplójából derül ki.

- 2026-10-30, telepítés utáni távoli ellenőrzés: a publikus `/BillingRequestTest/` már `/BillingRequestTest/` base értékű HTML-t ad; a Blazor script és a mély kliensútvonalak HTTP 200-at kapnak. A publikus `/BillingRequestTest/bff/bootstrap` viszont IIS-féle HTML 404-et ad. Ugyanekkor a külön API közvetlen `http://ps-intraws/ps_dev_team_solutions/BillingRequestServiceTest/bff/bootstrap` és `/health` útvonala HTTP 500.30 „ASP.NET Core app failed to start” választ ad. A hálózati frontend csomag root `web.config` fájlja tartalmazza az API rewrite szabályát, de a tényleges IIS-konfiguráció/ARR érvényesülése nincs igazolva. A két szerveroldali hibát külön kell kivizsgálni; API startup napló vagy Windows Event Log nélkül a 500.30 konkrét oka nem állapítható meg.

- 2026-10-30, PS APPS-hoz igazított hálózati kiadás: a referencia projekt `Test.pubxml` és a működő csomag gyökér `web.config` fájlja alapján a BillingRequest SDK-publikáció teljes `wwwroot` burka marad a hálózati mappában. A gyökérben pontosan `wwwroot`, `dotnet.js`, `BillingRequest.Client.WebAssembly.runtimeconfig.json`, `BillingRequest.Client.WebAssembly.staticwebassets.endpoints.json`, `web.config` van. A gyökér web.config a statikus kéréseket `wwwroot` alá, az API/auth kéréseket a külön BillingRequestServiceTest alkalmazáshoz írja át; a `wwwroot/index.html` base értéke `/BillingRequestTest/`. A parancssori Release `FolderProfile` publish sikeres; a helyi és a hálózati wrapper HTTP-próbája 113/113 fájlt, deep linket, WASM MIME-ot és fake API proxyt igazolt. Az IIS tényleges URL Rewrite/ARR működése és a Visual Studio gombos publikálás még nincs igazolva. A korábbi lapos csomagra vonatkozó bejegyzések történeti állapotok.

- Ismételt parancssori publish után a hálózati mappa egyik változatlan `.wasm.gz` fájlját másik folyamat zárolta; az általános másolás hibával állt meg. A fájlonkénti SHA256-egyezésnél kihagyó és változásnál újrapróbáló script ugyanabból a helyi csomagból hibamentesen befejezte a publikálást. Az összes **324 forrásfájl SHA256 lenyomata egyezik** a hálózati cél megfelelő fájljával. A hálózati gyökérből kiszolgált 114 nem tömörített/konfigurációs fájl HTTP-próbája sikeres; a BFF ellenőrzése fake API-val történt. Ezután a teljes `dotnet publish ... -c Release -p:PublishProfile=FolderProfile` fordítás + hálózati másolás is **0 hibával** befejeződött. A VS gomb és a publikus IIS még nincs igazolva.

- A felhasználó által megadott hálózati cél kezdetben 326 fájlos `wwwroot` burkot, runtime JSON-t, `dotnet.js` fájlt és gyökérszintű `web.config`-ot tartalmazott, gyökérszintű `index.html` nélkül. A `FolderProfile` immár ezt a hálózati célt nevezi meg; kényszerített RID és SelfContained nélkül a parancssori Release publish `wasm-tools` nélkül lefordul. A publikáló előbb biztonsági másolatot készít a repo `tmp/inside2-publish-backup-*` mappájába, majd a felkészített statikus fájlokat a hálózati mappa gyökerébe másolja. Az első másolási ellenőrzés a Windows PowerShell környezetben hiányzó `Get-FileHash` miatt leállt; .NET SHA256-alapú javítás után ugyanabból a helyi csomagból a hálózati másolás sikeres, a korábbi burok és hostfájlok eltávolítva.
- A hálózati mappa `index.html` fájlja `/BillingRequestTest/` alapútvonalú; `web.config`, WASM JS és CSS jelen van, a korábbi `wwwroot` burok nincs. A teljes hálózati tartalom helyi HTTP-próbája: 114 fájl, minden asset/deep link, WASM MIME és fake API-proxy sikeres. Ezzel a **hálózati publikálási forrás** igazolt; a publikus IIS webhely még külön telepítést/ARR és OIDC-ellenőrzést igényel.

- Második publikus HTTP-próba: `/BillingRequestTest`, `/BillingRequestTest/` és `/BillingRequestTest/index.html` mind 200-as, 862 karakteres, `<base href="/" />` HTML-t adnak. A prefixel ellátott `legacy.css` és Blazor script 200, a `/BillingRequestTest/bff/bootstrap` továbbra is 200-as HTML. A helyes korábbi külön csomag `index.html` fájlja 885 karakteres és `/BillingRequestTest/` alapútvonalú. Az előző VS staging `wwwroot` ezzel szemben `/` alapútvonalú volt; ezért a VS célhelyet és a helyben történő átalakítást korrigáltuk.
- `dotnet publish -p:PublishProfile=FolderProfile -c Release` újra sikeres. Az immár közvetlenül a VS PublishUrl által megjelölt `tmp/inside2-vs-20261030-093000-450/wwwroot` mappában `<base href="/BillingRequestTest/" />` van. A 113 statikus fájl, a deep linkek és a külön API-alkalmazás alútvonalára irányított fake proxy HTTP-próbája sikeres. A Visual Studio gombos publish, a tényleges IIS proxy és az OIDC továbbra sem igazolt.

- A felhasználó Visual Studio képe után a módosult profil ténylegesen `RuntimeIdentifier=browser-wasm`, `SelfContained=true` és UNC `PublishUrl` értéket tartalmazott; a VS két hibája ebből adódott. A profil és a tárolt `.pubxml.user` célhely javítása után a `dotnet publish ... -p:PublishProfile=FolderProfile -c Release` 0 hibával végzett, `wasm-tools` nélkül. Az új `artifacts/inside2-test-client-20261030-085743-771` csomag 113 statikus fájlja és API-alútvonalas fake proxyja helyi HTTP-próbán sikeres. A VS felületi Publish gomb és a távoli IIS még nincs igazolva.

- Külső, csak olvasási HTTP: `https://inside2.process-solutions.hu:10443/BillingRequestTest/` 200, HTML-ben `<base href="/" />`; prefixel ellátott Bootstrap CSS és Blazor JS 200; `/BillingRequestTest/bff/bootstrap` 200 `text/html`. Következtetés: a telepített kliens még régi base-t használ és a BFF-kérés az SPA fallbackba kerül.
- Megvalósítás: relatív kliensútvonalak; Inside2Test flat static package és IIS rewrite a külön API-alkalmazásra; publikus könyvtárhoz kötött session/CSRF/OIDC correlation/nonce sütik, publikus login/logout visszatérési URL-ek; helyi Node proxy két külön virtuális könyvtárral; Visual Studio FolderProfile helyi csomagolás.
- Ellenőrzés: .NET Release teszt **257/257** (`tests/BillingRequest.Tests/TestResults/wasm-subpath.trx`); célzott auth-teszt **19/19** (`wasm-subpath-auth.trx`); Node **8/8**; `tools/verify-static-package.mjs` 113 statikus fájl és fake API-proxy HTTP-próbája sikeres. Külön `dotnet publish -p:PublishProfile=FolderProfile` sikeres. API- és klienscsomag: `artifacts/inside2-test-20261030/`.
- Külső IIS/ARR telepítés, valódi OIDC callback/logout és a megújított oldalon a BFF JSON/401 válasz még nem igazolt. Sem adatbázishoz, sem éles szerverkonfigurációhoz írás nem történt.

## BR-WASM-02 – Önálló statikus frontend (2026-10-28)

- A Client ASP.NET Core projekt megszűnt a solutionben és minden aktív projekthivatkozásban. Korábbi forrása és helyi publikálási beállításai megőrizve a gyökér alatti `.local/retired-client-host-20261028` mappában. Az API nem hivatkozik WebAssembly/UI assemblyre; a böngészőben nincs Infrastructure vagy OIDC szervercsomag.
- Release build: **0 hiba, 0 figyelmeztetés**. Teljes .NET teszt: **255 sikeres, 0 hibás, 0 kihagyott**, `tmp/test-results/static-full.trx`. Az API-ba költöztetett hosttesztek mellett új regresszió igazolja a cookie és bearer séma szétválasztását és a megengedett/idegen Origin kezelését. Az OIDC teszt saját metaadatot/sütit használ, külső belépést nem bizonyít.
- A statikus Node szerver tesztje: **6/6 sikeres**, `tools/static-client.test.mjs`. Vizsgált: deep link, WASM MIME/bájtok/tömörített HEAD, hiányzó asset és konfiguráció 404, HTTP-metódusok, CSRF/cookie/body/query/redirect továbbítása, hamis forwarded fejléc cseréje, API leállásakor statikus elérhetőség és 502.
- Külön exportletöltési JavaScript regresszió: **1/1 sikeres**. A fejlesztői szerver a helyi Node 14.20 szintaxisellenőrzésén is átment; négy PowerShell-script parserellenőrzése és az IIS-konfiguráció XML-parse sikeres (utóbbi nem IIS/ARR futási próba). A 326 statikus fájl között nincs szerver-executable/runtimeconfig/appsettings/DPAPI. A print.css SHA-256 változatlan: `7C64DA2FB18FFB8A3BCF4FB16EF59CFC4878BC4A638F5FD345814D18E4316B62`.
- `tools/Publish-Release.ps1` sikeresen elkészítette az `artifacts/static-client-20261028/client` és `api` csomagokat. A client gyökérben nincs szerverprogram, server runtimeconfig vagy appsettings; a publikált API nem tartalmaz BillingRequest.Client* assemblyt. A csomagokba titok nem került. A kliens WASM runtime-ját a böngésző kapja, a frontend webkiszolgálón nem szükséges .NET.
- A publikált csomag tényleges HTTP-próbája két külön eszköz által követett folyamatban: API 5292, Node statikus frontend 5293. Izolált adatbázis: `tmp/static-api-smoke/.local`; Generation/ReferenceDataSync/EmailDelivery kikapcsolva. Bootstrap és session sikeres, a CSRF-védett rule preview első dátuma 2026-10-15. Közvetlen form URL 200, blazor.webassembly.js 200, WASM MIME application/wasm. Az API leállítása után a közvetlen rule URL továbbra is 200 és WASM shell. Eredmények: `tmp/static-api-smoke/result.json`, `offline-result.json`. Mindkét tesztfolyamat leállítva.
- Egy összevont háttérfolyamat-indító parancsot az automatikus ellenőrzés letiltott, részletes indok nélkül; a tényleges próbát külön, az eszköz által nyilvántartott folyamatokkal végeztük el.
- A kiadásban nincs WebAssembly.Server csomag. Az API OIDC csomagjának sérülékeny tranzitív Pkcs 9.0.4 függőségét explicit 10.0.13-ra emeltük; restore/build hibamentes. A publish a hiányzó opcionális wasm-tools workloadra tájékoztató üzenetet ad; AOT/native WASM optimalizáció nem történt.
- Nem igazolt: vállalati OIDC callback/logout, éles IIS/ARR/nginx telepítés, Visual Studio F5 és friss böngészős felületi elfogadás. A korábbi BR-WASM-01 böngészős eredmény történeti bizonyíték, nem az új statikus telepítés teljes elfogadása. Sem Dev2, sem régi/éles adatbázis nem volt érintett.

Az alábbi BR-WASM-01 hostos telepítési leírást a BR-WASM-02 felváltja; teszteredményei történeti adatok.

## BR-WASM-01 – Blazor WebAssembly átállás (2026-10-28)

- Megvalósítás: `BillingRequest.Client.WebAssembly` (`Microsoft.NET.Sdk.BlazorWebAssembly`, net10.0), önálló böngészőoldali indulás `blazor.webassembly.js`-sel. Az összes oldal, komponens, UI-szolgáltatás, CSS, JavaScript és nyomtatási stílus ide költözött. A Client host megtartja az OIDC/tokenkezelést és letöltési végpontokat, az azonos eredetű `/bff/api` proxyval szolgálja ki a HTTP-kéréseket. Nincs szerveroldali UI-circuit vagy `_blazor` hub.
- Release solution build: **0 hiba, 0 figyelmeztetés**. Teljes .NET tesztcsomag: **251 sikeres, 0 hibás, 0 kihagyott**. A külön exportletöltési JavaScript-teszt sikeres a mellékelt Node futtatókörnyezettel (a rendszer alapértelmezett régi Node-verziója nem támogatja a `--test` kapcsolót).
- **13 új hostteszt**: SPA shell és közvetlen form/rule útvonal; nincs SignalR negotiate végpont; nincs publikus appsettings; POST/PUT/PATCH/DELETE antiforgery nélkül elutasítva; JSON body/query és bináris adatok megőrzése; böngésző által küldött bearer/cookie nem továbbítható; szerveroldali token, 401 és 409 továbbítás; külső URL/path manipuláció tiltása; PDF-letöltés; OIDC challenge és antiforgery-védett kijelentkezés, tokentár-bejegyzés törlése. Az OIDC teszt statikus tesztmetaadatot és saját tesztsütit használ, nem igazol valós vállalati callbacket.
- A `dotnet publish src/BillingRequest.Client -c Release -o tmp/wasm-publish` Release csomagot készít, optimalizált és tömörített WASM erőforrásokkal. A böngészőnek szánt BillingRequest assemblyk: `Client.WebAssembly` és `Contracts`; a szerverhost, Infrastructure és OIDC tokentár nincs a browser csomagban. Nincs `wwwroot/appsettings*.json`.
- Böngészős próba a publikált, optimalizált csomaggal (`localhost:5291`): Form List, a helyi tesztszámla megnyitása, magyar szám- és dátumformátum, menü össze-/kinyitása. Mennyiség 2-ről 4-re módosítva: a preview HTTP POST után a bruttó összeg **26 670 → 53 340 HUF**. Ekkor böngészőkonzol-hiba nem jelentkezett. A BFF-en keresztül sikeres számla- és szabálylétrehozás saját helyi próbaadatokkal; közvetlen rule URL a hosttesztben ellenőrzött.
- A régi helyi SQLite adatfájl induláskor nem volt kompatibilis az újabb numerikus ID-migráció induló sémájával (`AttachmentDrafts already exists`). Nem töröltük/reseteltük; a további próba teljesen külön, a `tmp/wasm-smoke-api/.local` alatti új SQLite fájlt használt. Generálás, törzsszinkron és levélküldés a próbán kikapcsolva. Dev2, régi/éles adatbázis vagy külső üzleti forrás kapcsolata nem történt. A tesztfolyamatokat leállítottuk.
- A print.css SHA-256 továbbra is `7C64DA2FB18FFB8A3BCF4FB16EF59CFC4878BC4A638F5FD345814D18E4316B62`.
- Végső tiszta publikálás: `tmp/wasm-release-verified`. Külön HTTP-próbával ellenőrzött a WASM shell, bootstrap, mindkét BillingRequest WASM assembly letöltése és a közvetlen rule URL. Az ismételten használt első publish mappában előző hash-ű asset is maradt, ezért a végső ellenőrzés friss célmappában történt; telepítéskor is tiszta kiadási könyvtár szükséges.
- A WebAssembly csomagok 10.0.13-as javított verziót használnak. A restore a korábbi 10.0.9-es WASM server csomagot biztonsági figyelmeztetéssel blokkolta; a figyelmeztetést nem némítottuk el. [Microsoft advisories: WASM debugger](https://github.com/advisories/GHSA-g27p-qf6j-c96c), [WASM debug endpoint](https://github.com/advisories/GHSA-qjpx-jqm5-h2c4). A tesztprojekt tranzitív Pkcs-függőségének javított 10.0.13-as verziója explicit hivatkozást kapott.
- **Nyitott:** valódi céges bejelentkezési callback/logout, teljes form/rule/export/nyomtatási üzleti és képi elfogadás. A további rule editor böngészőpróbát a munkamenet közben letiltott helyi böngészővezérlés megakadályozta. A technikai átállás nem jelenti az IN-06/BR-07 elfogadási kapuk lezárását.

## Form Editor képi paritás és központi e-mail állapot (2026-10-07)

- Release solution build: **0 hiba, 0 figyelmeztetés**. Automatizált tesztek: **238 sikeres, 0 hibás, 0 kihagyott**.
- A `SendEmailCentrally` mező SQL Server- és SQLite-migrációja elkészült, a dev2 sémára alkalmazva. A célkorlátozott, read-only legacy visszatöltés 67 900 forrássort olvasott és 9 444 célszámlát módosított; az ismételt futás 0 módosítással igazolta az idempotenciát. A kikapcsolt kapcsolóhoz tartozó levél sorba állítását regressziós teszt tiltja.
- A régi `BillingRequestFormClient/src/assets/print.css` és az új `wwwroot/print.css` SHA-256 lenyomata azonos: `7C64DA2FB18FFB8A3BCF4FB16EF59CFC4878BC4A638F5FD345814D18E4316B62`.
- Helyi dev2 böngészős próba a 157109-es Completed formon, 1920×1000-es nézetben: a storno gombok egy sorban és jobbra; readonly fejlécmezők és Vendor selectnyíl; Customer címkék, tömörített első sor, központi e-mail kapcsoló és soros címzettek; Invoice Body kék címkék, readonly stílus, leírásszámláló és figyelmeztetés; eredeti Senior Planning üres állapot; automatikus, frissítőgomb nélküli Total. A Senior Planning lekérés readonly formon is elérhető, az elfogadó kapcsoló továbbra is letiltott.
- A Connected Forms blokk feltételesen, valóban kapcsolt storno/new adatoknál jelenik meg; automatizált szerződés- és stornoéletciklus-tesztek fedik. Friss felhasználói képi/üzleti elfogadás továbbra is szükséges, ezért IN-06 nincs lezárva.

## Architektúradokumentáció ellenőrzése (2026-10-07)

Elkészült a [rendszerfelépítési és változásáttekintés](ARCHITECTURE.md). A solution, projektfüggőségek, API/Blazor indítás, EF modell, tokenkezelés, audit és aktuális konfiguráció forrásolvasással ellenőrizve. A generálás alapkonfigurációja bekapcsolt; a törzsszinkron és e-mail alapból kikapcsolt, a dev2 launch profil a törzsszinkront felülírja. A dokumentum helyi hivatkozásai ellenőrizve. Kódváltozás, új build/teszt, alkalmazásindítás és adatbázis-kapcsolat nem történt; új külső vagy üzleti elfogadási bizonyíték nem keletkezett. Az alábbi korábbi eredmények időpontjai változatlanok.

Utolsó ellenőrzés: 2026-10-04, Windows, .NET SDK 10.0.400, net10.0.

- Teljes solution Release build: **0 hiba, 0 figyelmeztetés**. Automatizált tesztek: **224 sikeres, 0 hibás, 0 kihagyott**.
- A tesztek saját, memóriában lévő SQLite adatbázisokon futnak. A Blazor kliens fordítását külön a solution build ellenőrzi.
- Mind a 285 nyilvántartott eredeti forrásfájl SHA-256 lenyomata változatlan. A régi adatbázis kizárólag az engedélyezett, célkorlátozott read-only export során volt elérve; írás és éles adatbázis-módosítás nem történt.
- SQL Server és SQLite sémagenerálás offline sikeres; mindkét provider esetén nincs migrálatlan modellváltozás. A SQL Server idempotens migrációs szkript újragenerálva. A séma táblákat, kulcsokat és indexeket tartalmaz, üzleti nézetet/függvényt/eljárást/triggert nem.
- A VPN csatlakoztatása után az engedélyezett dev2 adatbázison minden EF-migráció sikeres. Ellenőrzött állapot: 30 felhasználói tábla, a felhasználó által létrehozott 1 Database Mail infrastruktúra-eljárás, 0 függő migráció. SQL Server integrációs próba sikeres, a kitalált üzleti próbaadatok visszagörgetve.

## Automatizált lefedettség

Számítások, ToEven kerekítés, időszakos teljesítési dátum, régi naptármód, szerepkörök és job-hozzáférések, JWT, céladatbázis-védelem, migrációk, konkurens módosítás, audit, szabályállapotok és idempotens generálás, legutóbbi generált/sablon számla közötti választás, törzsadatok, árfolyamok, csatolmányok, export/ledger, kézbesítési előkészítés, tervezés.

A BR-07 tesztek érvényes és hibás JWT-ket, inaktív felhasználót, ismeretlen és többértelmű csoportmappinget, canonical/legacy claim-leképezést, a régi HR-pozíció és explicit szerepkör szabályait, mind a hat szerepkör create/admin/finance/dispatch API- és UI-policy mátrixát, valamint idegen cég számlájának, csatolmánylistájának és közvetlen fájl-URL-jének elutasítását vizsgálják. A Blazor közös session/key tár két külön példánnyal, titkosított access-, refresh- és ID-token tartalommal igazolt. A valódi IdP átirányítása és loginoldala elérhető; a hitelesített callback és logout interaktív felhasználói próbára vár.

Az újabb regressziós tesztek külön vizsgálják:

- Többcímzettes mezők és örökölt ügyfél/postázási mezők mentését.
- Újraexport: eredeti fájl megőrzése, kijelölt igények újraexportja, többiek visszaállítása, elavult verzió, hibás kérés miatti teljes visszagörgetés, teljes csomag visszaállítása új fájl nélkül.
- Riport: kizárólag Completed, nem archivált igények; időszakkezdés vagy LedgerImported esemény dátuma; budapesti éjfél; opcionális záródátum, egyéves korlát nélkül; 32 adatoszlop, soronkénti tételek és mentett számítási eredmények; numerikus összegcellák és képletinjektálás elleni szövegkezelés.
- Save As: a módosított űrlap másolása az eredeti adatainak/verziójának változtatása nélkül; új név ellenőrzése; határidő és folyamatállapot alaphelyzetbe állítása.

## Böngészős próba

A régi képernyőszerkezetre átállított helyi Blazorban ellenőrizve:

1. Ügyfél, job és resource kiválasztása keresőlistából, ügyféladatok kitöltése.
2. DEMO igény mentése és újratöltése: 2 × 10 000 HUF, nettó 20 000, áfa 5 400, bruttó 25 400; címzett `test@example.invalid` megmarad.
3. Mennyiség módosítása 3-ra: külön újraszámoló gomb nélkül nettó 30 000, áfa 8 100, bruttó 38 100. Ez a próbamódosítás nem lett elmentve.
4. Számított dátumok visszatöltése: Due Date 2026-10-24, Performance Date 2026-09-24. A Send by Post kapcsoló megjeleníti a címmezőket és a csatolmányblokkot; a tesztkapcsolás nem lett mentve.
5. Régi logó, jobb oldali menü, szekciók, kompakt mezők, ikonok és lábléc vizuális ellenőrzése a régi források és kézikönyv alapján. Ez még nem teljes pixelazonossági igazolás.

A helyi `.local/billingrequest.v2.dev.db` kizárólag kitalált DEMO törzsadatokat és tesztigényt tartalmaz. A korábbi `.local/billingrequest.dev.db` megmaradt. Külső levélküldés nem történt.

## Megismétlés

```powershell
dotnet build BillingRequest.sln --no-restore
dotnet test BillingRequest.sln --no-build --no-restore
dotnet run --project tools/BillingRequest.Schema --no-build
dotnet ef migrations has-pending-model-changes --project src/BillingRequest.Infrastructure --context SqliteBillingDbContext --no-build
dotnet ef migrations has-pending-model-changes --project src/BillingRequest.Infrastructure --context SqlServerBillingDbContext --no-build
```

Fordítás előtt állítsd le a workspace futó API/Client példányait, mert Windows zárolhatja a DLL-eket. EF tooling esetén a startup projekt maga az Infrastructure legyen; a Schema tool nem hivatkozik közvetlenül az EF Design csomagra.

Nem igazolt: teljes régi UI/funkcióparitás, hitelesített céges OIDC callback/logout, valós Navision export, SeniorPlanning és bizonylattár integrációk, a fájlbájtokkal együtt teljes adatimport, terhelés és átállási/visszaállási próba. A Business Central/Synapse és PS Intranet törzsadatforrás 2026-09-26-án technikailag igazolt. Részletek: [funkciótérkép](MIGRATION.md), [UI-azonosság](UI-COMPATIBILITY.md), [BR-07 jegyzőkönyv](BR-07-AUTHORIZATION.md), [BR-08 jegyzőkönyv](BR-08-REFERENCE-SYNC.md).

## Dev2-cím és további folyamatok (2026-09-24)

- Új engedélyezett végpont: 10.0.1.17\PSDEV2,15001 / BillingRequest_Refactoring. A megadott titkosítási beállítás csak erre a pontos végpontra engedélyezett; eltérő port/instance/adatbázis tiltását tesztek ellenőrzik.
- A korábbi SQL/TCP-időtúllépés a VPN csatlakoztatása után megszűnt. Az InitialRefactoring és PreserveLegacyScreenFields migrációk sikeresen lefutottak.
- Többcéges export: külön fájlok, közös tranzakció, későbbi cég hibája esetén minden korábbi változás és fájl visszagörgetése tesztelt.
- Ütemezett generálás: külön belső szereplő, budapesti dátumváltás, új kontextusból ismételt futáskor nulla duplikáció tesztelt. A háttérütemező nincs bekapcsolva.
- Jóváhagyás szerkesztett mezőkkel: közös mentés és státuszváltás; hibás adat és zárolt státusz melletti utólagos szerkesztés elutasítása tesztelt.
- Böngészőben: mentetlen 4-es mennyiség elhagyási figyelmeztetésének elutasítása után a mező megmaradt; Save As új névvel 4-es mennyiséget másolt. A másolat 5-re módosítva, külön mentés nélkül jóváhagyva 50 000 nettó / 13 500 áfa / 63 500 bruttó összeget tárolt. A jóváhagyott igény másolási névmezője is szerkeszthető.
- A helyi v2 adatbázisban így két DEMO igény van: az eredeti Created és egy Approved másolat. Az eredeti mennyiség ellenőrizve változatlanul 2.

## SQL Server és szabályszerkesztő ellenőrzése

- A dev2 smoke próba ellenőrzi az identity sorszámot, mentést/visszaolvasást, job szerinti jogosultságot, elavult kontextus mentésének 409-es elutasítását, státuszfolyamatot, többcéges exportot, ledger-egyeztetést, riportot és levélelőállítást. Minden üzleti adat egy külső tranzakció végén visszagörgetve; levél nem ment ki.
- Szabálygenerálás és ismétlésvédelem SQL Serveren is sikeres. A jövőbeli állapot mentése megőrzi a naptár eredeti kezdődátumát; már számlát generált szabály archiválását a szerver elutasítja.
- Új regressziós tesztek: időzített állapot és beállítás közös mentése, hibás állapot teljes elutasítása, generált szabály törlésvédelme, régebben indult szabály mai dátumtól számolt előnézete és érvénytelen előnézeti dátum.
- Az API `/health` válasza healthy / Local / Dev2. Az új előnézeti HTTP-végpont 2020-ban indult, havonta 30-án esedékes szabálynál 2026-09-01-től 2026-09-30, 2026-10-30, 2026-11-30 dátumokat ad.
- A Blazor új szabály képernyője a dev2 profillal betöltött. A SQL adatbázisban nincs tartós DEMO számla; a korábbi böngészős DEMO mentések a külön SQLite adatbázishoz tartoznak.
- A konkurenciapróba két elavuló EF-kontextust vizsgál; párhuzamos terheléspróbát nem helyettesít.

## Jobfelelősök (2026-09-24)

- A JobResponsibles migráció dev2-n sikeres, nyolc törzsadatmezőt ad hozzá. Mindkét provider modellje és migrációja egyezik; offline DDL és idempotens SQL-frissítőszkript újragenerálva.
- SQL smoke: jobfelelős mentése és számlalistában visszaolvasása sikeres, a teljes üzleti próbaadat-tranzakció visszagörgetve.
- Regressziók: cég és job szerinti összerendelés, inaktív job történeti felelőse, fix adminjob, azonos nevű külön személyek, törzsadatnév-frissítés; szerepkörök, régi ID_Type/PMSA ágak és Other viselkedés. A létrehozó nem felelősszűrési adat.
- Böngésző: a dev2 üres számlalistán a lenyíló szűrő megnyílik, Other jelölése módosítható, Apply Filter után bezárul és újranyitva megőrzi a választást. Valós személyadatokkal teljes UI-átvétel még szükséges.

## Save As ügyfélfrissítés (2026-09-25)

- API-regresszió: az aktuális cég ügyfele nyer az azonos kódú másik cégével szemben; név/cím/irányítószám/adószám/nyelv/áfacsoport frissül, az üres új EU-adószám törli a régi értéket. A fizetési feltétel törzsbeli napértéke újraszámolja a másolat esedékességét.
- A postázási felülírások, szerkesztett mennyiség és az eredeti számla adatai/verziója megmaradnak. Ismeretlen fizetési feltételnél nincs új számla. DAY kódok, nulla és 365 napos határ tesztelt; meglévő fix határidő megőrzése tesztelt.
- Dev2 smoke sikeres: másoláskori ügyfélfrissítés, fizetési napérték és postázási felülírás ellenőrizve; eredeti ügyfél változatlan. Az összes próbaadat visszagörgetve, levélküldés nem történt. Nincs új migráció vagy üzleti adatbázisobjektum.
- A változás szerveroldali; új böngészős Save As mentés ezen a napon nem történt.

## Szabályűrlap mentetlen módosításai (2026-09-25)

- A szabályűrlap NavigationLock védelmet kapott. Az adatpillanatkép az időzített Status/From mezőket is tartalmazza. Sikeres mentés/archiválás frissíti a pillanatképet; sikertelen mentés nem törli a módosításjelzést.
- Böngészőben ellenőrizve: névmódosítás utáni elhagyás figyelmeztet; megszakításkor a név megmarad. Hiányzó sablon miatt elutasított mentés után is figyelmeztet. Kizárólag a Status változtatása is figyelmeztet; az eredeti mezőértékek visszaállítása után a Form List figyelmeztetés nélkül megnyílik.
- A build 0 hibával és 0 figyelmeztetéssel sikeres. Ez kizárólag kliensoldali változás; az előző 107 tesztet nem futtattuk újra. Böngészős próba során nem keletkezett tartós adat. A külső navigáció védelme bekötve, külön böngészőbezárási próba nem történt.

## Riport Excel-dátumok (2026-09-25)

- A régi ExcelReportGenerator hat dátumoszlopának formátuma átvezetve. A dátumcellák numerikus Excel-sorszámot és dátumstílust kapnak; üres dátumból nem keletkezik nulla vagy 1900-as dátum. AD/AE/AF megjelenítése ezres tagolású egész, a tárolt tizedesek változatlanok.
- Új regressziók: 2024-02-29 ismert Excel-sorszáma, mind a hat dátumoszlop visszaolvasása, budapesti napváltás, üres dátumcellák, stíluskapcsolat, tizedespontosság, szöveges fejléc és képletmentes szövegek. A külön Navision export továbbra is az eredeti, szöveges cellaformátumot használja.
- 109 automatizált teszt sikeres, build 0 hiba/0 figyelmeztetés. Dev2 teljes smoke, benne riportgenerálás, sikeres; próbaadatok visszagörgetve. Excel asztali alkalmazásban külön vizuális ellenőrzés nem történt; Pivot és teljes sablonparitás továbbra is hiányzik.

## Automatikus exportletöltés (2026-09-25)

- A számlalista, pénzügyi oldal és fájlt létrehozó újraexport automatikus letöltést indít az elmentett exportcsomagokból. A csak visszaállító, fájl nélküli újraexport nem indít letöltést. Sikertelen letöltés esetén az export nem fut újra, a fájllink megmarad.
- `node tests/export-downloads.test.mjs` sikeres: több fájl, ismételt azonosító, UTF-8 és egyszerű fájlnév, ideiglenes objektum-URL felszabadítása, üres lista, idegen útvonal elutasítása, hálózati/HTTP-hiba és fájl helyett kapott oldal elutasítása. Egy cég letöltési hibája nem akadályozza a többit.
- Solution build: 0 hiba/0 figyelmeztetés. A JavaScript-próba izolált hálózati/DOM helyettesítésekkel futott; valódi böngészős többfájlos letöltést és vállalati OIDC-munkamenetet ebben a lépésben nem vizsgáltunk. A korábbi 109 .NET-tesztet kliensoldali változás miatt nem futtattuk újra.

## Valódi böngészős exportpróba (2026-09-25)

- Külön ExportQa SQLite adatbázisban négy kitalált számla, két cég és öt exportcsomag keletkezett. Dev2-be ezek nem kerültek. A normál helyi SQLite fájl is külön maradt.
- A Blob-alapú automatikus letöltés nem adott böngészős letöltési eseményt; a kézi link működött. A megoldás most HEAD ellenőrzés után a hitelesített export-URL-t adja a böngésző natív letöltéskezelőjének. A GET/HEAD végpont ugyanazt a jogosultságvizsgálatot használja; új exportot egyik sem készít.
- Excel újraexport: pontos fájlnévkeresés, indoklás, kijelölés és automatikus letöltési esemény sikeres. Az eredeti export megmarad.
- Kétcéges export: mindkét fájl létrejött, mindkét új számla Exported lett, egy automatikus letöltési esemény érkezett. A második automatikus esemény nem érkezett meg a várakozás alatt; a második céges fájl kézi linkje sikeres letöltési eseményt adott. A teljes automatikus többfájlos letöltés ebben a böngészőben nincs igazolva. A felület külön jelzi a kézi linkek használatát.
- A JavaScript regresszió HEAD kérést, közvetlen export-URL-t, fájlnévkezelést és hibakezelést ellenőriz; Blob/objektum-URL már nincs a megoldásban.

## BR-01 funkcióleltár és paritási tesztalap (2026-09-25)

- A régi forrásból automatikusan kinyert mind az 58 service/helper művelet szerepel a forráshelyes [BR-01 funkciómátrixban](BR-01-FUNCTION-MATRIX.md). Besorolás: 7 átvezetve, 44 részleges, 5 hiányzik, 2 elhagyásra javasolt.
- A SQL-leltár mind a 191 deklarált objektumot tételes státusszal és alkalmazásrétegbeli gazdával tartalmazza: 48 függvény, 30 eljárás, 36 tábla, 77 nézet. Besorolás: 1 átvezetve, 28 részleges, 160 hiányzik, 2 elhagyásra javasolt. A forrás SQL nem futott, adatbázis-kapcsolat nem nyílt.
- A kliens 52 statikusan felismerhető egyedi service URL-je, valamint a konfigurációs, időzített és külső függőségek leltározva. Három publikus service nélküli klienshívás és egy endpointként leltározott belső helper külön eltérésként látható.
- [38 paritási teszteset](BR-01-PARITY-TESTS.md) és [18 döntési tétel](BR-01-DECISIONS.md) készült. Az exportdátum, bármely/minden job láthatóság, névegyediség, Other szűrés, Save As ügyfélfrissítés, nem támogatott fizetési kód és generálási időszak/visszapótlás külön szerepel.
- `./tools/Verify-Br01.ps1` ellenőrzi a művelet-, kliensendpoint- és SQL-leltár teljességét, azonosítóinak egyediségét és a kötelező témákat. Az ellenőrzés sikeres. A solution build 0 hibával és 0 figyelmeztetéssel, 109 .NET teszt és a JavaScript exportletöltési próba sikeresen futott. A pénzügyi azonosság továbbra sem igazolt anonimizált, konzisztens referenciaadat és régi elvárt eredmény nélkül.

## BR-02 önálló szabályok (2026-09-25)

- Önálló és számlából pillanatképezett szabály mentése, szerkesztése, másolása és generálása tesztelt. A másolat kikapcsolt, az aktív név cégenként egyedi; audit, jobalapú olvasási/írási jog és generált szabály törlésvédelme regressziós tesztet kapott.
- Egy külön migrációs teszt a BR-02 előtti SQLite sémába régi sablonszámlát és szabályt ír, majd ellenőrzi a cég, létrehozó, ügyfél, tételsor, mennyiség, egységár és sablonhivatkozás átvezetését. Mindkét provider modelljén 0 függő modellváltozás van.
- Dev2-n a `StandaloneRules` migráció sikeres. A kibővített SQL smoke sablonos és önálló generálást, önálló másolást, ismétlésvédelmet, időzített állapotot és archiválási védelmet ellenőriz; a tranzakció visszagörgetve.
- Böngészőben sikeres volt az önálló szabály létrehozása, ügyfél/job/tétel kiválasztása, mentés, mennyiség és egységár szerkesztése, Save As, kikapcsolt másolat, generálás, generált számlalink és Delete elrejtése. A próba közben talált üres név/előnézet és beviteli szinkronhibák javítva. A helyi SQLite fájlok a próba előtti mentésből visszaálltak.

## BR-03 pénzügyi és naptár-azonosság (2026-09-25)

- A régi kliens `getNetAmount`, `calculateTotals`, `calculatePerfmDate` és Merge-validátorai, a régi service admin/export számítása, valamint a `dbo.sp_InvoicesFromFirstEnableRules` és `dbo.SpecifingInvoiceDayByRule` forrása alapján elkészült a forráspénznem szerinti nettó, a kerekítetlen alapból történő átváltás, a tételtípus- és Merge-validáció, továbbá a két eltérő régi naptárszabály szétválasztása.
- A BR-03 mátrix normál/OOP/other fee/admin/előleg/kártérítés sorokat, negatív jóváírást, több VAT/admin VAT/fix díjat, HUF és nem HUF kerekítést, hóvégi szökőévet, negyedéves számlahónapot, évváltást, érvényességet és a generálás DeadlineFlag-viselkedését ellenőrzi.
- Az új vagy szerkesztett számlák számításverziója `BR03-1`. Regressziós próba igazolja, hogy puszta státuszváltáskor a mentett bruttó és CalculationVersion változatlan marad.
- 133 .NET-teszt és a JavaScript letöltési teszt sikeres. Mindkét provider offline sémája generálható és 0 függő modellváltozást jelez. Dev2 smoke sikeres: 20 tábla, 0 üzleti adatbázisobjektum, 0 függő migráció; a tranzakció visszagörgetve, levél nem ment ki.
- A 285 nyilvántartott régi forrásfájl lenyomata változatlan; a BR-01 teljességi ellenőrző sikeres. Pénzügyi üzleti elfogadás továbbra is IN-01 referenciaadatra, a szolgáltatási időszak és hosszabb visszapótlás DEC-007/008 döntésre vár. Részletek: [BR-03 jegyzőkönyv](BR-03-FINANCIAL-CALENDAR-PARITY.md).

## BR-05 számlaűrlap-munkafolyamatok (2026-09-25)

- A mentés előtti csatolmány felhasználóhoz és csoportazonosítóhoz kötött, 24 órás draftként tárolódik. Fájlonként 10 MB, csoportonként 20 fájl, engedélyezett kiterjesztés és biztonságos fájlnév érvényes. Sikeres számlamentéskor a draftok a számlával egy tranzakcióban kerülnek a végleges csatolmányok közé.
- Automatizált próbák igazolják, hogy hibás számlavalidáció nem fogyasztja el a draftot; hiányzó, idegen vagy lejárt draft nem hoz létre részleges számlát; a lejárt rekord takarítható; a Finance szerepkör nem tölthet elő; az atomi hozzárendelés és letöltött tartalom egyezik.
- A régi hasonlósági kulcs két ága és figyelmeztető szövege átvezetve. A névegyediség az aktív cég + ügyfél + normalizált név kulcson működik, archivált név újrahasználható. DEC-003/004 üzleti elfogadása továbbra is nyitott.
- Az `InvoiceWorkflowCompletion` migráció mindkét providerhez elkészült. Dev2-n sikeresen alkalmazva: 21 tábla, 0 üzleti adatbázisobjektum, 0 függő migráció. A kibővített smoke előfeltöltést, végleges csatolást és hasonlósági találatot is ellenőriz; a teljes próbatranzakció visszagördült.
- Build: 0 hiba/0 figyelmeztetés; 139 .NET-teszt, a JavaScript exportletöltési próba és a BR-01 teljességi ellenőrző sikeres. Mindkét EF provider 0 függő modellváltozást jelez, az offline sémák újragenerálva.
- Új helyi böngészős próbát a rendelkezésre álló automatizálási böngésző nem engedett: a `localhost` és `127.0.0.1` címet kliensoldalon blokkolta. A helyi SQLite adatbázis a próba előtti mentésből visszaállt. A minden státuszra/szerepkörre kiterjedő vállalati böngészős átvétel BR-07/11-ben nyitott, ezért BR-05 nincs üzletileg elfogadottnak jelölve. Részletek: [BR-05 jegyzőkönyv](BR-05-INVOICE-WORKFLOWS.md).

## BR-06 riport, Pivot és tervezés (2026-09-25)

- A 32 örökölt riportoszlop teljes maradt. A százalékos és fix adminisztrációs díjak job/budget csoportonként külön `admincost` sorok; a riport nettó összege a mentett nettó + admin nettó összeggel egyezik.
- A kimenet valódi, tisztított `PivotTable1`-et és cache-t tartalmaz. Elrendezése Job szűrő, Description sor, PERIOD oszlop és ConvertedNetAmount összeg, `PivotStyleLight16` stílussal. A cache forrása az aktuális `A1:AF<n>` tartomány, megnyitáskori frissítéssel. Régi céges cache-elemek, egyéni XML-ek, felhasználói útvonalak és személyes metaadatok nincsenek benne.
- Üres és 2500 soros riport, hat numerikus dátumoszlop, három numerikus összegoszlop, tárolt pontosság és képletinjektálási védelem tesztelt. A mentett Pivot-nézet, cache és Data ugyanazokat a tényleges összegeket tartalmazza. Open XML SDK: 0 validációs hiba. Artifact Tool: két lap, 32 oszlopos adattartomány, 21 000-es Pivot-végösszeg = 20 000 alap + 1 000 admin, 0 képlethiba-találat, sikeres Data- és Pivot-render.
- A tervezési részletes API havi job/resource/pénznem bontásban budget, actual, remaining és actual százalék értéket ad. A nulla budget százaléka üres, a pénznemek külön maradnak, a jobjogosultsági szűrés megmaradt. A Blazor Planning táblázat a régi forecast feliratokat és CSS-osztályokat használja.
- Build: 0 hiba/0 figyelmeztetés; 142 .NET-teszt, JavaScript letöltési próba és BR-01 teljességi ellenőrzés sikeres. Mindkét provider offline sémája generálható és 0 függő modellváltozást jelez.
- Dev2 smoke sikeres, benne a 32 mezős Pivot riport ellenőrzése. 21 felhasználói tábla, 0 üzleti adatbázisobjektum, 0 függő migráció; minden próbaadat visszagördült, levél nem ment ki.
- Az Excel COM `Workbooks.Open` ezen a gépen hibával állt meg, ezért a kézi Excel megnyitás/frissítés/mentés külső ellenőrzési tétel. IN-01 golden master nélkül az üzleti Data/Pivot egyezés, IN-04 tesztvégpont nélkül a SeniorPlanning adapter nem igazolható. Részletek: [BR-06 jegyzőkönyv](BR-06-REPORTING-PLANNING.md).

## BR-08 törzsadat- és árfolyamszinkron (2026-09-25)

- A forrásfüggetlen szinkronmag cég + típus + kód kulccsal kezeli a törzsadatokat, cég + pénznem + dátum kulccsal az árfolyamokat. Forrásazonosító, hash, forrásmódosítás és utolsó szinkron időpontja tárolódik; a futási összesítő és sorhibák külön táblában maradnak.
- Automatizált regresszió igazolja az ismételt futás duplikációmentességét, módosítást, teljes scope biztonságos inaktiválását, hibás sor karanténját és az érintett scope védelmét, történeti számlapillanatkép változatlanságát, historikus árfolyamütközést, adminjogot, kiesést és sikeres újrapróbálást, valamint a JSON adapter értékhű beolvasását.
- A `ReferenceDataSynchronization` migráció mindkét providerhez elkészült. Dev2-n sikeresen alkalmazva: 23 felhasználói tábla, 0 üzleti adatbázisobjektum, 0 függő migráció. A kibővített smoke szinkronbeszúrást, módosítást, inaktiválást és aktívlistás szűrést ellenőriz; a teljes próbatranzakció visszagördült.
- Build: 0 hiba/0 figyelmeztetés; 173 .NET-teszt, JavaScript letöltési próba és BR-01 teljességi ellenőrzés sikeres. Mindkét EF provider 0 függő modellváltozást jelez, az offline sémák újragenerálva.
- 2026-09-26-án a felhasználó engedélyével valós, csak olvasási Synapse `BCSync` és `PS_Intranet_Latest` forráspróba történt a régi hitelesítéssel. Mindhárom cégből 2 736 customer, 182 resource, 60 payment term, 530 budget, 10 unit, három cégscope-ban 1 253 job és 2 798 árfolyam olvasódott be. Dev2 szinkron `Succeeded`, 0 hiba; a teljes állomány 7 277 törzsadatsor. Az ismételt futás 0 beszúrást/módosítást/inaktiválást, 10 075 változatlan rekordot és 0 hibát adott. A VS dev2 profil óránkénti háttérfrissítést indít. A teljes tesztkészlet 208/208 sikeres, Release build 0 hiba/0 figyelmeztetés. Üzleti adatgazdai mintavétel és többpéldányos futási lease még nyitott, ezért a csomag nincs üzletileg elfogadottnak jelölve.

## BR-09 külső műveletek (2026-09-25)

- A régi Load funkció új alkalmazásrétegbeli folyamata egy futásban kezeli a ledger-visszaigazolást, PDF-hozzárendelést és SeniorPlanning upsertet. Stabil külső műveletazonosító, timeout, futási állapot, sorhibajegyzék és audit kész.
- A ledger cég + exportált külső azonosító alapján egyeztet; ismételt azonos dokumentum változatlan. Eltérő könyvelt bizonylat, idegen cég vagy ismeretlen külső ID elkülönül. A PDF fejléc, név, 10 MB-os limit, SHA-256, stabil ID és számlakapcsolat ellenőrzött; letöltése a meglévő számla-jogosultságot használja.
- SeniorPlanning adatnál a forrás és stabil ID megmarad, a természetes kulcs ütközése, megváltoztatása és régebbi forrásverzió elutasított. Szinkronizált sor kézzel nem írható felül.
- Az `ExternalOperationsIntegration` migráció mindkét providerhez elkészült. Dev2-n 25 felhasználói tábla, 0 üzleti SQL-objektum és 0 függő migráció van. A SQL smoke ledger/PDF/planning betöltést és ismétlésvédelmet ellenőrzött, majd a próbatranzakció visszagördült.
- Build: 0 hiba/0 figyelmeztetés; 179 .NET-teszt, JavaScript letöltési próba és BR-01 teljességi ellenőrzés sikeres. Mindkét EF provider 0 függő modellváltozást jelez; az offline sémák és idempotens SQL-frissítőszkript újragenerálva.
- IN-04 nélkül a valós Synapse/Navision, bizonylattár és SeniorPlanning hálózati adapter nem tesztelhető. A JSON adapter a jóváhagyásra váró adatszerződés technikai megvalósítása; külső és üzleti elfogadást nem bizonyít.

### Valós legacy Load adapter (2026-10-06)

- A régi `CompleteForm` forráskódjának megfelelő adapter a Business Central/Synapse customer ledgerből, csak olvasási kapcsolaton keresi az exportált űrlapok dokumentumszámát. A lekérdezés csak a céladatbázisban ténylegesen `Exported` állapotú cég + külső ID párokat kapja meg; a teljes ledgert nem tölti le.
- Az alapértelmezett provider `BusinessCentralSynapse`, ezért a Form List `Load` művelete nem kér `ExternalOperations:SnapshotPath` beállítást. A JSON provider megmaradt izolált tesztelésre.
- Dev2 élő futás: `Succeeded`, 2 ledger-visszaigazolás, 2 `Completed` állapot, 0 hiba. Az azonnali ismétlés `Succeeded`, 0 új állapotváltás, 0 hiba. E-mail-küldés, forrásoldali írás és éles adatbázis-kapcsolat nem történt.
- `dotnet test BillingRequest.sln -c Release --no-restore`: **229/229 sikeres**, build 0 hiba/0 figyelmeztetés.

## BR-10 e-mail és háttérfolyamatok (2026-09-25)

- Elkészült az alapból kikapcsolt, régi `dbo.sendMails` szerződést használó Database Mail adapter és worker. A küldő mindig a BillingRequest aktuális alkalmazás-adatbázisának eljárását használja; nincs külön kapcsolati cél vagy alternatív SMTP-út. A szerveroldali címzettkorlát és az induláskori konfigurációvalidáció kizárólag a felhasználó által engedélyezett `richard.havasi@ps-bpo.com` tesztcímet fogadja el.
- Az outbox atomikus lease-t, többpéldányos foglalást, exponenciális retry/backoffot, maximális próbakeretet, poison `Failed`, valamint timeout/leállás/lejárt lease esetére automatikusan nem újraküldött `Uncertain` állapotot kezel.
- Sikeres feldolgozás provider/message azonosítót és auditot ír. A bizonytalan eredmény verzióellenőrzött kézi egyeztetése külön auditált API-művelet. A levél előnézeti `.eml` letöltése nem változtat kézbesítési állapotot.
- A számlalevél és a visszavonási értesítés külön idempotenciakulccsal tárolható. A külső ledger/PDF/planning betöltés automatizált tesztben üresen hagyja az outboxot.
- A szabálygenerálás adatbázis-lease-t kapott; élő idegen lease blokkolja a második példányt, lejárt lease után a generálás folytatódik, az ismételt futás nem duplikál.
- A `ReliableEmailDelivery` és `BackgroundGenerationLease` migráció tiszta SQLite adatbázison és dev2 SQL Serveren sikeres. Dev2: 26 tábla, 0 üzleti SQL-objektum, 0 függő migráció; a smoke tranzakció visszagördült.
- 186 teszt sikeres, build 0 hiba/0 figyelmeztetés, mindkét provider 0 függő modellváltozás. A dev2 `dbo.sendMails` hétparaméteres szerződése és `sp_send_dbmail` hívása ellenőrzött; egyetlen levél ment ki kizárólag `richard.havasi@ps-bpo.com` címre, CC/BCC és csatolmány nélkül. Database Mail azonosító `797278`, állapot `sent`. A régi/éles adatbázishoz nem történt kapcsolat; DEC-011 címzett- és sablonelfogadás nyitott.

## BR-11 UI- és munkafolyamat-azonosság (2026-09-25)

- A régi Angular HTML/SCSS és a 2025.04.29-i kézikönyv alapján a Form List, Form editor, Rule List, Rule editor, Post List, Email List és Reporting képernyő tételes összevetése elkészült. A régi/új bizonyítékok a `docs/evidence/br11` könyvtárban, a mátrix a [BR-11 jegyzőkönyvben](BR-11-UI-PARITY.md) található.
- Javítva: a Post List visszakapta a Recipient, Recipient Person, Address, NOA és Post State oszlopokat és szűrőket; az Email List külön régi oszlopszerződést és legutóbbi kézbesítési állapotot használ; Sent/Posted sor nem jelölhető újra. A Rule List alapértelmezett Enabled szűrője helyreállt.
- A számlalista API címzett-, cím- és összesített csatolmányszámot ad. Az új regresszió ellenőrzi ezt, valamint a két diszpécserlista oszlopait, megjelenített állapotát és kijelölési védelmét.
- Helyi Blazor/SQLite böngészős próba: Form Name szűrés, Responsible megnyitás/Escape, riportdátum és gombengedélyezés sikeres. Képernyőmentés készült alapméreten, továbbá 1366×768 és 1920×1080 nézetben; a jobb oldali műveletsáv és lapozás elérhető maradt. Tartós próbaadat nem keletkezett.
- 188 .NET-teszt, a JavaScript exportletöltési regresszió és a BR-01 teljességi ellenőrzés sikeres. Solution build: 0 hiba, 0 figyelmeztetés.
- IN-06 nélkül a támogatott vállalati böngészők, végleges felbontások és üzleti tesztelők szerinti pixelazonossági elfogadás nem zárható le. A céges OIDC/szerepkör és valós nagy adathalmaz próbája külső bizonyítékra vár; ezért BR-11 technikailag ellenőrzött, üzletileg nem elfogadott.

### Felhasználói képpár alapján végzett korrekció (2026-09-26)

- A számlaeditor customer törzsadatai egyszerű readonly értékként jelennek meg, aláhúzás nélkül. A régi, vesszővel tárolt központi címzetteket a kliens és a domain validáció is kezeli, a felület címenként külön sort rajzol.
- A részletes számla DTO a létrehozó nevét a migrált `UserProfiles` törzsből oldja fel, és a parent rule sorszámát/nevét is visszaadja. Dev2 olvasási ellenőrzésben a képen szereplő `847` profilhoz név tartozik.
- A régi `ID_status=6` helyes jelentése `Not Invoiced`; a visszaküldési állapot külön enumértéket használ. Generált számlán a kapcsoló és a parent rule link megjelenik, az állapotváltás szerveroldali policyvel védett.
- Az admin blokk tartalmazza az Admin Merge, Default Admin VAT, konvertált és bruttó admin összeget; az Admin fee calculator job/budget szerint csoportosítja a százalékos és fix díjat. A fix admin sor ismét mutatja a line type, job lookup, budget, 17-es resource és nettó összeg mezőit.
- Adatmodell: `AdminMergeGroup` az invoice és rule invoice részleteken, SQL Server és SQLite migrációval, frissített offline DDL-lel. A dev2 migráció sikeres; 67 211 meglévő invoice és 2 035 rule megmaradt, a 67 211 régi rekord 1-es alap admin merge értéket kapott.
- Ellenőrzés: `dotnet test BillingRequest.sln -c Release --no-restore` → 203/203 sikeres; mindkét provider `has-pending-model-changes` → nincs eltérés; dev2 migráció és teljes, visszagörgetett SQL smoke sikeres, e-mail nem ment ki.

### Billing details képpár alapján végzett korrekció (2026-09-27)

- A referencia [régi képernyő](evidence/br11/old-billing-details-2026-09-27.png) és a javítás előtti [új képernyő](evidence/br11/new-billing-details-before-fix-2026-09-27.png) megőrizve. A régi Angular sablon alapján helyreállt a háromsoros mezősorrend, a `yyyy. MM. dd.` dátumkép, a `Fixed Due Date`, a kódot mutató `Payment Term`, az automatikus vagy kézzel rögzített `Due Date`, valamint a Periodic Settlement szerinti Description/szolgáltatási időszak váltás és a kötelező dátumok hibajelzése.
- Az egyenlő pénznemhez tartozó Currency Rate ismét üres readonly érték, a Comment egyvonalas mező. A fizetési feltétel üzleti kódját a `PaymentTermCode` mező őrzi; customer kiválasztáskor a Business Central payment-term törzs kódja és napértéke kerül be.
- A `BillingDetailsParity` SQLite és SQL Server migráció elkészült, az offline sémák frissültek. Dev2 alkalmazás után 0 függő migráció, 0 üres invoice és 0 üres rule payment-term kód maradt.
- A képen szereplő új GUID a régi 157147-es rekordhoz tartozik. Read-only forrás-összevetés egy számladátum-eltérést és 947 korábban napértékből visszaképzett payment-term kódot talált. A `RepairBillingDetails` művelet kizárólag a dev2 célon 1 dátumot és 947 kódot javított; ismételt futása 0 módosítás. A teljes 67 211 rekordos végső kontroll invoice date, performance date, deadline, payment days és payment code szerint egyaránt 0 eltérést adott.
- Ellenőrzés: 210/210 teszt sikeres; solution Release build 0 hiba/0 figyelmeztetés; offline DDL újragenerálva. A legutóbbi vizuális módosítás böngészős bizonyítéka és üzleti elfogadása nyitott, mert az aktív Visual Studio Debug példányt az ellenőrzés során nem állítottuk le.

## BR-12 offline adatimport és egyeztetés (2026-09-25)

- Az importáló egy verziózott, normalizált JSON-csomagot olvas; nincs benne régi adatbázis-kapcsolat. A dev2 kapcsolat kizárólag a meglévő DPAPI segéddel és a `DatabaseTargets.Dev2` célkorlátozással nyitható meg.
- Stabil `packageId + entityType + legacyId` leképezés, rekord- és csomaghash, futási állapot, checkpoint és hibanapló készült. Változatlan ismételt futás nem duplikál; azonos csomagazonosító eltérő tartalommal leáll.
- A sorrend kezeli a törzsadatot, árfolyamot, jogosultságot, exportot, számlát/tételt/admin díjat, szabályt és körkörös hivatkozását, státusz- és audittörténetet, ledgerazonosítókat, kézbesítést és csatolmányt. Az idegen kulcsok és egyedi indexek végig aktívak.
- A történeti nettó, áfa, bruttó és tételösszegek újraszámítás nélkül maradnak meg. Régi audit `Legacy:` eredetjelölést kap. Történeti levél csak igazolt küldési idővel és `Sent` állapotban importálható, ezért az import nem indít e-mailt.
- Három új automatizált teszt ellenőrzi a teljes csomagot, a történeti érték megőrzését, az újrafuttatást, a hibás hivatkozás/duplikált ID/csatolmányhash elutasítását és a megváltoztatott csomag blokkolását. A teljes tesztkészlet: 191 sikeres teszt; build 0 hiba, 0 figyelmeztetés.
- A `LegacyImportTracking` migráció SQLite és SQL Server providerhez elkészült; mindkét modell 0 függő változást jelez. Dev2-n alkalmazva: 29 felhasználói tábla és 0 függő migráció. A SQL smoke explicit régi számlasorszámot importált, egyeztetett, majd a teljes próbatranzakciót visszagörgette; próbaadat és e-mail nem keletkezett.
- A valós régi adatok még nem kerültek át. Ehhez az adatgazda által készített, jóváhagyott IN-01 offline exportcsomag, a fájltárból kinyert csatolmánytartalom és forrásoldali kontrollösszegek szükségesek; ezek nélkül pénzügyi és üzleti elfogadás nem állítható.

### Valós dev2 import (2026-09-26)

- A felhasználó külön engedélye alapján a régi `BillingRequest` adatbázis csak `ApplicationIntent=ReadOnly` kapcsolattal, pontos szerver- és adatbáziscél-ellenőrzéssel volt olvasható. Írás, migráció vagy sémautasítás nem futott rajta.
- Az export eleji és végi forráslenyomat egyezett. A 383 MB-os offline csomag a gitignore alatti `.local/legacy-import` könyvtárban van; titkot nem tartalmaz.
- Dev2 célba commitolva: 67 211 számla, 182 104 kapcsolható számlatétel, 890 admin díj, 400 404 kapcsolható számlaaudit, 2 035 szabály, 3 404 szabályaudit, 3 404 szabályállapot és 13 616 történeti `Sent` kézbesítés. Összesen 490 074 stabil régi–új leképezés készült.
- A forrás- és céljelentés minden cég/státusz/pénznem csoportban azonos számladarabot, mentett nettó, áfa és bruttó összeget adott. Független új kapcsolat ugyanazokat a commitolt darabszámokat olvasta. Ismételt teljes import: 0 új, 490 074 változatlan rekord.
- A forrásban talált 2 454 fejléc nélküli tétel és 1 165 fejléc nélküli státuszesemény nem kapcsolható biztonságosan, ezért nem került célszámlára. 10 734 számla nem létező szabályra hivatkozott; a hibás kapcsolat leválasztva. 126 szabály mintaszámlája hiányzott; ezek archivált történeti szabályként maradtak meg. A régi 96 számla- és 20 szabálynév-duplikáció miatt a cél keresőindexei nem egyediek, az alkalmazás új mentési ellenőrzése változatlanul tiltja az új duplikációt.
- A régi adatbázis 573 aktív csatolmánynevet tartalmaz. A tényleges fájltár gyökere elérhető, de 570 számla-alkönyvtár olvasása `UnauthorizedAccessException`, további 3 könyvtár hiányzik. A hash-ellenőrzött kiegészítő csatolmányexport/import elkészült, de 0 fájlbájt importálható a jelenlegi jogosultsággal. Ez a BR-12 egyetlen konkrét technikai adatmaradványa.
- A Visual Studio `BillingRequest – Dev2` profil és az API alapértelmezett `http` launch profile-ja a DPAPI-védett helyi kapcsolatból dev2-t használ. Tényleges próba: `/health` = `healthy`, adatbázis = `Dev2`; az első számlalista 5 sort és 65 667 aktív számlát jelzett. A korábbi kliens ezután az egész állományt letöltötte; ezt a 2026-09-26-i lapozási optimalizálás megszüntette. Az aktuális bizonyítékot a lentebbi teljesítményrész rögzíti.

## Régi BillingRequest authentikáció (2026-09-26)

- A régi kliens és service alapján igazolt szerződés: `inside2` IdentityServer, `billingui`, `openid profile authorization billing`, `id_token token`, `sub = ID_hrStaff`, majd BillingRequest `UserRole`/HR fallback. A régi kód tokentárolási mintája nem került át: az új kliens a tokent szerveroldali, Data Protectionnel védett sessionben tartja.
- Read-only exportból 3 259 aktuális HR-profil került a dev2 `UserProfiles` táblájába, köztük 34 explicit BillingRequest szerepkör. Ismételt import: 0 beszúrás, 0 módosítás, 0 törlés, 3 259 változatlan. A futó API csak ezt az új táblát olvassa.
- A `LegacyAuthenticationProfiles` migráció mindkét providerhez elkészült és dev2-n alkalmazva; dev2 30 felhasználói tábla, 0 függő migráció. A `dbo.sendMails` az egyetlen engedélyezett alkalmazási adatbázis-eljárás.
- Futási próba: a kliens 302-vel a valódi IdentityServer loginoldalára irányított, pontos `http://localhost:4200/auth-callback` címmel és a régi scope-okkal. Az API `/health` válasza `Bearer`/`Dev2`, token nélkül az `/api/session` 401. A hitelesített callback/logout felhasználói próbára vár.
- Végső regresszió: 202/202 teszt sikeres; build 0 hiba, 0 figyelmeztetés. A kijelentkezéshez szükséges ID-token is kizárólag a titkosított szerveroldali sessiontárban marad.
- A valós belépési próba feltárta, hogy az IdentityServer JWKS 2020-ban lejárt X.509 tanúsítványt publikál. A legacy profil ezt célzottan RSA-kulcsként kezeli: az RS256 aláírás, issuer, audience és token-élettartam ellenőrzése megmarad. A normál profil továbbra is elutasítja. Az új regressziós teszttel együtt 202/202 teszt sikeres.

## Betöltési teljesítmény részellenőrzése (2026-09-26)

- A Form List API szerveroldalon lapoz, oszloponként szűr és rendez. A kliens induláskor alapból 50 `InvoiceSummary` sort kér; lapváltáskor csak a következő oldalt tölti. A lapok között kijelölt exportverziók megmaradnak. A Responsible szűrő teljes választéka csak a szűrő tényleges megnyitásakor töltődik be, így a régi teljes-scope működés megmarad anélkül, hogy az indulást lassítaná.
- A Rule Editor `Base Invoice Header` mezője legfeljebb 30 név/sorszám találatot kér le, ezért a szerkesztő nem materializálja a teljes számlaállományt. A törzsadat lookupok hívásonként legfeljebb 30 rekordot kérnek és 200 ms-os késleltetéssel elnyomják a köztes billentyűleütések lekéréseit. A szabályhoz tartozó job-nevek közül csak a ténylegesen hivatkozott kódok töltődnek.
- A számlaeditor session-, lookup- és részletlekérése párhuzamosan indul. Nincs új adatbázisobjektum, migráció vagy adatváltozás.
- Automatizált bizonyíték: szerveroldali lapozás/rendezés/szűrés és a master-data limit külön regressziós teszttel; teljes eredmény **205/205 sikeres**, Release build **0 hiba, 0 figyelmeztetés**.
- Engedélyezett dev2 read-only mérés 67 211 összes és 65 667 aktív számla mellett: első, 50 soros lista **578 ms**; `HOLD` sablonnévre 30/1 858 találat **238 ms**; 30-as job lookup **18 ms**. A mérőparancs: `tools/Use-Dev2.ps1 -Mode Performance`; kapcsolatot csak a DPAPI fájlból nyit, titkot nem ír ki.
- Ez célzott lekérdezési bizonyíték, nem teljes BR-13 terhelésteszt. A többfelhasználós terhelés, export/csatolmány memória, hostolás, mentés-visszaállítás és elfogadott válaszidőcél továbbra is nyitott.

## Rule List örökölt sablonhiba (2026-09-26)

- Dev2 read-only vizsgálat 10 aktív szabályt talált, amelynek sablonszámlája archivált. A rekordok és számlarészletek megvannak; a normál számlaútvonal az archivált számlát továbbra is 404-gyel rejti el.
- A szabályfolyamat külön jogosultságvédett sablonfeloldást használ. Így a történeti szabály listázható, megnyitható, változatlan sablonnal menthető és generálható, miközben az archivált számla nem kerül vissza a Form Listbe.
- A Rule List korábbi szabályonkénti státusz-, generálás-, sablon- és joblekérései kötegelt lekérdezésekre változtak. Dev2-n **1 860** nem archivált szabály teljes leképezése **4 072 ms**, kivétel nélkül.
- Új regresszió archivált sablonnal igazolja a lista, a védett sablonvégpont, a normál 404 és a generálás viselkedését. Teljes eredmény: **206/206 teszt sikeres**. Adatbázis-írás és sémaváltozás nem történt.

## Not invoiced állapotváltás történeti számlán (2026-09-26)

- A Not invoiced kapcsoló kizárólag státuszt vált; nem ment szerkesztett számlaadatot, nem futtat pénzügyi újraszámítást, és megőrzi a korábban tárolt due/performance dátumot, nettó, admin, áfa, bruttó és tételeredményeket.
- Ezért a régi, `PeriodicSettlement=true`, de hiányzó szolgáltatási időszakú számlák is átválthatók. A verzió-, szerepkör- és job-hozzáférés ellenőrzése változatlanul kötelező.
- Kompatibilitásként a szerver elfogadja, ha egy korábbi kliens a mentett adatokkal teljesen azonos payloadot küld. Ha bármely mező eltér, 409 választ ad, és mentést vagy újratöltést kér; módosított adatot nem veszít el csendben.
- Regressziós próba hiányos `PeriodStart` értékkel igazolja a Not invoiced be- és kikapcsolást, a pénzügyi pillanatkép változatlanságát és a módosított payload elutasítását. Teljes eredmény: **207/207 sikeres**.

## Responsible szűrő szerveroldali javítása (2026-09-27)

- A Form List korábban a szűrő első megnyitásakor 5 000-es párhuzamos lapokban letöltötte mind a 65 667 aktív számla összefoglalóját, majd a böngészőben szűrt. Ez okozta a nem reagáló `Filter responsibles` mezőt.
- Az új `/api/invoice-responsibles` végpont kizárólag az aktuális oszlopszűréshez tartozó egyedi cég/munkaszám párokat és az ezekből számolt felelősöket adja vissza. A felelős kiválasztása után a találatszám, rendezés és lapozás az adatbázisban történik; az `Other` ág ugyanazt a `ResponsibilityPolicy` szabályt használja.
- Regressziós teszt igazolja a felelősopciókat, az egyetlen felelősre szűrt teljes találatszámot, az első lapot és az üres aktív kijelölést. Teljes eredmény: **209/209 sikeres**; Release build: **0 hiba, 0 figyelmeztetés**.
- Engedélyezett dev2 read-only mérés 67 211 összes és 65 667 aktív számlán: **24 felelős + Other 218 ms**, egy 26 783 találatos felelős első 50 sora **3 498 ms**. A mérés sem adatot, sem sémát nem módosított.

## Form List Doc. No PDF-letöltés (2026-09-30)

- A nem üres `Doc. No` érték ismét hivatkozás. A kliens `target="_blank"` attribútummal új ablakot nyit, és a szerveroldali hitelesített letöltési proxyn keresztül PDF-letöltést indít.
- A dokumentumvégpont ugyanazzal a számlajogosultsággal védett, mint a Form List. Elsőként az új adatbázisban tárolt PDF-et használja; ennek hiányában a régi működés szerinti, fix tárhelyfiókra/fájlrendszerre/céglistára korlátozott Business Central Data Lake útvonalról olvas. A Data Lake előtti dokumentumokhoz a cégenként és biztonságos fájlnévre korlátozott régi read-only fájlmegosztás a végső tartalék. A külön tárhely-hitelesítés DPAPI-védett, gitből kizárt fájlban van.
- Automatizált regresszió igazolja a dokumentumszám listázását, a jogosultságvédett PDF-választ és a fájlnevet. Release build: **0 hiba, 0 figyelmeztetés**; teljes teszt: **210/210 sikeres**.
- Engedélyezett dev2 read-only próba valódi migrált HU_PS bizonylattal sikeres: **232 597 bájt**, érvényes `%PDF-` fejléc és SHA-256 ellenőrzés. A régi fájlmegosztás tartalékágának élő próbáját a már rögzített fájltári olvasási jogosultsághiány akadályozza. A dev2 adatbázisban adat- vagy sémamódosítás nem történt. A friss Form List böngészős és üzleti elfogadása nyitott.

## Invoice body, Total és Senior Planning korrekció (2026-09-30)

- Az eredeti `billing-form.component.html/.ts` alapján a tételsorban ismét külön, readonly `Net Amount`, `Conv. Net` és `Gross Amo.` érték látszik. A `Measure` és `VAT Code` csak törzsadat-lookupból választható. A `Budget Code` kizárólag akkor jelenik meg, ha legalább egy kiválasztott job `Non Chargeable`; chargeable soron tiltott és `CL10101` alapértéket kap.
- A jobforrás `JobCategory` mezője bekerült a szerződésbe és mindkét provider migrációjába. A dev2 referenciafrissítés `Succeeded`, 0 hibával; ellenőrzött eredmény: **759 NCH**, **3 006 chargeable** job. A történeti számlatételekből idempotensen felépített VAT-lookup **12** cég/kód sort adott; második futás 0 új rekordot írt.
- A Total áfakód és áfaszázalék szerinti base/VAT/gross részletezést, majd Total Net/Total VAT/Total Gross sort mutat. A százalékos és fix admin díjak ugyanabba a teljes pénzügyi összegbe kerülnek, mint a szerveroldali `InvoicePolicy` számításban.
- A Form editor visszakapta a Senior Planning blokkot, a régi kötelezőmező-súgót, job/resource összevetést, frissítést és az `I agree with the Senior Planning forecast` perzisztált kapcsolót. A dev2 `Forecasts` tábla jelenleg **0** külső sort tartalmaz; ezért a felület üres/nulla adat helyett egyértelműen jelzi, hogy nincs szinkronizált adat. A tényleges Senior Planning forráskapcsolat és üzleti értékegyezés külső bizonyítékra vár.
- Az `InvoiceBodyForecastParity` SQLite és SQL Server migráció elkészült és dev2-re alkalmazva. Offline DDL és idempotens SQL Server migrációs script frissült; mindkét provider 0 függő modellváltozást jelez. Dev2 rollback smoke sikeres, e-mail nem ment ki. Teljes eredmény: **211/211 teszt**, Release build **0 hiba/0 figyelmeztetés**. Friss böngészős és üzleti elfogadás nyitott.

## Senior Planning élő forecast (2026-09-30)

- A régi `SeniorPlanningConnection` alapján implementált szerveroldali összehasonlítás három actual időszakot, a számla nettó összegét, a szolgáltatási időszak tervét és három forecast időszakot ad vissza. Az időszakhossz, a hónaphatárok, a 17-es admin resource és a havi árfolyamkezelés a régi algoritmust követi.
- A nyers terv/tény adat PSDEV1-ről `ApplicationIntent=ReadOnly` kapcsolattal érkezik. A kapcsolat szerver- és adatbáziscélja kódban korlátozott, hitelesítése DPAPI-védett; titok nem került konfigurációba vagy kimenetbe. A lekérdezés élő próbája sikeres volt.
- A számítás, csoportosítás és pénznemváltás C#-ban történik. Az új adatbázis sémája nem változott, és a forrásba írás nem történt.
- Ellenőrzés: a nyolcoszlopos időszak- és összegregresszió, valamint a forecast-elfogadást szerveroldalon megkövetelő workflow-teszt sikeres; teljes teszt **213/213**, Release build **0 hiba/0 figyelmeztetés**. A futó Visual Studio-példányt nem állítottuk le, ezért az új felület friss böngészős összevetése és üzleti mintaegyezése nyitott.

## Form List Period korrekció (2026-09-30)

- A lista korábban tévesen a `ServiceDescription` szabad szöveget adta vissza Periodként, és ezen szűrt/rendezett. A kijelzés most a régi SQL `Service_Period` CASE-logikáját követi: azonos kezdő/záró hónap `yyyy-MM`, eltérő hónapok `yyyy-MM - yyyy-MM`, ad-hoc vagy hiányos történeti periodikus dátumok esetén a performance dátum `yyyy-MM-dd`.
- A szerveroldali Period szűrés és rendezés ugyanarra a dátumlogikára került. Regresszió ellenőrzi mindhárom kijelzési alakot, a pontos tartományszűrést és az időrendi rendezést.
- Dev2 kizárólagos olvasási kontroll: 67 211 rekord, a javított szabály szerint 0 üres Period; 49 961 egyhónapos, 6 392 többhónapos és 10 858 performance-fallback sor. Adat- és sémamódosítás nem történt.
- Teljes ellenőrzés: **215/215 teszt**, Release build **0 hiba/0 figyelmeztetés**. A futó Visual Studio-példányt nem állítottuk le; friss böngészős ellenőrzéshez újraindítás szükséges.

## Senior Planning éles/lokális nézetegyezés (2026-09-30)

- A lokális tényértékeket az Intranet sales category kapcsolat megsokszorozta, mert egy NAV resource kódhoz több kategóriasor tartozhat. A lekérdezés most resource kódonként egy leírást választ, a pénzügyi értéket nem duplikálja.
- A sorhalmaz a régi működés szerint a job összes Senior Planning terv-erőforrásának és a számlán kért job/resource pároknak az uniója. Emiatt a számlán nem szereplő, de a tervben létező nulla vagy tervezett sorok is láthatók.
- A nem HUF értékekhez a Senior Planning havi `tbl_splCurrencyHistory` történetének az adott hónapban legutolsó érvényes árfolyama használatos. Business Central árfolyam csak hiányzó Senior Planning történet esetén tartalék.
- PSDEV1 read-only kontroll, `VEO00102`, 2026.06–2026.12: 68 nyers havi sor, 12 actual, 56 plan; erőforrások `1,4,7,8,17,31,32,53`; EUR havi történet 2026.05-től 360 HUF/EUR. A forrásba és a dev2 adatbázisba nem történt írás.
- A regresszió külön ellenőrzi a forrásból érkező, számlán nem szereplő resource sort és a Senior Planning havi árfolyam elsőbbségét. Teljes eredmény: **216/216 teszt sikeres**; Release build: **0 hiba, 0 figyelmeztetés**. A futó Visual Studio-példány újraindítása utáni böngészős képpár és üzleti elfogadás nyitott.
- A második képpár alapján a megmaradt vizuális eltérésekhez az eredeti Angular `_components.scss`, `_layout.scss` és markup szolgált közvetlen referenciaként. A Blazor táblában `colgroup` rögzíti az eredeti `1% + 5% + 5% + 8 × 11,125%` kiosztást, így a színes jobsáv már nem foglal teljes adatoszlopot. A sorok paddingje, betűmérete, fejléc-csoportszínei és a forecast műveletsor az eredeti értékeket használják. A forecast megjelenítése a régi klienshez hasonlóan ezres tagolású, tizedesjegy nélküli; a számítási érték változatlan. Az eredeti `refresh_SpData.png` másolata a refaktorált kliens saját assetje. A módosítás utáni teljes Release build hibamentes.

## Form Editor hiány- és validációaudit (2026-10-03)

- Statikusan összevetve: régi `billing-form.component.html/.ts`, közös Angular validátorok és print dialog; új `InvoiceEditor.razor`, szerződések, `InvoicePolicy`, `WorkflowPolicy`, `BillingService`, store és BR-11 regressziók.
- Igazoltan meglévő blokkok: customer/billing details, body, admin és fix admin díj, Senior Planning, Total, audit, Save As, draft attachment, mentetlen állapot figyelmeztetés és a történeti összeget megőrző `Not invoiced` státuszváltás.
- Igazolt hiány: 7 P0 adat/workflow-rés, 13 P1 működési vagy UI-paritási eltérés és 7 üzleti döntést igénylő régi–új szabálykülönbség. Részletes bizonyíték és elfogadási sorrend: [FORM-EDITOR-GAP-AUDIT](FORM-EDITOR-GAP-AUDIT.md).
- A változatlan baseline ellenőrzése: `dotnet test BillingRequest.sln -c Release --no-restore` — **216/216 sikeres**, 0 sikertelen, 0 kihagyott.
- Ebben a lépésben forráskód, séma és adat nem változott; külső rendszerhez és adatbázishoz nem történt kapcsolódás. Az audit még nem jelent megvalósítást vagy üzleti elfogadást.

## BR-11-FORM-01 — állapot- és validációs kapu (2026-10-03)

- A `Save`, `Approve` és `Submit` ugyanazt az `EditContext`-validációt és szerveroldali `invoices/preview` kaput használja. Hibánál a mezőszintű üzenetek és az összesítés látszik, a kliens az első hibás mezőre fókuszál.
- A kliens a fejléc, tételsor és fix admin mezők aktuális domainkorlátaihoz tartozó hibákat helyben jelzi. A szerveres domain policy maradt a végső adat-integritási kapu.
- Generált `NotInvoiced` számlán a számlaadatok readonly állapotban maradnak; csak a `Not invoiced` kapcsoló aktív. A történeti pénzügyi pillanatkép megőrző státuszút nem változott.
- Approve/Submit előtt megerősítő dialógus jelenik meg. A felelősségi figyelmeztetés a legacy manager, regional manager, senior és invoice responsible azonosítókat vizsgálja, kis- és nagybetűtől függetlenül. Hiányzó job szám esetén a művelet nem folytatható; a meglévő szerveroldali hard access szabály nem gyengült.
- Az automatikus kalkuláció hibája látható. A legutóbbi sikeres totals érték megmarad, ezért átmeneti vagy mezőhiba nem tünteti el csendben a pénzügyi eredményt.
- Új regressziók: a négy felelősi szerep, a hiányzó job visszajelzés, valamint a Created/NotInvoiced/Approved és jogosultságfüggő mező-/kapcsolóállapot.
- `dotnet build BillingRequest.sln -c Release --no-restore` — **sikeres**, 0 warning, 0 error.
- `dotnet test BillingRequest.sln -c Release --no-build` — **224/224 sikeres**, 0 sikertelen, 0 kihagyott.
- Adatbázis-, séma- és külső rendszerhívás nem történt. A 1920×1080 böngészős képi és folyamat-elfogadás még nyitott, ezért a csomag nincs üzletileg elfogadottnak jelölve.

## Rule Editor hiány- és validációaudit (2026-10-04)

- Az új Rule Editor, API/application/domain réteg és offline importer statikusan összevetésre került a régi Angular Rule Editorral, WCF műveletekkel, `tbl_RuleHeader`/`tbl_RuleBody`/history modellel és a generálási folyamattal.
- Hét P0, tizenhárom P1 és hét üzleti/architekturális döntés maradt. A részletes bizonyíték és a hat javítási csomag: [RULE-EDITOR-GAP-AUDIT.md](RULE-EDITOR-GAP-AUDIT.md).
- A fő adatkockázat igazolt forráskódból: a `LegacySourceExporter.ExportRules` nem exportálja a `tbl_RuleBody` és `tbl_RuleBodyHistory` tartalmát, az új domain pedig a szabály job-tagságát az `Invoice.Lines` számlatételeivel azonosítja. Emiatt a korábbi 2 035 szabályos fejlécimport nem bizonyít teljes job- és generálási paritást.
- További kiemelt hiány a közvetlen Save validációmegkerülése, a CH/NCH típus szerveroldali újraszámításának hiánya, a részleges standalone blueprint, a hiányos master-data integritás és az, hogy Save As esetén a képernyő nem mentett változásai elvesznek.
- Változatlan automatizált baseline: **224/224 teszt sikeres**, Release build **0 hiba, 0 figyelmeztetés**. Az audit nem kapcsolódott éles vagy dev2 adatbázishoz, nem hívott külső rendszert és nem módosított alkalmazáskódot vagy adatot.

## BR-11-RULE-01 — külön Rule Job életciklus (2026-10-04)

- A `RuleJobs` és `RuleJobHistory` külön tárolja a szabály job-tagságát, érvényességét és obsolete állapotát; a számla-blueprint tételei ettől függetlenek maradnak.
- A generálás aktív jobra szűr, megtartja az adott job összes számlatételét, a legutóbbi generált számlából örököl, újonnan aktivált jobnál pedig a blueprintre esik vissza. A generált név ismét `Rule_Frequency_Deadline_yyyy-MM-dd`.
- A szabály mentése minden aktív jobra jogosultságot ellenőriz, és a job master data alapján szerveroldalon számolja a CH/NCH típust.
- Az offline legacy export/import szerződés kezeli a `tbl_RuleBody` és `tbl_RuleBodyHistory` rekordokat, stabil mappinggel és orphan-validációval. A régi adatbázist ebben a futásban nem nyitottuk meg.
- Migrációk: `RuleJobLifecycleParity` és `RuleJobTemplateBackfill`, SQLite és SQL Server providerhez. A SQLite upgrade-regresszió igazolja a template-alapú job és history visszatöltését.
- Dev2 `BillingRequest_Refactoring`: **2 284 Rule Job**, **2 284 history**, **272 job nélküli szabály**, 0 függő migráció. Ez kompatibilitási visszatöltés a már migrált template-adatokból; a 272 szabály és a pontos régi history forráshű lezárásához új, engedélyezett offline export kell.
- `dotnet test BillingRequest.sln --no-restore` — **226/226 sikeres**. `dotnet build BillingRequest.sln -c Release --no-restore` — **0 warning, 0 error**. Mindkét provider `has-pending-model-changes` — nincs eltérés.
- A teljes dev2 SQL Server smoke **15,2 s alatt sikeres**, a tranzakció visszagörgetve, e-mail nem ment ki. A riportlekérdezés az időszakot már SQL-ben szűri, így nem tölti memóriába mind a 67 211 számlát.

### Rule Editor képpáros CSS-korrekció

- A régi Angular markup közvetlen osztályreferenciái kerültek vissza: Vendor `seventh`, Rule Name `quarter`, státusz előtti `twelfth` spacer, From `tenth`; a Data blokk `fifth/fifth/(quarter)/fifth`; a Rule Body `third + 4 × eighth`.
- A képernyő nem mutatja a régi UI-ban nem szereplő `Payment Term`, `Create Days Before` és `Valid Until` mezőket. Az értékek szerződés- és migrációkompatibilitás miatt a modellben megmaradtak.
- A származtatott customer-, job- és következő dátum mezők disabled, szürke és border nélküli megjelenítést kapnak. A Fixed Invoice legacy toggle, az Add Job művelet ismét kék ikon/szöveg háttér nélkül.
- `dotnet build BillingRequest.sln -c Release --no-restore`: **0 warning, 0 error**. `dotnet test BillingRequest.sln -c Release --no-build --no-restore`: **226/226 sikeres**.
- Friss böngészős képi ellenőrzés nyitott: a Codex computer-use felületén nem volt elérhető a felhasználó megnyitott Chrome-lapja. A futó Visual Studio Client újraindítása szükséges az új CSS/Blazor assembly betöltéséhez.

## Dev2 identity-reset és régi numerikus ID-k (2026-10-05)

- Kizárólag az engedélyezett `BillingRequest_Refactoring` célon történt írás. A reset segéd először `DB_NAME()` alapján fail-closed módon ellenőrzi a célt; éles vagy régi adatbázishoz nem kapcsolódott.
- A teljes alkalmazásséma újraépítése után az `Invoices.Id` és `Rules.Id` közvetlen elsődleges kulcsa SQL Server `int IDENTITY(1,1)`. A korábbi GUID főkulcsok és a külön `InvoiceIdentity`/`RuleIdentity` táblák megszűntek. Az importer a régi ID-t csak ellenőrzött 1..`int.MaxValue` tartományban fogadja el.
- A 383 MB-os offline csomag visszatöltése és forrás–cél egyeztetése sikeres: 67 211 invoice, 2 035 rule, 13 616 történeti dispatch, 490 074 mapping; a forrás- és céloldali pénzügyi bontás egyezett.
- SQL kontroll: `Invoices.Id:int:identity`, `Rules.Id:int:identity`; legacy-ID eltérés invoice/rule `0|0`; maximum és aktuális identity érték invoice `157147|157147`, rule `29987|29987`. A következő új rekord ezért automatikusan a következő szabad értékről indul.
- A reset után helyreállt 3 259 user profile, 10 168 referenciarekord, 12 történeti VAT-kód és 2 284 template-alapú RuleJob + history. A 272 job nélküli szabály korábbi, dokumentált külső adatbizonyíték-hiánya változatlan.
- A Blazor útvonalak a listákból `/formeditor/form/{régi ID}` és `/ruleeditor/rule/{régi ID}` alakúak. A szerver és az adatbázis közvetlenül ezt a numerikus főkulcsot használja; új API-regresszió invoice, rule és rule-template esetet is ellenőriz.
- `dotnet test BillingRequest.sln -c Release --no-restore`: **227/227 sikeres**. Release build: **0 warning, 0 error**. SQL Server és SQLite `has-pending-model-changes`: nincs eltérés. Dev2 függő migráció: nincs.
- Friss böngészős ellenőrzés és üzleti elfogadás még nyitott; a futó Visual Studio példányt újra kell indítani az új route-ok betöltéséhez.

## Blazor circuit hibakezelés (2026-10-06)

- Élő ellenőrzéskor a Client a 4200-as, az API az 5180-as porton figyelt; az API `/health` 200 választ adott `Bearer` és `Dev2` állapottal. A korábbi sárga sáv ezért nem folyamatleállást, hanem nem kezelt komponenskivétel miatt lezárt Blazor circuitet jelzett.
- A teljes route-fa `AppErrorBoundary` védelmet kapott. A kivétel szerveroldali naplóba kerül, az oldal kezelhető hibaállapotot mutat, navigációkor a boundary helyreáll.
- A `BillingApi` a timeoutot, hibás vagy üres JSON-t és nem támogatott választ `HttpRequestException` formában továbbítja az oldalak meglévő hibakezelésének. Development módban részletes circuit-diagnosztika aktív.
- `dotnet build BillingRequest.sln -c Release --no-restore`: 0 hiba, 0 figyelmeztetés. `dotnet test BillingRequest.sln -c Release --no-build --no-restore`: 227/227 sikeres.
- A Visual Studio debug újraindításakor az API a Dev2 SQL kapcsolat timeoutja miatt leállt. `Test-NetConnection 10.0.1.17 -Port 15001`: sikertelen; az aktív útvonal WiFi (`192.168.100.48`), nem VPN. Ez környezeti blokkoló, ezért az új klienshibakezelés böngészős végellenőrzése VPN-helyreállításra vár.

### Kétértelmű kliensroute gyökérok és javítás

- A VPN helyreállása után a Dev2 API `/health` 200/`healthy`/`Dev2`, a kliens HTTP 200 választ adott. Az oldal mégis az alkalmazásszintű hibát mutatta, ezért ez már nem hálózati vagy SQL-kapcsolati hiba volt.
- A szerveroldali kivétel: `InvalidOperationException: The following routes are ambiguous` az `InvoiceEditor` két azonos alakú `/formeditor/form/{...:int}` deklarációjára. Ugyanez a hiba a Rule Editornál is jelen volt két `/ruleeditor/rule/{...:int}` és két `/ruleeditor/form/{...:int}` deklarációval.
- A legacy, felhasználói URL-ek számalapúak maradtak: `/formeditor/form/{Number:int}`, `/ruleeditor/rule/{Number:int}`, `/ruleeditor/form/{TemplateNumber:int}`. A közvetlen főkulcsos belső utak külön prefixet kaptak: `/invoices/{Id:int}`, `/rules/{Id:int}`, `/rules/from-invoice/{TemplateId:int}`. A Dispatch lista az ID-alapú belső útvonalat használja.
- Élő böngészős Dev2 ellenőrzés: Form List 65 667 aktív rekorddal betöltött; `/formeditor/form/157147` megnyitotta a HOLD formot; `/ruleeditor/rule/28935` megnyitotta a parent rule-t és a generált számlák listáját. Egyik oldalon sem jelent meg a globális hibaállapot.
- A `ClientRouteTests.RoutableComponentsDoNotDeclareAmbiguousTemplates` minden routolható Blazor komponenst reflektál, a paraméterneveket normalizálja, és meghiúsul azonos szerkezetű route esetén.
- `dotnet build BillingRequest.sln -c Release --no-restore`: **0 warning, 0 error**. `dotnet test BillingRequest.sln -c Release --no-build --no-restore`: **228/228 sikeres**.

## Developer adminisztráció és audit (2026-10-07)

- Új `Developer` szerepkör került az `Administrator` fölé. A közös szerepkör-policy alapján minden korábbi adminműveletet elér, a három új adminisztrációs funkciót viszont kizárólag Developer használhatja. Az API minden végpontja külön is ellenőrzi ezt, ezért a menü elrejtése nem az egyetlen védelem.
- A Felhasználók jogosultsága oldal felhasználót vesz fel, nevet és szerepkört módosít, valamint felhasználót töröl. Saját profil törlése és az utolsó Developer eltávolítása tiltott. A kézzel beállított szerepkört a későbbi Intranet-profil szinkron nem írja felül és a kézzel kezelt felhasználót nem törli.
- A Rule generálások oldal a kézi és ütemezett futások kezdési/befejezési idejét, kezdeményezőjét, állapotát, generált számlaszámát és hibaüzenetét mutatja. A futásnapló sikeres, hibás és kihagyott lease-esetet is tárol.
- Az Audit log minden hitelesített `/api` kérés után külön adatbázis-scope-ban rögzíti a felhasználót, műveletet, célt, HTTP-eredményt és időtartamot. A form- és rule-megnyitás, létrehozás, módosítás, lista-, felhasználó-, generálási és adminnapló-művelet beszédes eseménynévvel jelenik meg. Az audit a bevezetés utáni eseményekre vonatkozik; történeti böngészési esemény nem rekonstruálható.
- Migrációk: `20261007071406_DeveloperAdministration` (SQL Server) és `20261007071415_DeveloperAdministration` (SQLite). Mindkét provider `has-pending-model-changes` ellenőrzése szerint a modell migrációazonos.
- Dev2 célkorlátozott alkalmazás: kizárólag `BillingRequest_Refactoring`; a migráció után **32** alkalmazástábla és **0 függő migráció**. A 3278-as Havasi Richárd profil Developer rangra került (`Role=7`, kézi felülírás). A tévesen megjelölt 847-es `_PS Budapest Office Hungary` technikai profil visszaállt eredeti Admin és automatikusan szinkronizált állapotára (`Role=0`, kézi felülírás kikapcsolva). A fő adatok változatlanok: **67 211 invoice**, **2 035 rule**, **490 074 legacy mapping**; a legacy ID-eltérés invoice/rule oldalon **0/0**.
- A dev2 `UserProfiles` 3 259 sora teljes HR-címtár névfeloldáshoz és örökölt szerepkörhöz; ebből **34** a régi BillingRequest explicit szerepkör-bejegyzése, és **1** kézzel kezelt profil van. A jogosultsági oldal csak az explicit vagy kézzel kezelt rekordokat adja vissza. Felvételkor egy már létező címtárprofilra kerül kézi felülírás; törléskor a profil és a névfeloldás megmarad, a külön jogosultság megszűnik és visszaáll az örökölt PMSA szerepkör.
- `dotnet build BillingRequest.sln -c Release --no-restore`: **0 warning, 0 error**. `dotnet test BillingRequest.sln -c Release --no-restore`: **234/234 sikeres**, 0 sikertelen, 0 kihagyott.
- Automatizált regresszió igazolja, hogy Admin nem használhatja a Developer végpontokat; Developer felhasználót hozhat létre, szerkeszthet és törölhet, közben megtartja az adminjogokat; a teljes HR-címtár nem jelenik meg jogosultságként; meglévő HR-profil felvétele és a felülírás törlése megőrzi az alap-profilt; továbbá a kézi szabálygenerálás és a form megnyitása bekerül a megfelelő naplóba. A három oldal böngészős képi és üzleti elfogadása még nyitott.

## Automatikus rule-generálás élő dev2 futása (2026-10-07)

- A `Generation:Enabled` alapértéke true. A worker API-induláskor azonnal, majd 15 percenként fut `Europe/Budapest` üzleti dátummal. A lease egy óráig kizárja a párhuzamos példányt; befejezéskor felszabadul.
- A generálás csak a kilencnapos catch-up és a szabály `CreateDaysBefore` előretekintési ablakában esedékes szabályokat dolgozza fel. A státuszok, job-törzs és árfolyamok batch/cache betöltést kaptak; ezzel megszűnt a 2 035 szabályos N+1 lekérdezés és a 13 perces SQL timeout.
- Egy hibás szabály nem szakítja meg a teljes futást. A futás `CompletedWithErrors` állapotot, generált darabszámot, teljes hibaszámot és legfeljebb 2 000 karakteres részletet rögzít. A Developer Rule generálások oldalon ez azonnal látható.
- A régi importált számlák eltérő import-`GenerationKey` értéket és eltérő legacy nevet használhatnak. Az idempotencia ezért az új kulcs mellett a **rule ID + tényleges számladátum** párt is ellenőrzi; az azonos cég+ügyfél+legacy generált név további kompatibilitási tartalék. Az ismétlés nem jelzi hibának és nem hoz létre duplikátumot.
- A 8247-es szabály célzott kontrollja igazolta a hibát és a javítást: a 2026-09-30-i tervezett generálás a kilencnapos catch-up miatt 2026-10-07-én még vizsgálandó, de a hozzá tartozó 155560-es, 2026-10-10-i számla már létezik. A javítás utáni dev2 futás nem generált új rekordot, a futásnapló nem tartalmazta a 8247-es szabályt, és továbbra is pontosan egy ilyen rule+dátum számla maradt.
- Első sikeres élő dev2 kör: **559 form létrehozva**, a worker által létrehozott összes rekord száma 559. Azonnali ismétlés: **0 új form**. A kompatibilitási névellenőrzés után a részhibák 162-ről 111-re, a rule+dátum védelem után **50** valódi hibás/hiányos rule-ra csökkentek; jellemző ok az aktív jobhoz hiányzó generálható számlatétel. Ezek adatjavításra várnak, de az érvényes szabályokat nem blokkolják.
- Célkorlátozott kézi próba: `tools/Use-Dev2.ps1 -Mode Generation`. Csak a dev2 `BillingRequest_Refactoring` célon fut, függő migráció esetén leáll. Éles vagy régi adatbázishoz nem kapcsolódott.

## Storno branch-paritás (2026-10-07)

- A read-only `BillingRequestFormClient` `storno-form` ága és a régi service storno-commitjai tételesen össze lettek vetve az új kóddal. Az új projektben korábban nem volt storno adatmodell vagy munkafolyamat.
- Az ág két későbbi hibajavítása is lefedett: a fix admin díj negatív tartománya engedélyezett és a Senior Planning bemenetek üres listával is biztonságosak. A régi service aktuális, még commitolatlan riportjavítása (URL-dekódolt felhasználónév és Admin teljes riport-hozzáférés) az új architektúrában már eleve teljesül: a dekódolást az ASP.NET kérésfeldolgozó végzi, az Administrator/Developer riportlekérdezése pedig a közös `Visible()` policy alapján globális.
- Implementált működés: Completed normál formból Storno vagy Storno + New; negatív tétel- és fix admin összegek a Stornón, pozitív másolat a New formon; eredeti bizonylatszám és vevői átvétel/módosítás oka; Original/Storno/New navigáció; New Submit együtt továbbítja a kapcsolt Stornót; Created kapcsolt Storno/New pár együtt archiválódik. Már nem Created kapcsolt form korrekciós adata nem íródik felül.
- Az export cég és formtípus szerint külön csomagot képez. A fájlnevek `BR_NORMAL`, `BR_STORNO`, illetve `BR_NEW` jelölést kapnak; Storno `Document_Type=3`, New `Document_Type=2`, és a régi ág szabálya szerint kerül át az eredeti dokumentumszám.
- Migrációk: `20261007111633_StornoForms` (SQL Server), `20261007111639_StornoForms` (SQLite). Mindkét provider `has-pending-model-changes` eredménye tiszta. `tools/Use-Dev2.ps1 -Mode Inspect`: 33 tábla, 0 függő migráció.
- A célzott `tools/Invoke-LegacyImport.ps1 -Mode SyncStorno` kizárólag a read-only régi `BillingRequest` forrást és az engedélyezett `BillingRequest_Refactoring` célt használta. Első futás: 2 korrekció, 3 hiányzó form beszúrva; második futás: 0 beszúrás, 0 módosítás, 2 változatlan kapcsolat. Célkontroll: Normal 67 770, Storno 2, New 1; kapcsolatok: `135471→157757`, illetve `150613→157717/157718`.
- `dotnet build BillingRequest.sln -c Release --no-restore`: 0 hiba, 0 figyelmeztetés. `dotnet test tests/BillingRequest.Tests/BillingRequest.Tests.csproj -c Release --no-build`: **237/237 sikeres**. A tesztek lefedik a létrehozást, összegelőjelet, kapcsolatokat, adatfrissítést, együtt beküldést, együtt törlést és Navision storno exportot.
- Külső Navision tesztimport és friss böngészős felhasználói elfogadás még nem történt, ezért ez a rész nincs üzletileg elfogadottnak jelölve.

