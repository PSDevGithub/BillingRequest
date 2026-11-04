# BillingRequest próbaátállás és éles átállási forgatókönyv

**2026-11-04, BR-WASM-05:** a kliens a PSApps mintájára böngészős OIDC-t és közvetlen bearer API-hívásokat használ. A korábbi BFF/proxy/tokentár leírások történeti állapotok; aktuális telepítés: [STATIC-CLIENT-DEPLOYMENT](STATIC-CLIENT-DEPLOYMENT.md). Ez nem élesítési engedély.

Tervezet, 2026-09-25. **Jelenleg nem végrehajtható éles runbook:** a célkörnyezet, időpont, felelősök, RPO/RTO, végleges parancsok és üzleti elfogadás még hiányoznak. Ezeket BR-13–15 tölti ki a próba eredménye alapján.

A jelenlegi felhasználói tilalom szerint az agent nem kapcsolódhat éles adatbázishoz, és nem módosíthatja a régi projektmappákat. Az alábbi éles lépéseket a kijelölt üzemeltetők végzik. A dokumentum nem oldja fel ezt a korlátozást. A fejlesztési és próbaátállási munka csak engedélyezett tesztcélokon történik.

## Felelősségek és kötelezően kitöltendő adatok

2026-10-28-i technikai kiegészítés: a kiadás két csomagból áll, **statikus Client.WebAssembly frontend + külön .NET 10 API**. A korábbi Client hostot nem kell telepíteni. A frontend URL-ek API-hoz továbbítása és a BrowserAuthentication konfiguráció átvezetése a [statikus telepítési leírás](STATIC-CLIENT-DEPLOYMENT.md) szerint történik. Ez telepítési minta; a tényleges IIS/ARR/nginx, HTTPS és céges bejelentkezési elfogadás a BR-13–15 kapuk része marad.

| Mező | Jelenlegi érték |
|---|---|
| Üzleti/pénzügyi elfogadó, helyettes | Kijelölendő |
| Átállást vezető üzemeltető, helyettes | Kijelölendő |
| Adatgazda és export/import felelős | Kijelölendő |
| Identitás-, Navision-, levelezés- és többi integrációs gazda | Kijelölendő |
| Új kliens/API URL, host, adatbázis és tárhely | Kijelölendő, a dev2 nem automatikus éles cél |
| Release azonosító, csomaghash, séma- és importverzió | Próba után rögzítendő |
| Adatzárási időpont, forrás időzóna, átállási ablak | Egyeztetendő |
| RPO, RTO, maximális elfogadott kiesés | Jóváhagyandó |
| Visszaállást elrendelő személy és határidő | Kijelölendő |
| Kommunikációs csatorna, támogatási időszak | Kijelölendő |

## A. Előkészítés és indulási feltételek

1. BR-01–13 bizonyítékainak összegyűjtése, eltéréslista és vállalt kivételek lezárása. Kritikus adatvesztési, pénzügyi vagy jogosultsági hiba esetén nincs indulás.
2. Engedélyezett tesztkörnyezetben BR-14 teljes próba, mért importidővel és tényleges restore-próbával. A tesztben használt csomag legyen az élesítésre jelölt csomag, vagy minden utólagos változás újra ellenőrzött.
3. Telepítési, sémafrissítési, import-, ellenőrző és leállító parancsok véglegesítése. Minden módosító lépés előtt célkörnyezet-azonosság ellenőrzése. Titkokra csak tárolóhivatkozás kerüljön a runbookba.
4. Régi és új háttérfolyamatok, SQL Agent jobok, szinkronok és kézi exporthelyek listája; egyértelműen ki futtathat melyik oldalon. Egyszerre ne legyen két aktív számlagenerátor vagy küldő.
5. Friss, visszaállítható adatbázis- és fájlmentés, restore-jogosultság és elegendő tárhely. A csatolmánytár és az adatbázis konzisztens párt alkosson.
6. Felhasználók értesítési szövegének előkészítése, karbantartási/olvasási üzem és tesztelők kijelölése. Üzenetküldés csak külön felhasználói megbízás alapján történik.

