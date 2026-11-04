# BR-11 — UI- és munkafolyamat-azonossági jegyzőkönyv

Dátum: 2026-09-25

## Eredmény

A régi Angular sablonok és SCSS, a 2025.04.29-i felhasználói kézikönyv, valamint a jelenlegi Blazor képernyők tételes összevetése megtörtént. A vizsgálat során talált két, felhasználó számára látható listaeltérés javítva lett:

- a Post List ismét a régi `ID / Doc. No / Recipient / Recipient Person / Address / NOA / Post State` oszlopsort, szűrőket és kijelölhetőséget használja;
- a Rule List visszakapta az alapból bekapcsolt Enabled szűrőt.

Az Email List régi oszlop- és szűrőfeliratai külön szerződésbe kerültek. A Post Listhez szükséges címzett, postacím és csatolmányszám egyetlen számlalista-lekérdezésben érkezik; a csatolmányszám nem képernyőnkénti lekérdezéssorozatból készül. A már elküldött e-mail, illetve már postázott sor ismét nem jelölhető ki.

## Képernyőmátrix

| Képernyő | Régi referencia | Új bizonyíték | Ellenőrzött elemek | Eredmény |
|---|---|---|---|---|
| Form List | [kézikönyv](evidence/br11/old-form-list-manual.png) és `request-list.component.html` | [1366×768](evidence/br11/form-list-1366x768.png), [1920×1080](evidence/br11/form-list-1920x1080.png) | fejléc, oldalsáv, szűrők, oszloprend, rendezés, lapozás, kattintható Doc. No PDF-letöltés új ablakban, Edit/View, Export | automatizáltan és Business Central olvasási próbával ellenőrzött; friss böngészős elfogadás nyitott |
| Form editor | [kézikönyv](evidence/br11/old-form-editor-manual.png) és `billing-form.component.html` | [1366×768](evidence/br11/form-editor-1366x768.png), [alap nézet](evidence/br11/new-form-editor.png) | szekciók, mezőcsoportok, kapcsolók, dátumok, oldalsáv, összegblokkok, csatolmány és dialógusok forrásból | helyi böngészőben ellenőrzött |
| Rule List | [kézikönyv](evidence/br11/old-rule-list-manual.png) és `rule-list.component.html` | [1366×768](evidence/br11/rule-list-1366x768.png), [alap nézet](evidence/br11/new-rule-list.png) | oszloprend, szűrők, Enabled szűrő, rendezés, lapozás | helyi böngészőben ellenőrzött |
| Rule editor | [kézikönyv](evidence/br11/old-rule-editor-manual.png) és `rule-editor.component.html` | [alap nézet](evidence/br11/new-rule-editor.png) | Vendor & Rule, Customer, Data, Jobs, állapot, Save As/Delete, generált számlák, történet | helyi böngészőben ellenőrzött |
| Post List | `post-list.component.html` és régi SCSS | [alap nézet](evidence/br11/new-post-list.png), [1366×768](evidence/br11/post-list-1366x768.png) | címzett-, cím-, csatolmány- és postázási oszlopok, szűrők, kijelölés | javítva és ellenőrzött |
| Email List | `email-list.component.html` és régi SCSS | [alap nézet](evidence/br11/new-email-list.png) | oszloprend, e-mail állapot, szűrők, elküldött sor védelme | ellenőrzött |
| Reporting | `reporting.component.html` és régi SCSS | [alap nézet](evidence/br11/new-reporting.png) | From Date, Get Report, tiltott/engedélyezett gombállapot | ellenőrzött |

A kézikönyv régebbi képernyőképei kevesebb Form List oszlopot mutatnak, mint a rendelkezésre bocsátott végleges Angular forrás. Ilyenkor a tényleges régi forrás oszlopkészlete volt az elsődleges referencia.

## Folyamatpróbák

- Form Name szűrés valós helyi mintasoron: a találati sorok száma megfelelően egyre csökkent.
- Responsible szűrő: fókuszra megnyílt, Escape billentyűre bezárult.
- Reporting: dátum megadása után a Get Report gomb engedélyezetté vált.
- A listák üres adathalmazzal is megtartották a fejlécet, szűrősort és `0 - 0 of 0` lapozást.
- A fő nézetek 1366×768 és 1920×1080 méretű böngészőnézetben is használhatók; a jobb oldali műveletsáv és az alsó lapozás elérhető maradt.
- A mentetlen számla- és szabályűrlap NavigationLock védelme implementált és korábbi böngészős regresszióban igazolt. A mostani automatizálás a módosított szabályoldalon maradást visszaigazolta, a natív megerősítő párbeszéd tartalmát nem tudta külön eseményként kiolvasni.

## Automatizált ellenőrzés

