---
id: R00010
status: Neu
datum: 2026-11-28
---

# R00010: Protokoll schreiben

## Beschreibung

kanbanE schreibt jeden Protokolleintrag als eine JSON-Zeile in die Konsole und in eine Datei im Log-Ordner aus der Konfiguration, mit Zeitpunkt samt Versatz, Protokollstufe, Ereignisname, Kennung der Anfrage und den Feldern des Eintrags. Eine abgewiesene Anfrage hinterlässt genau eine Zeile mit ihrer Ursache, nie ihren Rumpf, ihre Köpfe oder einen API-Key. Wie viel geschrieben wird, bestimmt die Protokollstufe der Konfiguration; Debug-Zeilen erscheinen erst mit Stufe Debug.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 11 (Logging: Ziel, Format, Standardstufe, „nie im Protokoll“, abgewiesene Anfragen nur mit Ursache).

### Domänenbezug

- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md) — darf nie im Protokoll stehen, auch nicht als Teil eines Kopfes.
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md) — eine eingerichtete Instanz ist die Ausgangslage, damit eine Anfrage ohne Anmeldung 401 bekommt (sonst 409 `einrichtung.offen`).
- Begriffe ohne Glossareintrag: **Protokollstufe** (Debug, Information, Warning, Error) und **Ereignisname** (`anfrage.abgewiesen`). Sie heißen hier bewusst nicht „Stufe“ und „Ereignis“, weil das Glossar diese Wörter schon für die [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md) eines Board-Rechts und das [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md) der Historie vergibt. Die Feldnamen in der Zeile bleiben `stufe` und `ereignis` (ADR-0006).

## User Stories

Als Betreiber, der kanbanE auf einem Server im LAN ohne Sammeldienst betreibt,
möchte ich jeden Protokolleintrag als JSON-Zeile in der Konsole und in einer Datei im Log-Ordner finden, abgewiesene Anfragen mit ihrer Ursache,
damit ich nach einem Vorfall nachlesen kann, welche Anfrage woran scheiterte, und die Datei weitergeben kann, ohne Inhalte oder Keys preiszugeben.

### US-1

**Abgewiesene Anfrage ohne Geheimnisse**

- **Gegeben** eine eingerichtete Instanz mit Log-Ordner `<tmp>/log` und `log-stufe` `Information`
- **Wenn** ich ohne Anmeldung `POST /api/boards` mit dem Rumpf `{"titel":"Marke-XY"}` und dem Kopf `Authorization: Bearer kbe_Schluessel-4711` sende
- **Dann** antwortet kanbanE 401, in der Konsole und in `<tmp>/log/kanbanE-<JJJJMMTT>.json` steht je eine JSON-Zeile mit `zeit` samt Versatz, `stufe` `Information`, `ereignis` `anfrage.abgewiesen`, einer Kennung `anfrage` und `grund` `anmeldung.erforderlich`, und weder „Marke-XY“ noch „kbe_Schluessel-4711“ steht irgendwo im Protokoll

### US-2

**Debug erst mit Stufe Debug**

- **Gegeben** eine eingerichtete Instanz mit `log-stufe` `Information`
- **Wenn** ich `GET /api/instanz` rufe, kanbanE beende und mit `log-stufe` `Debug` erneut starte und `GET /api/instanz` noch einmal rufe
- **Dann** steht nach dem ersten Aufruf keine Zeile mit `stufe` `Debug` im Protokoll, nach dem zweiten eine Zeile `anfrage.beantwortet` mit `stufe` `Debug` und `status` 200

### US-3

**Zeilen einer Anfrage zusammenführen**

- **Gegeben** eine Instanz mit `log-stufe` `Debug`
- **Wenn** ich zweimal ohne Anmeldung `POST /api/boards` sende
- **Dann** tragen die beiden Zeilen der ersten Anfrage dieselbe Kennung `anfrage` und die beiden der zweiten eine andere

### US-4

**Log-Ordner nicht anlegbar**

