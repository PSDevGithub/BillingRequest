# BR-09 — Load, ledger, PDF/bizonylattár és SeniorPlanning

Állapot: **a régi Load ledgerfolyamata valós Business Central/Synapse forrással technikailag és dev2-n ellenőrzött; üzleti átvételre vár** (frissítve: 2026-10-06).

## Elkészült viselkedés

A régi `CompleteForm` Load művelet alkalmazásrétegbeli megfelelője a Business Central/Synapse customer ledgerből keresi ki az exportált űrlapok bizonylatszámát. A Form List `Load` művelete közvetlenül ezt indítja. Találatkor kitölti a dokumentumszámot, `Completed` állapotba lépteti az űrlapot és auditot ír. A régi megoldással egyezően ez a művelet nem tölti be a Senior Planning adatokat, és nem másolja be a PDF-et; a Senior Planning frissítés és a jogosultságvédett, igény szerinti PDF-letöltés külön folyamat.

Minden külső sor stabil `operationId` értéket igényel. A futás eltárolja a forrást, időpontot, állapotot, könyvelt igények, csatolt dokumentumok, tervezési upsertek, változatlan elemek és hibák számát. A sorhibák külön karanténba kerülnek; egy hibás PDF vagy tervezési sor nem rejti el a többi sikerét. Forráskiesés és timeout `Failed`, vegyes eredmény `PartiallySucceeded` állapotú, és az újrapróbálás előzménye megmarad.

Ledger sor csak azonos cég és `ExternalId` alapján pontosan megtalált, exportált igényt könyvelhet. Azonos bizonylat ismételt betöltése változatlan eredményt ad. Már könyvelt igény eltérő bizonylatszáma, idegen cég és ismeretlen külső azonosító hibajegyzékbe kerül.

A PDF legfeljebb 10 MB, `.pdf` nevű és `%PDF-` fejléccel rendelkező tartalom lehet. A `SourceSystem + operationId` egyedi; ugyanaz a stabil dokumentumazonosító nem rendelhető más igényhez vagy eltérő tartalomhoz. A dokumentum a meglévő csatolmány-jogosultságon keresztül tölthető le, ezért idegen számla közvetlen URL-lekérése továbbra is tiltott. A hash és az integrációs eredet auditban és csatolmány-metaadatban megmarad.

A SeniorPlanning sor cég, job, resource, hónap és pénznem szerint kerül a forecast modellbe. A stabil külső azonosító kulcsa nem változhat, régebbi forrásverzió nem írhat felül újabbat, és a külső adat nem veheti át egy kézi vagy más forrásból származó sor kulcsát. A szinkronizált sor kézzel nem módosítható.

## JSON adapter

Az automatizált és izolált integrációs tesztekhez megmaradt JSON adapter az abszolút `ExternalOperations__SnapshotPath` fájlt olvassa, legfeljebb `ExternalOperations__TimeoutSeconds` ideig. Csak akkor aktív, ha `ExternalOperations__Provider=Json`. Rövid szerződés:

```json
{
  "sourceSystem": "approved-test-integrations",
  "retrievedAt": "2026-09-25T12:00:00Z",
  "ledger": [
    {
      "operationId": "ledger-2026-42",
      "company": "HU_PS",
      "externalId": "42_BILLREQ",
      "documentNumber": "INV/2026/42",
      "pdfFileName": "INV_2026_42.pdf",
      "pdfBase64": "JVBERi0xLjcK...",
      "modifiedAt": "2026-09-25T11:55:00Z"
    }
  ],
  "planning": [
    {
      "operationId": "sp-J42-17-202609-HUF",
      "input": {
        "company": "HU_PS",
        "jobNumber": "J42",
        "resourceCode": 17,
        "month": "2026-09-01",
        "currency": "HUF",
        "amount": 100000,
        "actualAmount": 75000
      },
      "modifiedAt": "2026-09-25T11:50:00Z"
    }
  ]
}
```

A fájl csak jóváhagyott tesztadatot tartalmazhat. Titok, connection string vagy éles rendszerből kontrollálatlanul kimásolt személyes adat nem kerülhet bele.

## Business Central/Synapse adapter

Az alapértelmezett `BusinessCentralSynapse` provider a BR-08 során beállított, DPAPI-val védett Business Central hitelesítést használja. A forráscím, adatbázis és cégek kódban engedélylistásak, a SQL-kapcsolat `ApplicationIntent=ReadOnly` módban nyílik. A provider kizárólag az aktuálisan exportált űrlapok cég + külső azonosító párját kéri le, legfeljebb 500 elemes, paraméterezett kötegekben; nem olvassa végig a teljes ledgerállományt. A `SnapshotPath` ennél a providernél nem szükséges.

A forráslekérdezés a régi `CompleteForm` mezőivel egyezően az `External Document No.` alapján keresi a `Document No.` értéket. Több találat esetén a legfrissebb forrásmódosítás és ledger sorszám dönt. A stabil műveletazonosító a cég és a Business Central rendszerazonosító alapján készül.

## Bizonyíték

- 229 automatizált .NET-teszt sikeres. A BR-09 próbák ledger/PDF/SeniorPlanning betöltést, ismétlésvédelmet, auditot, jogosultságot, idegen céget, hibás PDF-et, stabilazonosító-ütközést, forráskiesést/helyreállást, JSON-beolvasást és azt vizsgálják, hogy a valós adapter csak az exportált űrlapok azonosítóit kapja meg.
- Build: 0 hiba és 0 figyelmeztetés. Mindkét EF provider migrációja és modellje egyezik; az offline sémák és az idempotens SQL Server script újragenerálható.
- Az `ExternalOperationsIntegration` migráció dev2-n sikeresen lefutott: 25 felhasználói tábla, 0 üzleti view/procedure/function/trigger, 0 függő migráció.
- A dev2 rollback smoke valós SQL Server tranzakcióban ledger-könyvelést, PDF-hozzárendelést, SeniorPlanning upsertet és ismételt duplikációmentes betöltést ellenőrzött. A teljes próbatranzakció visszagördült.
- 2026-10-06-án a valós, csak olvasási Business Central/Synapse adapter dev2 céladatbázissal lefutott. Az első futás 2 exportált űrlapot `Completed` állapotba léptetett, 0 hibával; az azonnali ismétlés 0 új módosítást és 0 hibát adott. A forrásba nem történt írás, e-mail nem ment ki.

## Nyitott külső bizonyíték

A valós ledgerolvasás és dev2 állapotváltás igazolt. Nyitott maradt az üzleti mintavételes dokumentumszám-egyeztetés, a külső szolgáltatás kiesési próbája és a teljes böngészős felhasználói átvétel. A PDF Data Lake olvasása és a Senior Planning integráció külön már rendelkezik technikai próbával, de ezek nem a legacy `Load` művelet részei.
