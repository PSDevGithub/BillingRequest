# BillingRequest teljes kiváltási terv

**2026-11-04, BR-WASM-05:** a kliens a PSApps mintájára böngészős OIDC-t és közvetlen bearer API-hívásokat használ. A korábbi BFF/proxy/tokentár leírások történeti állapotok; aktuális telepítés: [STATIC-CLIENT-DEPLOYMENT](STATIC-CLIENT-DEPLOYMENT.md). Ez nem élesítési engedély.

Verzió: 1.0 · Készült: 2026-09-25 · Állapot: végrehajtásra előkészített terv.

Ez a dokumentum a hátralévő fejlesztés és átállás vezérfonala. A felhasználó csomagonként adja ki a munkát, például: **„Csinálhatod a BR-01-et.”** A terv elkészítése nem jelenti a csomagok elindítását. A soron következő feladatot és a készültséget a [WORK-QUEUE](WORK-QUEUE.md) tartalmazza.

## 1. Cél és teljesítési feltételek

2026-10-28-i felhasználói pontosítás: önálló Blazor WebAssembly kliens, szerveroldali .NET-függőség nélkül. A `Client.WebAssembly` statikus fájlcsomag; a régi `Client` host megszűnt, az OIDC és a BFF az API-ba került (`BR-WASM-02`, felváltja a BR-WASM-01 hostolását). Technikai és elfogadási állapot: WORK-QUEUE/VERIFICATION; telepítés: STATIC-CLIENT-DEPLOYMENT.

A régi Angular/WCF/SQL üzleti megoldás teljes kiváltása egy Visual Studio solutionben, strukturált .NET 10 szolgáltatással és Blazor felülettel. Az új adatbázis adatokat, kapcsolatokat, integritási korlátokat és indexeket tárol; üzleti számítás, workflow, generálás és integrációs vezérlés az alkalmazásban marad.

A „teljes” állapothoz együttesen kell:

1. Minden használatban lévő régi funkciónak legyen megfeleltetett, igazolt új megoldása; az elhagyott funkcióról legyen dokumentált üzleti döntés.
2. A régi és az új rendszer ugyanazon referenciaesetekre egyező számításokat, státuszokat, jogosultságokat és kimeneteket adjon. Minden eltérés legyen kivizsgált és elfogadott, ne implicit új szabály.
3. A képernyők és munkafolyamatok vizuálisan és működésben feleljenek meg az eredetinek. Ne maradjon fejlesztői helyettesítő képernyő a régi menüpont mögött.
4. A történeti adatok, csatolmányok és külső hivatkozások ellenőrizhetően átvihetők legyenek; ne induljanak újra régi pénzügyi vagy kézbesítési műveletek.
5. A tényleges céges bejelentkezés és minden szükséges integráció tesztkörnyezetben igazolt legyen.
6. Legyen kipróbált telepítés, megfigyelés, mentés/visszaállítás, átállási próba és jóváhagyott indulási döntés.

## 2. Bizonyított kiinduló állapot

- A solution, rétegek, API és Blazor működik. A legutóbbi teljes build 0 hibás/0 figyelmeztetéses; 142 .NET-teszt és a külön exportletöltési JavaScript-próba sikeres.
- Dev2 séma és migrációk működnek; 21 felhasználói tábla, 0 üzleti nézet/eljárás/függvény/trigger. Ez nem bizonyítja, hogy minden régi SQL üzleti viselkedés már átkerült.
- Számlafolyamatok, számítások, export/újraexport, szabálygenerálás, audit, törzsadatok, felelősszűrés, csatolmányok és riportok részben vagy nagyrészt elkészültek; a bizonyítékok terjedelme eltér.
- A tényleges e-mail-küldés nincs bekötve; az ütemezett generálás alapból kikapcsolt. Céges OIDC és külső rendszerek végpontjai nincsenek élőben végigtesztelve.
- Teljes adatimportáló nincs. Összevont export még elutasított; a tisztított, frissíthető Pivot elkészült, de Excel desktop és üzleti referencia-átvétele nyitott. Teljes UI-azonosság hiányzik. Az önálló szabályéletciklus a BR-02-ben elkészült.
- Automatikus egyfájlos újraexport-letöltés böngészőben sikeres; kétcéges exportnál csak egy automatikus esemény igazolt, a második kézi link működik.
- A 285 nyilvántartott régi forrás lenyomata változatlan. Teljes éles átvétel nem történt.

