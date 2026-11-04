# Rule Editor hiány- és validációaudit

Audit dátuma: 2026-10-04  
Állapot: forrásalapú audit elkészült; BR-11-RULE-01 alkalmazás- és sémarésze megvalósítva, külső legacy adatbizonyítéka és üzleti elfogadása nyitott

## Cél és vizsgált források

Az audit az új Blazor Rule Editor teljes viselkedését vetette össze a régi Angular klienssel, a régi WCF szolgáltatással és a régi adatmodellel. A vizsgálat kiterjedt a létrehozásra, módosításra, másolásra, státuszkezelésre, sablonválasztásra, jobokra, generálásra, előnézetre, jogosultságra, auditra és migrációra.

Közvetlen referenciák:

- új kliens: `src/BillingRequest.Client/Components/Pages/RuleEditor.razor`, `Rules.razor`, `InvoiceTemplateLookup.razor`;
- új üzleti réteg: `src/BillingRequest.Application/BillingService.cs`, `OperationsService.cs`;
- új domain: `RecurrencePolicy.cs`, `LegacyCalendarPolicy.cs`, `InvoicePolicy.cs`;
- új perzisztencia és import: `EfBillingStore.cs`, `LegacySourceExporter.cs`, `LegacyImporter.cs`;
- régi kliens: `BillingRequestFormClient/src/app/rule-editor/*`;
- régi szolgáltatás és adatmodell: `BillingRequestService/Server/SAjax.svc.cs`, `tbl_RuleHeader`, `tbl_RuleBody`, `tbl_RuleBodyHistory` és `sp_CreateInvoiceFromRule`.

Az éles adatbázishoz nem történt kapcsolódás. A régi forrásmappák kizárólag olvasási referenciák voltak. A jelen audit nem módosított alkalmazáskódot, sémát vagy adatot.

## Ami jelenleg megvan

Az új megoldásban működik az önálló szabály létrehozása, a számlából induló szabály, a szabálylista, a státusz időzítése, a következő dátumok előnézete, a generált számlák hivatkozása, a verzióütközés, a törlésvédelem, az alap audit és a szerepkörös API-védelem. A naptári algoritmust, a hónapmodulót, hóvégi eseteket és a kilencnapos háttér-visszapótlási korlátot automatizált tesztek fedik.

Ezek a korábbi BR-02/BR-03 ellenőrzések valós eredményei, de nem igazolják a Rule Editor mezőszintű, migrációs és régi UI-folyamat szerinti teljességét. A mély összevetés az alábbi hiányokat tárta fel.

## P0 – adatot vagy generált számlát hibásan befolyásoló hiányok

