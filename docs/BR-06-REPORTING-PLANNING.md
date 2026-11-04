# BR-06 — Riport, Pivot és tervezési számítások

## Megvalósított viselkedés

- A riport `Data` lapja a régi 32 oszlopot és sorrendet tartja. A hat dátumoszlop numerikus Excel-dátum, az AD–AF érték numerikus összeg, a felhasználói szöveg inline sztring, ezért `=`, `+`, `-` vagy `@` kezdetű adat sem lesz képlet.
- A százalékos és fix adminisztrációs díjak `(JobNumber, BudgetCode)` szerint összesítve külön `admincost` sorok. A resource 17, a mennyiség 1, a mértékegység `O`, a megnevezés a régi nyelvi szabályt követi. A riport `ConvertedNetAmount` összege így a mentett nettó + admin nettó összeggel egyezik.
- A munkafüzetben valódi `PivotTable1`, Pivot cache és cache record rész van. A régi elrendezés: `Job_No_` szűrő, `Description` sor, `PERIOD` oszlop, `ConvertedNetAmount` összeg, `PivotStyleLight16`. A cache forrása minden előállításkor a teljes `A1:AF<n>` tartományra frissül, megnyitáskor frissítést kér.
- A sablon reprodukálhatóan épül a `tools/Build-Br06PivotTemplate.ps1` scriptből. A forrásból csak a Pivot szerkezete és megjelenése szolgált referenciaként; a végleges sablon nem tartalmaz régi számla-, job-, ügyfél- vagy leírásértéket, egyéni XML-t, felhasználói útvonalat vagy szerzői nevet. Az alkalmazás minden riportnál a tényleges adatokra cseréli a látható Pivot-crosstabot, a cache mezőértékeit és a cache rekordokat is, így a megnyitás előtti mentett nézet és a frissítés forrása azonos összeget ad.
- A tervezési API megőrzi a havi, job/resource/pénznem kulcsú upsertet. Az új részletes szerződés havi budget, actual, remaining és actual százalék értéket, valamint időszaki összesítést ad. A nulla budget százaléka `null`, így nincs osztási hiba. A pénznemek nem keverednek, a jobjogosultsági szűrés tovább él.
- A Blazor Planning oldal a régi forecast tábla fő fogalmait és legacy CSS-osztályait használja. A külső SeniorPlanning-forrás nincs bekötve; annak adaptere, job/resource megnevezései és ACTUAL/invoice-period/PLAN időablakai BR-09-ben, engedélyezett tesztvégponttal igazolhatók.

## Ellenőrzés

- `dotnet test BillingRequest.sln --no-restore`: 142/142 sikeres.
- Riportregresszió: Pivot részek és mezőindexek, 32 oszlop, üres és 2500 soros riport, teljes forrástartomány, admin sorok és összegre egyezés, dátum- és számtípus, tárolt pontosság, képletbiztonság, személyes metaadat tiltása.
- Open XML SDK validáció a kitalált QA-riporton: 0 hiba.
- Artifact Tool import és ellenőrzés: `Pivot` és `Data` lap, 3 × 32 QA adattartomány, a látható Pivot 21 000-es végösszege egyezik a Data 20 000 + 1 000 értékével, 0 képlethiba-találat; mindkét lap renderelése sikeres.
- Dev2 smoke: az engedélyezett `BillingRequest_Refactoring` adatbázisban előállított 32 mezős Pivot riport sikeres; a teljes üzleti tranzakció visszagördült. 21 felhasználói tábla, 0 üzleti adatbázisobjektum, 0 függő migráció.
- `dotnet build BillingRequest.sln --no-restore`: 0 hiba, 0 figyelmeztetés. Mindkét EF provider 0 függő modellváltozást jelez; mindkét offline séma generálható. A BR-01 teljességi és JavaScript exportletöltési próba sikeres.

## Nyitott bizonyítékok

- A háttérben indított Excel COM megnyitás ezen a gépen `Workbooks.Open` hibával állt meg, ezért a végleges fájl kézi Excel-megnyitása, Pivot-frissítése és mentése még külső ellenőrzési tétel. A fájl Excel által létrehozott Pivot-sablonra épül, OpenXML-valid és másodlagos XLSX-importtal olvasható, de ez nem helyettesíti az Excel asztali átvételt.
- Anonimizált, konzisztens régi referenciaadat és elvárt régi riport nélkül a Data/Pivot üzleti golden-master egyezés nem bizonyítható (IN-01).
- A SeniorPlanning tesztszerződés és tesztvégpont hiánya miatt a külső adapter, a régi időablakok, átváltás és end-to-end forecast összevetés BR-09/IN-04 része.
- A számlaűrlapba ágyazott régi forecast blokk pixelazonossága és minden támogatott felbontás böngészős ellenőrzése BR-11/IN-06 része.
