# Statikus WebAssembly kliens – BR-WASM-02

## inside2 / BillingRequestTest (2026-10-30)

**A Visual Studio `FolderProfile` közvetlen célja most a hálózati publikálási mappa:** `\\10.0.0.12\data\PS\PSadmin\_Operation\DEVS\Publish\inside2\Default Web Site\BillingRequestTest`. A célhelyet a Visual Studio Settings képernyőjén ne állítsd át; a profil már tartalmazza. A bevált parancs ugyanazt a profilt használja:

```powershell
dotnet publish src/BillingRequest.Client.WebAssembly/BillingRequest.Client.WebAssembly.csproj -c Release -p:PublishProfile=FolderProfile
```

A profil először helyben, a .NET WebAssembly SDK-val publikál, majd a **teljes SDK-kimenetet** másolja a hálózati mappába, ugyanazzal az ötelemes gyökérszerkezettel, mint a működő PS APPS projekt: `wwwroot/`, `dotnet.js`, `BillingRequest.Client.WebAssembly.runtimeconfig.json`, `BillingRequest.Client.WebAssembly.staticwebassets.endpoints.json`, `web.config`. Az `index.html`, `_framework` és a CSS/JS fájlok a `wwwroot` alatt vannak. A gyökér `web.config` a PS APPS-hoz hasonlóan oda irányítja a statikus kéréseket; ezen felül az API és hitelesítési útvonalakat az API-alkalmazáshoz továbbítja. A `wwwroot/index.html` alapútvonala `/BillingRequestTest/`. A korábbi hálózati tartalmat a repo `tmp/inside2-publish-backup-<időpont>` mappájába menti. A `browser-wasm` a böngészőben futó .NET célplatformja; a frontend szerveren továbbra sincs .NET runtime-függőség. A Visual Studio Publish gomb viselkedése külön ellenőrzendő.

A tesztwebhely a `/BillingRequestTest/` virtuális könyvtárban fut. Ehhez az `Inside2Test` profil kell:

```powershell
.\tools\Publish-Release.ps1 -Profile Inside2Test
```

A külön `.\tools\Publish-Release.ps1 -Profile Inside2Test` parancs új `artifacts/release-<időpont>/client` és `api` mappát készít, hálózati másolás nélkül. A `client` tartalma a statikus webgyökérbe, az `api` tartalma a külön BillingRequestServiceTest IIS alkalmazásba való. Ezt a kézi, kétkomponensű kiadáshoz használd; a fenti `FolderProfile` kizárólag a statikus klienst teszi a megadott hálózati mappába.

A hálózati Inside2Test csomag `wwwroot/index.html` fájljában `<base href="/BillingRequestTest/" />` van. A **gyökér** `web.config` és a `wwwroot/web.config` egyaránt az `/BillingRequestTest/bff/*`, `/downloads/*`, `/login`, `/logout` és OIDC callback kéréseket a tényleges API-végpontra, `https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/` alá továbbítja. A gyökér konfiguráció akkor kell, ha az IIS a PSApps-szerű burkot kapja; a `wwwroot/web.config` akkor, ha az üzemeltetés csak a `wwwroot` tartalmát másolja a tényleges webgyökérbe. A két helyen azonos nevű rewrite-szabályok öröklését a belső `<clear />` kezeli. Az IIS URL Rewrite és az ARR proxy engedélyezése szükséges. A `BillingRequestTest` IIS alkalmazáskészlete **No Managed Code**, az API alkalmazásé is **No Managed Code**, utóbbi gépen a .NET 10 Hosting Bundle szükséges.

A PSApps BlazorUI nem használ `/bff/bootstrap` végpontot: böngészős OIDC-t konfigurál és tokennel hívja közvetlenül a saját API-ját. A BillingRequest BFF-je az OIDC tokent az API-n tartja, ezért az IIS proxyútvonal a kliens indulásának része. A két alkalmazás statikus publikálási szerkezete követhető együtt, a hitelesítési folyamata különböző.

Az API tesztkörnyezeti címei és nem titkos hitelesítési adatai az `src/BillingRequest.Api/appsettings.Production.json` fájlban vannak. A SQL-kapcsolat a Gitből kizárt `src/BillingRequest.Api/appsettings.Production.local.json` fájlban van; a publikált API-csomagban ennek is szerepelnie kell. A jelenlegi `FolderProfile1` csak helyi `bin/Release/net10.0/publish` csomagot készít, a gateway tényleges IIS-fizikai mappájába való telepítést külön kell igazolni.