- **Gegeben** eine Konfiguration, deren `log-ordner` unter einer vorhandenen Datei liegt (`<tmp>/datei.txt/log`)
- **Wenn** ich kanbanE starte
- **Dann** endet es mit Exit-Code 2, die Zeile auf stderr nennt `log-ordner`, und es meldet keine Bereitschaft

### US-5

**Vorgaben ohne Angabe**

- **Gegeben** eine Konfiguration ohne `log-ordner` und ohne `log-stufe`
- **Wenn** ich kanbanE starte und `GET /api/instanz` rufe
- **Dann** liegt das Protokoll unter `log/` neben der Konfigurationsdatei, die Zeile `start.bereit` steht darin, und keine Zeile hat `stufe` `Debug`

## Funktionale Anforderungen

- Jeder Protokolleintrag ist genau eine Zeile gültiges JSON mit `zeit` (ISO 8601 mit Versatz der Ortszeit), `stufe`, `ereignis`, `nachricht` und den Feldern des Eintrags, flach und klein geschrieben.
- Dieselben Zeilen stehen in der Konsole und in der Datei `<log-ordner>/kanbanE-<JJJJMMTT>.json`.
- `log-ordner` hat die Vorgabe `log/` neben der Konfigurationsdatei, `log-stufe` die Vorgabe `Information`; erlaubt sind `Debug`, `Information`, `Warning`, `Error`.
- Jede Zeile, die während einer Anfrage entsteht, trägt deren Kennung `anfrage`; zwei Anfragen haben verschiedene Kennungen.
- Jede abgewiesene Anfrage (Antwort 400–499) erzeugt genau eine Zeile `anfrage.abgewiesen` mit `status`, `grund`, `methode` und `pfad` (ohne Abfragezeichenkette).
- Je beantwortete Anfrage entsteht auf Stufe Debug eine Zeile `anfrage.beantwortet` mit `status`, `methode`, `pfad` und `dauer_ms`.
- Ein Log-Ordner, der sich nicht anlegen oder beschreiben lässt, und eine unbekannte `log-stufe` verweigern den Start mit Exit-Code 2 und nennen den Schlüssel.
- Zeilen, die vor dem Lesen der Konfiguration entstehen (etwa `start.verweigert` bei ungültiger Konfiguration), stehen in derselben JSON-Form in der Konsole.
- Bestehende Ereignisse behalten ihren Namen (`start.bereit`, `start.verweigert`, `anmeldung.abgewiesen`, …); ihre Werte stehen als eigene Felder.

## Nicht-funktionale Anforderungen

- Sicherheit: Rumpf, Köpfe (`Authorization`, `Cookie`), Abfragezeichenkette, Passwörter und API-Keys erscheinen in keiner Zeile, auf keiner Stufe; Eingaben erscheinen höchstens als Länge oder Kennung, Ausnahmen nur mit ihrem Typ (ADR-0017). Debug heißt mehr Ereignisse, nicht mehr Inhalte.
- Betrieb: ein Log-Ordner je Instanz (ADR-0006). Rotation nach Größe und Aufbewahrung gehören I0007 Protokoll rotieren und aufräumen.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. „Echtes Programm“ heißt: Akzeptanztest gegen das gestartete Programm auf eigener Test-Datenbank, Konsole und Datei gelesen. Das Protokoll ist ein Adapter ohne Interactor (ADR-0017, „Festlegungen für Test und Betrieb“) — deshalb steht das Hauptkriterium am Programm.

### Abweisung ohne Geheimnisse

- [ ] Gegeben eine eingerichtete Instanz mit Log-Ordner L und `log-stufe` `Information`, wenn `POST /api/boards` ohne Anmeldung mit dem Rumpf `{"titel":"Marke-XY"}` und dem Kopf `Authorization: Bearer kbe_Schluessel-4711` kommt, dann antwortet kanbanE 401, und in der Konsole wie in `L/kanbanE-<JJJJMMTT>.json` steht je genau eine Zeile mit `ereignis` `anfrage.abgewiesen`, `stufe` `Information`, `status` 401, `grund` `anmeldung.erforderlich`, `methode` `POST`, `pfad` `/api/boards`, einer nicht leeren `anfrage` und einer `zeit`, die auf den Versatz der Ortszeit endet (etwa `+01:00`). (Akzeptanztest, echtes Programm)
- [ ] Gegeben dieselbe Anfrage, wenn Konsole und Datei danach durchsucht werden, dann enthält keine Zeile „Marke-XY“, „kbe_Schluessel-4711“ oder „Schluessel-4711“ — mit Positivkontrolle: der gesendete Rumpf und Kopf enthielten beides, und die Zeile aus dem vorigen Kriterium ist da. (Akzeptanztest, echtes Programm)

