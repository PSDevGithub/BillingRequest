# Statikus WebAssembly kliens – közvetlen API és OIDC

2026-11-04, BR-WASM-05. A BillingRequest a PSApps.BlazorUI mintájára működik: a böngésző jelentkezik be az IdentityServerhez, és bearer tokennel közvetlenül hívja a külön API-t. Nincs BFF, bootstrap, szerveroldali tokentár, frontend API-proxy vagy külön publikáló PowerShell-script.

## Konfiguráció

A kliens `wwwroot/appsettings.json` és `appsettings.{Development,Local,Test,Production}.json` fájljai nyilvánosak.

| Kulcs | Tartalom |
|---|---|
| `BillingApi:BaseUrl` | Teszt: `https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/api/`, helyi: `http://localhost:5180/api/` |
| `Authentication:Authority` | `https://inside2.process-solutions.hu:10443/gateway/authentication` |
| `Authentication:ClientId` | `billingui` |
| `Authentication:ResponseType` | `id_token token`, a PSApps régi IdentityServer SPA-mintája szerint |
| `Authentication:DefaultScopes` | `openid`, `profile`, `authorization`, `billing` |
| `Authentication:Mode` | `Oidc`; `Local` csak loopback frontenddel és API-val engedélyezett |

A callback a frontend alapcíme + `auth-callback`; Test esetén `https://inside2.process-solutions.hu:10443/BillingRequestTest/auth-callback`. A logout utáni cím a frontend alapcíme. Ez védett oldal, ezért visszatéréskor új OIDC-belépést kezdeményez; a bejelentkezési képernyő megjelenését a céges SSO-munkamenet állapota határozza meg. Az IdentityServer `billingui` regisztrációjában ezeknek és a frontend originnek engedélyezettnek kell lenniük. A tényleges vállalati bejelentkezés és kijelentkezés külső ellenőrzésre vár.

A böngésző a publikus inside2 címet használja; a korábbi belső `10.0.155.10` IIS-proxycímet nem kell a frontendbe tenni. Nincs frontend ARR-függőség. Az API gateway infrastruktúrája továbbra is külön üzemeltetési felelősség.

Az API továbbra is ellenőrzi a token aláírását, lejáratát, issuerét, audience-ét, és a szerveroldali profil alapján a jogosultságokat. `BrowserClients:AllowedOrigins` engedélyezi a frontend origint; a CORS nem engedélyez credential/cookie hitelesítést. A `Content-Disposition` fejléc látható a kliensnek a fájlnevek megőrzéséhez. A régi `BrowserAuthentication` és `BrowserBackend` konfiguráció megszűnt. SQL-kapcsolat, jelszó és API-titok kizárólag az API védett konfigurációjában maradhat.

## Publikálás

Visual Studio: a Client.WebAssembly projekten **Publish → Test**. A korábbi `FolderProfile` a Test kompatibilitási neve.

```powershell
dotnet publish src/BillingRequest.Client.WebAssembly -c Release -p:PublishProfile=Test
dotnet publish src/BillingRequest.Client.WebAssembly -c Release -p:PublishProfile=Production
dotnet publish src/BillingRequest.Api -c Release -o artifacts/api-publish
```

Az aktuális VS-profilok `PublishUrl` értéke a felhasználó által beállított BillingRequestTest hálózati cél. Helyi ellenőrzéshez a `PublishDir` és `PublishUrl` értékét is repo alatti mappára kell felülírni. A Production profil előkészítő minta, jelenlegi API-beállításai a teszt gatewayre mutatnak: éles telepítés előtt jóváhagyott címek és IdP-regisztráció szükséges. A VS Publish hálózati másolást végezhet; az agent helyi ellenőrzése nem telepít.

Az `AppBasePath` a `.pubxml` fájlban van; Test és a jelenleg ugyanoda célzó Production: `/BillingRequestTest/`. Más telepítési alútvonal esetén ezt is a tényleges URL-hez kell igazítani; a környezet neve önmagában nem határozza meg az útvonalat. A környezetet a `WasmApplicationEnvironmentName` választja ki. MSBuild az asset-fingerprintelés és tömörítés előtt állítja elő az indexet és az IIS-konfigurációt.

A teljes SDK-kimenetben `wwwroot/`, `dotnet.js`, két SDK JSON és `web.config` található. IIS-ben a teljes mappa telepíthető; ha csak a `wwwroot` tartalma kerül a webgyökérbe, az ottani `web.config` használható. Mindkét konfiguráció statikus kiszolgálást és SPA fallbacket biztosít, beleértve az `auth-callback` és `authentication/*` útvonalakat. Frontend: No Managed Code, Static Content és URL Rewrite; .NET Hosting Bundle csak az API-gépen kell.

## Fájlletöltések

Export/újraexport, csatolmány, riport, PDF és előkészített e-mail egyaránt a normál API-ról, Authorization fejléccel töltődik. A kliens Blob URL-lel indít letöltést, PDF-nél új ablakos előnézetet; blokkolt popup esetén letölt. Token nem kerül querybe vagy fájllinkbe. Több exportnál megmaradnak a kézi letöltési linkek. A fájl a böngésző memóriájába kerül; nagy fájlokra külön terhelési elfogadás szükséges.

## Helyi fejlesztés és ellenőrzés

A solution Api + Client.WebAssembly profiljai megmaradtak. A Node kiszolgáló tisztán statikus, nincs API-proxy. A `Start-LegacyAuth.ps1` Development/OIDC klienst indít a 4200 porton; a `Start-Local.ps1` Local klienst a 5181 porton. Az API CORS ezekhez a localhost origineket engedélyezi. Ezek fejlesztői indítók, nem publikálási követelmények.

`tools/verify-static-package.mjs <publish-mappa> [Test|Production]` (alapértelmezés: Test) ellenőrzi az asseteket, a környezetet, a konfigurációt és a SPA callback route-okat. A .NET-tesztek a közvetlen bearer API-t, CORS-t, jogosultságokat és tokenhatárokat ellenőrzik. A külső IdP/IIS és az üzleti átvétel állapotát a WORK-QUEUE és VERIFICATION tartalmazza.