**A kapu bizonyítéka:** elfogadott próba-jegyzőkönyv, kitöltött felelősök és környezetek, release manifest, rollback-döntés. Bármelyik hiánya esetén az élesítés halasztandó.

## B. Adatzárás és végső forráscsomag

1. Üzemeltető leállítja vagy karbantartási módba teszi a régi írást, generálást, küldést és érintett szinkronokat. Megvárja/egyezteti a folyamatban lévő műveleteket.
2. Rögzíti a zárási időpontot, utolsó számla/export/ledger/generálási/kézbesítési azonosítókat. Ellenőrzi, hogy a zárás után nincs új írás. A nyitott vagy bizonytalan kimenetelű küldéseket külön listázza.
3. Adatgazda konzisztens offline csomagot készít: szükséges táblák/adatok, csatolmányok, audit és külső hivatkozások; fájllista, sémaverzió, rekordszám és hash manifest. Az agent nem éles lekérdezéssel szerzi meg ezt.
4. Ha előtöltés történt, a végső különbözet csak igazolt változáskövetéssel alkalmazható. Nem megbízható módosításdátumra alapozott delta helyett teljes, zárt állapotú importot kell tervezni.

**B kapu:** forráscsomag konzisztens és teljes; utolsó műveletek állapota ismert. Enélkül nincs céloldali üzleti aktiválás.

## C. Telepítés és adatbetöltés

1. Új alkalmazás telepítése még felhasználói írás és kimenő integráció nélkül. Generálás, e-mail-küldés és külső bizonylatot létrehozó folyamatok kikapcsolva maradnak.
2. Jóváhagyott új adatbázis migrációja, sémaverzió ellenőrzése. Üzleti SP/funkció/trigger/nézet ne kerüljön vissza kerülőmegoldásként.
3. Import dry-run: hivatkozások, kódok, típusok, fájlok és kötelező adatok validálása. Hibás sorok listája és döntés; csendes kihagyás nem megengedett.
4. A jóváhagyott csomag adatbázis nélküli validálása: `.\tools\Invoke-LegacyImport.ps1 -Mode Validate -Input <csomag.json>`. Ezután a verziózott import futtatása: `.\tools\Invoke-LegacyImport.ps1 -Mode ApplyDev2 -Input <csomag.json>` a kijelölt tesztkörnyezetben; az éles futtatási cél és hitelesítés külön üzemeltetői csomag része. A BR-12 folyamat checkpointot és stabil azonosító-megfeleltetést használ. Történeti adatbetöltés nem vált ki generálást, e-mailt vagy külső exportot.
5. Ellenőrzés: cégenként és státuszonként rekordszám; pénznemenként nettó/áfa/bruttó; sorok és szabályállapotok; generálási kulcsok; exportfájlok és külső bizonylatszámok; csatolmányok száma/mérete/hash-e; jogosultsági minták.
6. Eltérés esetén javítás és ismételhető import a kipróbált eljárással. Importhiba nem indok a forrás módosítására vagy az ellenőrzések kikapcsolására.

**C kapu:** minden eltérés rendezett vagy név szerint elfogadott; pénzügyi összegek eltérésének nincs általános automatikus toleranciája. HUF/EUR és más pénznemek nem összegezhetők egyetlen ellenőrzőszámba.

## D. Felhasználói próba és döntési pont

1. Kijelölt tesztelők valódi szerepkörökkel belépnek; listák, jogosultságok, mintaszámlák/szabályok, csatolmányok és riportok ellenőrzése. A próba ne hozzon létre valódi külső bizonylatot vagy ügyféllevelet.
2. Egészségjelzések, hibaarány, válaszidő és napló ellenőrzése. A bejelentkezés, fájlletöltés, tokenfrissítés és logout is része a próbának.
3. Üzleti/pénzügyi és üzemeltetési felelős rögzíti az indulási vagy visszaállási döntést, időponttal.