| ID | Hiány | Bizonyíték és hatás | Szükséges javítás |
|---|---|---|---|
| RE-001 | A bal oldali Save közvetlenül hívja a mentést, így megkerüli az `EditForm` validációját. A `RuleInput.Invoice` összetett objektum mezőinek rekurzív kliensvalidációja sincs biztosítva. | A markup `OnValidSubmit="Save"` mellett külön `@onclick="Save"` utat tart fenn. Hibás vagy hiányos beágyazott számlaadat csak későn, általános szerverhibaként jelenhet meg. | Egyetlen `EditContext`-alapú műveleti kapu, rekurzív validáció, mezőhöz kötött hibák és első hibára fókusz; API-s validáció változatlanul kötelező. |
| RE-002 | Az új modell a szabály job-tagságát és a számlasablon tételeit ugyanabban az `Invoice.Lines` listában kezeli. | A régi rendszerben `tbl_RuleBody` külön tárolta a jobokat, a generáló eljárás pedig ezekhez választott tételeket az alap- vagy legutóbbi számlából. Az új szerkesztőben a job törlése számlatételt töröl, azonos job több tétele pedig többszörös jobként jelenik meg. A lezárt és obsolete tagság sem reprezentálható. | Külön Rule Job entitás, érvényesség/obsolete előzmény és külön számla-blueprint. A generálás ennek metszetéből épüljön fel, regresszióval többsoros jobra, lezárt jobra és nem fix szabályra. |
| RE-003 | A régi szabályok importja nem olvassa a `tbl_RuleBody` és `tbl_RuleBodyHistory` tartalmát. | A `LegacySourceInspector` számolja a táblát, de a `LegacySourceExporter.ExportRules` csak fejlécet, státuszt és sablonhivatkozást exportál. Így a dev2-re került 2 035 szabály job-köre és jobtörténete nincs forráshűen migrálva. | Read-only offline export bővítése, idempotens céloldali backfill, darabszám/hash/árva-egyeztetés és mintás forrás–cél kontroll. Külső adatbizonyítékig ez nem jelölhető késznek. |
| RE-004 | A Rule Editor nem számolja újra a szabály CH/NCH típusát a kiválasztott jobokból. | A régi kliens mentéskor `RuleType = NCH`, ha bármely job Non Chargeable. Az új editor csak jobkódot ír, miközben a Rule List és a generált számla az elrejtett `Invoice.InvoiceType` értékét használja. | Aktív, céghez tartozó jobkategóriából szerveroldali RuleType-számítás; a kliens csak kijelzi. Teszt vegyes, csak NCH és csak CH jobokra. |
| RE-005 | Az önálló szabály számla-blueprintje hiányos. | A szerződésben és a generálásban szereplő tételtípus, admin százalék, budget, tételpénznem/árfolyam, merge group, fix admin díjak, fizetési kód és több számlafejléc-adat nem szerkeszthető. Új szabálynál ezek rejtett alapértékei kerülnek a generált számlába. | A régi működéshez szükséges teljes blueprint szerkesztése vagy üzletileg jóváhagyott, látható és szerveroldali default-szabályok. Az Invoice Editor közös komponenseit kell újrahasználni. |
| RE-006 | A szerver nem ellenőrzi teljesen, hogy a customer, job, resource, VAT, unit, budget és payment term aktív, a kiválasztott céghez tartozó törzsadat-e. Cégváltáskor a kliens a függő értékeket sem üríti. | Kézzel küldött vagy korábban betöltött idegen/inaktív kód menthető; a későbbi generálás hibás törzsadatot örökölhet. | Ugyanaz a szerveroldali törzsadat-kapu, mint a Form Editornál; cégváltáskor függő mezők törlése és célzott lookup-újratöltés. |
| RE-007 | A Save As nem a képernyő aktuális állapotát másolja. | A kliens csak nevet és verziót küld; a szerver a már perzisztált szabályt klónozza. A még el nem mentett job-, dátum-, státusz-, customer- vagy blueprint-változások csendben elvesznek. A régi Save As az aktuális formértékeket mentette új azonosítóval. | A validált aktuális snapshotot küldő másolás, új névvel és inaktív kezdőállapottal; regresszió nem mentett módosításokra. |

## P1 – workflow-, ellenőrzési és felületi paritáshiányok