Források: [MIGRATION](MIGRATION.md), [UI-COMPATIBILITY](UI-COMPATIBILITY.md), [VERIFICATION](VERIFICATION.md), [CONFIGURATION](CONFIGURATION.md). A tesztszám nem készültségi százalék.

## 3. Végrehajtási rend

Állapotok: **Tervezett → Folyamatban → Megvalósítva → Ellenőrzött → Elfogadott**. Külső bemenetre váró rész külön „Várakozik” megjegyzést kap, a bizonyítottan kész részek megtartásával.

Egy csomag menete: meglévő kód és referenciák ellenőrzése; pontos eltéréslista; implementáció; szükséges migráció; célzott tesztek és érintett regressziók; UI-változásnál böngészős próba; dokumentáció és státusz frissítése. Adatmodell-változásnál mindkét provider migrációja és offline DDL-je frissül, az engedélyezett dev2 próbák visszagörgethető tesztadatokkal futnak.

Minden csomag bizonyítéka tartalmazza a változott viselkedést, tesztparancsot/eredményt, referenciaeseteket, ismert korlátokat és a következő függőséget. A build önmagában nem elfogadási bizonyíték. Az éles lépések előkészítése és azok végrehajtása külön munka.

## 4. Fejlesztési csomagok, ajánlott sorrendben

### BR-01 — Teljes funkcióleltár és egyezőségi tesztalap

**Feladat:** a meglévő 58 szolgáltatás/helper művelet és a SQL-leltár minden üzletileg releváns elemének megfeleltetése. Klienshívások, konfigurációk, időzített és külső folyamatok függőségeinek összegyűjtése. Tételes státusz: átvezetve, részleges, hiányzó, elhagyásra javasolt. Ne számoljuk teljesített funkciónak a puszta endpoint-létezést.

**Kimenet:** forráshelyekkel ellátott megfeleltetési mátrix; számozott tesztesetek és elvárt eredmények; nyitott döntések jegyzéke. Rögzítendő eltérések: exportdátum átírása, bármely/minden job láthatósága, névegyediség hatóköre, Other szűrés, Save As ügyfélfrissítés, nem támogatott fizetési kódok, generálási időszak és visszapótlás.

**Elfogadás:** minden leltározott elem besorolva, nincs gazdátlan hiány; döntést igénylő eltérés és hiányzó bizonyíték látható. Anonimizált minták hiányában a mátrix elkészülhet, de pénzügyi azonosság nem jelölhető igazoltnak.

### BR-02 — Önálló szabályok és teljes szabályéletciklus

**Függőség:** BR-01 szabályokra vonatkozó feltérképezése.

**Feladat:** korábbi számla nélküli szabály fejléce/tételei, ügyfél/job/felelős mezők, másolás és szerkesztési szabályok átvezetése. A tényleges szabályadat legyen önálló modell; ne rejtett, felhasználó számára láthatatlan számlával helyettesítsük. Sablonból létrehozás és meglévő sablonhivatkozások kompatibilis migrációja. Fixed Invoice, utolsó generált adat, időzített állapot, lejárat és törlésvédelem egységesítése.

**Elfogadás:** önálló és számlából létrehozott szabály egyaránt menthető/generálható; jogosultság, duplikációvédelem, audit és régi szabályok migrációja tesztelt. Böngészős teljes életciklus igazolt.

### BR-03 — Pénzügyi számítások és naptár teljes azonossága

**Függőség:** BR-01; BR-02 a szabálygenerálási esetekhez.

**Feladat:** normál/OOP/admin/előleg/jóváírás/kártérítés, több pénznem/áfa, fix díj, negatív ár, kerekítés és teljesítési dátum referencia-összevetése. MergeGroup üzleti szabályának rekonstruálása a forrásból és mintákból; a hiányos vagy kikommentezett kód nem elég bizonyíték. Hóvége, szökőév, évváltás, negyedév, érvényesség és elmaradt generálás tesztmátrixa.

**Elfogadás:** minden elfogadott referenciaeset sor- és fejlécszinten egyezik; minden eltérés magyarázott. Változó számításverzió mellett a történeti összegek nem számolódnak át észrevétlenül.

