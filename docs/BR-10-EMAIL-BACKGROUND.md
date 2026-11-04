# BR-10 – E-mail, értesítések és háttérfolyamatok

Állapot: **technikailag és dev2 Database Mail küldéssel ellenőrzött; üzleti címzés jóváhagyása szükséges** (2026-09-25).

## Megvalósított működés

- Az e-mail outbox külön számla- és visszavonási értesítést tárol stabil, egyedi idempotenciakulccsal.
- A worker feltételes adatbázis-frissítéssel foglal üzenetet. Két alkalmazáspéldány ugyanazt a sort nem küldi egyszerre.
- A biztosan sikertelen próba exponenciális visszavárással ismétlődik, majd a beállított próbakeret után `Failed` poison állapotba kerül.
- Timeout, leállítás vagy lejárt feldolgozási lease esetén az állapot `Uncertain`. Ilyenkor nincs automatikus újraküldés; a Finance/Admin API verzióellenőrzött kézi egyeztetéssel rögzíti a provider bizonyítékát vagy a végleges hibát.
- Sikeres küldés provider/message azonosítót, időpontot és `EmailSent` auditot tárol. A `.eml` letöltése továbbra sem számít küldésnek.
- A BillingRequest minden tényleges e-mailt a saját aktuális alkalmazás-adatbázisának `[dbo].[sendMails]` eljárásán keresztül ad fel. Nincs külön levelezési adatbázis-kapcsolat és nincs alternatív közvetlen SMTP-út. Az eljárás az `msdb.dbo.sp_send_dbmail` hívást és a profilleképezést csomagolja. Az adapter az alkalmazásban is ellenőrzi a címzettet; ebben a fejlesztési állapotban kizárólag a felhasználó által engedélyezett `richard.havasi@ps-bpo.com` cím fogadható el, és a konfiguráció sem állítható át más címre.
- Az adapter és worker alapból kikapcsolt. Jelszó nincs kódban vagy dokumentumban.
- Visszavonás külön értesítést tesz az outboxba. A végleges régi `GetMailData` szereplőleképezéshez DEC-011 szükséges; jelenleg a számlán mentett címzettet használja.
- A szabálygenerálás adatbázis-lease-t kapott. Élő idegen lease alatt a második példány nem generál; lejárt lease után a futás folytatható. A meglévő generálási kulcs továbbra is megakadályozza a duplikált számlát.
- Külső ledger/PDF/SeniorPlanning vagy későbbi történeti import nem tesz üzenetet az outboxba.

## Biztonsági korlát és küldési próba

2026-09-25-én a felhasználó létrehozta a `[dbo].[sendMails]` infrastruktúra-eljárást az engedélyezett dev2 `BillingRequest_Refactoring` adatbázisban. A céladatbázis, az eljárás neve, hétparaméteres szerződése és az `sp_send_dbmail` hívás ellenőrzése után egyetlen tesztlevél került sorba kizárólag a `richard.havasi@ps-bpo.com` címre, CC/BCC és csatolmány nélkül. Database Mail azonosító: `797278`, végső állapot: `sent`. A régi/éles adatbázishoz nem történt kapcsolat.

## Bizonyíték

- 186 sikeres .NET-teszt. A BR-10 tesztek lefedik az egyszeri foglalást, újraindítást, providerazonosítót, biztos hibát, backoffot, poison állapotot, timeoutot, lejárt lease-t, kézi egyeztetést, tiltott címzettet, visszavonási értesítést és generálási lease-t.
- Hibamentes solution build és mindkét EF provider esetén nulla függő modellváltozás.
- Tiszta SQLite adatbázison minden migráció sikeresen végigfutott.
- Dev2-n a `ReliableEmailDelivery` és `BackgroundGenerationLease` migráció sikeresen lefutott. Eredmény: 26 felhasználói tábla, a felhasználó által létrehozott 1 Database Mail infrastruktúra-eljárás, 0 függő migráció. A smoke tranzakció visszagördült. A külön engedélyezett levélpróba `sent` állapotú.

## Nyitott bizonyíték

- IN-05 sikeres küldési ága igazolt az engedélyezett dev2 eljárással. A hiba- és timeout-ág automatizált adapterteszttel igazolt; valós hálózati hibapróba BR-13 üzemeltetési környezetében marad.
- DEC-011: a visszavonási és egyéb belső értesítések végleges címzettjei, NCH/admin ág és nyelvi sablonok üzleti jóváhagyása.
- Több folyamatból álló terhelési és leállítási próba a BR-13 része; a többpéldányos viselkedést most adatbázis-integrációs teszt igazolja.
- A régi eljárás nem adja vissza az `sp_send_dbmail` `mailitem_id` értékét és nem támogat provider oldali idempotenciát. SQL timeout után ezért marad kötelező a `Uncertain` egyeztetés.