### Protokollstufe

- [ ] Gegeben eine eingerichtete Instanz mit `log-stufe` `Debug`, wenn `GET /api/instanz` beantwortet wird, dann steht in Konsole und Datei eine Zeile mit `stufe` `Debug`, `ereignis` `anfrage.beantwortet` und `status` 200; mit `log-stufe` `Information` steht nach derselben Anfrage in keiner der beiden eine Zeile mit `stufe` `Debug`, wohl aber die Zeile `start.bereit` (Positivkontrolle). (Akzeptanztest, echtes Programm)
- [ ] Gegeben eine Konfiguration ohne `log-ordner` und ohne `log-stufe`, wenn kanbanE startet, dann liegt die Datei unter `log/` neben der Konfigurationsdatei, und Debug-Zeilen fehlen; mit `log-stufe` `Laut` endet der Start mit Exit-Code 2, und die Zeile auf stderr nennt `log-stufe`. (Unit-Test Konfigurationsleser für Vorgaben und `Laut`; Akzeptanztest für die Datei unter `log/`)

### Kennung der Anfrage

- [ ] Gegeben `log-stufe` `Debug`, wenn nacheinander zwei Anfragen ohne Anmeldung an `POST /api/boards` kommen, dann tragen `anfrage.beantwortet` und `anfrage.abgewiesen` der ersten Anfrage dieselbe Kennung `anfrage`, die beiden Zeilen der zweiten eine andere — zwei Anfragen, vier Zeilen, zwei Kennungen. (Integrationstest der Middleware; am Programm in der Abtastung mitgeprüft)

### Jede Abweisung genau einmal

- [ ] Gegeben eine eingerichtete Instanz, wenn je eine Anfrage diese Abweisungen auslöst — 401 `anmeldung.erforderlich` (ohne Anmeldung), 401 `anmeldung.fehlgeschlagen` (falsches Passwort), 403 `herkunft.unzulaessig` (fremde Herkunft), 409 `einrichtung.abgeschlossen` (zweites Festlegen), 400 `anfrage.ungueltig`, 413 `anfrage.zu-gross` und 415 `anfrage.kein-json` (an der Anmeldung) und 404 (unbekannter Weg unter `/api/`, angemeldet) —, dann steht je genau eine Zeile `anfrage.abgewiesen` mit `status` gleich der Antwort und nicht leerem `grund`: 8 Abweisungen, 8 Zeilen; eine Antwort 200 erzeugt keine; in einer Instanz ohne Einrichtung erzeugt die 409 `einrichtung.offen` ebenso genau eine. (Akzeptanztest, Abtastung über alle Abweiser; dass eine 500 keine `anfrage.abgewiesen` erzeugt, prüft der Integrationstest der Middleware)
- [ ] Gegeben ein vollständiger Lauf (Start, Abweisungen, Anmeldung, Ende), wenn alle Zeilen von Konsole und Datei gelesen werden, dann ist jede Zeile gültiges JSON mit `zeit`, `stufe`, `ereignis` und `nachricht`, und jedes `ereignis` passt auf `^[a-z]+(\.[a-z-]+)+$` — mit Positivkontrolle: der Lauf hat mindestens 10 Zeilen. (Akzeptanztest, Abtastung aller Zeilen eines Laufs)

### Zeilenform

- [ ] Gegeben ein Eintrag zur Ortszeit 2026-11-28 10:15:03,123 (Versatz +01:00) auf Stufe Information mit der Vorlage `start.bereit adresse={Adresse} port={Port}` und den Werten `https://nuc5` und 51234, wenn er geschrieben wird, dann ist er genau eine Zeile mit `zeit` beginnend mit `2026-11-28T10:15:03.123` und endend mit `+01:00`, `stufe` `Information`, `ereignis` `start.bereit`, `adresse` `https://nuc5` und `port` 51234; ein Wert mit Zeilenumbruch bleibt in derselben Zeile. (Unit-Test des Formatierers)

