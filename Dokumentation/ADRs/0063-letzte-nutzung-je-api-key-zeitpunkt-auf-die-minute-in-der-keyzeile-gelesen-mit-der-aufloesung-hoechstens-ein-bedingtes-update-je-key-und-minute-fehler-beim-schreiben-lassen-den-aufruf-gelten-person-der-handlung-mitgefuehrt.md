# ADR-0063: Letzte Nutzung je API-Key — Zeitpunkt auf die Minute in der Keyzeile, gelesen mit der Auflösung, höchstens ein bedingtes UPDATE je Key und Minute, Fehler beim Schreiben lassen den Aufruf gelten, „handelte zuletzt als“ wird mitgeführt

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #30 I0030, Lauf 30-architekt-1)
**Kontext-Anforderung**: — (WBS D0005 I0030; Auftrag Abschnitt „API-Keys“, Vision Leitplanken 2, 6, 11; Kartenkommentar „Handelte zuletzt als“)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist am Bau je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0042 (Spalte `ZuletztBenutztAm` war vorgemerkt), ADR-0062 (Invariante „kein Zwischenspeicher der Auflösung“ bleibt)

## Kontext

**Bestand (`main` e80d3645 und `karte/29`, gelesen 2026-12-08)**:

- `dbo.ApiKey` (Migration 0012) hat **keine** Nutzungsspalte; `ZuletztBenutztAm` ist nur in A00091 und ADR-0042 vorgemerkt. Migrationen: main bis 0031, `karte/25` belegt 0032, `karte/29` keine ⇒ diese Karte nimmt **0033**.
- `Schluesselaufloesung.AufloesenAsync` hält die Form (47 Zeichen, `kbe_`), hasht und fragt je Anfrage **eine** SQL-Abfrage (`FindeAktivenBenutzerAsync`, JOIN `Benutzer` und `Person`); `karte/29` (ADR-0062) lässt sie die Zeile ohne Filter auf `WiderrufenAm` lesen und im Code entscheiden (`key.widerrufen`). Kein Zwischenspeicher, und ADR-0062 verbietet ihn ausdrücklich auch für I0030.
- Die Auflösung ist heute rein lesend; die Datenbank läuft mit READ_COMMITTED_SNAPSHOT (ADR-0031): Leser warten nicht auf die Schreibsperre einer Zeile.
- `GET /api/wer/keys` liest `LiesEigeneAsync` (Eigentum über `BenutzerId` der Sitzung, nie über einen Pfadwert) und liefert `Keyeintrag(Id, Name, AngelegtAm, WiderrufenAm)`; die Maske `api-keys.js` zeigt Angelegt mit `toLocaleString("de-DE", Tag Monat Jahr Stunde Minute)`, also in der Zeitzone des Browsers. Artboard D0005 hat noch keine Spalte „Zuletzt benutzt“; die Vorlage `Dokumentation/Auftrag/Wireframes/ApiKeys.html` zeigt „Zuletzt benutzt“ und „Handelte zuletzt als“ und für widerrufene Keys den letzten Stand.
- **„Handelte zuletzt als“**: gemeint ist die **Person**, in deren Namen der Key zuletzt gehandelt hat (D00019, D00018: `X-KanbanE-Wer` nennt bei schreibenden Aufrufen die handelnde Person, ohne Kopf handelt der Benutzer des Keys; WBS **I0032**). Der Kopf ist **nicht gebaut**. Heute handelt jeder Key-Aufruf als die Person seines Benutzers (`Keybenutzer.PersonId`, schon in der Abfrage). Die Spalte wäre bis I0032 also immer das Kürzel des Eigentümers.
- Lastprofil (Vision): bis zu 30 Agenten, 20 Menschen, Spitze rund 50 Anfragen je Sekunde; ein Agent ruft einen Key oft in schneller Folge.

**Kräfte**: Kriterium: „zuletzt benutzt 10:34“ mit Datum, nie benutzt ⇒ „nie“. Die Anzeige braucht die **Minute**, nicht die Sekunde. Ein Schreibfehler der Nutzungsangabe darf nie einen Aufruf scheitern lassen (Nebensache gegen Hauptsache). Kein Zustand im Prozess (ADR-0062). Nutzungszeitpunkte sind Verhaltensdaten: so wenig wie möglich, nur der letzte, nie eine Folge.

## Optionen

