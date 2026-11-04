# BR-02 — Önálló szabályok és teljes életciklus

Állapot: **Ellenőrzött**, 2026-09-25.

## Elkészült viselkedés

- A szabály saját, szerkeszthető számlafejlécet, tételsorokat és fix admin költségeket tárol. A `TemplateInvoiceId` opcionális forráshivatkozás, a generálás nem függ rejtett számlától.
- Új szabály létrehozható önállóan vagy meglévő számlából. A számlából induló szabály a létrehozáskor saját pillanatképet kap; a forrásszámla későbbi módosítása nem írja át.
- A szabályszerkesztő kezeli a céget, ügyfelet, pénznemeket, fizetési napot, jobokat, felelősöket, tételeket, gyakoriságot, határidőjelzőt, érvényességet, Fixed Invoice módot és időzített állapotot.
- A Save As teljes szabályadatot másol új néven, a másolatot kikapcsolt állapotban hozza létre. A név cégenként egyedi az aktív szabályok között.
- Nem fix szabály a legutóbbi generált igényből folytatja az adatokat; fix szabály a saját mentett pillanatképét használja. A generált igények linkként megjelennek a szabályon.
- A szabály olvasási és írási joga a saját jobadataiból számolódik. A generált igénnyel rendelkező szabály archiválása tiltott. Minden létrehozás, módosítás és állapotütemezés auditált.

## Adatátállás

A `StandaloneRules` migráció mind SQLite, mind SQL Server providerhez elkészült. A korábbi sablonos szabályoknál:

1. a cég és létrehozó átkerül a sablonszámlából;
2. a teljes számlafejléc, minden tételsor és fix admin költség bemásolódik a szabály saját tábláiba;
3. a régi sablonhivatkozás kompatibilitási és eredetjelző kapcsolatként megmarad.

Az új adatbázis továbbra is csak adatot, kapcsolatot, indexet és integritási korlátot tartalmaz. Szabálygenerálási vagy naptári üzleti logika nem került SQL objektumba.

## Ellenőrzési bizonyíték

- 113/113 .NET teszt sikeres, köztük önálló mentés/szerkesztés/másolás/generálás, sablonpillanatkép, névütközés, jogosultság, audit, törlésvédelem és egy BR-02 előtti SQLite séma automatikus adatátállítása.
- Mindkét EF provider modellje egyezik a migrációjával; az offline SQLite és SQL Server sémák újragenerálva.
- A dev2 `BillingRequest_Refactoring` adatbázis migrálva: 20 felhasználói tábla, 0 üzleti view/procedure/function/trigger, 0 függő migráció.
- A dev2 tranzakciós smoke az önálló és sablonos generálást, az önálló szabály másolását és a törlésvédelmet is ellenőrzi; minden próbaadat visszagörgetve, levél nem ment ki.
- Böngészőben végigment az önálló létrehozás, ügyfél/job/tétel kitöltés, mentés, szerkesztés, Save As, kikapcsolt másolat, generálás, generált számlalink és törlésvédelem. A helyi adatbázis a próba után a mentésből visszaállt.

## Fennmaradó, más csomaghoz tartozó munka

A régi naptár és pénzügyi eredmények teljes referenciaazonossága BR-03; az üzemi háttérfuttatás BR-10; a teljes képernyőnkénti vizuális összevetés BR-11; a régi éles adatok offline importja BR-12 része.