### Start und Fehlerpfad

- [ ] Gegeben ein `log-ordner`, der unter einer vorhandenen Datei liegt (`<tmp>/datei.txt/log`), wenn kanbanE startet, dann endet es mit Exit-Code 2, die Zeile auf stderr nennt `log-ordner`, der Port nimmt keine Verbindung an, und die Konsole enthält keine Zeile `start.bereit`. (Akzeptanztest, echtes Programm; Anlegen und Schreibprobe zusätzlich als Integrationstest)
- [ ] Gegeben eine Konfiguration ohne `port`, wenn kanbanE startet, dann steht auf der Konsole eine JSON-Zeile mit `ereignis` `start.verweigert` und `code` 2, und stderr trägt unverändert `kanbanE: Start verweigert (2): …`. (Akzeptanztest, echtes Programm)

## Betroffene Verzeichnisstruktur

- Einstieg: `Source/KanbanE.Web/Program.cs` — dünner Adapter (Start-Logger, Konfiguration, Log-Ordner, voller Logger).
- Protokoll: `Source/KanbanE.Web/Protokoll/` — Formatierer, Aufbau, Log-Ordner, Anfragekontext und Abweisung ([A00036](../Dokumentation/Architektur/A00036-protokollzeile.md), [A00037](../Dokumentation/Architektur/A00037-abweisungsprotokoll.md)).
- Geändert: `Source/KanbanE.BL/Konfiguration/` (Protokolleinstellungen), `Source/KanbanE.Web/Anmeldung/`, `Source/KanbanE.Web/Einrichtung/` (Grund merken), `Source/KanbanE.Web/KanbanE.Web.csproj` (`Serilog.Sinks.File` 7.0.0).
- Tests: `Source/KanbanE.BL.Tests/Konfiguration/`; Unit- und Integrationstests des Protokolls im Testprojekt, das `KanbanE.Web` erreicht (Ort entscheidet der entwickler); `Source/KanbanE.AcceptanceTests/` (`Testfaelle/`, `Testsprache/`, `Testumgebung/`, `Treiber/`).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0131–B0139); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler. Entscheidungen nach [ADR-0006](../Dokumentation/ADRs/0006-logging-mit-serilog.md) und [ADR-0017](../Dokumentation/ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md).

1. **Programmstart** (`Program.cs`, B0137)
   - 1.1 Start-Logger: nur Konsole, Stufe Information, Formatierer B0132 (B0134)
   - 1.2 Konfiguration lesen, `log-ordner` und `log-stufe` prüfen → sonst Code 2 (B0131)
   - 1.3 Log-Ordner anlegen und Schreibprobe → sonst Code 2 mit `log-ordner` (B0133)
   - 1.4 voller Logger: Konsole und Datei, Stufe aus der Konfiguration, `Enrich.FromLogContext()` (B0134)
   - 1.5 Zertifikate, Port-Vorprobe, Migrationen, Kestrel wie bisher
2. **Jede Anfrage** (Middleware ganz außen, B0135)
   - 2.1 `anfrage` = `TraceIdentifier` in den `LogContext`
   - 2.2 weiterreichen; abweisende Stellen rufen `Abweisung.Merke(kontext, grund)` (B0136)
   - 2.3 nach der Antwort: Status 400–499 → Zeile `anfrage.abgewiesen`; immer → Debug-Zeile `anfrage.beantwortet`