### BR-04 — Navision export és importálási szerződés

**Függőség:** BR-03; külső import igazolásához teszt Navision.

**Feladat:** összevont tételek, 62 oszlop, céges dimenziók, dátumok, szövegtördelés, pénznem és exportkerekítés. CSV karakterkészlet/határolás szabályainak lezárása. Újraexport, teljes visszaállítás és régi fájl megőrzése. Egy- és többfájlos letöltés vállalati böngészőkben; ha változtatás szükséges, a régi használatot követő megoldás kiválasztása, nem automatikus ZIP-formátumváltás.

**Elfogadás:** referenciafájlok szemantikus egyezése és sikeres tesztimport; külső dokumentumszám és összeg egyezik. Hiba nem hagy részleges csomagot/státuszt, újrapróba nem duplikál külső bizonylatot.

### BR-05 — Számlaűrlap hiányzó munkafolyamatai

**Függőség:** BR-01; pénzügyi validációkhoz BR-03.

**Feladat:** mentés előtti csatolmánykezelés, méret/darabszám/jogosultság; elhagyott feltöltések takarítása definiált ideiglenes tárolással. Duplikációs figyelmeztetések és névegyediség régi szabályai. Save As, jóváhagyás, visszaküldés, mezőtiltások, hibás mezők és mentetlen állapotok teljes folyamatának lezárása.

**Elfogadás:** félbeszakított mentésnél nincs elveszett vagy téves számlához rendelt csatolmány; hibás validáció nem törli a bevitelt; minden érintett státusz/szerepkör böngészőben tesztelt.

### BR-06 — Riport, Pivot és tervezési számítások

**Függőség:** BR-03 és megtisztított riportreferencia.

**Feladat:** 32 oszlop és admin-tételképzés lezárása; valódi Pivot munkalap, gyorsítótár és frissülő forrástartomány; régi megjelenés. KPI/budget/forecast képletek és SeniorPlanning-adatszerződés. Céges adatot tartalmazó sablon nem másolható át tisztítás nélkül.

**Elfogadás:** Data/Pivot összegek egyeznek a referenciával; üres és nagy riport működik; Excelben megnyitható/frissíthető; dátumok/számok típusai és képletbiztonság ellenőrzött. Külső SeniorPlanning-adapter a BR-09 része.

### BR-07 — Céges hitelesítés és jogosultsági megfeleltetés

**Függőség:** BR-01 döntései; élő próbához céges teszt app-regisztráció.

**Feladat:** OIDC login/logout/lejárat/frissítés; AD/céges csoport → szerepkör, ID_Type/PMSA → szűrés; cég/job/státusz szerinti olvasás/írás és letöltési jogok. Aktív és kilépett munkatársak kezelése. HTTPS origin/callback, proxy és többpéldányos munkamenet/key storage rendezése.

**Elfogadás:** pozitív és negatív szerepkörmátrix API-n és UI-n; jogosulatlan rekord, fájl és másik cég adata nem érhető el. A helyi fejlesztői admin nem helyettesíti a céges próbát.

### BR-08 — Törzsadat- és árfolyamszinkron

**Függőség:** BR-01 integrációs leltár, BR-07 jogosultsági adatmodell; tesztforrások.

**Feladat:** ügyfél, job, felelős, resource, VAT, fizetési feltétel, budget és árfolyam adapterei; cég szerinti azonosítás, változáskövetés, inaktiválás és hibajegyzék. Hiányzó referencia ne kapjon találgatott értéket. Szinkronfrissesség és újrapróbálás látható legyen.

**Elfogadás:** ismételt szinkron nem duplikál; hibás sorok elkülönülnek; történeti számla nem íródik át automatikusan. Kiesés és helyreállás tesztelt.

### BR-09 — Load, ledger, PDF/bizonylattár és SeniorPlanning adapterek

**Függőség:** BR-04, BR-06, BR-08; engedélyezett tesztvégpontok.

**Feladat:** a Load tényleges régi beolvasása, külső bizonylat-egyeztetés, PDF-hozzárendelés, tervezési adatcsere. Külső műveletenként stabil azonosító, timeout, részleges hiba, ismétlésvédelem és audit. Teszt/éles konfiguráció szétválasztása.