- `Br11UiParityTests.InvoiceListCarriesLegacyPostListFieldsAndAttachmentCount`: a Post List mezői és összesített csatolmányszáma az API-listában megmarad.
- `Br11UiParityTests.DispatchPresentationMatchesLegacyEmailAndPostTables`: a két régi oszlopszerződés, állapotmegjelenítés és újrakijelölési védelem rögzített.
- Teljes eredmény: 188 sikeres .NET-teszt; JavaScript exportletöltési regresszió és BR-01 teljességi ellenőrzés sikeres; solution build 0 hiba, 0 figyelmeztetés.

## Nyitott külső elfogadás

A technikai BR-11 munka megvalósítva és helyi böngészőben ellenőrizve. Üzletileg még nem jelölhető elfogadottnak, mert az IN-06 szerinti támogatott vállalati böngészőlista, végleges felbontáslista, aktuális éles referencia-képek és kijelölt üzleti tesztelők nem állnak rendelkezésre. A céges OIDC-, szerepkör- és valós nagy adathalmazos átvétel a BR-07/BR-14 külső bizonyítékaival együtt zárható le.

Az összevetés nem nyitott kapcsolatot a régi vagy éles adatbázishoz. A böngészős próba kizárólag a helyi SQLite fejlesztői profilt használta; tartós próbaadatot nem hozott létre.

## 2026-09-26-i form-editor korrekció

A felhasználó aktuális régi/új képernyőpárja a korábbi általános ellenőrzésnél részletesebb eltéréseket mutatott. Javítva lett a readonly customer mezők megjelenése, a legacy vesszős e-mail lista sorbontása, a Created by profilnév, a generált számla Not invoiced kapcsolója és parent rule hivatkozása, továbbá az Admin Merge/összegblokk, az Admin fee calculator és a teljes fix admin sor. A 6-os legacy státusz `Not Invoiced`; a refaktor belső `Reverted` állapota külön értéket használ.

Az admin merge perzisztenciájához mindkét provider `InvoiceEditorParity` migrációja és az offline DDL frissült. A migráció a dev2 `BillingRequest_Refactoring` adatbázison lefutott, a visszagörgetett teljes SQL smoke sikeres. A kódoldali regresszió 203/203 zöld teszt. A mostani javítást a termékgazdának a megadott aktuális képpárral még vizuálisan el kell fogadnia; ezért a csomag státusza továbbra sem „Elfogadott”.

## 2026-09-27-i billing-details korrekció

A felhasználó új [régi](evidence/br11/old-billing-details-2026-09-27.png) és [javítás előtti új](evidence/br11/new-billing-details-before-fix-2026-09-27.png) képpárja alapján a számlázási blokk nemcsak vizuálisan, hanem viselkedésében is eltért. A Blazor oldal visszakapta a régi dátumformátumot és mezősorrendet, a Fixed Due Date kapcsolót, a kódos Payment Term lookupot, a kapcsoló szerinti Due Date szerkeszthetőséget, valamint a periodikus elszámolás szerint váltakozó Description vagy kötelező szolgáltatási időszak mezőket.

A `PaymentTermCode` külön perzisztált mező. A dev2 migráció után a régi adatbázissal végzett, csak olvasható teljes összevetés 67 211 számlán egy számladátum- és 947 payment-term kódeltérést talált; a célkorlátozott javítás után mind az öt ellenőrzött dátum/fizetési dimenzió 0 eltérést mutatott. A javító ismételt futása 0 módosítást végzett. A teljes automatizált eredmény 210/210 teszt és hibamentes Release build.

A mostani kliensmódosítás újraindított Debug példánnyal végzett böngészős összevetésre vár. Ezért a Form editor legutóbbi billing-details sora technikailag megvalósított és automatizáltan ellenőrzött, vizuálisan és üzletileg még nem elfogadott.

## 2026-09-30-i Invoice body és forecast korrekció

Az eredeti Angular tételsablon és `calculateTotals` alapján helyreállt a Gross Amo. oszlop, a három számított összeg readonly viselkedése, a Measure/VAT lookup, valamint az NCH job-kategóriához kötött Budget Code. A Total ismét áfakódonként mutatja a base, VAT és gross értékeket, majd a három végösszeget. A Senior Planning Forecast blokk a kötelezőmező-súgóval, job/resource összevetéssel, frissítéssel és perzisztált elfogadó kapcsolóval visszakerült.

A dev2 job-törzs kategóriái és a VAT lookup adatai igazoltak, de a dev2 `Forecasts` tábla jelenleg üres. A felület ezt külön hibaüzenetként mutatja; kitalált forecast-értéket nem jelenít meg. A valós Senior Planning adapter/szinkron és a friss böngészős képpár ezért külső ellenőrzésre vár. A kódoldali eredmény 211/211 teszt, hibamentes Release build, mindkét EF modellhez 0 függő változás és sikeres dev2 rollback smoke.
