# BR-01 nyitott döntések és szükséges bizonyítékok

A „Javaslat” nem elfogadott üzleti szabály. A döntést a megjelölt gazdának kell rögzítenie; addig az érintett későbbi csomag nem zárható „Elfogadott” állapotba.

| ID | Döntés / hiányzó bizonyíték | Javaslat | Gazda | Blokkolt csomag | Állapot |
|---|---|---|---|---|---|
| DEC-001 | Exportkor a régi rendszer átírja-e a számla exportdátumát/teljesítési dátumát, vagy külön export-pillanatkép kell? | Történeti számlaadat ne módosuljon; külön export-pillanatkép és audit őrizze a kimenetet. Csak referencia alapján térjünk el. | Pénzügy + termékgazda | BR-04 | Nyitott |
| DEC-002 | Több felelős/job szűrésnél „bármely job” vagy „minden job” legyen a láthatósági feltétel? | Jogosultságnál minden érintett jobhoz kelljen grant; felhasználói szűrőnél bármely kijelölt felelős egyezzen. | Üzleti + jogosultsággazda | BR-05/07 | Nyitott |
| DEC-003 | Számla- és szabálynév névegyedisége globális, cégenkénti, létrehozónkénti vagy csak aktív rekordokra érvényes? | Cég + típus + normalizált név, az aktív rekordokra; migráció előtt ütközésriport. | Üzleti + adatgazda | BR-02/05/12 | Nyitott |
| DEC-004 | Mely mezők adják a „similar form” egyezést és blokkoló vagy figyelmeztető legyen? | Régi mintából rekonstruált kulcs; alapból figyelmeztetés, pénzügyi duplikációs kulcsnál blokkolás. | Pénzügy + termékgazda | BR-05 | Nyitott |
| DEC-005 | Az Other szűrő pontos halmaza ID_Type/PMSA, szerepkör, aktív státusz és üres felelős esetén | A régi rekordmintából rögzített komplementer halmaz; ne név alapján képezzük. | Üzleti + identitásgazda | BR-07 | Nyitott |
| DEC-006 | Save As és normál mentés milyen fizetési kódokat támogat, és mi legyen ismeretlen kódnál? | Kifejezett támogatási lista; ismeretlen kód blokkoló, naplózott hiba, találgatott napérték nélkül. | Pénzügy + master-data gazda | BR-05/08 | Nyitott |
| DEC-007 | Szabálygeneráláskor hogyan számítandó a számla szolgáltatási időszaka? | A régi naptármezőkből referenciaesetekkel rögzített policy, külön számladátum/teljesítés/esedékesség szabállyal. | Pénzügy | BR-02/03 | Nyitott |
| DEC-008 | Mennyi a visszapótlási ablak hosszabb leállás után? | A jelenlegi 9 nap csak átmeneti kompatibilitási alap; konfigurálható korlát és kézi dry-run/engedélyezés hosszabb időre. | Üzleti + üzemeltetés | BR-03/10 | Nyitott |
| DEC-009 | Mely régi `TRS_GetWebLocalStorage_ByID` preferenciákat kell megtartani? | Csak felhasználói UI-preferenciák; hitelesítés és jogosultság ne tárolódjon klienspreferenciaként. | Termékgazda + security | BR-07/11 | Nyitott |
| DEC-010 | Szabály és alapszámla eltérésénél mely mezők változhatnak, és kell-e figyelmeztetés vagy új sablon? | Mezőnkénti engedélylista és látható diff; pénzügyi mező eltérése ne legyen néma. | Pénzügy + termékgazda | BR-02 | Nyitott |
| DEC-011 | Hiányzó szabály, missed billing és revert értesítések címzettje, nyelve és ismétlési rendje | Verziózott sablon, szerepkörből/céges törzsből képzett címzett, deduplikációs kulcs eseményenként. | Üzleti + levelezési gazda | BR-10 | Nyitott |
| DEC-012 | Retenció, archiválás és végleges törlés a régi destruktív SQL helyett | Nincs HTTP-s tömegtörlés; jóváhagyott időablakos admin job, dry-run, audit és mentés-ellenőrzés. | Adatgazda + üzemeltetés | BR-13 | Nyitott |
| DEC-013 | `GetAllFormsTest` és a két hiányzó SeniorPlanning klienshívás aktív üzleti funkció-e? | Kliensútvonal és használati napló alapján döntés; fejlesztői maradvány csak írásos jóváhagyással törölhető. | Termékgazda | BR-06/09/11 | Nyitott |
| DEC-014 | Export formátum: CSV kódolás/határoló, XLSX, többcég esetén több letöltés vagy csomag | A régi elfogadott importformátum marad; automatikus ZIP-re váltás csak kifejezett döntéssel. | Pénzügy + Navision gazda | BR-04 | Nyitott |
| DEC-015 | Régi és új szerepkörök, ID_Type/PMSA és céges csoportok megfeleltetése | Név szerinti, verziózott mapping; helyi admin nem kerül production mappingbe. | Identitásgazda + üzleti | BR-07/12 | Nyitott |
| DEC-016 | Történeti audit importja: eredeti idő/szereplő és új importesemény viszonya | Eredeti audit külön eredetjelöléssel megmarad; az import saját technikai auditot is ír, de nem imitál üzleti eseményt. | Audit/adatgazda | BR-12 | Nyitott |
| DEC-017 | Külső levélküldő bizonytalan timeoutja esetén automatikus retry vagy kézi egyeztetés | Bizonytalan állapot és szolgáltatói lekérdezés; vak retry csak idempotenciakulccsal. | Levelezési gazda + üzemeltetés | BR-10 | Nyitott |
| DEC-018 | Támogatott böngészők, felbontások és vizuális tolerancia | Név szerinti vállalati böngésző/verzió és referencia-képpár; funkcionális eltérésnél nincs pixel-tolerancia. | Termékgazda | BR-11 | Nyitott |

## Bekérendő bizonyítékcsomagok

1. **IN-01:** anonimizált, egymással konzisztens ügyfél/job/számla/tétel/szabály/audit/export/csatolmány csomag, a régi rendszer elvárt eredményeivel. Ez kell PAR-001–012, PAR-017–023, PAR-029 és PAR-035 lezárásához.
2. **IN-02/03:** szerepkör- és jobhozzáférési mapping, valamint teszt OIDC-regisztráció. Ez kell PAR-013–016, PAR-033–034 lezárásához.
3. **IN-04:** teszt Navision/Synapse/SeniorPlanning/bizonylattár végpont és adatszerződés. Ez kell PAR-021, PAR-025–026 és PAR-031–032 végrehajtásához.
4. **IN-05:** teszt levélküldő és kizárólag tesztcímzettek. Ez kell PAR-027–028-hoz.
5. **IN-06:** régi képernyőképek vagy futtatható tesztkörnyezet, támogatott böngészők/felbontások és üzleti tesztelő. Ez kell PAR-036-hoz.

Titkot és személyes/éles üzleti adatot nem kell a repositoryba tenni. A referenciacsomag legyen anonimizált és konzisztens; hash és forrásverzió az összehasonlíthatósághoz elég.