### Frage 1 — Wie und wann wird geschrieben

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Die Auflösung schreibt selbst: ein `UPDATE … OUTPUT` ersetzt die Abfrage | ein Roundtrip | **jede** Anfrage schreibt (50/s auf eine Zeile, Schreibsperre, Log-Last); ein Fehler des Schreibens ist ein Fehler der Auflösung (503 für gültigen Key); die Auflösung ist nicht mehr rein lesend; Drosselung unmöglich |
| **B** | **Die Abfrage der Auflösung liest `ZuletztBenutztAm` und `ZuletztAlsPersonId` mit; der Code vergleicht mit der laufenden Minute und setzt nur bei „älter“ ein bedingtes `UPDATE` ab.** Gewählt | im Normalfall (gleiche Minute) **keine** zweite Abfrage und **kein** Schreiben; höchstens ein Schreiben je Key und Minute; kein Zustand im Prozess, mehrere Knoten wären richtig; Auflösung und Schreiben getrennt testbar | Schreiben nach dem Lesen ist ein zweiter Roundtrip (nur einmal je Minute und Key); der Vergleich im Code kann veraltet sein — darum steht er im `WHERE` noch einmal |
| C | Merkliste im Prozess, gesammelt alle paar Sekunden schreiben | weniger Roundtrips | Zustand im Prozess, Verlust beim Beenden, Anzeige hinkt, Zeit im Test schwer; löst kein Problem, das das Lastprofil hat |
| D | Hintergrund-Warteschlange (Kanal) mit eigenem Schreiber | Aufruf nie gebremst | Verlust beim Beenden, Rückstau, eigener Betriebsbaustein (Start, Ende, Gesundheit) für eine Zeile je Minute |
| E | Aus dem Protokoll (`key.ausgewiesen`) ableiten | keine Tabelle | Protokoll rotiert (ADR-0034), ist keine Datenquelle der Anwendung |

**Gewählt: B.** Die Anweisung:

```sql
UPDATE dbo.ApiKey
   SET ZuletztBenutztAm = @Minute, ZuletztAlsPersonId = @PersonId
 WHERE KeyId = @KeyId
   AND (ZuletztBenutztAm IS NULL OR ZuletztBenutztAm < @Minute
        OR (ZuletztBenutztAm = @Minute AND ZuletztAlsPersonId <> @PersonId));
```

`@Minute` ist die Zeit des `TimeProvider` auf die Minute abgeschnitten. Folgen: höchstens ein Schreiben je Key und Minute (bei wechselnder Person je Wechsel; heute nie, ab I0032 durch die Zahl der Agenten je Key begrenzt); der Wert wandert nie rückwärts (Wettlauf und zurückgestellte Uhr: kein Schreiben, die Anzeige bleibt auf dem höheren Stand); zwei gleichzeitige Aufrufe in der Minute: einer schreibt, der andere sieht 0 Zeilen. Beim Wechsel der Minute fragen alle gleichzeitigen Aufrufe einmal; die Bedingung im `WHERE` macht daraus ein Schreiben.

### Frage 2 — Genauigkeit und Zeitzone

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Minute, gespeichert als `DATETIMEOFFSET(0)` auf die Minute abgeschnitten; Anzeige wie „Angelegt“ in der Zeitzone des Browsers, Format Tag Monat Jahr Stunde Minute.** Gewählt | der Wert trägt keine Sekunden (weniger Verhaltensdaten), die Drosselung ist die Genauigkeit: Anzeige und Speicher sind **gleich genau**; eine Zeitzone wie bei „Angelegt“ | wer die Sekunde braucht, hat sie nicht (nicht verlangt) |
| B | Sekunde speichern, 60 s Abstand zum letzten Schreiben | genauer | die Anzeige kann bis zu 59 s hinter dem letzten Aufruf liegen, ohne dass der Wert es sagt; mehr Verhaltensdaten ohne Zweck |
| C | Zeitzone der Instanz serverseitig formatieren | eine Zone für alle | bricht mit „Angelegt“ und dem Gerät des Betrachters |

### Frage 3 — Wer sieht was

Nur der Eigentümer, über denselben Weg wie die Liste: `LiesEigeneAsync` filtert nach `BenutzerId` der **Sitzung**, nie nach einem Wert aus dem Aufruf; Pflege der Keys nur mit Sitzung (ADR-0042). Kein neuer Weg, kein neues Recht, **keine neue Grenze**. Auch der Superadmin sieht nur eigene Keys. Ein Key selbst liest die Liste nicht (403 `anmeldung.sitzung-erforderlich`).

### Frage 4 — Widerrufene und gelöschte Keys

Die Anzeige bleibt: ein widerrufener Key zeigt den **letzten Zeitpunkt vor dem Widerruf** (Vorlage: „alter-test“ mit 03.09. und „widerrufen 10.09.“). Das Schreiben geschieht nur für eine **gelungene** Auflösung (Key aktiv, Benutzer nicht gelöscht, Form richtig): ein Versuch mit widerrufenem Key ändert die Zeile nicht, der Versuch steht im Protokoll (`key.abgewiesen grund=key.widerrufen`). Ein Aufruf, den die Sperre der Passwortpflicht oder die Sitzungspflicht danach mit 403 abweist, **zählt** als Nutzung des Keys (er hat sich ausgewiesen; ein Hinweis auf Gebrauch ist gerade das Gewünschte).

