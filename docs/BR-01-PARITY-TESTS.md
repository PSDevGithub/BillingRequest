# BR-01 paritási tesztkatalógus

Ezek a tesztek adják a következő csomagok elfogadási alapját. Az **Automatizált** sorhoz már van zöld regresszió. A **Referencia kell** sor végrehajtható tesztdefiníció, de anonimizált régi bemenet és elvárt eredmény nélkül nem jelölhető igazoltnak. A **Külső próba kell** tesztkörnyezetet vagy szervezeti konfigurációt igényel.

| ID | Terület és bemenet | Elvárt eredmény | Bizonyíték / állapot | Gazda |
|---|---|---|---|---|
| PAR-001 | Normál számla egy tétellel, HUF, VAT | Sor nettó, áfa, bruttó és fejlécösszeg a régi eredménnyel egyezik; mentéskor a szerver számol | Automatizált, BR03-1 verziózott; régi referencia kell | BR-03 |
| PAR-002 | Több tétel, eltérő VAT/admin VAT, fix admin díj | Minden sor és összeg ToEven kerekítéssel egyezik | Automatizált többkulcsos és fix díjas mátrix; referencia kell | BR-03 |
| PAR-003 | Előleg, jóváírás, OOP, kártérítés, negatív ár | Elfogadás/elutasítás és előjel mezőnként egyezik | Minden tételtípus és negatív előjel automatizált; referencia kell | BR-03 |
| PAR-004 | Több pénznem és dátumozott árfolyam | A megfelelő cég utolsó érvényes árfolyama, HUF érték és exportösszeg egyezik | Forrás-/célpénznem és kerekítés automatizált; külső árfolyam/referencia BR-08 | BR-03/08 |
| PAR-005 | Szabály hóvége, február, szökőév, negyedév | A következő dátumok az elfogadott régi naptárszabály szerint egyeznek | Régi procedure hónapmodulója, hóvége, szökőév és évváltás automatizált; referencia kell | BR-03 |
| PAR-006 | Régebben engedélyezett szabály generálása | A generálási szolgáltatási időszak és visszapótlás DEC-007/008 szerint, duplikáció nélkül készül | Érvényesség és duplikáció automatizált; DEC-007/008 döntés kell | BR-03/10 |
| PAR-007 | Ugyanaz a generálási batch kétszer / újraindítás után | Második futás 0 új számlát hoz létre | Automatizált SQLite és dev2 | BR-10 |
| PAR-008 | Szabály létrehozása korábbi számla nélkül | Teljes fejléc/tétel menthető, előnézet és generálás működik | Hiányzik | BR-02 |
| PAR-009 | Szabály sablonból, Fixed Invoice ki/be | Az elfogadott sablon vagy legutóbbi generált adat kerül felhasználásra | Automatizált részág; referencia kell | BR-02 |
| PAR-010 | Szabály időzített állapot, lejárat, archiválás | Státusz és érvényesség a megfelelő üzleti napon vált; generált szabály védett | Automatizált részág | BR-02 |
| PAR-011 | Számla névegyediség két cég, két user, archivált rekord | Ütközés pontosan a DEC-003-ban elfogadott hatókörben | Automatizált cég + ügyfél + aktív, normalizált névre és archivált újrahasználatra; DEC-003 üzleti döntés és valós ütközésriport kell | BR-05/12 |
| PAR-012 | Hasonló számla/duplikációs figyelmeztetés | A régi egyezési mezőkkel azonos jelöltek és figyelmeztetés jelenik meg | Régi periodikus/nem periodikus kulcs és figyelmeztetés automatizált; anonimizált referencia és DEC-004 elfogadás kell | BR-05 |
| PAR-013 | Lista felhasználó, cég és egyetlen job grant mellett | Csak az elérhető rekordok jelennek meg | Automatizált részág | BR-07 |
| PAR-014 | Több kiválasztott felelős: bármely job | A rekord akkor látszik, ha legalább egy kapcsolódó job megfelel | Döntés DEC-002 és referencia kell | BR-07 |
| PAR-015 | Több kiválasztott felelős: minden job | A rekord csak akkor látszik, ha minden kapcsolódó job megfelel | Döntés DEC-002 és referencia kell | BR-07 |
| PAR-016 | Other felelősszűrő Manager/Assistant és más szerepkörnél | A régi ID_Type/PMSA szerinti komplementer halmaz, üres/vegyes felelősökkel is egyezik | Automatizált policy; valós mapping kell | BR-07 |
| PAR-017 | Save As aktuális ügyféltörzzsel | Név/cím/adószám/nyelv/VAT frissül; postázási override és eredeti rekord megmarad | Automatizált és dev2 smoke | BR-05/08 |
| PAR-018 | Save As nem támogatott fizetési kóddal | Nem jön létre félkész másolat; a felhasználó egyértelmű hibát kap | Automatizált ismeretlen kódra; támogatási lista DEC-006 | BR-05/08 |
| PAR-019 | Mentés, frissítés és elavult verzió | Az elavult írás 409, a tárolt adat és audit nem sérül | Automatizált és dev2 smoke | BR-05 |
| PAR-020 | Mentés előtti és mentés utáni csatolmány, megszakítás | Nincs elveszett vagy más számlához rendelt fájl; limit és takarítás determinisztikus | Automatizált: atomi claim, validáció utáni megmaradás, tulajdonos, 24 órás lejárat, típus és 10 MB/20 fájl korlát; dev2 smoke sikeres | BR-05 |
| PAR-021 | Normál export egy és több céggel | Cégként külön 62 oszlopos fájl, helyes állapot, részhiba esetén teljes rollback | Automatizált új oldalon; tesztimport kell | BR-04 |
| PAR-022 | Exportdátum és teljesítési dátum | A forrásadat módosítása vagy pillanatképezése a DEC-001 döntéssel egyezik | Döntés és referencia kell | BR-04 |
| PAR-023 | Újraexport kijelöléssel és teljes visszaállítás | Eredeti fájl megmarad; csak kijelölt tételek változnak; fájl nélküli reset nem tölt le | Automatizált | BR-04 |
| PAR-024 | Export több automatikus böngészős letöltéssel | Minden céges fájl letöltési eseményt kap a támogatott böngészőkben | Egy fájl igazolt, második csak kézi link | BR-04/11 |
| PAR-025 | Ledger import kétszer ugyanazzal a külső bizonylattal | Állapot és dokumentumszám egyszer kerül rögzítésre, ismétlés idempotens | Automatizált és dev2 rollback smoke; IN-04 oda-vissza próba kell | BR-09 |
| PAR-026 | Külső PDF/bizonylat egyeztetés | Csak az adott céghez és bizonylathoz tartozó PDF érhető el; idegen fájl tiltott | Automatizált stabil ID/hash/cég/jogosultság és dev2; valós bizonylattárpróba kell | BR-09 |
| PAR-027 | E-mail queue siker, timeout, bizonytalan válasz, retry | Nincs kontrollálatlan dupla küldés; szolgáltatói azonosító és audit megmarad | Küldő adapter és sandbox kell | BR-10 |
| PAR-028 | Revert értesítés | A megfelelő címzettek, nyelv és sablon egyszer kerül sorba | Hiányzik | BR-10 |
| PAR-029 | 32 oszlopos riport üres, egy- és többtételes számlával | Sorok, dátumtípusok és összegek egyeznek; nincs képletinjektálás | Automatizált új oldalon; referencia kell | BR-06 |
| PAR-030 | Excel Pivot megnyitás és refresh | A Pivot forrása a teljes Data tartomány, összegek egyeznek és Excelben frissíthető | Hiányzik; tisztított sablon kell | BR-06 |
| PAR-031 | SeniorPlanning forecast resource és pénznem szerint | Időszak, actual/plan, árfolyam és összeg a külső tesztforrással egyezik | Adapter upsert/ismétlés/ütközés automatizált és dev2; IN-04 referencia kell | BR-06/09 |
| PAR-032 | Törzsadatszinkron ismételve, módosult és hibás sorral | Nincs duplikáció; módosítás/inaktiválás követhető; hibás sor elkülönül | Automatizált és dev2 rollback smoke; valós IN-04 forráspróba kell | BR-08 |
| PAR-033 | OIDC login/logout/lejárat/refresh és csoportmapping | A munkamenet és szerepkör helyes; lejárt/hibás token nem fér hozzá | Offline JWT, aktív státusz, csoportmapping és többértelmű szerep automatizált; élő céges IdP kell | BR-07 |
| PAR-034 | Jogosulatlan számla, export és attachment URL | 403/404, tartalom és metaadat nem szivárog | Hat szerepkörös API-mátrix és idegen cég/attachment automatizált; vállalati UI-próba kell | BR-07 |
| PAR-035 | Offline import kétszer ugyanazzal a csomaggal | Stabil régi–új ID, nincs duplikáció; darabszám/összeg/hash egyezik | Importáló és anonimizált csomag kell | BR-12 |
| PAR-036 | UI képernyőpár minden útvonalon és szerepkörrel | Elrendezés, felirat, modal, ikon, billentyű és workflow észrevehetetlenül egyezik | Részleges; referencia-képek és böngészőlista kell | BR-11 |
| PAR-037 | Párhuzamos mentés, export, generálás több app példánnyal | Nincs elveszett írás, dupla export/generálás; hiba diagnosztizálható | Egyrekordos concurrency tesztelt; load kell | BR-10/13 |
| PAR-038 | Restore és teljes próbaátállás | Import/egyeztetés után a rollback és ismételt előreállás reprodukálható | Környezet és runbook-próba kell | BR-13/14 |

Pénzügyi, export- és riportparitás csak akkor kerülhet „igazolt” állapotba, ha ugyanahhoz az anonimizált bemenethez rendelkezésre áll a régi rendszerből származó elvárt eredmény, és az összevetés eltérés nélkül vagy jóváhagyott eltéréssel lefutott.
