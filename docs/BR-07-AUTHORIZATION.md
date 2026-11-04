# BR-07 — Céges hitelesítés és jogosultságok

Állapot: **a régi BillingRequest hitelesítési folyamat implementálva és az IdP loginoldalig ellenőrizve; a hitelesített callback felhasználói próbára vár** (2026-09-26).

## Elkészült viselkedés

- A kompatibilitási profil ugyanazt az `inside2` IdentityServert, `billingui` kliensazonosítót, `openid profile authorization billing` scope-készletet, implicit `id_token token` választ és `/auth-callback` visszatérést használja, mint a régi Angular kliens. A token ezután szerveroldali, titkosított sessiontárba kerül; a Blazor oldal nem tárolja JavaScript storage-ban.
- A régi IdentityServer JWKS jelenleg egy 2020-ban lejárt X.509 tanúsítványba csomagolt RSA aláírókulcsot publikál. A `legacy-auth` profil célzott kompatibilitási kapcsolóval elfogadja ezt a kulcsot, de továbbra is ellenőrzi az RS256 aláírást a HTTPS discovery által publikált kulccsal, valamint az issuert, audience-t és tokenlejáratot. Az általános Bearer profil változatlanul elutasítja a lejárt aláíró tanúsítványt.
- A régi `sub = ID_hrStaff` feloldás átkerült az új adatbázis `UserProfiles` táblájába. A 3 259 aktuális HR-profil mellett a BillingRequest 34 explicit szerepkör-felülírása megmaradt. A nem regisztrált dolgozóknál a régi Senior/Manager/Partner/egyéb alapértelmezés, az `ID_Type` és a `PMSA` transzformáció változatlan.
- A felhasználótörzs offline JSON-csomaggal, megismételhetően frissíthető; a második dev2 import 3 259 változatlan rekordot jelzett. A futó alkalmazás nem kapcsolódik a régi BillingRequest vagy PS Intranet adatbázishoz.

- Az API csak aláírt, megfelelő issuer/audience/lejáratú Bearer tokent fogad el. A külső claim-ekből külön belső `billing_*` identitás készül; az alkalmazási kód nem használ közvetlenül külső szerepkör-claimet.
- Az általános OIDC profilban a konfigurált céges csoportazonosítók `UserRole` értékekre képezhetők. A régi kompatibilitási profil ehelyett a validált `sub` alapján a dev2-re importált BillingRequest/HR szerepkört használja, ahogy a régi service tette.
- Ha egy profil aktív státusz claimet konfigurál, a hiányzó, hamis vagy ismeretlen érték fail-closed módon elutasítja a munkamenetet. A régi kompatibilitási profilban ezt a felhasználótörzs aktuális HR-rekordja helyettesíti.
- A régi `ID_Type` és `PMSA` opcionális claimje csak a felelősszűréshez kerül a belső identitásba; hozzáférést nem ad.
- A cég/job hozzáférés minden érintett jobra érvényes grantot kér. A saját rekord olvasható marad; más cég vagy nem engedélyezett job számlája, csatolmánylistája és fájlja 404-et ad.
- Az admin-, pénzügyi és kézbesítési végpontok teljes hat szerepkörös API-mátrixa automatizált. A számlalétrehozás pozitív/negatív hat szerepkörös mátrixa job granttal együtt automatizált.
- A Blazor általános OIDC profilja code flow + PKCE-t használ. A régi kompatibilitási profil az eredeti `id_token token` implicit szerződést használja. Az access-, refresh- és kijelentkezéshez szükséges ID-token szerveroldali, titkosított tárban marad; a logout POST + antiforgery védelemmel fut. A böngésző csak titkosított, HttpOnly, Secure cookie-t és véletlen session ID-t kap.
- Több klienspéldányhoz közös `SessionStorePath` és `SharedKeyPath` használható. A tokenfájl Data Protectionnel titkosított, a frissítést megosztott fájlzár sorosítja. Production OIDC indulás közös útvonalak és HTTPS `PublicOrigin` nélkül leáll.
- A külső HTTPS originből képzett callback és logout redirect rögzített; egy ugrásnyi forwarded header támogatott. További proxy csak a `Hosting:KnownProxies` listában bízható meg.

## Konfiguráció

Az API minimális példája, valós csoportazonosító nélkül:

```text
Authentication__Mode=Bearer
Authentication__Authority=https://identity.example.invalid/
Authentication__Audience=billing-api
Authentication__Identity__SubjectClaim=sub
Authentication__Identity__DisplayNameClaim=name
Authentication__Identity__ActiveClaim=account_enabled
Authentication__Identity__GroupClaim=groups
Authentication__Identity__GroupRoles__<group-object-id>=Manager
```

A kliens további kötelező production értékei:

```text
Authentication__Mode=Oidc
Authentication__PublicOrigin=https://billing.example.invalid/
Authentication__SharedKeyPath=<korlátozott közös kulcstár>
Authentication__SessionStorePath=<korlátozott közös session tár>
Hosting__KnownProxies__0=<reverse-proxy IP>
```

A `ClientSecret`, a valós csoportazonosítók és a tárolóútvonalak környezeti/titoktároló konfigurációk; nem kerülnek a repositoryba.

## Bizonyíték

- Solution build: 0 hiba, 0 figyelmeztetés.
- 202 .NET teszt sikeres. Ebben benne van a helyes, hibás aláírású, rossz issuer/audience értékű, lejárt, aláíratlan, subject vagy aktív státusz nélküli, ismeretlen csoportú, inaktív és többértelmű szerepkörű token, a régi HR/explicit szerepkör-leképezés, valamint a publikált, de lejárt X.509 tanúsítványhoz tartozó RSA-kulcs célzott kompatibilitási próbája.
- Automatizált a canonical claim és legacy filter-claim leképezés, a hat szerepkörös create/admin/finance/dispatch API- és UI-policy mátrix, valamint a más céghez tartozó számla és attachment közvetlen URL-jének elutasítása. A Blazor az illetéktelen létrehozás, szerkesztés, jóváhagyás, export, e-mail és postázás műveleteit nem jeleníti meg.
- A `LegacyAuthenticationProfiles` migráció mindkét providerhez elkészült és dev2-n alkalmazva; nincs függő migráció.

## Nyitott külső bizonyíték

- IN-02/DEC-005/DEC-015: az identitásgazda és üzleti gazda valós csoport → szerepkör, aktív státusz, `ID_Type`/`PMSA`, cég/job és kilépett munkatárs mappingje.
- A régi IdP discovery, authorize átirányítás és loginoldal elérése igazolt. A tényleges felhasználónév/jelszó beküldését, a callbacket és a logoutot jogosult felhasználónak kell interaktívan ellenőriznie; automatizált teszt nem kezelhet vállalati bejelentkezési adatot.
- Az identitásgazdának le kell cserélnie a 2020-ban lejárt aláíró tanúsítványt. A csere után az `Authentication:Compatibility:AllowExpiredSigningCertificate` kapcsolót ki kell kapcsolni.
- A teljes vállalati identitásos böngészős és vizuális szerepkörmátrix BR-11 üzleti UI-átvételével együtt marad nyitott.

A helyi fejlesztői admin nem számít vállalati bizonyítéknak, és Production környezetben nem indítható.