### Frage 5 — „Handelte zuletzt als“

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Mitführen: Spalte `ZuletztAlsPersonId` (FK `dbo.Person`) in 0033, im selben Schreiben; Wert heute die Person des Key-Benutzers, ab I0032 die gewählte Person des Wer-Kopfes; die Liste zeigt Kürzel und Art.** Gewählt (PO-Frage 1) | die Spalte der Vorlage entsteht ohne zweite Migration; I0032 ändert **nur** den Wert; die Vergangenheit lässt sich später nicht nachholen, die Spalte vom ersten Tag an schon | bis I0032 zeigt sie immer den Eigentümer: wenig Aussage, aber wahr |
| B | Spalte erst mit I0032 (Maske, Migration, Wert) | Maske ohne Redundanz | zweite Migration und Maskenänderung, I0032 bräuchte eine Rückfüllung, die es nicht geben kann; Kartenkommentar sagt „mit aufnehmen“ |
| C | Name der Person als Text in die Keyzeile kopieren | keine Verbindung | Kürzel ändern sich (#202), Art sieht man nicht; Verweis nur per Primärschlüssel (Hausregel) |

Verweis per `PersonId`, angezeigt über `LEFT JOIN dbo.Person` (aktuelles Kürzel, Art); Anzeige „–“ wenn nie benutzt. Eine Person lässt sich nie löschen (stilllegen), der FK bricht nichts.

## Entscheidung

**Gewählt: 1 B, 2 A, 3 Eigentümer, 4 Anzeige bleibt, 5 A.**

- **Migration 0033** (`0033_api_key_letzte_nutzung.sql`): `ALTER TABLE dbo.ApiKey ADD ZuletztBenutztAm DATETIMEOFFSET(0) NULL, ZuletztAlsPersonId INT NULL`; `FK_ApiKey_ZuletztAlsPerson` auf `dbo.Person (Id)`; `CK_ApiKey_Nutzung`: beide Spalten NULL oder beide gesetzt; kein Index (nur Zugriff über `KeyId`/Hash). Bestehende Keys bleiben `NULL` = „nie“ (**kein Rückwirken**: ein Zeitpunkt vor der Einführung ist nie bekannt gewesen; die Anzeige „nie“ ist für sie „nicht erfasst“ — in der Maske genügt der Text des Kriteriums, im Bericht benannt).
- **Auflösung**: `Keybenutzer` trägt zusätzlich `ZuletztBenutztAm` und `ZuletztAlsPersonId`; `Schluesselaufloesung` bekommt `TimeProvider` und eine zweite Naht `Func<Guid, DateTimeOffset, int, CancellationToken, Task>` (`merkeNutzung`), wie schon `findeBenutzer` — der Test zählt die Aufrufe ohne Datenbank. Reihenfolge: Form → Hash → Abfrage → Widerruf/Löschung entscheiden → **erst dann** Nutzung vermerken → `AngemeldeterBenutzer`.
- **Vermerken**: `ApiKeyRepository.VermerkeNutzungAsync(keyId, minute, personId, ct)` mit der Anweisung oben; der Aufrufer (`Schluesselaufloesung`) ruft nur, wenn `ZuletztBenutztAm` leer oder kleiner als die Minute ist (oder die Person abweicht). **Jeder `SqlException` und jede Zeitüberschreitung des Vermerkens wird gefangen und als `key.nutzung-nicht-vermerkt keyId={KeyId} grund={…}` (Warnung, nie Name, Schlüssel, Hash) protokolliert**; der Aufruf läuft mit der gelungenen Auflösung weiter. Abbruch durch den Aufrufer (`OperationCanceledException`) wird nicht gefangen.
- **Liste**: `Keyeintrag` bekommt `ZuletztBenutztAm` (`DateTimeOffset?`) und `ZuletztAls` (`Kuerzel`, `Art`, nullbar); `GET /api/wer/keys` liefert `zuletztBenutztAm` (ISO 8601, `null` = nie) und `zuletztAls` (`{kuerzel, art}` oder `null`); die API-Beschreibung nennt beide (Beschreibungsprüfung). Sortierung unverändert.
- **Maske** (Artboard D0005 nachzuziehen): zwei Spalten „Zuletzt benutzt“ (Datum und Minute wie „Angelegt“; leer ⇒ Text „nie“ — das Kriterium sagt „nie“, die Vorlage „noch nie“: das Kriterium gilt) und „Handelte zuletzt als“ (Kürzel mit Art-Abzeichen, nur als Text; „–“ bei nie). Widerrufene Zeilen zeigen die Werte weiter. Fremdtext nur über `textContent` (X00013).
- **Aufbewahrung**: der Wert lebt und stirbt mit der Zeile, es gibt **keine Folge** von Zeitpunkten und keine Quelladresse; er wird nie ohne den Eigentümer gelesen. Eine Löschfrist für widerrufene Keys oder gelöschte Benutzer ist eine DSGVO-Frage (Sammelkarte „Ohne Mensch nicht lösbar“), nicht Teil dieser Karte.

## Betrieb und Test

- Erster Test: `Schluesselaufloesung` mit Naht (Eingabe: Zeile mit Zeitpunkt, `FakeTimeProvider`; Ausgabe: Aufrufe der Naht): gleiche Minute ⇒ 0 Aufrufe, ältere Minute oder leer ⇒ 1, Person abweichend ⇒ 1, widerrufener Key ⇒ 0, Naht wirft ⇒ Aufruf gilt. Dann `ApiKeyRepository` gegen SQL Server: Bedingung (kein Rückwärtsschreiben, gleiche Minute schreibt nichts), 20 gleichzeitige Vermerke ⇒ ein Wert, `CK_ApiKey_Nutzung`; dann Akzeptanz über den API-Treiber (`mi` ruft mit Key, Liste nennt die Minute; nie benutzter Key `null`; widerrufener Key behält den Stand; fremder Benutzer sieht nichts) und ein Browsertest der Spalten (hell, dunkel, 320 px).
- Betrieb: kein Start-, Gesundheits- oder Konfigurationsschritt; Fehlerpfad Datenbank nicht erreichbar bleibt 503 (die Abfrage davor scheitert zuerst); Schreibfehler nur als Warnung. Last: im Beharrungszustand 0 zusätzliche Abfragen, höchstens ein Schreiben je Key und Minute (20 Menschen, 30 Agenten, je mehrere Keys ⇒ unter 200 Schreiben/min im ungünstigsten Fall).

## Pre-Mortem

- *Wir hören nach einem Monat, die Anzeige stimme nicht*: Uhr zurückgestellt ⇒ Anzeige steht, bis die Uhr den alten Wert passiert (benannt, kein Rückwärtsschreiben ist gewollt); Rückfüllung gibt es nicht.
- *Die Auflösung wird langsam*: das Vermerken liegt nur auf dem Minutenwechsel; fällt es aus (Sperre, Zeitüberschreitung), wartet der Aufruf höchstens die Befehlszeit des Datenzugriffs — der Bau legt dafür eine kurze Grenze (Empfehlung 2 s) fest und prüft sie mit einem langsamen Fake.
- *Jemand baut einen Zwischenspeicher „für die Last“*: ADR-0062 bleibt Grenze; dieses Vermerken ist kein Zwischenspeicher der Auflösung, die Zeile wird bei **jedem** Aufruf frisch gelesen.
- *I0032 verändert den Kopf*: die Person kommt aus der Auflösung des Kopfes nach der Key-Auflösung; die Naht nimmt sie als Parameter, es ändert sich nur der Aufrufer.

## Fragen an den PO (Empfehlung zuerst; ohne Antwort gilt sie)

1. „Handelte zuletzt als“ jetzt mit aufnehmen, bis I0032 mit dem Eigentümer als Wert? **Ja** (Variante 5 A; sonst fehlt die Vergangenheit für immer) — Alternative: Spalte erst mit I0032.
2. Nutzung nur auf die Minute und höchstens ein Schreiben je Key und Minute? **Ja**.
3. Text „nie“ (Kriterium) statt „noch nie“ (Vorlage)? **„nie“**.
4. Aufbewahrung der Nutzungsangabe: lebt mit der Zeile, Löschfrist als DSGVO-Frage auf die Sammelkarte? **Ja**.

## Konsequenzen

- Neu: Migration 0033, zwei Spalten, eine Naht, ein Vermerken, zwei Felder in der API und zwei Spalten der Maske. Nicht neu: Weg, Recht, Grenze.
- Berührt `Schluesselaufloesung`, `ApiKeyRepository` (`LiesIdentitaet`, `LiesListe`), `Keybenutzer`, `Keyeintrag`, `Keyendpunkt`, `api-keys.js` — **dieselben Dateien wie `karte/29`**: I0030 wird erst gebaut, wenn I0029 gemergt ist.
- ADR-0042 „später: `ZuletztBenutztAm` gedrosselt“ ist hiermit eingelöst; A00091 nennt es unter A00110.