| ID | Hiány | Elvárt irány |
|---|---|---|
| RE-008 | Az új generált számlanév csak `szabálynév_dátum`; a régi név a frequency és deadline megnevezést is tartalmazta. | A pontos régi névformátum visszaállítása vagy kifejezett üzleti döntés és ütközésvizsgálat. |
| RE-009 | A Base Invoice Header kereső általános számlalistából választ, ezért olyan generált vagy állapotú számlát is felajánlhat, amelyet mentéskor a szerver elutasít. | Külön, szabályhoz használható sablonlekérdezés, ugyanazzal a jogosultság- és állapotszabállyal, mint a mentés. |
| RE-010 | A sablon kiválasztása azonnal és megerősítés nélkül lecseréli a teljes blueprintet. Nincs vendor/customer eltérésjelzés és visszaállítás. | Régi megerősítő dialógus, cancel esetén az előző érték visszaállítása, valamint customer/vendor eltérés figyelmeztetés. |
| RE-011 | A customerből származó registered address, tax, EU tax, language és VAT posting group szerkeszthető mezőnek látszik és felülírható. | Customer kiválasztásból származó readonly kijelzés; customer-váltáskor egységes frissítés. |
| RE-012 | A Payment Term napok száma szabad numerikus mező, miközben a régi felület és a Form Editor kódos, törzsadatból választott payment termet használ. | Aktív, cégfüggő Payment Term lookup; a napérték ebből számolódjon. |
| RE-013 | A státuszváltás auditoka fix szöveg, nincs felhasználói ok. Disabled választáskor a From dátum nem áll automatikusan a régi szabály szerint, és a mező sem válik readonlyvá. | Látható státuszfolyamat, kötelező/értelmes ok, régi Enabled/Disabled dátumviselkedés, effektív és következő státusz egyértelmű kijelzése. |
| RE-014 | Mentés előtt nincs visszapótlási előnézet és figyelmeztetés arra, hány múltbeli számla készülne. | A háttérgenerálás kilencnapos korlátját figyelembe vevő dry-run lista és megerősítés. Az azonnali vagy háttérgenerálás módját DEC-008 szerint kell lezárni. |
| RE-015 | A Save folyamatosan látszik, nincs dirty-state szerinti „Save changes”, és a mentés/törlés/másolás megerősítése nem követi a régi folyamatot. | Dirty tracking, műveletenként megfelelő megerősítés, mentés utáni stabil állapot. |
| RE-016 | A lezárt jobok és az obsolete jobok külön blokkjai hiányoznak. | A külön Rule Job modell után readonly Closed Jobs és történeti Obsoleted Jobs blokkok, a régi eltávolítási szabályokkal. |
| RE-017 | A history nyers JSON snapshotot és technikai actor azonosítót mutat; a jobtörténet nincs külön. | Strukturált fejléc- és jobtörténet, feloldott felhasználónévvel, régi oszlopokkal. |
| RE-018 | Hiányzik a jobonkénti „nem te vagy a responsible” figyelmeztetés és a régi négy staff szerepkör „legalább egy saját job” ellenőrzése. | A BR-07 szigorúbb hozzáférésével egyeztetett, látható readiness/warning; a választott szabályt dokumentálni kell. |
| RE-019 | A nem látható generált számlák teljesen eltűnnek; a régi felület `Access denied` sort mutatott. | Biztonságos, metaadatot nem szivárogtató darabszám/helyőrző vagy kifejezett döntés a teljes elrejtésről. |
| RE-020 | A régi jobról indított új szabály útvonal és előkitöltés nincs az új kliensben. | Használat igazolása; ha élő folyamat, route és előkitöltés visszaállítása, egyébként dokumentált kivezetés. |

## Nyitott üzleti és architekturális döntések

| Döntés | Kérdés | Alapértelmezett javaslat |
|---|---|---|
| RE-D01 | Szabály módosításához elég legalább egy saját job, vagy minden jobhoz szerkesztési jog kell? | A BR-07 fail-closed, minden jobra kiterjedő szerveres szabály maradjon; a UI előre mutassa a hiányzó jogokat. |
| RE-D02 | A szabálynév egyediségének scope-ja customer vagy teljes company? | A régi customer+name szabályt kell alkalmazni, amíg üzleti döntés másként nem rendelkezik; kapcsolódó DEC-003. |
| RE-D03 | Aktiváláskor azonnal készüljenek el a múltbeli számlák, vagy csak háttérfolyamatban? | A kilencnapos biztonsági korlát maradjon, de mentés előtt legyen pontos dry-run; kapcsolódó DEC-008. |
| RE-D04 | Egy standalone szabály teljes számlát szerkeszthet, vagy kötelező alap-számlából indulnia? | A már vállalt standalone életciklus miatt teljes, közös Invoice Editor blueprint-komponens javasolt. |
| RE-D05 | Vendor/customer eltérhet az alap-számlától? | Figyelmeztetés és tudatos megerősítés; kapcsolódó DEC-010. |
| RE-D06 | A hozzáférés nélküli generált számla darabszáma megjelenhet-e? | Csak biztonsági felülvizsgálat után; addig a jelenlegi teljes elrejtés maradjon. |
| RE-D07 | A régi generált számlanév külső szerződés-e? | Kompatibilitási követelményként kezelendő, amíg export/keresés/üzleti elfogadás nem bizonyítja az ellenkezőjét. |

