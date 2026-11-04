# Form Editor hiány- és validációaudit

Dátum: 2026-10-03  
Állapot: audit elkészült; BR-11-FORM-01 megvalósítva és automatizáltan ellenőrizve, böngészős elfogadásra vár  
Terjedelem: a régi Angular `billing-form.component.html/.ts`, a közös validátorok, valamint az új Blazor kliens, szerződések, domain policy, alkalmazásszolgáltatás és regressziós tesztek összevetése.

## Eredmény

A Form Editor fő blokkjai már megvannak: fejléc és ügyféladatok, billing details, tételsorok, admin díjak, Senior Planning, Total, audit, Save As, státuszváltások, mentetlen módosítás figyelmeztetés és csatolmány-draft. A hátralévő problémák egy része azonban nem vizuális eltérés: közvetlen API-hívással vagy bizonyos állapotokban olyan adat is menthető, amelyet a régi kliens nem engedett volna.

Az alábbi `P0` elemeket a teljes kiváltás előtt kötelező javítani. A `P1` elemek működés- és felületparitási hiányok. A `D` jelű pontoknál a régi és az új viselkedés tudatosan eltérhet; ezeket üzleti döntés nélkül nem szabad egyik irányba sem átírni.

## Megvalósítási állapot

| Csomag | Lefedett pontok | Technikai állapot | Nyitott bizonyíték |
|---|---|---|---|
| BR-11-FORM-01 | FE-001, FE-002, FE-008, FE-009, FE-020 | Megvalósítva; tiszta Release build és 224/224 zöld teszt | Böngészős státusz-, hibamegjelenítés- és megerősítés-próba |
| BR-11-FORM-02…06 | Minden további FE és FE-D pont | Még nem indult | A csomagok saját elfogadási feltételei |

A BR-11-FORM-01 az utolsó érvényes kalkulációt hiba esetén megtartja, a mentő és jóváhagyó műveleteket közös validációs kapura tereli, a négy régi job-felelősi mező alapján megerősítést ad, és a `NotInvoiced` állapotban csak a státuszkapcsolót hagyja aktívan. Ez technikai megvalósítás; a felhasználói képi és folyamat-elfogadás külön nyitott.

## P0 — adat- és workflow-helyesség