**Elfogadás:** tesztrendszerben oda-vissza egyeztetett dokumentumok; kétszeri import nem kétszeri teljesítés; idegen PDF nem csatolható; külső kiesés kezelhető. A Load már nem fejlesztői pótlóoldal.

### BR-10 — E-mail, értesítések és háttérfolyamatok

**Függőség:** BR-02/03 generálás, BR-07/09 címzés és bizonylatok; tesztküldő/sandbox címzett.

**Feladat:** tényleges küldő adapter, sorfoglalás/lease, retry/backoff, hibás üzenetek kezelése, szolgáltatói azonosító és állapotegyeztetés. Számlagenerálás versenyhelyzetben és hosszabb kiesés után. Több alkalmazáspéldány, leállítás közbeni munka és audit. Pontosan egyszeri küldés nem ígérhető olyan szolgáltatónál, amely nem támogat ismétlésvédelmet: bizonytalan kimenetel külön állapot/egyeztetést igényel.

**Elfogadás:** tesztcímzettekkel siker/hiba/timeout/újraindítás kipróbálva, nincs kontrollálatlan dupla generálás vagy küldés. Történeti import nem indít levelet. Éles címzetteknek küldés nem része a fejlesztési engedélynek.

### BR-11 — Teljes UI- és munkafolyamat-azonosság

**Függőség:** BR-02–10 felületi funkciói; referencia-képernyők és elfogadott böngésző/felbontáslista.

**Feladat:** összes lista, editor, kereső, dátumválasztó, modal, ikon, szöveg, sortörés, lapozás, billentyűkezelés és validáció összevetése. Szerepkörfüggő műveletek, hibás/üres/nagy adathalmaz, mentetlen változás, többfüles használat. Az összevetés korábban is kezdhető, a végső lezárás csak kész funkciókon történik.

**Elfogadás:** képernyőnkénti referencia/új képpár és folyamatjegyzőkönyv; nincs nyitott, észrevétlen kiváltást akadályozó eltérés. Eltérést csak kifejezett üzleti döntés fogadhat el.

### BR-12 — Offline adatimport és egyeztetés

**Függőség:** BR-01 leképezés; BR-02/03/07/08 végleges adatszerkezet; anonimizált konzisztens adatcsomag.

**Feladat:** dry-run/validálás, stabil régi–új azonosítótábla, újraindítható import, checkpoint, hibás sorok karanténja és importnapló. Törzsadatok/jogok → számlák/tételek → szabályok/hivatkozások → státusz/audit → export/ledger/kézbesítés → csatolmányok sorrendjét a tényleges körkörös kapcsolatokhoz kell igazítani. Ideiglenes hivatkozásfeloldás külön lépés; nem idegen kulcsok végleges kikapcsolása.

**Elfogadás:** ismételt import nem duplikál; forrássorszámok és külső azonosítók megmaradnak külön megfeleltetéssel. Cégenként/státuszonként/pénznemenként darabszám, mentett nettó/áfa/bruttó és csatolmányhash egyezik. Régi audit eredete jelölt; nincs utólag újraszámolt történet. A folyamat fájlból dolgozik, nem nyit éles kapcsolatot.

### BR-13 — Telepítés, üzemeltetés és terhelés

**Függőség:** BR-07/09/10 és kijelölt célkörnyezet.

**Feladat:** jóváhagyott teszttelepítés, HTTPS/reverse proxy/IIS vagy választott host, egészségellenőrzés, build/release csomag, konfiguráció/titoktároló, napló/riasztás, SQL index és lekérdezési teljesítmény, export/csatolmány memóriaigény. Aktuális localhost-kötések és production profil tudatos rendezése. Mentés/visszaállítás és adatok megőrzési/törlési eljárása. RPO/RTO és válaszidő célokat a gazdák adják meg, nem találjuk ki.

**Elfogadás:** dokumentált telepítés ismételhető, restore ténylegesen sikeres, elfogadott terhelést bír, párhuzamos mentés/import/generálás és lejárt bejelentkezés tesztelt. Titkok nem szerepelnek csomagban vagy naplóban.

