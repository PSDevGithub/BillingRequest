# Átállás és funkcióazonosság

## Kiinduló állapot és határok

Angular 6 kliens, WCF/EF szolgáltatás, 58 nyilvános szolgáltatás/helper művelet. A kapott SQL-export leltára: 36 tábla, 77 nézet, 48 függvény, 30 eljárás. A leltár nem futó adatbázis-lekérdezés és nem tartalmaz bizonyítottan minden SQL Agent jobot/külső függőséget.

Az eredeti források csak olvasva lettek, a SQL-export nem lett végrehajtva. A 285 nyilvántartott forrásfájl lenyomata az ellenőrzéskor változatlan. Régi kapcsolati titkok nincsenek átmásolva. A VPN csatlakoztatása után a dev2 refactoring adatbázis migrációi és SQL Server integrációs próbái sikeresek; a kitalált üzleti próbaadatok visszagörgetve.

## Funkciótérkép

2026-10-28: a felület Blazor WebAssemblyre állt át (`BR-WASM-01`). A szerveroldali UI-circuit függősége megszűnt; a C# üzleti validáció továbbra is az API-ban fut. A következő BR-WASM-02 lépésben a céges hitelesítés az API-ba került, a frontend kizárólag statikus fájlokból fut, és az új BFF HTTP-határ automatizált teszteket kapott. Ez nem zárja le a meglévő funkcionális/vizuális, integrációs és üzleti elfogadási hiányokat; a WASM-mal végzett teljes vállalati bejelentkezési próba külön nyitott.

| Régi terület | Új megvalósítás | Fennmaradó eltérés / ellenőrzés |
|---|---|---|
| SaveForm, GetForm, névellenőrzés, törlés | REST, Blazor, verziózás, aktív ügyfélhez kötött névegyediség, soft archive | DEC-003 üzleti elfogadása és teljes régi adatátállási leképezés szükséges |
| GetSimilarForms | Régi időszakos/nem időszakos egyezési kulcs, nem blokkoló figyelmeztetés | Anonimizált régi referencia és DEC-004 üzleti elfogadás szükséges |
| GetFormListHandler | Lapozás, keresés, szerepkör és job szerinti láthatóság | Céges user/staff mapping importja hiányzik |
| Státuszkezelés | WorkflowPolicy + audit, export/ledger külön művelet; visszavonáskor idempotens outbox értesítés | DEC-011 végleges érintetti címzés és sablonelfogadás hiányzik |
| Pénzügyi számítás | Decimal, ToEven, tételárfolyam, fix díj, külön admináfa, negatív ár | MergeGroup összevonás, előlegelszámolások és minden örökölt kerekítési variáns paritása nem igazolt |
| calculatePerfmDate | C# InvoicePolicy | Vizsgált négy régi dátumág tesztelt; üzleti átvétel szükséges |
| SpecifingInvoiceDayByRule | Külön LegacyCalendarPolicy és választható mód | Teljes SQL naptárfüggvény-készlet golden master összevetése hiányzik |
| Szabályok | Önálló saját fejléc/tételek, számlából pillanatkép, másolás, audit, időzített állapot, jobjogosultság, generált linkek és törlésvédelem | A kompatibilis új-sémás sablonszabály-migráció kész; a régi éles adatforrás teljes offline importja és jobfelelős importja BR-12/08 |
| Generálás | Idempotens, teljes batch tranzakció, árfolyam és időszak kezelése; többpéldányos adatbázis-lease és lejárat utáni helyreállás | Háttérütemező alapból kikapcsolva; teljes periódusparitás és BR-13 üzemi terhelés/leállítás ellenőrzése szükséges |
| Törzsadatok, árfolyam | Saját táblák, admin API/felület, dátum szerinti keresztárfolyam; forrásfüggetlen szinkronmag, változáskövetés, scope-alapú inaktiválás, hibakarantén, futási előzmény és JSON snapshot adapter | Valós Synapse/Navision/PS Intranet tesztadapter és IN-04 külső bizonyíték hiányzik |
| Navision export | 62 oszlopos XLSX és a régi Angular bájttáblájával kódolt CSV, cégenként külön fájl, minden csomag és státusz egy tranzakcióban | Merge és admindíjak helyben tesztelve. Történeti díjegyeztetés és külső tesztimport nyitott |
| CompleteForm / Load | Külső snapshot adapter, cég + külső azonosító validáció, stabil műveletazonosító, idempotens ledger-egyeztetés, részhiba és audit | Valós Synapse/Navision végpont és IN-04 oda-vissza próba hiányzik |
| SendMails/PostForm | Outbox; mindig az aktuális BillingRequest adatbázis `dbo.sendMails` Database Mail adaptere; lease, retry/backoff, `Failed`/`Uncertain`, egyeztetés és audit; .eml előnézet, postázásjelölés | Az eljárás nem ad vissza `mailitem_id`-t; végleges üzleti címzés nyitott |
| Csatolmányok | Mentés előtti, felhasználóhoz kötött 24 órás draft és atomi hozzárendelés; jogosultság, max. 10 MB, max. 20 fájl/igény, audit, SHA-256, letöltés | Régi állományok importja, külső bizonylat/PDF tár integráció hiányzik |
| Riport / SeniorPlanning | 32 oszlopos XLSX/Pivot és havi job/resource/pénznem forecast; stabil azonosítós SeniorPlanning adapter, forráseredet, retry és ütközésvédelem | Excel desktop/golden master és valós IN-04 SeniorPlanning referencia hiányzik |
| Hitelesítés | Validált JWT, fail-closed csoport-/aktív-státusz mapping, OIDC code+PKCE, szerveroldali refresh, többpéldányos titkosított session/key tár | Céges teszt app-regisztráció és élő login/refresh/proxy próba hiányzik |
| Adatbázis | Verziózott SQLite és SQL Server migráció; nincs üzleti SP/funkció/trigger | SQL Server migráció és visszagörgetett integrációs próba sikeres; teljes régi adatimport hiányzik |
| Régi cleanup/retention eljárások | Nem kerültek át automatikusan | Megőrzési szabály és jóváhagyott külön adminfolyamat szükséges |