| ID | Biztos eltérés | Jelenlegi hatás | Elvárt lezárás |
|---|---|---|---|
| FE-001 | A jobb oldali `Save`, `Approve` és `Submit` gombok közvetlen eseménykezelőt hívnak; nem az `EditForm` érvényes submit útján futnak. | A DataAnnotations kliensoldali kapuja és a mezőhibák nem vezérlik a műveletet. A szerver ugyan több hibát elutasít, de a felhasználó csak összesített HTTP-hibát kap. | Egységes `EditContext`, validálás minden mentő/státuszváltó művelet előtt, mezőszintű hiba és fókusz az első hibás mezőre. A szerver maradjon a végső kapu. |
| FE-002 | Generált `NotInvoiced` számlán a teljes `<fieldset>` engedélyeződik, mert `FieldsEnabled = Editable || CanToggleNotInvoiced`. | A felület minden mezőt szerkeszthetőnek mutat, miközben a státuszváltás csak a kapcsolót menti. Ez megtévesztő és módosításvesztést okozhat. | Ebben az állapotban kizárólag a `Not invoiced` kapcsoló legyen aktív; minden más mező és művelet readonly/tiltott. Böngészős regresszió szükséges. |
| FE-003 | A szerver nem ellenőrzi teljes körűen, hogy a Customer, Payment Term, Job, Resource, Unit, VAT, Budget és Country kód aktív, megfelelő céghez tartozó törzsadat-e. | Elavult vagy kézzel küldött payload nem létező kódokat menthet. A lookup önmagában nem adat-integritási védelem. | Szerveroldali, kötegelt törzsadat-validáció. Új/módosított rekordnál aktív és céghelyes hivatkozás kell; történeti inaktív kód olvasható maradjon, és a kompatibilitási szabály külön legyen tesztelve. |
| FE-004 | A resource ellenőrzése nem követi a régi `ContainsResCode` szabályt. A `ResourceCode=0`, nem létező resource, rossz job type vagy rossz `IncludedInAdminCost` kapcsolat menthető. | Hibás számlatétel és hibás Senior Planning/export alapadat jöhet létre. | NCH jobnál létező resource; chargeable `normal` sornál a job type-hoz tartozó, adminba bevont resource; `other fee` sornál a job type-hoz tartozó, adminba nem vont resource legyen kötelező. A UI lookup is erre szűrjön. |
| FE-005 | NCH sornál és fix admin sornál a Budget Code szerveroldalon nem kötelező és nincs tagságvizsgálat. Chargeable soron idegen budget is a payloadban maradhat. | Hibás vagy üres dimenzió kerülhet később az exportba. | NCH esetén kötelező, létező budget; chargeable esetben az elfogadott alapérték vagy üres/normalizált érték pontos szabálya. A `CL10101` és a régi `CL00101` közti eltérést adatreferenciával kell lezárni. |
| FE-006 | Cégváltáskor az új UI nem üríti és nem ellenőrzi újra a cégfüggő Customer, Payment Term, Job, Resource, VAT és kapcsolódó adatokat. | HU_PS adatok HU_AAPS/HU_TSPS számlán maradhatnak. | A régi `setVendor` viselkedésének megfelelő függőmező-törlés, új lookup-scope és szerveroldali cégkonzisztencia-ellenőrzés. |
| FE-007 | A régi `Send Email Centrally` üzleti állapot hiányzik a modellből. Az új felületen a címzettlista mindig látszik, üresen is menthető, a védett `PSInvoiceSending@ps-bpo.com` cím törölhető, kikapcsolt központi küldésnél nincs bejelentkezett felhasználói fallback. | A kézbesítési mód jelentése elveszett; Submit után eltérő címzettkör keletkezhet. | Külön perzisztált kapcsoló; bekapcsolva legalább egy érvényes címzett és a védett alapcím kezelése; kikapcsolva a régi felhasználói e-mail fallback; történeti migráció és e-mail-dispatch teszt. |

## P1 — működés- és felületparitás

