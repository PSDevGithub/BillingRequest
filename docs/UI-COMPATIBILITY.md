# UI-azonosság: referencia és nyitott eltérések

A cél az eredeti felület és munkafolyamat megőrzése Blazorban. A jelenlegi állapot közelebb került ehhez, de még nem igazoltan pixelazonos és nem tekinthető teljes kiváltásnak.

## Felhasznált referenciák

Csak olvasott forrás: `BillingRequestFormClient/src/app` HTML/SCSS/TypeScript, az eredeti logó és az `Invoice calendar & Billing request - User manual_2025 04 29.pdf`. A kézikönyv kiválasztott oldalai a workspace `tmp/pdfs` könyvtárában lettek renderelve összehasonlításhoz.

A másolt SCSS a `src/BillingRequest.Client.WebAssembly/Styles/Legacy` könyvtárban van; a Blazor adaptációk az `app.css` fájlban, a lefordított régi stílus a `legacy.css` fájlban. Az Angular/Material futtatókörnyezet nincs betöltve. A logó, kézikönyv, Bootstrap 4.6.1 CSS és Font Awesome Free 5.0.13 WOFF2 betűk helyi statikus fájlok. A vendor fájlok szerzői/licencfejlécei megmaradtak (Bootstrap: MIT; Font Awesome: a mellékelt fejléc szerinti kód MIT, font SIL OFL, ikon CC BY).

## Átvezetett képernyők és viselkedések

- Form List: eredeti oszloprend, angol feliratok, szűrősor, lapozás, jobb oldali menü; valódi határidő és InvoiceType értékek.
- Form editor: Vendor & Form, Customer, Billing details, Items, Admin fee calculator, Fix admin fees, Senior Planning Forecast, Total és History szekciók; régi mezőosztályok, kapcsolók, ügyfél/job/resource/VAT keresők; több e-mail-cím és `Send Email Centrally`; Connected Forms; automatikus szerveroldali összegelőnézet; számított dátumok; szerepkör szerint látható szerkesztőműveletek. A külön „Admin cost” szekció nem része az eredeti felületnek; az admin összesítő mezők az Invoice Body végén vannak.
- Rule List/Rule Editor: örökölt oszlopok, önálló vagy alap számlából induló szabály, ügyfél/job/felelős/tétel mezők, Fixed Invoice, gyakoriság és határidőjelző, következő dátumok, Save As, generált számlalinkek és történet. Mentetlen mező- vagy időzített állapotváltozás elhagyása megerősítést kér; sikertelen mentés után is megmarad a védelem.
- Post List/Email List: kompakt táblák, szűrés, lapozás, kijelölés. E-mail sorba állítás jelenleg előkészítés, nem kézbesítés.
- Revert Export: régi párbeszédszerkezet, fájlnévkeresés, indoklás és tételenkénti újraexport.
- Reporting: From Date és Get Report, egyéves mesterséges korlát nélkül.
- Post List: az eredeti Recipient, Recipient Person, Address, NOA és Post State oszlopokkal, a régi szűrőkkel és a már postázott sorok újrakijelölési védelmével.
- Email List: az eredeti oszlop- és szűrőfeliratokkal; a legutóbbi kézbesítési állapot látható, a Sent sor nem jelölhető újra.
- Rule List: az eredeti, alapból bekapcsolt Enabled szűrővel.

## Fennmaradó, konkrét eltérések

A 2026-10-07-i nyolc képes Form Editor összevetés alapján a storno gombsor, readonly fejléc, Customer, központi e-mail, Connected Forms, Invoice Body, Senior Planning, Total és nyomtatási stílus korrekciója elkészült. A 157109-es dev2 történeti minta 1920×1000-es helyi böngészőben ellenőrzött; a vállalati böngészős/felhasználói pixel-elfogadás továbbra is IN-06 része.