**Részállapot, 2026-09-27:** a Form List szerveroldali lapozást, oszlopszűrést és rendezést használ, ezért induláskor csak az aktuális 50 sort kéri le. A Responsible szűrő megnyitása csak az érintett munkaszámokból képzett, egyedi felelőslistát tölti le; a kiválasztott felelős szerinti szűrés és lapozás is a szerveren történik, a böngésző nem tölti le a teljes számlaállományt. A szabály szerkesztő Base Invoice Header mezője 30 találatos szerveroldali kereső, a törzsadat-választók 30 találatos, 200 ms késleltetésű keresők. A számlaeditor egymástól független induló lekérései párhuzamosan futnak. Dev2 read-only mérés 65 667 aktív számla mellett: első 50 sor 353 ms, 30 találatos `HOLD` sablonkeresés 259 ms, 24 felelős opció előállítása 218 ms, egy 26 783 találatos felelősszűrés első 50 sora 3 498 ms. A teljes BR-13 terhelési, hostolási, restore- és párhuzamossági elfogadása továbbra is nyitott.

### BR-14 — Teljes próbaátállás és üzleti átvétel

**Függőség:** BR-01–13 ellenőrzött, a releváns külső próbák sikeresek.

**Feladat:** a [CUTOVER-RUNBOOK](CUTOVER-RUNBOOK.md) teljes szárazpróbája engedélyezett tesztkörnyezetben: adatzárás szimuláció, import, egyeztetés, üzleti forgatókönyvek, visszaállás, ismételt előreállás. Időmérés és hibajavítás.

**Elfogadás:** üzleti/pénzügyi/IT felelősök név szerint rögzített jóváhagyása; 0 nyitott kritikus pénzügyi, adatvesztési vagy jogosultsági hiba; vállalt kivételek írásban. A „tesztek zöldek” nem helyettesíti ezt.

### BR-15 — Éles átállási csomag, majd stabilizálás

**Függőség:** BR-14, konkrét időpont, felelősök és indulási döntés.

**Feladat:** verziózott telepítési csomag, végleges runbook, ellenőrzőlista, felelősi elérhetőségek és rollback pont összeállítása. Az éles végrehajtást jelen hozzáférési korlátok mellett az illetékes üzemeltető végzi. Utána egyeztetések, megfigyelés és hibajavítás; régi rendszer kivezetése csak elfogadott stabil működés és megőrzés után.

**Elfogadás:** runbook bizonyítékokkal kitöltött, első teljes számlázási ciklus egyeztetett, nincs elveszett vagy duplikált művelet; régi adatok elérhetősége és archiválási felelőssége rendezett.

## 5. Külső bemenetek és döntések

| Azonosító | Szükséges bemenet | Mikorra kell | Gazda szerepe |
|---|---|---|---|
| IN-01 | Anonimizált, egymással konzisztens törzs/számla/szabály/audit/export/csatolmány minta és elvárt kimenetek | BR-01 tesztalap, BR-03/04/06/12 lezárás | Üzleti + adatgazda |
| IN-02 | Szerepkör-, cég- és jobhozzáférési táblázat; régi ID_Type/PMSA jelentése | BR-07 | Üzleti + identitásgazda |
| IN-03 | Teszt OIDC-regisztráció, authority/audience/scope/callback és csoportmapping | BR-07 élő próba | Identitásgazda |
| IN-04 | Navision/Synapse/SeniorPlanning/bizonylattár végpont és adatszerződés | BR-04/08/09; a BC/Synapse és PS Intranet törzsforrás 2026-09-26-án technikailag igazolt, a többi végpont nyitott | Integrációs gazdák |
| IN-05 | Teszt levélküldő és kizárólag tesztcímzettek | BR-10 | Levelezési gazda |
| IN-06 | Támogatott böngésző, felbontás, referencia-képernyők és üzleti tesztelők | BR-11 | Termékgazda |
| IN-07 | Hostolás, terhelési számok, mentési/megőrzési követelmény, RPO/RTO | BR-13 | Üzemeltetés + adatgazda |
| IN-08 | Átállási ablak, felelősök, új írások utáni visszaállási döntés | BR-14/15 | Üzleti + üzemeltetési vezető |

Titkok védett helyi/szervezeti tárolóba kerüljenek. Szükséges adatot csak az érintett csomagnál kérünk; hiányzó bemenet mellett az önállóan elvégezhető előkészítés folytatható. Időbecslés BR-01 után adható; jelenleg nem áll rendelkezésre megalapozott teljes hátralévő óraszám.