| ID | Eltérés | Szükséges munka |
|---|---|---|
| FE-008 | Az Approve és Submit azonnal végrehajtódik. A régi kliens mindig megerősítést kért, és külön figyelmeztetett, ha a felhasználó egyik jobért sem felelős. | Megerősítő dialógus és a felelősségi eredmény megjelenítése. A jelenlegi szerveroldali hard access szabály gyengítése csak külön üzleti/jogosultsági döntéssel történhet. |
| FE-009 | A legacy mezőszintű hibaüzenetek nagy része hiányzik. | Kötelező/hibás Customer, Payment Term, Description, Service Period, Job, Resource, Merge, Measure, OIC, VAT, Quantity, Unit Price, Budget és admin díj mezők mellett az eredetivel egyező hibaállapot és szöveg. |
| FE-010 | A régi pontosvessző-tilalom nincs a Form Name, Recipient, Recipient Person, szolgáltatási leírás, Other Information és tételleírás mezőkön. | Közös domain validátor; a CSV/export csak második védelmi vonal legyen. |
| FE-011 | Az ad-hoc `Description` a régi rendszerben kötelező, nem lehetett csak whitespace, maximum 50 karakter és nem tartalmazhatott pontosvesszőt. Az új mező opcionális és 250 karakteres. | A régi szerződés visszaállítása, mezőszintű számlálóval és szerveroldali ellenőrzéssel. |
| FE-012 | Ügyfélválasztáskor az új kliens csak a recipient nevet és az összevont címet tölti. A régi kliens Country/City/Post Code/Address mezőket is külön másolta. | A törzsadatszerződés címmezőinek pontosítása és teljes recipient kitöltés. Az egyedi kézbesítési felülírás Save As során maradjon meg a dokumentált régi szabály szerint. |
| FE-013 | A meglévő űrlap Form Name mezője az új UI-ban módosítható; a régi szerkesztő a normál edit állapotban letiltotta, és átnevezésre a Save As folyamat szolgált. | Állapotfüggő readonly szabály és regresszió, vagy dokumentált üzleti döntés az átnevezés engedélyezéséről. |
| FE-014 | Az Exported/Completed admin nézetből hiányzik az `Export Name`, Completed + SendByPost esetben pedig a `Post State`. | Az Invoice DTO bővítése az exportcsomag nevével, valamint a két readonly fejlécmező és jogosultsági/láthatósági feltétel visszaállítása. |
| FE-015 | A Form Editor oldalsávból hiányzik a státuszfüggő `Post List` link. | A régi szerepkör- és státuszfeltétellel jelenjen meg. A globális User Manual már megvan a `MainLayout`-ban, ezért az nem hiány. |
| FE-016 | A Print gomb csak `window.print()` hívást végez. | A régi Print Configuration négy opciója (`Merge Rows`, magyar nyelv, státuszlog, postacím) és a külön nyomtatható számlanézet visszaállítandó. |
| FE-017 | A meglévő csatolmány ugyanabban az ablakban nyílik; a feltöltő nem jelzi a régi PDF-only/multiple szerződést. | Letöltés `target="_blank"`; elfogadott fájltípus és többes feltöltés viselkedésének lezárása, majd UI/API egységesítése. |
| FE-018 | A tételsor régi job-színjelölő sávja hiányzik. | A Senior Planninggel azonos, stabil job-színkód megjelenítése a sor elején. |
| FE-019 | A Customer lookup értéke a név, miközben az üzleti kulcs a kód. Az azonos nevű ügyfelek és a kézzel visszaírt név kezelése nincs egyértelműen lezárva. | A kiválasztott kód legyen a forrás; a név csak megjelenítés. Azonos nevű ügyfelekre és név/kód eltérésre teszt kell. |
| FE-020 | Az AutoPreview hibát elnyeli: hiba esetén eltűnnek a totals értékek, de a felhasználó nem kap konkrét mezőhibát. | A legutóbbi érvényes számítás kezelése és látható, mezőhöz kötött hiba; ne tűnjön el csendben a pénzügyi eredmény. |

## D — lezárandó üzleti eltérések

Ezeknél az új rendszer jelenlegi szabálya részben tudatos BR-03/BR-07 döntés lehet. Javítás előtt referenciaeset vagy tulajdonosi döntés szükséges.

| ID | Régi viselkedés | Új viselkedés | Döntés |
|---|---|---|---|
| FE-D01 | Unit Price nem lehetett nulla; HUF-ban csak egész érték; negatív értéket sem engedett a kliens. | Nulla és negatív ár, valamint HUF tizedes input is átmegy a tartományellenőrzésen; a negatív jóváírást BR-03 támogatja. | Tételtípusonként rögzíteni kell, mikor engedett nulla/negatív/tizedes ár. |
| FE-D02 | Fixed admin fee kötelező és pozitív volt. | Nulla és negatív összeg is megengedett. | Jóváírás/fix díj üzleti szabály. |
| FE-D03 | Admin Cost (%) egy konfigurált listából választható. | Bármely 0–100 közti szám beírható. | Engedélyezett százaléklista vagy szabad százalék. |
| FE-D04 | Advance tétel esetén a Due Date lehetett korábbi az Invoice Date-nél, máskor nem. | Minden esetben tiltott a korábbi Due Date. | Az advance kivétel szükségessége. |
| FE-D05 | A központi e-mail lista kijelzett korlátja 250 karakter volt. | Az új szerződés 500 karaktert és maximum 20 címet enged. | 250 vagy 500 karakter, illetve címzettmaximum. |
| FE-D06 | A régi csatolmányválasztó PDF-only és multiple volt. | Az API több fájltípust enged, a Blazor választó egyszerre egy fájlt vesz át. | Elfogadott fájltípusok és egyszerre feltölthető fájlok. |
| FE-D07 | A nem felelős jóváhagyó/submitáló figyelmeztetés után folytathatta. | A szerver job access ellenőrzése bizonyos szerepeknél blokkolhat. | A BR-07 jogosultsági szabály az irányadó; a régi warning csak akkor állítható vissza folytathatóként, ha ezt az adatgazda elfogadja. |