3. **Akzeptanztest** (B0138, B0139)
   - 3.1 Testinstanz mit eigenem Log-Ordner und Stufe; Konsole und Datei als JSON-Zeilen lesen
   - 3.2 Bestandstests von Textform auf Felder umstellen

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Program.cs` (Logger zweimal bauen); Middleware-Kette in `Webanwendung` (neue Middleware vor `Fehlerprotokoll`); die abweisenden Stellen (Anmeldepflicht, Herkunftsprüfung, Einrichtungssperre, Endpunkte).

- `Protokolleinstellungen` (DTO, immutable) — Log-Ordner und Protokollstufe aus der Konfiguration.
- `Protokollzeilenformat` (Operation, pur, `ITextFormatter`) — `LogEvent` → eine JSON-Zeile mit Hausfeldern.
  - `void Format(LogEvent eintrag, TextWriter ziel)`
- `Protokollordner` (Operation, Ressource) — legt den Ordner an und prüft die Schreibbarkeit, sonst Startverweigerung Code 2.
  - `void Sicherstellen(string ordner)`
- `Protokollaufbau` (Integration) — baut Start-Logger und vollen Logger.
  - `static Logger BaueStartlogger()`
  - `static Logger Baue(Protokolleinstellungen einstellungen)`
- `Anfragekontext` (Middleware, dünner Adapter) — setzt `anfrage`, schreibt nach der Antwort `anfrage.abgewiesen` und `anfrage.beantwortet`.
- `Abweisung` (statisch, Adapter) — merkt den Grund einer Abweisung an der Anfrage.
  - `static void Merke(HttpContext kontext, string grund)`

### Änderungen an bestehenden Klassen

- `KonfigurationLeser.Lies` liest `log-ordner` (Vorgabe `log/` neben der Konfigurationsdatei) und `log-stufe`; `Konfiguration` trägt die `Protokolleinstellungen`.
- `Anmeldepflicht`, `Herkunftspruefung`, Einrichtungssperre, `Einrichtungsendpunkt`, `Sitzungsendpunkt` und der Rückfall für unbekannte Wege rufen `Abweisung.Merke` mit dem Fehlercode ihrer `Fehlerantwort`.
- Testumgebung: `Testkonfiguration` schreibt `log-ordner`/`log-stufe`; `Programmprozess`, `Startverweigerung`, `AnmeldenUndAbmelden` (Protokollsuche, `Apiweg.AusProtokollzeile`) lesen Felder statt Textform.

Artboard: entfällt — D0001 Betrieb und Start hat keinen Bildschirm.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: das Protokoll ist Adapter, beobachtbar nur an Konsole und Datei des Programms — deshalb laufen Abweisung, Geheimnisse, Stufe, Abtastung und Fehlerpfad als Akzeptanztest gegen das echte Programm (ohne Browser). Test zuerst: der rote Akzeptanztest „401 mit Marke-XY und Key“ steht vor der ersten Bubble.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Formatierer: Zeilenform, Ereignisname aus dem ersten Wort, Felder klein, Zeilenumbruch im Wert, Ausnahme nur als Typ.
- Konfigurationsleser: Vorgaben, erlaubte und unbekannte Protokollstufe.
- Entscheidung „Abweisungszeile ja/nein“ aus Status und Grund (400–499 ja, 200 und 500 nein).

**Integration:** Log-Ordner anlegen und Schreibprobe (Pfad unter einer Datei); Logger mit Konsole und Datei in einem temporären Ordner; Middleware mit Kennung je Anfrage.
**E2E:** die Akzeptanztests am Programm. Mutantenprobe für den entwickler: eine Zeile, die den Kopf `Authorization` protokolliert, muss das Geheimnis-Kriterium rot machen; ein Abweiser ohne `Abweisung.Merke` muss die Abtastung rot machen.

## Abhängigkeiten

- Abhängig von: I0001 Gerüst: Programm starten (R00001, gebaut); genutzt werden die 401 aus I0014 Anmelden und abmelden (R00005), die 409 aus I0012 Superadmin-Passwort festlegen (R00003) und die Exit-Codes aus I0002 Start verweigern bei Fehler (R00004); ADR-0004, ADR-0006, ADR-0011, ADR-0017.
- Blockiert: I0007 Protokoll rotieren und aufräumen, I0008 Flut und lange Transaktionen protokollieren (setzt auf `anfrage.abgewiesen` und die Middleware auf).
- Parallel: I0049 Board anlegen (R00006) baut `POST /api/boards`; das erste Kriterium gilt vorher wie nachher, weil die Anmeldepflicht vor jedem Weg unter `/api/` entscheidet.

## Offene Fragen

- Keine an den Betreiber. Vorläufig nach Empfehlung entschieden (WBS, Offene Fragen): `anfrage.abgewiesen` nur für 400–499; Debug-Zeile `anfrage.beantwortet` je Antwort; die Logzeile aus R00004 steht als JSON mit `ereignis` und `code`.
- An den product-owner: Leitplanke 11 nennt eine Stufe „Exception“, ADR-0006 nicht. Empfehlung: keine fünfte Stufe, eine Ausnahme ist Error mit Feld `ausnahme`.

## Manuelle Vorbereitungstätigkeiten

- SQL Server `mssql-lokal` auf 127.0.0.1:14330 erreichbar; Zugang aus der Umgebung, nie aus dem Repository.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die stumme 401: heute weist die Anmeldepflicht eine Anfrage ohne Anmeldung ab, ohne eine Zeile zu schreiben, und die übrigen Zeilen stehen als Text nur in der Konsole, ohne Bezug zur Anfrage. Wenn eine Middleware ganz außen jeder Anfrage eine Kennung gibt und nach der Antwort genau eine Abweisungszeile mit Grund schreibt, dann sieht der Betreiber jede Abweisung an einer Stelle und kann sie mit den übrigen Zeilen derselben Anfrage verbinden. Weil diese Zeile nur feste Felder trägt und Rumpf, Kopf und Abfrage nie übergeben werden, kann ein Geheimnis gar nicht erst hineingeraten — die Probe mit „Marke-XY“ und Key belegt es, statt es nur zu behaupten. Die JSON-Form in einer Datei macht das Protokoll nach dem Schließen des Fensters lesbar und maschinell filterbar. Der Hebel sitzt am Anfang der Middleware-Kette und am Aufbau des Loggers, weil dort alle Zeilen und alle Abweisungen durchlaufen; I0008 setzt für die Flut an derselben Stelle an.

## Missing-Docs

- Lesbarkeit der Datei der Dateisenke während des Laufs (Puffer, `flushToDiskInterval`) ist nicht belegt; die Probe von ADR-0006 las nach dem Beenden.

## Notizen

**Verworfene Alternativen** (Umfang des Slice):
- Nur die 401-Zeile, wie das Fertig-Kriterium sie nennt: verworfen, weil ADR-0017 eine Stelle für alle Abweisungen wählt und I0008 darauf aufsetzt; eine 401-Sonderzeile müsste I0008 wieder umbauen.
- Rotation nach Größe und Aufbewahrung gleich mitbauen: verworfen — eigener Slice I0007; hier nur die tägliche Datei, die der Dateiname braucht.
- Kopf `X-Anfrage` mit der Kennung in der Antwort: Vorschlag des architekt (A00037), eigene spätere Anforderung.

**Gegenbeispiele (Drei Amigos, nach Empfehlung entschieden):**
- 500 aus einer Ausnahme: keine `anfrage.abgewiesen` (bleibt `anfrage.fehlgeschlagen`) — als Kriterium aufgenommen.
- `log-stufe` in anderer Schreibweise (`debug`): Grenzfall des entwicklers im Unit-Test (Empfehlung: ohne Unterschied der Groß- und Kleinschreibung annehmen); kein eigenes Kriterium.
- Leerer Rumpf mit Key nur im Kopf: von der Abtastung mitgedeckt (Kopf wird nie protokolliert); kein eigenes Kriterium.
- Key in der Abfragezeichenkette (`?key=…`): `pfad` trägt nie die Abfrage — Unit-Test der Middleware; kein eigenes Kriterium.

**Außerhalb dieses Slices:** Rotation und Aufbewahrung (I0007), Flut und lange Transaktionen (I0008), Zustand von Datenbank und Ablageordner (I0009), Felder `person` und `benutzer` (mit Anmeldung und Keys, I0014/I0028).

**Umfang:** I0006: 9 Bubbles — 5 Standardmuster (2h), 4 unklar (2–4h): 18–26h, ungemessen (0 von 9 Werten belegt, Richtwerte).
