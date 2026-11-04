# BR-03 pénzügyi és naptár-azonosság

Állapot: **megvalósítva és technikailag ellenőrzött; üzleti referencia-elfogadásra vár**. Dátum: 2026-09-25.

## Elkészült viselkedés

- A számlatétel nettó értéke a tétel forráspénznemének pontosságával készül (HUF: 0, más pénznem: 2 tizedes). Az átváltás a régi klienshez igazodva a kerekítetlen `mennyiség × egységár × árfolyam` értékből indul, majd a számlapénznem pontosságára kerekít.
- A szerver számolja és ellenőrzi a normál, OOP, other fee, előleg, admin és kártérítés típusokat. A negatív egységár jóváírásként megőrzi az előjelet. Kártérítés csak nulla VAT/admin értékkel, előleg és admin sor további admin százalék nélkül fogadható el.
- Több VAT-kulcs, eltérő admin VAT, százalékos és fix admin díj, több pénznem és `MidpointRounding.ToEven` kerekítés regressziós mátrixot kapott.
- A Merge forrásból bizonyítható szabálya átkerült: 1–100 közötti, nem csökkenő, kihagyás nélküli csoportsorozat. A BR-03 előtti új rendszerben létrejött, kizárólag nullákat tartalmazó sorozat kompatibilitási okból továbbra is olvasható és szerkeszthető. A régi exportban a Merge oszlop kitöltése ki volt kommentelve, ezért annak külső fájlviselkedését a BR-04 tesztimporttal zárja le.
- A régi generálás most közvetlenül a `dbo.sp_InvoicesFromFirstEnableRules` hónapmoduló- és hóvége-szabályát követi. A procedure a `DeadlineFlag` paramétert átvette, de nem használta; a generálás ezért nem tolja el vele a dátumot. A külön `dbo.SpecifingInvoiceDayByRule` portja megmaradt az azt használó egyedi dátumesetekhez.
- A havi/negyedéves/féléves/éves gyakoriság, számlahónap, hóvége, február, szökőév, évváltás, szabálykezdet és -vég automatizáltan ellenőrzött.
- Az új vagy ténylegesen szerkesztett számla `BR03-1` számításverziót kap. A puszta lekérdezés és státuszváltás a mentett összeget és verziót változatlanul hagyja, ezért történeti összeg nem számolódik újra észrevétlenül.

## Forrás-összevetés

| Terület | Régi forrás | Átvezetett szabály |
|---|---|---|
| Nettó/átváltott összeg | `billing-form.component.ts/getNetAmount` | Forráspénznem szerinti nettó, nyers értékből célpénznemre váltás |
| Fejlécösszegek/admin | `calculateTotals`, `adminFees`, `SAjax.svc.cs` export előkészítés | Szerveroldali sor-, admin-, VAT- és bruttóösszeg, ToEven kerekítés |
| Teljesítési dátum | `calculatePerfmDate` | Számladátum / esedékesség / időszak vége + 60 nap négy ága |
| Merge | `ContainsMerge`, 1–100-as törzs és exportforrás | Növekvő, kihagyás nélküli csoportazonosító; külső export BR-04 |
| Ismétlődés | `dbo.sp_InvoicesFromFirstEnableRules` | Hónapmoduló, nap hóvégéhez szorítása, érvényességi ablak |
| Egyedi régi dátum | `dbo.SpecifingInvoiceDayByRule` | Külön, változatlan kompatibilitási policy |

## Ellenőrzés

- Teljes .NET tesztcsomag: **133 sikeres, 0 hibás, 0 kihagyott**.
- Solution build a tesztfutás részeként: minden projekt sikeres.
- JavaScript letöltési regresszió: sikeres.
- SQLite és SQL Server modell: nincs függő modellváltozás; offline sémagenerálás sikeres.
- Dev2 `BillingRequest_Refactoring`: 20 tábla, 0 üzleti view/procedure/function/trigger, 0 függő migráció. A teljes smoke sikeres, minden üzleti próbaadat visszagörgetve, levél nem ment ki.
- BR-01 teljességi ellenőrző: 58 művelet, 52 kliensvégpont, 191 SQL-objektum, 38 paritási eset és 18 döntés rendben.

## Nyitott elfogadási feltételek

- Az IN-01 anonimizált, konzisztens régi bemenet és elvárt kimenet továbbra sem áll rendelkezésre. Emiatt a PAR-001–006 technikailag végrehajtható és automatizált részei elkészültek, de pénzügyi tulajdonosi referencia-elfogadás nélkül nem jelölhetők üzletileg elfogadottnak.
- DEC-007 nyitott: a generált számla szolgáltatási időszakának minden régi szerződéstípusra érvényes jelentése üzleti döntést igényel.
- DEC-008 nyitott: a jelenlegi kilencnapos automatikus visszapótlási ablak átmeneti érték; hosszabb kiesés szabálya és kézi kontrollja BR-10-ben zárandó.
- A dátumozott árfolyamforrás külső egyezése BR-08, a Merge/Navision fájl tényleges fogadói egyezése BR-04 feladata.

Következő végrehajtható csomag: **BR-04 — Navision export és importálási szerződés**.