## Már meglévő, megtartandó ellenőrzések

- Cégek és pénznemek zárt listája; pozitív árfolyam és azonos pénznemnél 1-es árfolyam.
- 1–200 tétel, pozitív mennyiség, százalékok 0–100 között, damages/advance/admin tételtípus-specifikus számítási korlátok.
- Merge csoport 1–100, nem csökkenő és kihagyás nélküli sorrend; a migráció előtti csupa nulla történeti kompatibilitás.
- Periodikus számlán kötelező és rendezett szolgáltatási időszak; Senior Planning elfogadás Approve/Submit előtt.
- Egyedi formnév ügyfél és cég szerint, optimista verziókezelés, szerepkör- és jobhozzáférés, mentetlen módosítás figyelmeztetés.
- Save As ügyféltörzs-frissítés, számított Net/Converted Net/Gross és Total, tétel- és áfakerekítés, duplikációs jelzés.
- Új számla csatolmányainak 24 órás draftja és atomikus hozzárendelése, darab-/méretkorlát és szerveroldali tulajdonosellenőrzés.
- `Not invoiced` státuszváltás nem számolja újra a történeti pénzügyi pillanatképet.

## Javasolt végrehajtási sorrend

1. **BR-11-FORM-01 — állapot és validációs kapu:** FE-001, FE-002, FE-008, FE-009, FE-020.
2. **BR-11-FORM-02 — központi e-mail küldés:** FE-007 és FE-D05, történeti migrációval és BR-10 regresszióval.
3. **BR-11-FORM-03 — törzsadat-integritás:** FE-003–FE-006, FE-012, FE-019; kötegelt szerveroldali ellenőrzéssel.
4. **BR-11-FORM-04 — mező- és tételszabályok:** FE-010, FE-011 és FE-D01–FE-D04.
5. **BR-11-FORM-05 — megjelenítési/paritási maradék:** FE-013–FE-018 és FE-D06.
6. **BR-11-FORM-06 — böngészős elfogadás:** új/létező/generált/NotInvoiced/Approved/Submitted/Exported/Completed/Reverted státusz, minden szerepkör, három cég, CH/NCH, post/e-mail, periodikus/ad-hoc, csatolmány, Save As és print mátrix.

## Ellenőrzési minimum a javításokhoz

- Domain és API regresszió minden új szerveroldali kapura, közvetlen hibás payloadokkal is.
- Blazor komponens vagy Playwright teszt a gombok validációs kapujára és a státuszfüggő readonly mezőkre.
- Dev2-n csak visszagörgethető vagy read-only próba; e-mail teszt kizárólag a korábban engedélyezett címre.
- Képpáros ellenőrzés 1920×1080 nézetben a régi felülettel, külön a hosszú tételsorokra és hibás mezőkre.
- Az automatizáltan zöld, dev2-n igazolt és felhasználó által elfogadott állapot továbbra is külön jelölendő.

Aktuális regressziós állapot: `dotnet test BillingRequest.sln -c Release --no-build` — 224/224 sikeres, 0 sikertelen, 0 kihagyott. A BR-11-FORM-01 technikailag megoldott pontjait a fenti állapottábla jelöli; a többi hiány és a böngészős elfogadás nyitott.