A `BrowserAuthentication:CallbackPath` maradjon a ténylegesen regisztrált `/auth-callback` érték. A regisztrált publikus redirect URI a `PublicOrigin` és a callback útvonal együttese, például `https://inside2.process-solutions.hu:10443/BillingRequestTest/auth-callback`. A `Hosting:KnownProxies` értékei között a frontend ARR tényleges IP-címe kell legyen a továbbított `Host`, `Proto` és kliens-IP fejlécek megbízható feldolgozásához; ez nem kérésenkénti IP-engedélyezési lista. A szerver saját belső API-hívásának elérését is ellenőrizni kell. A kulcs- és munkamenettár a statikus webgyökéren kívül, `C:\ProgramData\BillingRequestTest` alatt van. A SQL-kapcsolatot tartalmazó helyi appsettings fájl kizárólag az API-csomagba kerülhet, a statikus klienscsomagba nem.

**Telepítés utáni ellenőrzés:** a `/BillingRequestTest/` HTML-jében az új `base` érték látszik; a `/BillingRequestTest/vendor/bootstrap-legacy.min.css` és `/BillingRequestTest/_framework/blazor.webassembly.js` 200-at ad; a `/BillingRequestTest/bff/bootstrap` bejelentkezés nélkül 401-et, bejelentkezve JSON-t ad. A 200-as HTML válasz ezen az API-útvonalon azt jelenti, hogy az IIS proxy helyett az SPA fallback fut. Ezt az új `web.config` és az ARR beállításával kell helyrehozni. A régi Angular `index.html` és assetek nem maradhatnak az új webgyökérben. A frontend újraindítása után a böngésző gyorsítótárát is frissíteni kell.

2026-11-03-án a publikus `/BillingRequestTest/bff/bootstrap` IIS 404-et adott, miközben a hálózati csomagban `wwwroot/index.html` megvolt, de `wwwroot/web.config` nem. Ez megfelel annak a telepítési elrendezésnek, ahol csak a `wwwroot` tartalma jut a tényleges webgyökérbe. Az új csomag mindkét elrendezéshez tartalmaz rewrite-szabályt. A hálózati mappába és az IIS-re való új telepítés, valamint a publikus BFF-válasz igazolása még nyitott.

2026-10-30-án a publikus tesztoldal még `<base href="/" />` HTML-t adott; a prefixel ellátott CSS/Blazor script 200-at, a `/BillingRequestTest/bff/bootstrap` viszont 200-as **HTML-t** adott. Ez a távoli állapot a fenti csomag telepítése előtt lett mérve. A csomag helyi HTTP-próbája sikeres, az IIS és a vállalati bejelentkezés ellenőrzése még nyitott.

2026-10-28. A `BillingRequest.Client` ASP.NET Core host megszűnt. A frontend szerverén **nem kell .NET runtime vagy ASP.NET Core Hosting Bundle**. A böngésző tölti le és futtatja a WebAssemblyhez csomagolt .NET runtime-ot. A fejlesztéshez/fordításhoz továbbra is .NET 10 SDK szükséges; a külön API szerverén .NET 10 fut.

## Publikálás

```powershell
.\tools\Publish-Release.ps1
```

Az új `artifacts/release-<időpont>` könyvtárban két telepítési egység jön létre:

| Mappa | Telepítési cél |
|---|---|
| `client` | Statikus webhely gyökere: HTML, JS, CSS, WASM, képek, IIS web.config. Nem kell belőle alkalmazásfolyamatot indítani. |
| `api` | Külön ASP.NET Core szolgáltatás: hitelesítés, tokentár, adatbázis és üzleti műveletek. |

Külön is publikálhatók:

```powershell
dotnet publish src/BillingRequest.Client.WebAssembly -c Release -o artifacts/client-publish
dotnet publish src/BillingRequest.Api -c Release -o artifacts/api-publish
```

Az első parancsból **csak a `client-publish/wwwroot` tartalmát** másold a statikus webhely gyökerébe. Mindig új kiadási könyvtárból, együtt cseréld az asseteket. Ide ne másolj API-konfigurációt, DPAPI-fájlt, kulcstárat vagy munkamenettárat.

## URL-ek és proxy

A böngésző egyetlen publikus eredetet használ. A webszerver a fájlokat maga adja vissza, a következő útvonalakat változatlan útvonallal és queryvel az API-hoz továbbítja:

- `/bff/*`, `/downloads/*`
- `/login`, `/logout`
- `/auth-callback`, `/signin-oidc`, `/signout-callback-oidc`, `/signout-oidc`

A POST törzsét és a Cookie, Set-Cookie, Location, Origin, X-BillingRequest-CSRF fejléceket meg kell őrizni. Ne cache-eld ezeket az útvonalakat. A kliensroute-ok – például `/formeditor/form/157109` – a statikus index.html fájlra esnek vissza. A proxy-szabályok az SPA fallback előtt álljanak.

Az API BFF rétege a szerveren tárolt bearer tokennel hívja a normál API-végpontokat. Így megmarad a JWT-ellenőrzés, profilfeloldás, jogosultság, validáció és audit. A cookie önmagában nem hitelesít a közvetlen `/api/*` végpontokon.

## IIS

