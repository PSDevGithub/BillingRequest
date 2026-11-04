# BR-05 — Számlaűrlap munkafolyamatok

Állapot: **megvalósítva és automatizáltan ellenőrzött; üzleti és teljes böngészős elfogadásra vár**. Dátum: 2026-09-25.

## Megvalósított viselkedés

- A mentetlen, postázandó űrlap fájljai szerveroldali ideiglenes tárolóba kerülnek. Egy fájl legfeljebb 10 MB, egy csoport legfeljebb 20 fájl; a fájlnév és a kiterjesztés engedélyezési listával védett.
- Az ideiglenes fájl felhasználóhoz és véletlen csoportazonosítóhoz kötött, SHA-256 lenyomatot kap, és 24 óra után lejár. A lejárt rekordok minden előfeltöltési lista- vagy feltöltési művelet előtt globálisan törlődnek; lejárt fájl számlához már nem rendelhető.
- A számla és a kiválasztott ideiglenes fájlok végleges csatolmányai ugyanabban az adatbázis-tranzakcióban mentődnek. Hibás számlaadat vagy hiányzó/idegen/lejárt fájl esetén sem számla, sem részleges csatolmány-hozzárendelés nem keletkezik, a még érvényes draft megmarad javításhoz.
- A régi `GetSimilarForms` kulcsa átvezetve. Nem időszakos igénynél ügyfél + teljesítési dátum, időszakosnál ügyfél + szolgáltatási időszak kezdete/vége az egyezés; az aktuális rekord és az archivált rekordok kimaradnak. A régi felület szövege figyelmeztetésként jelenik meg: `Similar form exist with these settings!`.
- A régi `CheckFormExist` alapján a név az aktív rekordok között ügyfelenként egyedi. Az új modell a tenantbiztonság miatt cég + ügyfélkód + kis-/nagybetűtől és szélső szóköztől független név kulcsot használ. Archiválás után a név újra használható.
- A Save As az aktuális, akár még nem mentett mezőértékeket másolja; frissíti a megtalált ügyféltörzs adatait, megőrzi a postázási felülírásokat, és nem módosítja az eredetit. Ismeretlen, nem üres fizetésifeltétel-kód blokkoló hibát ad.
- A mentés, szerkesztéssel egybekötött jóváhagyás, beküldés, visszaküldés és archiválás verziózott és auditált. Csak Created/Reverted állapot szerkeszthető. A felület a szerepkör és státusz alapján tiltja vagy elrejti a műveleteket; a szerver ugyanezeket önállóan ellenőrzi.
- A mentetlen mezők és az előfeltöltött fájlok is aktiválják az elhagyási figyelmeztetést. Sikertelen szervervalidáció nem állítja vissza a bevitt adatot.

## Adatmodell

Az `InvoiceWorkflowCompletion` migráció létrehozza az `AttachmentDrafts` táblát, valamint az `Invoices.CustomerCode` és `Invoices.PerformanceDate` oszlopokat. Utóbbiak a hasonlósági és névegyediség-lekérdezést az adatbázisban tartott üzleti eljárás nélkül teszik indexelhetővé. A migráció a már meglévő új-rendszerbeli rekordokat az `InvoiceDetails` adataiból tölti vissza. Mindkét provider migrációja és offline DDL-je elkészült; az adatbázisban továbbra sincs üzleti nézet, eljárás, függvény vagy trigger.

## Ellenőrzési bizonyíték

- `dotnet build BillingRequest.sln --no-restore`: 0 hiba, 0 figyelmeztetés.
- `dotnet test BillingRequest.sln --no-build --no-restore`: 139 sikeres, 0 hibás, 0 kihagyott.
- A BR-05 tesztek ellenőrzik a validáció utáni megmaradást, az atomi hozzárendelést, a tulajdonosi izolációt, a lejáratot és törlést, a szerepkört, fájltípust, 20 fájlos limitet, névegyediséget, archivált név újrahasználatát, valamint az időszakos és nem időszakos hasonlósági kulcsot.
- Mindkét EF provider 0 függő modellváltozást jelez; az offline SQLite és SQL Server sémagenerálás sikeres.
- A dev2 `BillingRequest_Refactoring` adatbázison a migráció sikeres: 21 felhasználói tábla, 0 üzleti adatbázisobjektum, 0 függő migráció. A SQL smoke az előfeltöltés végleges csatolását és a hasonlósági figyelmeztetést is ellenőrizte. Minden kitalált próbaadat visszagördült, levél nem ment ki.
- A BR-01 teljességi ellenőrző és a külön exportletöltési JavaScript-próba változatlanul sikeres.

## Nyitott elfogadási pontok

- DEC-003: az új cég + ügyfélkód + aktív név hatókör forráskompatibilis és tenantbiztos, de üzleti/adatgazdai jóváhagyása és migráció előtti valós ütközésriport BR-12-ben szükséges.
- DEC-004: a régi forrásból rekonstruált hasonlósági kulcs és a figyelmeztető jelleg automatizált, de anonimizált régi mintával üzletileg még nincs elfogadva.
- DEC-006: a DAY-kód és törzsadatból adott numerikus fizetési nap támogatott, az ismeretlen kód blokkolt; a vállalati támogatási lista BR-08-ban marad nyitott.
- A jelenlegi automatizálási böngésző a helyi `localhost` és `127.0.0.1` lapot kliensoldalon blokkolta. Emiatt ebben a csomagfutásban nem készült új, minden státuszra és szerepkörre kiterjedő böngészős jegyzőkönyv. A szerveroldali szerepkör-/státuszmátrix automatizált; a vállalati identitással végzett teljes UI-próba BR-07/BR-11 része.

Ezek miatt a csomag technikailag ellenőrzött részei elkészültek, de az **Elfogadott** állapot még nem adható meg.