**D kapu:** az első új üzleti írás vagy külső mellékhatás előtt még a korábbi állapot egyszerűbb visszaállítási ága alkalmazható. Ennek határát naplózni kell.

## E. Indulás és fokozatos aktiválás

1. Felhasználói forgalom átirányítása a jóváhagyott célra; régi rendszer írása tiltva marad. Az első új üzleti írás idejét és azonosítóját rögzíteni kell.
2. Törzsadat/ledger olvasó szinkronok kontrollált indítása, checkpoint-ellenőrzés. A régi exportokat/importokat ne tekintsük új feladatnak.
3. Generálás először esedékességi dry-run/ellenőrzés után; múltbeli hiányok pótlásáról külön döntés. Régi és új generátor egyidejű működése kizárt.
4. Kimenő export és levelezés aktiválása az integrációs gazdákkal. Az első valódi műveletek azonosítói és visszaigazolásai egyeztetendők; a bizonytalan küldés ne kapjon vak újrapróbát.
5. Megfigyelés és üzleti mintavétel az elfogadott támogatási időszakban, majd az első teljes számlázási ciklus lezárásakor.

## F. Visszaállás

**Kiváltó okok:** elveszett/duplikált számla vagy bizonylat, pénzügyi eltérés, jogosulatlan hozzáférés, tartós bejelentkezési vagy integrációs kiesés, elfogadott helyreállítási idő túllépése. A konkrét küszöbértékeket BR-13/14 rögzíti.

### F1 — Új üzleti írás és külső mellékhatás előtt

- Új alkalmazás forgalmának és minden háttérfolyamatának leállítása.
- Hibabizonyíték és céloldali állapot megőrzése.
- Régi rendszer és konfiguráció helyreállítása a kipróbált eljárással; ellenőrzés, majd csak a régi feldolgozók indítása.
- Visszaállási ellenőrzések és felhasználói tájékoztatás a kijelölt felelősökkel.

### F2 — Új üzleti írás vagy külső művelet után

- Mindkét oldali írás és kimenő feldolgozás befagyasztása; az új oldali állapot és naplók mentése.
- A vágási pont óta keletkezett új/módosult adatok, exportok, generálások és üzenetek tételes egyeztetése a külső rendszerekkel.
- Elsődleges opció a kontrollált előre javítás. Régi rendszerre visszatérés csak előzetesen kipróbált visszaimporttal vagy üzletileg jóváhagyott tételes egyeztetéssel.
- Tilos pusztán régi mentésre visszaállni és eldobni az új számlákat. Kiküldött e-mail és külső bizonylat nem vonható vissza adatbázis-restore-ral; korrekciójuk külön üzleti folyamat.
- Csak az egyeztetés és a folytatási irány jóváhagyása után indulhat újra egyetlen kijelölt feldolgozó oldal.

**Ha F2 még nincs kipróbálva/elfogadva, az éles indulásnak ez nyitott feltétele.**

## G. Stabilizálás és régi rendszer kivezetése

- Első napi, majd megállapodott rendszerességű darabszám/összeg/bizonylat/küldési egyeztetés; felelős és hibajegy minden eltéréshez.
- Első teljes számlázási ciklus és riportok üzleti elfogadása; teljesítmény és mentések ellenőrzése.
- Régi rendszer csak olvasható archiválása, hozzáférések és megőrzési idő rendezése. Törlés vagy hozzáférés-visszavonás nem automatikus következménye az új rendszer indulásának.
- Üzemeltetési dokumentáció, támogatási felelősség és rendszeres helyreállítási próbák átadása.

## Próba/éles jegyzőkönyv sablon

Minden A–G lépéshez: tervezett és tényleges idő, végrehajtó, környezet, release/importverzió, művelet, eredmény, bizonyíték helye, eltérés és döntéshozó. A jegyzőkönyv hivatkozhat védett naplóra, de nem tartalmazhat jelszót vagy szükségtelen személyes adatot.
