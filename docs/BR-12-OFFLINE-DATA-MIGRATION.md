# BR-12 — Offline adatimport és egyeztetés

## Biztonsági határ

Az importáló betöltési része **nem kapcsolódik a régi adatbázishoz**. A 2026-09-26-i külön felhasználói engedély alapján az exportáló a pontosan korlátozott régi `dev2 / BillingRequest` forrást `ApplicationIntent=ReadOnly` módban olvashatja, és ellenőrzött JSON-csomagot készít. A betöltés ezután kizárólag ezt a fájlt olvassa. Az egyetlen írható hálózati cél a célkorlátozással védett `dev2 / BillingRequest_Refactoring`. A kapcsolatot a meglévő DPAPI-fájl adja át; jelszó nem kerül parancssorba, naplóba vagy dokumentumba.

## Csomagszerződés

A formátum aktuális verziója `1.0`. A mintafájl: `tools/legacy-import/sample.package.json`. A mezők teljes, géppel ellenőrzött típusa a `tools/BillingRequest.LegacyImport/LegacyImportPackage.cs` fájlban található.

A csomag már normalizált célmodellt tartalmaz:

- `masterData`, `exchangeRates`, `jobAccess`;
- `invoices`, a beágyazott tételekkel és fix admin díjakkal, valamint a történeti `totals` értékekkel;
- `rules`, állapottörténettel és audittal;
- számlánként `history`, `attachments` és `dispatches`.

Minden rekordnak stabil, forrásoldali `legacyId` azonosítója van. A számla és szabály sorszáma pozitív és a saját típusán belül egyedi. A hivatkozások (`ruleLegacyId`, `templateInvoiceLegacyId`) ugyanezekre az azonosítókra mutatnak. A csatolmány tartalma base64, a `sha256` pedig a dekódolt bájtok nagybetűs vagy kisbetűs hexadecimális SHA-256 lenyomata. Csak igazoltan elküldött történeti levelek adhatók át; ezek a célban mindig `Sent` állapotba kerülnek.

Az import a csomagban tárolt történeti nettó, áfa és bruttó értékeket őrzi meg. Nem futtat rajtuk új számítást. A régi auditműveletek `Legacy:` előtagot kapnak, így az eredetük lekérdezhető.

## Futtatási sorrend

1. Az adatgazda anonim mintán, majd a jóváhagyott teljes exporton elkészíti a JSON-fájlt és rögzíti a forrás-adatállapot lenyomatát a `sourceFingerprint` mezőben.
2. Offline validálás, adatbázis-kapcsolat nélkül:

   ```powershell
   .\tools\Invoke-LegacyImport.ps1 -Mode Validate -Input .\path\package.json
   ```

3. A validációs jelentés és a forrásoldali darabszámok jóváhagyása után import dev2-re:

   ```powershell
   .\tools\Invoke-LegacyImport.ps1 -Mode ApplyDev2 -Input .\path\package.json
   ```

4. Ismételt futtatás ugyanazzal a változatlan csomaggal: nem hoz létre duplikátumot, a rekordokat `unchanged` eredménnyel számolja el. Azonos `packageId` eltérő fájllenyomattal hibát ad; javított exporthoz új csomagazonosító kell.
5. Utólagos céloldali egyeztetés:

   ```powershell
   .\tools\Invoke-LegacyImport.ps1 -Mode ReportDev2 -Input package-id
   ```

## Egyeztetés és hibakezelés

Az eredmény cég, státusz és pénznem szerint hasonlítja össze a számlák darabszámát, nettó, áfa és bruttó összegét. Emellett egyezik a szabályok, törzsadatok, árfolyamok, jogosultságok, csatolmányok és történeti küldések darabszáma. A rekordleképezések SHA-256 lenyomattal a `LegacyImportMappings`, a futások és ellenőrzési pontok a `LegacyImportRuns`, a céloldali hibák a `LegacyImportErrors` táblába kerülnek.

A betöltés tranzakciós. Üzleti adat vagy leképezés csak teljes fázis sikerénél marad meg. Sikertelen futás állapota és hibaüzenete megmarad, a csomag javítás után újraindítható. Idegen kulcsok és egyedi indexek végig aktívak.

## Nyitott külső bizonyíték

A technikai eszköz anonim, konzisztens IN-01 adatcsomag nélkül is tesztelhető. A valós adatok átvitele, az export teljessége, a fájltárból kinyert csatolmányok és a pénzügyi egyezés üzleti elfogadása csak az adatgazda által előállított jóváhagyott offline csomaggal zárható le.