## Számítási és működési részletek

A mentett számla a saját számítási eredményét és CalculationVersion értékét őrzi; státuszváltás és lekérdezés nem számolja újra. A BR-03-tól az új vagy szerkesztett rekord verziója `BR03-1`. A mennyiség pozitív, az egységár lehet negatív. A nettó a forráspénznem pontosságára kerekül, az átváltott nettó a kerekítetlen mennyiség × egységár értékből készül a célpénznem pontosságára. A tételpénznemtől eltérő fejlécpénznem esetén megadott árfolyam szükséges; a generálás a dátumig legutolsó rögzített árfolyamból számol, hiányzó adatot nem talál ki.

A generálás legfeljebb 9 napos visszapótlást és a CreateDaysBefore ablakot kezeli. FixedInvoice esetén mindig a szabály saját mentett számlapillanatképét használja; egyébként a korábbi nem archivált generált igény adatait, ennek hiányában a saját pillanatképet. A régi sablonhivatkozás csak kompatibilitási tartalék és eredetkapcsolat. Az időszakos modell a számlahónapot megelőző FrequencyMonths hónapot jelöli szolgáltatási időszaknak. Ez még nem bizonyítottan azonos minden régi szerződéstípussal.

A régi naptár külön mód, a kezdőhónaphoz igazodó új naptár külön mód. Régi adat nem válthat át automatikusan az új módra.

Exportkor a jóváhagyott dátumok megmaradnak; a régi kliens exportkor átállította a számla dátumát. A CSV elutasítja a pontosvesszőt/sortörést tartalmazó mezőt és a régi Angular bájttáblájában nem szereplő karaktert; az XLSX ilyen esetben használható. Az XLSX cellái szövegesek, nem végrehajtható képletek. A soronkénti exportkerekítés és a Navision által újraszámolt végösszegek összevetése még szükséges.

Finance/Administrator/Dispatch szerepkör globális olvasási hatókörű; más szerepkör saját létrehozott igényt vagy minden érintett jobra kapott jogosultsággal rendelkező igényt láthat. A módosítás minden érintett jobra írási jogot kér; admin kivétel. A job-hozzáférések kézi admin API-val kezelhetők. A job felelősi mezőit a BR-08 szinkronmag átveszi, de a vállalati személyforrás végleges szerződése és valós adapterpróbája még hiányzik.

## Az éles kiváltás fennmaradó feltételei

1. Az alap dev2 migráció és integrációs próba kész. Még szükséges: reprezentatív referenciaadatokkal végzett tartós, többfelhasználós átvételi próba.
2. Anonimizált offline referenciaadatok és elvárt exportok: díjösszevonás, több áfacsoport, előleg/jóváírás, OOP, naptár és időszakok. A kapott DDL nem helyettesíti ezeket.
3. Engedélyezett teszt integrációs végpontok és szerződések: identitás/csoportmapping, törzsadat/árfolyam, Navision/Synapse, SeniorPlanning, bizonylattár. Régi éles végpontokkal nem tesztelünk.
4. Offline adatimport stabil régi–új azonosító-leképezéssel, audit/csatolmány/státusz/szabály történet megőrzésével, darabszám- és összegellenőrzéssel. Jelenleg nincs ilyen importer.
5. A kész generálási ütemező üzemi ellenőrzése, idempotens küldő adapter és üzemeltetés: titoktároló, mentés/visszaállítás, megőrzés, terhelés, SQL Server konkurencia, többpéldányos munkamenetkezelés.
6. Üzleti funkcióparitás és átállási/visszaállási próba. A helyi tesztsiker ezeket nem helyettesíti.

További forráshivatkozások: `legacy-service-operations.json`, `legacy-sql-inventory.md`. Ezek olvasási leltárak, nem teljesített migrációs feladatlisták.

## Felület

A Blazor képernyők az eredeti HTML/SCSS és kézikönyv alapján készülnek. A megvalósított részleteket és a még fennálló konkrét eltéréseket a [UI-azonossági jegyzék](UI-COMPATIBILITY.md) tartalmazza. Teljes, felhasználó számára észrevétlen kiváltás még nincs igazolva.

## Storno és New történeti adatok

A teljes legacy csomag most már átveszi a régi `InvoiceHeader.FormType`, `Storno` és `StornoLink` adatait, és normalizált `InvoiceCorrections` kapcsolatot hoz létre. A már korábban betöltött dev2 állomány célzott, idempotens kiegészítése a `tools/Invoke-LegacyImport.ps1 -Mode SyncStorno` paranccsal végezhető. A parancs a régi adatbázist read-only kapcsolattal olvassa, a célazonosságot ellenőrzi, hiányzó kapcsolt form esetén megtartja a régi numerikus ID-t, és egy tranzakcióban írja a kapcsolatot. Éles futtatásra ez nem ad engedélyt; a jelenlegi célkorlátozás kizárólag a `BillingRequest_Refactoring` adatbázist engedi.