1. A Material dátumválasztók, selectek, egyes validációs és megerősítő párbeszédek natív Blazor/HTML vezérlőkkel adják ugyanazt a munkafolyamatot. Helyi képernyő-összevetés és 1366×768/1920×1080 próba készült; a végleges vállalati böngésző- és pixelazonossági elfogadás IN-06-ra vár. Részletek: [BR-11 jegyzőkönyv](BR-11-UI-PARITY.md).
2. A „Filter responsibles” már a jobtörzs Manager/Regional Manager vagy Senior/Invoice Responsible azonosítóira szűr, a fix adminjobokat is beleértve. Névkereső, többválasztós jelölők, Apply Filter, Select All és narancssárga kiválasztásjelzés elkészült mind a négy listán. A vállalati felelősadatok importja és az ID_Type/PMSA hitelesítési claim-megfeleltetés még szükséges; az új szerepkörök szerinti alapértelmezés nem helyettesíti a régi besorolást. A régi szerepkörfüggő Other viselkedés külön szerveroldali jelzőből működik.
3. A Form List Load gomb már a ledger/PDF/SeniorPlanning betöltést futtatja és frissíti a listát. A valós Navision/Synapse/PS/SeniorPlanning végponttal végzett vállalati próba és az admin/tervezési kiegészítő oldalak teljes vizuális azonossága még hiányzik.
4. Az önálló szabály és a számlából induló pillanatkép, valamint a jobfelelős-mezők elkészültek. A Status/From mezők időzített állapotot mentenek, a naptárkezdés megőrzésével. Már generált szabályon a Delete nem jelenik meg, és szerveroldalon is tiltott. A naptármezők változtatása frissíti a mai dátumtól számolt előnézetet. A teljes régi képernyővel végzett pixelazonossági összevetés BR-11-ben marad.
5. A 2026-09-26-i felhasználói form-editor képpár alapján javítva: aláhúzás nélküli readonly customer mezők; címenkénti e-mail sorok vesszős legacy adathoz is; névvel feloldott Created by; Not invoiced és parent rule; teljes admin fee calculator és fix admin fee mezősor. Az automatizált és dev2 ellenőrzés kész, a végső vállalati böngészős képi elfogadás nyitott.
5. A riport Data lapja 32 örökölt oszlopot ad, a százalékos és fix admin díjakat job/budget szerinti `admincost` sorokkal. A G/H/I/K/L/R oszlopok valódi Excel-dátumok, yyyy.mm.dd formátummal; a hiányzó dátumok üresek. Az AD/AE/AF oszlopok #,##0 megjelenítést kapnak, a tárolt pontosság megőrzésével. A tisztított Pivot a régi Job/Description/PERIOD/ConvertedNetAmount elrendezést és stílust követi, a teljes Data tartományra frissül. Régi céges cache-adat, egyéni XML és személyes metaadat nincs benne. A kézi Excel desktop és golden-master átvétel még szükséges.
6. Save As az aktuális mezőket másolja, külön névmegadó dialógussal a read-only számlákon is. A cég és ügyfélkód alapján megtalált aktuális törzsből frissül a név, bejegyzett cím/irányítószám, nyelv, áfacsoport, két adószám és fizetési napérték. A postázási felülírások és a rögzített határidő megmaradnak; az eredeti számla változatlan. Hiányzó ügyféltörzs esetén a másolt adatok megmaradnak; nem üres, ismeretlen fizetési feltétel 422-es hibát ad. Ez az utóbbi szigorítás és a cégenkénti keresés eltér a régi, csak PS ügyféllistát bejáró kódtól; üzleti átvétel szükséges.
7. A mentés előtti csatolmányfeltöltés a meglévő csatolmányblokk megjelenését követi; a fájlok 24 órás, felhasználóhoz kötött ideiglenes tárolóból a számlával egy tranzakcióban kerülnek végleges helyre. A régi `Similar form exist with these settings!` figyelmeztetés az eredeti egyezési kulccsal a teljesítési dátum, illetve az időszakmezők mellett jelenik meg. A mentetlen módosítások és draft fájlok elhagyása megerősítést kér. A teljes szerepkör-/státuszmátrix böngészős és pixelazonossági ellenőrzése BR-07/11-ben marad. Többcéges export cégenként külön fájllal és közös tranzakcióval készül; sikeres export és fájlt létrehozó újraexport után automatikus letöltés indul, a kézi linkek megmaradnak. A böngésző többfájlos letöltési korlátozása továbbra is érvényes; annak feloldását az alkalmazás nem végzi el. Jóváhagyáskor a módosított űrlap és státusz közösen mentődik.
8. A hiányzó külső integrációk miatt a teljes felhasználói folyamat azonossága még nem bizonyítható. A backendben szándékosan elutasított merge export sincs kész.

Az eredeti forrás és az új kód közötti funkciótérképet a [MIGRATION.md](MIGRATION.md) tartalmazza; a ténylegesen lefutott próbákat a [VERIFICATION.md](VERIFICATION.md).

