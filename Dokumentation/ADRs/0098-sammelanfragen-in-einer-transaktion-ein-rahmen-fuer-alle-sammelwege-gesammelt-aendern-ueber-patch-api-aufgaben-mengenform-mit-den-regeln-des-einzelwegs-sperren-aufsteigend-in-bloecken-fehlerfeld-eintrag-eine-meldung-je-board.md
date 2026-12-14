# ADR-0098: Sammelanfragen in einer Transaktion — ein Rahmen für alle Sammelwege, gesammelt ändern über `PATCH /api/aufgaben`, Mengenform mit den reinen Regeln des Einzelwegs, Sperren aufsteigend in Blöcken zu 1000, Fehlerfeld `eintrag`, eine Meldung je Board

**Status**: Akzeptiert — Schätzwerte der Schreibform (Entscheidung 2) und der Sperrblöcke (Entscheidung 3) sind Vermutungen und haben je eine Maß-Probe im ersten Bau-Schritt; zwei Fragen an den product-owner mit Empfehlung (ohne Antwort gilt sie)
**Datum**: 2026-12-14
**Entscheider**: Claude (autonom, architekt, Karte #36, Lauf 36-architekt-1)
**Kontext-Anforderung**: — (WBS I0036 „Sammelanfragen in einer Transaktion“, D0006; kein Requirement; Vision Leitplanken 7, 8, 12; Auftrag „Sammelanfragen tragen höchstens 5000 Einträge“, „Mehrfachauswahl … in einer Transaktion“)
**Erprobt durch**: — (nichts gebaut; Bestand am Quelltext von `karte/36` = `main` 7aaac5b2 gelesen)
**Ergänzt**: ADR-0048 (PATCH mit freiwilliger Version), ADR-0052 (eine JSON-Tür), ADR-0064 (Key-Regel), ADR-0073 (Fehlerform; neues Zusatzfeld `eintrag`), ADR-0075 (Sammeloperation `AufgabenArchivieren` füttert I0064; Code `sammel.zu-gross`), ADR-0088/0089 (Wirkung, unsichtbar heißt 404), ADR-0090 (Grenzen der Endpunkte-Beschreibung), ADR-0092 (Sammelweg je Aufgabe)

## Kontext

**Bestand (am Quelltext gelesen)**:

- **Es gibt keinen Weg über mehrere Aufgaben.** Die einzigen „Sammel“-Wege sind Mengen **an einer** Aufgabe: Commit-Verweise (`CommitsTransaktion`, ADR-0092), Teilaufgaben entfernen/wiederherstellen (`Teilaufgabentransaktion`, ADR-0055). Jeder Schreiber einer Aufgabe öffnet seine Transaktion selbst (`SchreibeAsync` → `InTransaktionAsync`), die Arbeit steht in `…UnterSperre(tx, …)` mit einer **einzigen** Aufgabe (`AufgabenaenderungTransaktion.cs`, `ZustaendigeTransaktion.cs`).
- **Die Entscheidung des Einzelwegs ist rein**: `Aenderungsentscheidung.Entscheide(benutzer, gespeichert, plaetze, version)`, `Feldvergleich.Vergleiche(…)`, `Bearbeitungsrecht.Gilt`, `Formpruefung`, `Aenderungsmass` rechnen im Speicher; Datenbankzugriff steht nur in `AufgabenRepository`, `PlatzRepository`, `Feldhistorie`. Der Einzelweg macht je Aufgabe sieben bis acht Anweisungen (Sperre mit Stand, Plätze, Labels, Klasse, Schreiben, Historie, Boards).
- **Sperren**: Schreiber einer Aufgabe nehmen `UPDLOCK, HOLDLOCK` auf **genau eine** Aufgabenzeile und lesen Plätze unter Snapshot ohne Sperre (`AufgabenRepository.SperreStand`, `PlatzRepository.LiesSichtbareDerAufgabe`); Board-Schreiber nehmen die Boardzeile (`UPDLOCK, ROWLOCK`); mehrere gleichartige Zeilen werden aufsteigend nach Id gesperrt (X00007, ADR-0092 Festlegung 5).
- **Strom**: der Verteiler hält je Abo einen Kanal mit 32 Plätzen; ist er voll, wird das Abo geschlossen (A00080). `aufgabe.geaendert` trägt nur die Kennung der Aufgabe; `strom.js` behandelt sie je Aufgabe.
- **Körper**: `Jsonanfrage.LiesBegrenztAsync(…, hoechstgroesseInByte)` hat den Parameter; der Einzel-PATCH nimmt 256 KiB (`Aufgabenaenderungsendpunkt.cs`). Beschreibung höchstens 20 000 Codepunkte, Titel 200, Labels 20 × 50 (`Aufgabenbeschreibungspruefung`, `Titelregel`, `Labelregel`).
- **Fehlerform** (ADR-0073): `{fehler}` mit festem Vorrat an Zusatzfeldern; „kein allgemeines `feld`, `details`“. `eintrag` gibt es nicht.
- **Wirkung** (ADR-0088): jeder Schreibweg nennt `Wegwirkung`; `aufgabe` heißt „die Aufgabe, die der Weg nennt, verlangt mindestens `bearbeiten`“ (`Wegwirkung.cs`).
- **Nachbarn**: ADR-0075 legt fest, dass die Sammeloperation `AufgabenArchivieren` „I0036 und I0064 mit Kennungen füttern“; I0064 Mehrfachauswahl (bewegen, archivieren, Klasse setzen), I0096 mehrere Aufgaben aus einer Liste, I0039 Anlegen über Schlüssel; `karte/35` (ADR-0097) bringt `Aufgabensichtbarkeit.IstSichtbar(alias)` als Mengenform der Sichtbarkeitsregel.
- **Quelle der Vorgabe**: kanbanD kennt je Art einen Weg (`PATCH /api/aufgaben/mehrere`, `POST …/archivieren`, `POST …/zurueckholen`, `POST /api/aufgaben/mehrere`, `…/bewegen-mehrere`), alle „ein Commit, nichts wird geschrieben, höchstens 5000 Einträge → 400“ (`src/web/endpunkte.rs:110–120`, `sammelgrenze!`).

**Qualitätsszenarien, die den Schnitt treiben**:

1. **Alles oder nichts** — 3 Änderungen, die dritte ungültig (Form, unsichtbar, kein Recht, veraltet): 400/404/403/409, **0** geänderte Aufgaben, 0 Historienzeilen, 0 Meldungen, Versionen unverändert. Auch bei einem Fehler **nach** dem ersten Schreibblock (Haken): 0 Änderungen.
2. **Grenze vor der Arbeit** — 5001 Einträge: 400 `sammel.zu-gross`, **0** Datenbankaufrufe, 0 Zeilen; 5000 laufen. Arbeit je Aufruf ≤ k × Einträge, Zahl der Anweisungen je Aufruf unabhängig von der Zahl (Zähler bei 1, 10, 1000, 5000).
3. **Antwortzeit** — 5000 Einträge unter 10 s (Vision 12), gemessen am Messbestand; währenddessen warten Schreiber **anderer** Aufgaben nicht (kein Tabellen-Sperre durch Eskalation), einzelne Aufgaben dieses Aufrufs höchstens für die Dauer des Aufrufs.
4. **Kein zweiter Weg** — Ein Eintrag ergibt dieselbe Antwort, Wirkung und Historie wie derselbe PATCH an der Aufgabe; N Einträge dasselbe wie N Einzelaufrufe, die alle gelingen.
5. **Kein Orakel** — unsichtbar und nicht vorhanden sind in einer Sammelanfrage byte-gleich (404), auch in Reihenfolge und Kosten; ein Eingeladener schreibt nie.
6. **Keine Flut** — 5000 geänderte Aufgaben überlaufen keinen Strom-Kanal und schließen kein Abo.

## Optionen

### Entscheidung 1 — Zuschnitt: welcher Weg, welche Operationen

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | **Ein gemischter Stapel** `POST /api/aufgaben/stapel` mit `[{op: "aendern" \| "zustaendige" \| "bewegen" \| …, …}]` | ein Aufruf für alles, was eine Mehrfachauswahl tun kann | eine Sperrfolge für Boardzeile **und** Aufgabenzeilen **und** Personen; Rechte je Operationsart; ein Schema, das jede künftige Art aufnimmt (Endpunkte-Beschreibung, Abtast-Test, Eingeladenen-Test brauchen einen gültigen Körper je Art); der Index-Fehler mischt Arten |
| **B** | **Ein Rahmen, ein Weg je Art**: gemeinsame Grenzen, Fehlerform, Sperrfolge, Ereignisfolge; I0036 baut den Rahmen und die Art „Felder ändern“ (`PATCH /api/aufgaben`); I0064 und I0096 setzen ihre Arten auf denselben Rahmen. Gewählt | der Rahmen ist das Gemeinsame (Szenarien 1, 2, 5, 6), die Art das Verschiedene; Rechte, Sperrfolge und Wirkung je Weg eindeutig; deckt sich mit kanbanD und mit der Zusage in ADR-0075 | je Art ein Weg und ein Test mehr; „bewegen und ändern in einem Aufruf“ geht nicht (die Sicht schickt dann zwei Aufrufe, die einzeln atomar sind) |
| C | Nur den Rahmen ohne Weg | kleinste Karte | das Fertig-Kriterium („Sammeländerung über 3 Aufgaben … 400“) ist nicht abnehmbar; der Rahmen ohne Nutzer ist ungeprüft |

Gewählt B. **Nicht Teil von I0036** (eigene Karten auf dem Rahmen): Mehrfachauswahl bewegen/archivieren (I0064, Sperre der Boardzeile **vor** den Aufgabenzeilen, ADR-0075), Anlegen aus einer Liste (I0096, Nummernkreis zuletzt), Idempotent anlegen (I0039). **Zuständige** und **Commits** über mehrere Aufgaben haben keinen Anlass in Vision oder Auftrag; ihre Transaktionen (`ZustaendigeTransaktion`, `CommitsTransaktion`) bleiben je Aufgabe und werden **nicht** in einer Schleife wiederverwendet — warum, zeigt Entscheidung 2.

### Entscheidung 2 — Schreibform der Art „Felder ändern“

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| V1 | **Schleife** über `AufgabenaenderungTransaktion.SchreibeUnterSperreAsync` je Eintrag in **einer** gemeinsamen `SqlTransaktion` | kein neuer SQL-Code, eine Implementierung der Regeln | Vermutung: 5000 × 7–8 Anweisungen = rund 35 000 Round-Trips; bei 0,2–0,3 ms je Anweisung 7–10 s, also an der Grenze von Szenario 3, und die Zeilensperren (`UPDLOCK, HOLDLOCK`) halten für diese Zeit |
| **V2** | **Mengenform** mit **denselben reinen Regeln**: eine Menge Stände lesen (Aufgabe, Beschreibung, Klasse, Labels, Plätze), je Eintrag im Speicher `Aenderungsentscheidung.Entscheide` und `Feldvergleich.Vergleiche` (unverändert aufgerufen), dann mengenweise schreiben (Aufgabe, Labels, Beschreibung, Historienzeilen). Gewählt | Anweisungen je Aufruf konstant in der Zahl der Einträge (Szenario 2), geschätzt eine Größenordnung unter V1; die Entscheidung bleibt an einer Stelle | neuer Datenzugriff (Mengen-Lesen, Mengen-Schreiben); die Gleichheit mit dem Einzelweg hängt am Test, nicht an derselben Methode |
| V3 | Je Eintrag eine eigene Transaktion, bei Fehler Gegenänderungen | kurze Sperren | Teilzustand sichtbar; bricht „genau eine Transaktion“ (Vision 7) |

Gewählt V2. **Was bewusst in Kauf genommen wird**: zwei Datenzugriffs-Formen derselben Regel (Einzel und Menge). **Durchsetzung**: Äquivalenztest (Szenario 4) über eine Abtastung von Änderungen (jedes Feld einzeln und alle zusammen, `null`-Entfernen, unverändert, veraltete Version, Klasse unbekannt, Eingeladener, Superadmin, unsichtbar): Sammel mit einem Eintrag ≡ Einzelweg (Status, Code, Zustand, Historienzeilen); Sammel mit N Einträgen ≡ N Einzelaufrufe. Die Schätzung „V1 rund 10 s“ ist **nicht gemessen**: fällt die Messung von V2 am Messbestand nicht unter 5 s für 5000 Einträge, nennt der entwickler es als Befund (Rückfall: Blockgröße, Kürzung der Historienzeilen — nicht V1).

### Entscheidung 3 — Sperren

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Alle Aufgabenzeilen in **einer** Anweisung mit `UPDLOCK, HOLDLOCK` | eine Anweisung | SQL Server eskaliert Zeilensperren auf die Tabelle, sobald **eine Anweisung** auf einer Tabelle rund 5000 Sperren hält (Herstellerdokumentation „Lock Escalation“, hier **nicht gemessen**); 5000 Einträge liegen genau dort: eine Tabellensperre auf `dbo.Aufgabe` hielte jeden anderen Schreiber der Instanz bis zum Commit auf |
| **B** | **Aufsteigend nach Id in Blöcken zu 1000 je Anweisung** (Ids im Speicher sortiert, in Scheiben geschnitten, je Scheibe ein Lesen-mit-Sperre in fester Folge), alle in der einen Transaktion, **vor** jedem Schreiben. Gewählt | keine Anweisung nähert sich der Schwelle; die Folge ist über alle Scheiben aufsteigend, zwei Sammelaufrufe sperren nie gegenläufig; Einzelschreiber nehmen genau eine Aufgabenzeile und bilden mit einem Sammelaufruf keinen Zyklus | 5 Anweisungen statt einer (konstant, unabhängig von der Zahl innerhalb der Scheibengröße) |
| C | Eine Sammelsperre der Instanz (`sp_getapplock`) für alle Sammelschreiber | deterministisch ohne Rücksicht auf Pläne | ein Sammelaufruf von 10 s blockiert jeden anderen; Zeitüberschreitung braucht eine eigene Antwort |
| D | Wiederholung bei Deadlock (1205) | keine Folgenregel | „keine Wiederholungsschleife“ (X00007); 500 bei Ausfall der Wiederholung |

Gewählt B; **Maß-Probe im ersten Bau-Schritt** (≤ ½ h, Wegwerf-Datenbank, Muster ADR-0097): (a) 5000 Aufgabenzeilen in Scheiben zu 1000 gesperrt → `sys.dm_tran_locks` zeigt **keine** Sperre der Art `OBJECT` auf `dbo.Aufgabe` im Modus `U`/`X`; (b) zwei Sitzungen sperren 200 gemeinsame Ids in gegenläufiger Anfragereihenfolge, 100 Wiederholungen: **0 × 1205**. Zeigt (a) eine Eskalation, schreibt der entwickler es als Befund; Rückfall ist C. Reihenfolge der Sperren eines Aufrufs: **Aufgaben aufsteigend** → (Klassen, Personen nur lesend unter Snapshot) → Historienanhang → **Zähler zuletzt** (X00007); I0064 setzt die Boardzeile **davor** (Board → Aufgabe, ADR-0075).

### Entscheidung 4 — Körper, Zählung, Reihenfolge der Abweisungen

- **Körpergrenze vor dem Puffern: 8 MiB (8 388 608 Byte)**, sonst 413 `anfrage.zu-gross`, Verbindung schließt (`Jsonanfrage.LiesBegrenztAsync` mit dem Parameter). Rechnung: 5000 Einträge ohne Beschreibung ≈ 5000 × 250 B ≈ 1,2 MiB; mit einer mittleren Beschreibung von 1,5 KiB ≈ 8 MiB; die Worst-Case-Summe (5000 × 130 KiB) ist kein Maß. Grenzprobe fürs Gate: `Content-Length: 8 388 609` (413 vor dem Lesen) **und** chunked mit 9 MiB.
- **Zählung ohne Parsen**: nach dem Puffern, **vor** `JsonDocument.Parse` und vor jeder Datenbank, zählt ein `Utf8JsonReader` die Elemente des Feldes `aenderungen` (nur Token, keine Objekte). Mehr als **5000** → 400 `sammel.zu-gross`; leer → 400 `sammel.leer`. Ein Zählfehler (kaputtes JSON) ist 400 `anfrage.ungueltig`.
- **Reihenfolge**: 401 → 415 `anfrage.kein-json` → 413 → UTF-8 und eine JSON-Tür (ADR-0052) → Zählung (`sammel.zu-gross`, `sammel.leer`) → Form **aller** Einträge in Anfragereihenfolge (Kennung, Felder, Version; kleinster fehlerhafter Index) → doppelte Aufgabe (`sammel.doppelt`, Index des zweiten Vorkommens) → **eine Transaktion**: Sperren aufsteigend → je Eintrag in Anfragereihenfolge Sichtbarkeit (404) → Recht (403) → Stand (409) → Inhalt (`klasse.unbekannt`) → erster Fehler beendet den Aufruf → mengenweise schreiben → Commit → Meldungen. Zustandsunabhängige Fehler (400) gehen den zustandsabhängigen (404/403/409) voraus: ein 400 sagt nichts über Existenz oder Recht (Szenario 5).

### Entscheidung 5 — Fehlerform

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Status und Code des Einzelwegs für den ersten fehlerhaften Eintrag + Zusatzfeld `eintrag`** (Ganzzahl, 0-basiert, Index in `aenderungen`). Gewählt | ein Fehlerkatalog für Einzel und Sammel; ein Agent, der den Einzelweg kann, kann den Sammelweg; 404 bleibt byte-gleich bis auf den Index, den der Aufrufer selbst gesendet hat | ein neues Zusatzfeld: eine Zeile in der Liste von ADR-0073 und in X00004 |
| B | Immer 400 `sammel.eintrag-abgelehnt` mit `grund` | ein Status | ein 400 für „unsichtbar“ wäre verschieden von einem 404 des Einzelwegs; ein zweites Vokabular |
| C | Liste aller Fehler je Eintrag | ein Aufruf zeigt alles | Größe (5000 Zeilen), Orakel über viele Einträge, Prüfarbeit über den ersten Fehler hinaus |

Gewählt A. Das Fertig-Kriterium („dritte ungültig → 400 `{fehler}`“) gilt für Formfehler wörtlich: 400 `titel.ungueltig` mit `eintrag: 2`. Das Feld `eintrag` steht **nur** an Fehlern, die einem Eintrag gehören (`sammel.doppelt` und alle Einzelcodes); `sammel.zu-gross`, `sammel.leer`, `anfrage.*` tragen es nicht.

### Entscheidung 6 — Ereignisse

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Je Aufgabe und Board `aufgabe.geaendert` wie der Einzelweg | keine Änderung an der Oberfläche | 5000 Meldungen je Board gegen einen Kanal mit 32 Plätzen: jedes Abo des Boards wird geschlossen (Szenario 6) |
| **B** | **Eine Meldung je betroffenem Board nach dem Commit**: Art `aufgaben.geaendert`, Board, Zahl der Aufgaben, keine Kennungen (Muster ADR-0075 Entscheidung 6 „Weckruf, dann nachlesen“); Sichten und offene Fenster des Boards lesen neu. Gewählt | ein Rahmen je Board und Lauf; keine Überlast; die Historie trägt trotzdem **je Aufgabe** ihre Zeilen | neue Meldungsart: `strom.js` und die Fenster müssen sie behandeln (kleine Oberflächenänderung in dieser Karte) |
| C | Je Aufgabe bis 25, darüber eine Meldung | alte Sicht bleibt für kleine Mengen unverändert | zwei Pfade und eine Schwelle, die jemand testen muss |

Gewählt B. Gemeldet wird erst nach dem Commit; ein Aufruf ohne Änderung (alle Einträge unverändert) schreibt nichts und meldet nichts.

## Entscheidung

1. **Zuschnitt (B)**: ein Rahmen (A00152) und in I0036 eine Art, `PATCH /api/aufgaben` „gesammelt ändern“ (A00153); weitere Arten (bewegen, archivieren, anlegen) bauen ihre Karten auf dem Rahmen; nie gemischt.
2. **Schreibform (V2)**: Mengenform mit den **unveränderten** reinen Regeln des Einzelwegs; Äquivalenztest ist die Durchsetzung.
3. **Sperren (B)**: Aufgabenzeilen aufsteigend in Scheiben zu 1000 vor jedem Schreiben, Zähler zuletzt; Maß-Probe (Eskalation, Gegenlauf).
4. **Körper und Zählung**: 8 MiB vor dem Puffern, Zählung ohne Parsen vor der Datenbank, 5000 → 400 `sammel.zu-gross`, Formfehler vor Zustandsfehlern.
5. **Fehlerform (A)**: Status und Code des Einzelwegs, Zusatzfeld `eintrag`; Codes neu: `sammel.zu-gross`, `sammel.leer`, `sammel.doppelt`.
6. **Ereignisse (B)**: eine Meldung `aufgaben.geaendert` je Board nach dem Commit.
7. **Weg**: `PATCH /api/aufgaben`, `.AuchMitKey()`, **kein** `.AuchBeiPasswortpflicht()`, `.Wirkung(Wirkungen.AufgabeBearbeiten)` (Art `aufgabe`, jede genannte Aufgabe verlangt `bearbeiten`; keine neue Wirkungsart, der Wertevorrat der Beschreibung bleibt). Körper `{"aenderungen": [{"aufgabe": "<guid>", "version"?: n, "titel"?, "beschreibung"?, "klasse"?, "labels"?, "faellig"?}]}` mit den Feldregeln und `null`-Regeln des Einzelwegs. Antwort `200 {"aufgaben": [{"aufgabe", "version", "geaendert"}]}` in Anfragereihenfolge (kleine Form, nicht die Leseantwort: 5000 Leseantworten wären Megabytes), `Cache-Control: no-store`.
8. **Rechte**: je Eintrag dieselbe Frage wie der Einzelweg (`SichtbarePlaetze`, `Bearbeitungsrecht`, Durchgriff des Superadmin, eingeladen schreibt nie) in Mengenform; Äquivalenztest. Nimmt `karte/35` vorher `Aufgabensichtbarkeit` auf `main`, benutzt der Bau dieses Prädikat statt einer eigenen Kopie, sonst legt er die Mengenform an und ADR-0097 nutzt sie (wer später merged, gleicht an).
9. **Endpunkte-Beschreibung**: Zusammenfassung höchstens 170 Zeichen (ein Weg kostet in der Kurzform rund 100, in der Vollform rund 300 Byte); die Grenzen der Kurzform (24 576 Byte) und der Vollform (49 152 Byte) werden **nicht** angehoben; der Bau meldet die gemessene Größe, die Fehlercodes stehen in `openapi.json`, nicht in der Liste.

## Konsequenzen

**Positiv:** Der Rahmen steht einmal; I0064, I0096 und die Spalten-Archivierung haben Grenze, Fehlerform, Sperrfolge und Meldung fertig. Ein Agent kann 5000 Änderungen in einem Aufruf schicken und weiß bei jedem Fehler, welcher Eintrag es war. Fehler- und Rechtekatalog bleiben die des Einzelwegs.

**Negativ / in Kauf zu nehmen:**
- Zwei Zugriffsformen derselben Regel (Entscheidung 2), bewacht von einem Äquivalenztest.
- `Version` je Aufgabe steigt um eins je **geänderter** Aufgabe; Menschen mit offenem Fenster auf einer dieser Aufgaben sehen `aufgabe.veraltet` beim nächsten Speichern (wie beim Einzelweg).
- Einträge ohne `version` überschreiben (ADR-0048 4-A „der Letzte gewinnt“); der Sammelweg ist **nicht** wiederholungssicher ohne `version`; mit `version` ist die Wiederholung `409 aufgabe.veraltet` am ersten bereits geänderten Eintrag.
- Eine neue Meldungsart: wer die Oberfläche nicht nachzieht, sieht Änderungen erst beim nächsten Lesen.
- 8 MiB Körper je Aufruf im Speicher (zweimal, Puffer und Dokument): bei der Flut-Grenze je Key (I0047) tragbar, bei vielen gleichzeitigen Keys ein Messpunkt (Matrix S5).

**Durchsetzung:** Zähler am einzigen Lese- und Schreibort (Anweisungen je Aufruf bei 1, 10, 1000, 5000 Einträgen gleich; 5001 → 0); Mutanten: Grenze 4999/5000/5001, Zählung nach der Datenbank, Scheibengröße 5000, absteigende Sperrfolge, Commit je Scheibe (Haken nach dem ersten Schreibblock), Meldung vor dem Commit, Meldung je Aufgabe; Äquivalenztest zum Einzelweg; Allquantor aus ADR-0088 (Eingeladener, Wirkung `aufgabe`); Sichtbarkeitstest aus ADR-0089 (Differenz „mit und ohne eine unsichtbare Aufgabe im Aufruf“); Architekturtest: der Rahmen ist der einzige Ort, der `5000` und `8 MiB` nennt.

## Pre-Mortem

1. **Tabellensperre.** Die Scheiben sind zu groß oder ein Lesen ohne Scheibe schleicht sich ein; ein Sammelaufruf hält `dbo.Aufgabe` für 8 s, andere Schreiber laufen in Zeitüberschreitungen. Früh-Indikator: `sys.dm_tran_locks` zeigt `OBJECT`-Sperre; Probe (a) im ersten Schritt. Gegenmittel: Blöcke, Probe, Rückfall C.
2. **Der Sammelweg weicht vom Einzelweg ab.** Eine Regel wird beim Einzelweg geändert (neues Feld, neue Grenze), die Mengenform bleibt stehen. Früh-Indikator: der Äquivalenztest hat kein Feld für das neue Merkmal. Gegenmittel: er läuft über die **Liste der Felder** der Aenderungsanfrage, ein neues Feld ohne Testzeile ist rot.
3. **Orakel über die Reihenfolge.** Ein Formfehler an Index 7 verdeckt die 404 an Index 2 — oder umgekehrt, und ein Angreifer liest aus der Wahl des Codes Existenz ab. Früh-Indikator: dieselbe Anfrage mit einer unsichtbaren und einer nicht vorhandenen Aufgabe liefert verschiedene Bytes. Gegenmittel: Reihenfolge Entscheidung 4, Differenztest.
4. **Strom-Sturm oder stille Sicht.** Meldung je Aufgabe (Kanäle voll) oder gar keine (Sicht bleibt alt). Früh-Indikator: aufzeichnender Verteiler zählt je Aufruf ≠ Zahl der Boards. Gegenmittel: Zählertest, `strom.js`-Test mit Fake-Strom.
5. **Halb geschrieben.** Ein Fehler beim zweiten Schreibblock hinterlässt den ersten. Früh-Indikator: Zeilenzähler nach einem Haken-Fehler ≠ vorher. Gegenmittel: eine Transaktion, Haken nach dem ersten Block.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Darf der Sammelweg die Beschreibung ändern?** Empfehlung: ja, Parität mit dem Einzelweg und kanbanD („Felder wie PATCH“); die Körpergrenze von 8 MiB trägt es. Alternative: nur Titel, Klasse, Labels, Fälligkeit (Körper ≤ 2 MiB), Beschreibung bleibt am Einzelweg.
2. **Genügt „keine Wiederholungssicherheit ohne `version`“** für Agenten? Empfehlung: ja; wer Wiederholbarkeit braucht, sendet `version` je Eintrag (409 am ersten schon geänderten); ein Idempotenzschlüssel ist I0039 und nicht Teil dieser Karte.

## Quellen / Bezüge

- Code: `Source/KanbanE.BL/Aufgaben/Aendern/AufgabenaenderungTransaktion.cs`, `Aenderungsentscheidung.cs`, `Feldvergleich.cs`, `Aenderungsanfrage.cs`; `Aufgaben/AufgabenRepository.cs` (`SperreStand`), `Boards/Platzierung/PlatzRepository.cs`; `Aufgaben/Zustaendige/ZustaendigeTransaktion.cs`; `Aufgaben/Commits/CommitsTransaktion.cs`; `Datenzugriff/SqlTransaktion.cs`; `Source/KanbanE.Web/Aufgaben/Aufgabenaenderungsendpunkt.cs`, `Jsonanfrage.cs`, `Api/Wirkungen.cs`, `Protokoll/Abweisung.cs`; `Source/KanbanE.BL/Wege/Wegwirkung.cs`
- Dokumente: Vision Leitplanken 7, 8, 12; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Zeilen 40, 60, 270); WBS I0036, I0064, I0096, I0039, I0242, I0111; kanbanD `src/web/endpunkte.rs:43–48, 110–120`; Vorgänger `herkunft.md` H014, H017, H019
- ADRs: 0048, 0052, 0055, 0064, 0073, 0075, 0088, 0089, 0090, 0092, 0097 (`karte/35`); Bausteine A00152 (neu), A00153 (neu), A00031, A00080, A00099; Aspekte X00004, X00007, X00012