1. Statikus webhely, alkalmazáskészlet: **No Managed Code**. A fizikai gyökér a publikált client mappa.
2. IIS Static Content, URL Rewrite és Application Request Routing (ARR) szükséges; az ARR szerver szintű proxyját engedélyezni kell. A frontendhez nem kell .NET 10 Hosting Bundle.
3. A csomag web.config fájlja tartalmazza a WASM MIME-típusokat, proxy-szabályokat és SPA fallbacket. Alapból az ugyanazon gépen, külön folyamatként futó `http://localhost:5180` API-ra továbbít.
4. Kösd HTTPS-re a publikus webhelyet; az API BrowserAuthentication:PublicOrigin értéke ez a publikus HTTPS cím legyen. A callback egyezzen az IdentityServer regisztrációjával.
5. Másik gépen futó API esetén módosítsd a rewrite célcímét; az API-n állítsd be a privát listen címet, és a proxy tényleges IP-jét vedd fel a `Hosting:KnownProxies` listába a továbbított fejlécekhez. .NET az API-gépen kell, a frontend gépén nem.

Az IIS/ARR telepítést és a tényleges vállalati callbacket ebben a munkamenetben nem futtattuk le.

## nginx

A `deploy/nginx-client.conf` HTTPS server blokkba illeszthető minta. Állítsd be a statikus gyökeret, TLS-tanúsítványt, publikus nevet és upstream API-címet. Ugyanaz a statikus klienscsomag használható; Node.js élesben nem szükséges.

## API-konfiguráció

A régi Client host konfigurációját az **API** környezetébe kell átvinni:

| API-beállítás | Tartalom |
|---|---|
| Authentication:Mode | Bearer; a hozzá tartozó Authority/Audience/Identity az `appsettings.Production.json` része |
| BrowserAuthentication:Mode | Oidc |
| BrowserAuthentication:Authority, ClientId, ResponseType, CallbackPath, Scopes | A teszt IdP és a `billingui` kliens beállításai az `appsettings.Production.json` fájlban |
| BrowserAuthentication:PublicOrigin | A **statikus frontend** publikus HTTPS címe |
| BrowserAuthentication:SharedKeyPath, SessionStorePath | A `C:\ProgramData\BillingRequestTest` alatti tartós könyvtárak; az API app pool írási joga szükséges |
| BrowserBackend:ApiBaseAddress | A gatewayen elérhető saját API-cím |
| Hosting:KnownProxies | A gateway tényleges forrás-IP-jét az IIS-nél ellenőrizni kell; eltérés esetén az `appsettings.Production.json` fájlt javítani kell, hogy a továbbított fejléceket az API elfogadja |
| ConnectionStrings:BillingRequest | A Gitből kizárt `appsettings.Production.local.json` része; a teszt SQL-jelszót ne másolják a forrásba vagy levélbe |

A táblázatban az `appsettings` hierarchikus kulcsait kettőspont jelöli. Az API alkalmazásbeállításai nem olvasódnak környezeti változókból. A helyi launch profilok `--environment Development` argumentummal választják ki a fejlesztői appsettings fájlokat; az IIS alapértelmezése Production. Az API saját címét ne irányítsd a frontend BFF-re, mert hívási hurkot okozna.

Megmaradt a Data Protection alkalmazásnév (BillingRequest.Client), így a korábbi kulcs- és tokentár átvihető. A kliensben nincs OIDC-titok vagy access/refresh token. A módosító hívások és kijelentkezés antiforgery-védettek.

## Helyi fejlesztés

Egy solution maradt, **Api + Client.WebAssembly** többprojekt-profilokkal. A WASM launch profil PowerShell-segédet hív: statikus publikálás, majd Node.js fejlesztői szerver. A .NET SDK és Node.js csak fejlesztői eszköz.

- `tools/Start-LegacyAuth.ps1`: régi login, frontend http://localhost:4200.
- `tools/Start-Local.ps1`: helyi admin, frontend http://localhost:5181.
- `tools/Start-Local.ps1 -DatabaseProfile Sqlite`: SQLite profil; nem írja felül Dev2-re a launch profil.
- Csak frontend: `tools/Start-StaticClient.ps1 -Port 4200`. Node legyen PATH-ban, vagy add meg a `-NodePath` paramétert.

A fejlesztői statikus szerver csak localhoston figyel. Kliensmódosítás után új publikálás/újraindítás és böngészőfrissítés szükséges. Ez a profil nem ad szerveroldali Blazor hibakeresést. Visual Studio F5 és teljes céges bejelentkezés felhasználói ellenőrzése még nyitott.

Microsoft háttérleírás: [standalone WebAssembly](https://learn.microsoft.com/en-us/aspnet/core/blazor/host-and-deploy/webassembly/?view=aspnetcore-10.0), [statikus IIS hosting](https://learn.microsoft.com/en-us/aspnet/core/blazor/host-and-deploy/webassembly/iis?view=aspnetcore-10.0).