## Javasolt végrehajtási sorrend

| Csomag | Tartalom | Elfogadási minimum |
|---|---|---|
| BR-11-RULE-01 | Külön Rule Job modell, `tbl_RuleBody` és history offline backfill, CH/NCH számítás, generálási job-szűrés és régi névformátum | Két provider migráció, idempotens dev2 backfill, forrás–cél darabszám/hash, többsoros/lezárt/obsolete/NCH regresszió, rollback smoke |
| BR-11-RULE-02 | Egységes kliens- és szervervalidáció, cégfüggő master-data integritás, cégváltási reset | Direkt API és UI tesztek minden törzsadatra; hibás payload nem menthető |
| BR-11-RULE-03 | Teljes számla-blueprint és Payment Term paritás | Új standalone és template-alapú szabályból generált számla mező- és pénzügyi egyezése |
| BR-11-RULE-04 | Save As snapshot, templateválasztás, mismatch warning, dirty state és megerősítések | Nem mentett változások másolási regressziója és böngészős folyamatpróba |
| BR-11-RULE-05 | Státusz, catch-up dry-run, audit és strukturált history | Státuszdátum/ok, effektív állapot, visszapótlási lista és fejléc/job history teszt |
| BR-11-RULE-06 | Closed/obsolete blokkok, responsible warning, hozzáférési megjelenítés, job route és végső CSS-paritás | Régi/új képpár, hat szerepkörös böngészős mátrix és üzleti elfogadás |

## Ellenőrzési állapot

- **BR-11-RULE-01 (2026-10-04):** RE-002, RE-004 és RE-008 megvalósítva és automatizáltan ellenőrizve. RE-003 export/import kódja elkészült; dev2-n a jelenlegi template-adatokból 2 284 kompatibilitási Rule Job és history sor jött létre, 272 szabály job nélkül maradt. A tiltott régi adatbázishoz nem történt kapcsolódás, ezért a `tbl_RuleBody`/history pontos darabszám-, hash- és mintakontrollja továbbra is nyitott.
- A generálási regresszió igazolja a többsoros jobot, az obsolete job eltávolítását, az újra aktivált job blueprint fallbackjét, a régi névformátumot és az NCH job szerveroldali típusát. Az offline importer külön job- és history rekordot tölt.
- Aktuális eredmény: **226/226 teszt**, Release build **0 hiba/0 figyelmeztetés**, mindkét provider `has-pending-model-changes` ellenőrzése tiszta, dev2-n nincs függő migráció és a teljes rollback smoke sikeres.

- Audit előtti és utáni változatlan baseline: `dotnet test BillingRequest.sln -c Release --no-restore` → **224/224 sikeres**.
- Az audit nem futtatott dev2 vagy külső rendszer lekérdezést, nem írt adatbázist, és nem módosította a futó alkalmazást.
- A BR-02 korábbi „ellenőrzött” jelölése az akkor implementált életciklusra és tesztesetekre érvényes. A `tbl_RuleBody`-migráció és a külön job/blueprint szemantika most feltárt hiánya miatt a teljes régi Rule Editor kiváltás üzletileg és adatmigrációsan még nem tekinthető késznek.
