# BR-08 — Törzsadat- és árfolyamszinkron

Állapot: **valós Business Central/Synapse és PS Intranet forrással technikailag ellenőrzött; üzleti átvételre vár** (2026-09-26).

## Elkészült viselkedés

Az alkalmazásréteg forrásfüggetlen szinkronmagot kapott ügyfél, job és felelős, resource, VAT, fizetési feltétel, unit, ország, irányítószám és budget törzsadatokhoz, valamint céges és dátumozott árfolyamokhoz. A kulcs törzsadatnál `Kind + Company + Code`, árfolyamnál `Company + Currency + Date`; hiányzó értéket a rendszer nem következtet ki.

Minden futás eltárolja a forrást, időpontokat, állapotot, beszúrt, módosított, inaktivált, változatlan és hibás sorok számát. Az adminfelület megmutatja a frissességet, az előzményeket és a karanténba tett sorok hibáját, és ugyanonnan indítható újrapróbálás. A forrás kiesése `Failed`, a hibás sorokat tartalmazó futás `PartiallySucceeded` állapotú.

Csak a forrás által teljesnek jelölt cég/típus scope-ból hiányzó aktív rekord inaktiválható. Ha az adott scope-ban hibás vagy ismételt sor van, az inaktiválás kimarad. Más forrás vagy kézi rekord kulcsát a szinkron nem veszi át. Régebbi forrásverzió és eltérő historikus árfolyam karanténba kerül. A már mentett számlák saját pillanatképe nem változik.

Az alapértelmezett adapter a régi rendszer forrásait követi. Az ügyfelek, resource-ok, fizetési feltételek, budgetek, mértékegységek és árfolyamok az Azure Synapse `BCSync` Business Central olvasási modelljéből érkeznek. A nyitott, magyar, chargeable vagy non-chargeable jobok és a partner/manager/senior/invoice responsible mezők a `PS_Intranet_Latest` `job.view_JobListForBilling` nézetéből jönnek. Mindkét kapcsolat csak olvasási módban nyílik; az engedélyezett szerver- és adatbázisnév kódban korlátozott.

A régi rendszerhez hasonlóan mindhárom cég (`HU_PS`, `HU_AAPS`, `HU_TSPS`) saját customer/resource/payment term/árfolyam scope-ot kap. A közös joblistát mindhárom céghez leképezzük; a budget és unit lista a régi működés szerint `HU_PS` forrású. A Visual Studio `http` és `legacy-auth` profil indulás után tíz másodperccel, majd óránként újraszinkronizál. Más környezetben a háttérfutás csak `ReferenceDataSync__Enabled=true` beállítással indul.

A korábbi JSON-pillanatkép adapter megmaradt izolált tesztekhez és ellenőrzött offline átadáshoz; ehhez `ReferenceDataSync__Provider=Json` szükséges.

## JSON-szerződés

Az adapter csak abszolút `ReferenceDataSync__SnapshotPath` útvonalat fogad. Rövid példa:

```json
{
  "sourceSystem": "approved-test-source",
  "retrievedAt": "2026-09-25T10:00:00Z",
  "completeScopes": [
    { "kind": "Customer", "company": "HU_PS" }
  ],
  "masterData": [
    {
      "input": {
        "kind": "Customer",
        "company": "HU_PS",
        "code": "TEST-001",
        "name": "Teszt ügyfél",
        "active": true
      },
      "modifiedAt": "2026-09-25T09:55:00Z"
    }
  ],
  "exchangeRates": [
    { "company": "HU_PS", "currency": "EUR", "date": "2026-09-25", "hufPerUnit": 400.00 }
  ]
}
```

A `completeScopes` kijelentés adatgazdai felelősség: csak akkor szerepelhet benne scope, ha a fájl annak teljes aktuális állományát tartalmazza. Üres, de teljesnek jelölt scope minden, ugyanebből a forrásból korábban betöltött aktív elemét inaktiválja.

## Bizonyíték

- 173 automatizált .NET-teszt sikeres. A BR-08 regresszió ismétlést, módosítást, inaktiválást, normál lista aktívszűrését, történeti számla változatlanságát, hibás scope védelmét, árfolyamütközést, jogosultságot, forráskiesést és helyreállást vizsgál.
- SQLite és SQL Server modellben nincs függő változás; az offline sémák és az idempotens SQL-frissítőszkript újragenerálhatók.
- A `ReferenceDataSynchronization` migráció az engedélyezett dev2 `BillingRequest_Refactoring` adatbázison sikeres. 23 felhasználói tábla, 0 üzleti view/procedure/function/trigger, 0 függő migráció.
- A dev2 smoke beszúrást, módosítást, inaktiválást és aktív/inaktív lekérdezést hajtott végre, majd a teljes tranzakciót visszagörgette.
- A 285 nyilvántartott régi forrásfájl lenyomata változatlan; éles adatbázis-kapcsolat nem történt.

## Valós forráspróba (2026-09-26)

- A felhasználó engedélyével a régi alkalmazás azonos hitelesítésével, csak olvasási módban sikerült kapcsolódni a Synapse `BCSync` és a `PS_Intranet_Latest` forráshoz.
- Beolvasott állomány: 2 736 customer, 182 resource, 60 payment term, 530 budget, 10 unit, háromszor 1 253 job és 2 798 árfolyam, összesen 7 277 törzsadatsor.
- Dev2 első teljes futás: `Succeeded`, 3 759 új job, 6 316 változatlan meglévő törzs/árfolyam, 0 hiba. Az azonnali ismétlés 0 új, 0 módosított, 0 inaktivált, 10 075 változatlan rekordot és 0 hibát adott, tehát a futás duplikációmentes. A korábbi Business Central futásokkal együtt dev2 minden forrásrekordot tartalmaz.
- A titkok két `.local/*.dpapi` fájlban, Windows CurrentUser DPAPI-védelemmel vannak; sem kódba, sem dokumentumba nem kerültek.

Nyitott marad a többpéldányos ütemezés közös lease-e, a végleges üzemeltetési titokátadás, valamint az üzleti adatgazdai mintavétel (különösen jobfelelősök, budget és historikus árfolyamok). Ezek miatt BR-08 még nincs üzletileg elfogadottnak jelölve.
