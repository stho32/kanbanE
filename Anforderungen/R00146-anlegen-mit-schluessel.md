---
id: R00146
status: Neu
datum: 2026-12-14
---

# R00146: Anlegen mit Schlüssel

## Beschreibung

Ein Agent legt über `POST /api/aufgaben` eine Aufgabe mit einem eigenen Schlüssel (`key`) an, zum Beispiel ein Sensor mit dem Kennzeichen seines Befunds. Gibt es auf diesem Board schon eine Karte mit diesem Schlüssel, entsteht keine zweite: die Antwort ist 200 mit dem gespeicherten Stand der vorhandenen Karte, und nichts wird geschrieben. Das gilt auch bei Wiederholungen nach einer verlorenen Antwort und bei gleichzeitigen Aufrufen.

Diese Anforderung klammert das Feature F0118 „Anlegen mit Schlüssel“ der Interaction I0039. Das Wiederöffnen einer archivierten Karte über den Schlüssel ist das Feature F0119 und kommt mit I0111 (PO #39 (1)); I0039 ist erst grün, wenn beide Features grün sind.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Mensch und Agent gleichberechtigt, der Agent über die REST-API), Zielbild 2 (ein Agent darf nie mehr als sein Benutzer) und Leitplanke 7 (jede schreibende Aktion eine Transaktion).

Nicht Umfang: das Wiederöffnen archivierter Karten (F0119, Braucht I0111); der Filter `schluessel` beim Lesen (F0113 unter I0035, siehe Akzeptanzkriterien „Auffindbar“); ein Schlüssel im Dialog der Oberfläche (ADR-0016 Entscheidung 6 C — der Dialog sendet keinen); das Ändern oder Löschen eines Schlüssels.

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Abschlussspalte](../Dokumentation/Domaenenwissen/D00004-abschlussspalte.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)

„Schlüssel (einer Karte)“ fehlt im Glossar — nicht zu verwechseln mit dem [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md) (Missing-Docs).

## User Stories

### US-1
**Einen Befund genau einmal anlegen**

Als Agent eines Sensors mit dem API-Key eines Bearbeiters von „Entwicklung“ möchte ich eine Aufgabe mit dem Schlüssel meines Befunds anlegen, damit derselbe Befund auch bei jeder Wiederholung genau eine Karte auf dem Board hat.

**Szenario: erste Anlage und Wiederholung**
- **Gegeben** Board „Entwicklung“ ohne Karte mit Schlüssel `k4`
- **Wenn** der Agent die Aufgabe „Login reparieren“ mit `key: "k4"` anlegt und denselben Aufruf danach wiederholt
- **Dann** antwortet der erste Aufruf mit 201 und der zweite mit 200, beide mit derselben GUID und Nummer
- **Und** auf „Entwicklung“ liegt genau eine Karte „Login reparieren“, die Historie nennt genau eine Anlage, und die nächste Anlage ohne Schlüssel bekommt die nächste Nummer ohne Lücke

**Szenario: Wiederholung mit anderem Inhalt**
- **Gegeben** auf „Entwicklung“ die Karte „Login reparieren“ mit Schlüssel `k4` in „Offen“, ohne Zuständige
- **Wenn** der Agent eine Aufgabe „Login dringend reparieren“ mit `key: "k4"`, Spalte „In Arbeit“ und einer Zuständigen anlegt
- **Dann** kommt 200 mit Titel „Login reparieren“, Spalte „Offen“ und ohne Zuständige
- **Und** die Karte ist unverändert, die Historie hat keinen neuen Eintrag

**Szenario: Schreibweise**
- **Gegeben** auf „Entwicklung“ eine Karte mit Schlüssel `k4`
- **Wenn** der Agent mit `key: " k4 "` und danach mit `key: "K4"` anlegt
- **Dann** trifft ` k4 ` die vorhandene Karte (200), `K4` legt eine neue an (201)

**Szenario: ungültiger Schlüssel**
- **Gegeben** Board „Entwicklung“, der Agent darf dort bearbeiten
- **Wenn** er mit `key: "   "` anlegt
- **Dann** kommt 400 `key.ungueltig`, und es entsteht keine Aufgabe

### US-2
**Je Board ein eigener Schlüssel**

Als Agent, der denselben Befund auf zwei Boards meldet, möchte ich auf jedem Board eine eigene Karte mit demselben Schlüssel bekommen, damit ein Befund auf einem Board nie die Karte eines anderen Boards trifft.

**Szenario: zweites Board**
- **Gegeben** auf „Entwicklung“ eine Karte mit Schlüssel `k4`, auf „Personal“ keine; der Agent darf auf beiden bearbeiten
- **Wenn** er auf „Personal“ mit `key: "k4"` anlegt
- **Dann** kommt 201 mit einer neuen GUID, und die Karte auf „Entwicklung“ bleibt unverändert

### US-3
**Gleichzeitige Wiederholungen**

Als Betreiber eines Sensors, der nach einem Neustart viele Meldungen auf einmal schickt, möchte ich, dass gleichzeitige Anlagen mit demselben Schlüssel genau eine Karte ergeben, damit kein Befund doppelt auf dem Board steht.

**Szenario: 20 gleichzeitige Aufrufe**
- **Gegeben** Board „Entwicklung“ ohne Karte mit Schlüssel `k4`, Nummernzähler bei 41
- **Wenn** 20 Aufrufe mit `key: "k4"` gleichzeitig ankommen
- **Dann** antwortet genau einer mit 201 und 19 mit 200, alle mit derselben GUID und der Nummer 42
- **Und** keine Antwort ist 500, und die nächste Anlage auf „Entwicklung“ bekommt die Nummer 43

### US-4
**Kein Verrat über den Schlüssel**

Als Administrator von „Personal“ möchte ich, dass niemand ohne Recht über Schlüssel etwas über die Karten meines Boards erfährt, damit Schlüssel keine Hintertür zu Inhalten sind.

**Szenario: ohne Sicht**
- **Gegeben** auf „Personal“ eine Karte mit Schlüssel `k4`; ein Agent mit dem API-Key eines Benutzers, der „Personal“ nicht sieht
- **Wenn** er auf „Personal“ einmal mit `key: "k4"`, einmal mit `key: "frei"` und einmal ohne `key` anlegt
- **Dann** sind die drei Antworten byte-gleich (404), Kopfzeilen ohne `date` eingeschlossen

**Szenario: nur eingeladen**
- **Gegeben** dieselbe Karte; ein Benutzer, der auf „Personal“ nur eingeladen ist
- **Wenn** er mit `key: "k4"` und ohne `key` anlegt
- **Dann** sind beide Antworten byte-gleich (403)

## Funktionale Anforderungen
- `POST /api/aufgaben` nimmt das optionale Feld `key` (Text) an; ohne `key` bleibt das Anlegen unverändert.
- Der Schlüssel wird vor jedem Vergleich in seine Speicherform gebracht: NFC, an den Rändern getrimmt samt Füllzeichen, 1 bis 128 Codepunkte, mindestens ein sichtbares Zeichen, keine Steuer-, Trenn- oder Formatzeichen; sonst 400 `key.ungueltig`; `key`, der kein Text ist, ebenso.
- Groß- und Kleinschreibung zählen: `K4` und `k4` sind verschiedene Schlüssel (PO #39 (3b)).
- Ein Schlüssel ist je Board eindeutig und gilt, solange die Karte auf dem Board liegt; die Datenbank erzwingt das.
- Ein Treffer antwortet 200 mit dem gespeicherten Stand und dem Schlüssel in Speicherform und schreibt nichts: keine Aufgabe, kein Platz, kein Historieneintrag, keine Nummer, keine Meldung im Ereignisstrom (PO #39 (3a)).
- Ein Treffer auf eine Karte in einer Abschlussspalte antwortet 200 und ändert nichts (PO #39 (3c)).
- Recht und Sichtbarkeit werden vor dem Schlüssel geprüft; ohne Sicht oder Bearbeitungsrecht ist die Antwort dieselbe wie ohne `key`.
- Der Schlüssel ist nach der Anlage unveränderlich; `PATCH` kennt kein `key` (PO #39 (3d)).
- Der Historieneintrag der Anlage nennt den Schlüssel.

## Nicht-funktionale Anforderungen
- Sicherheit: Label `sicherheit`; Angriffsmatrix `Angriffsmatrix-I0039` mit D1–D5 und D8 aus ADR-0100 (D6 mit F0119, D7 mit F0113); Protokollzeilen nennen den Schlüssel nie im Wortlaut, nur seine Länge.
- Grenzen: Körper des Wegs höchstens 16 KiB (darüber 413 `anfrage.zu-gross`, unverändert); API-Beschreibung gemessen Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B — Grenzen nie anheben.
- Last: eine Wiederholung ist ein Lesen und berührt den Nummernzähler nicht.

## Akzeptanzkriterien

### Kriterium des Features (F0118)
- [x] Gegeben Board „Entwicklung“ ohne Schlüssel `k4`, wenn ein Bearbeiter eine Aufgabe mit `key: "k4"` anlegt, dann kommt 201.
- [x] Gegeben die so angelegte Karte, wenn erneut mit `key: "k4"` angelegt wird, dann kommt 200 mit derselben GUID und Nummer, und die Zahl der Aufgaben, Plätze und Historieneinträge sowie der Nummernzähler sind vor und nach dem Aufruf gleich.
- [x] Gegeben die Karte „Login reparieren“ mit `k4` in „Offen“ ohne Zuständige, wenn mit `k4`, Titel „Anders“, Spalte „In Arbeit“ und einer Zuständigen angelegt wird, dann kommt 200 mit „Login reparieren“, „Offen“ und ohne Zuständige, und die Karte ist unverändert.
- [x] Gegeben eine Karte mit `k4`, wenn mit ` k4 ` angelegt wird, dann kommt 200 mit derselben GUID und `key: "k4"`; mit `K4` kommt 201 mit einer neuen GUID.
- [x] Gegeben eine Karte mit `k4` auf „Entwicklung“, wenn auf „Personal“ mit `k4` angelegt wird, dann kommt 201 mit einer neuen GUID.
- [x] Gegeben eine Karte mit `k4` in der Abschlussspalte „Erledigt“, wenn mit `k4` angelegt wird, dann kommt 200, und die Karte liegt weiter in „Erledigt“.

### Form des Schlüssels
- [x] Gegeben ein Bearbeiter, wenn er mit einem Schlüssel aus 128 Codepunkten anlegt, dann kommt 201; mit 129 Codepunkten kommt 400 `key.ungueltig`.
- [x] Gegeben ein Bearbeiter, wenn er mit `key` leer, nur aus Leerzeichen, mit Zeilenumbruch, mit U+202E, als Zahl oder als Liste anlegt, dann kommt jeweils 400 `key.ungueltig`; mit einem einzelnen Surrogat kommt 400 `anfrage.ungueltig` (die Tür der Fremdtexte weist es vor dem Feld ab, Festlegung E1 der Angriffsmatrix I0039), und es entsteht keine Aufgabe.
- [x] Gegeben eine Karte mit Schlüssel `ä` (U+00E4), wenn mit `ä` in zerlegter Form (a + U+0308) angelegt wird, dann kommt 200 mit derselben GUID.
- [x] Gegeben `key` ohne `board`, wenn angelegt wird, dann kommt 400 `board.fehlt`.

### Gleichzeitige Anlagen
- [x] Gegeben Board „Entwicklung“ ohne `k4` und Nummernzähler 41, wenn 20 Aufrufe mit `k4` gleichzeitig ankommen, dann kommt genau eine 201 und 19 mal 200, alle mit derselben GUID und Nummer 42, keine 500, und die nächste Anlage bekommt 43.
- [x] Gegeben zwei Anlagen mit demselben Schlüssel, die sich zwischen Suche und Speichern überholen, wenn die zweite zuerst speichert, dann antwortet die erste mit 200 und der GUID der zweiten (deterministisch geprüft, nicht nur durch Threads).

### Kein Orakel
- [x] Gegeben eine Karte mit `k4` auf „Personal“, wenn ein Benutzer ohne Sicht auf „Personal“ mit vergebenem, freiem, ungültigem und ohne `key` anlegt, dann sind alle vier Antworten byte-gleich (404).
- [x] Gegeben dieselbe Karte, wenn ein nur Eingeladener mit `key: "k4"` und ohne `key` anlegt, dann sind beide Antworten byte-gleich (403).
- [x] Gegeben `k4` auf einem für den Aufrufer unsichtbaren Board, wenn er auf „Entwicklung“ mit `k4` anlegt, dann kommt 201 wie ohne den fremden Schlüssel.

### Unveränderlich, Historie, Protokoll, Beschreibung
- [x] Gegeben eine Karte mit `k4`, wenn sie per `PATCH` mit `key: "k5"` geändert wird, dann trifft eine folgende Anlage mit `k4` weiter diese Karte und eine mit `k5` legt neu an.
- [x] Gegeben eine Anlage mit `k4`, wenn die Historie der Karte gelesen wird, dann nennt der Eintrag der Anlage `k4`.
- [x] Gegeben ein Markenwort als Schlüssel, wenn angelegt, wiederholt und gleichzeitig angelegt wird, dann steht das Markenwort in keiner Protokollzeile.
- [x] Gegeben die API-Beschreibung, wenn sie gelesen wird, dann nennt sie `key`, die Antwort 200 und `key.ungueltig`, und gemessen bleiben Kurzform ≤ 24 576 B und Vollform ≤ 49 152 B.
- [x] Gegeben ein Körper mit 16 385 Byte, wenn angelegt wird, dann kommt 413 `anfrage.zu-gross`; ein Schlüssel aus 128 Vier-Byte-Zeichen (512 Byte) bleibt darunter und ergibt 201.

### Auffindbar (abgenommen mit F0113)
- [ ] Gegeben auf „Entwicklung“ eine Karte mit `k4` und auf „Personal“ eine mit `k4`, wenn ein Benutzer, der nur „Entwicklung“ sieht, `GET /api/aufgaben?schluessel=k4` ruft, dann kommt nur die Karte auf „Entwicklung“ (PO #35 (1)). Gebaut und abgehakt mit F0113 unter I0035; mit F0118 allein nicht prüfbar, weil der Lesefilter dort entsteht.

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Aufgaben/Schluessel/` (Komponente A00155), Einstieg im Interactor `Source/KanbanE.BL/Aufgaben/AufgabeAnlegen.cs`, dünner Adapter in `Source/KanbanE.Web/Aufgaben/Aufgabenendpunkt.cs`, Migration `Source/KanbanE.BL/Migrationen/0049_aufgabe_schluessel.sql`; Tests spiegeln die Themenordner in Einheits-, Integrations- und Akzeptanztestprojekt.

## Technische Überlegungen

Entscheidungsgrundlage: ADR-0100 (Entscheidungen 1 B, 2 B, 3 A, 4 B, 5 A), A00155, Aspekte X00007 und X00014. Die Bubbles B1495–B1502 der WBS sind **Vorplanung** — welche es am Ende werden, entscheidet der entwickler.

### Ablauf
1. **Tür** (`Aufgabenendpunkt`): `key` ist Text oder fehlt, sonst 400 `key.ungueltig`.
2. **Interactor** `AufgabeAnlegen` — Reihenfolge und Hausregeln bleiben (Recht vor Wert, Nachtragsrecht, Nummer zuletzt):
   - 2.1 Board sichtbar und Bearbeitungsrecht (404/403 wie bisher), Nachtragsrecht.
   - 2.2 Form von Titel, Zuständigen und Schlüssel (`Schluesselregel.Pruefe`).
   - 2.3 In der einen Transaktion: Anlageort prüfen, dann bei gesetztem Schlüssel `SchluesselRepository.SucheAsync`.
     - 2.3.1 Treffer: Stand der Karte lesen, `SchluesselGetroffen`, nichts schreiben.
     - 2.3.2 Kein Treffer: Haken `NachDerSchluesselsuche`; anlegen wie bisher; nach dem Platz und vor der Nummer `FuegeEinAsync`; `aufgabe.angelegt` trägt `key`.
   - 2.4 Wettlauf: `SchluesselBereitsVergeben` (nur `PK_AufgabeSchluessel`) → Rollback, in neuer Transaktion einmal nachlesen (2.3.1); ist kein Treffer da, genau einmal neu anlegen, danach 500 mit Protokollzeile.
3. **Antwort**: 201 bzw. 200 mit `Aufgabenantwort` samt `key`.

### Grobentwurf

**Wichtige Einstiegsstellen:** Migration 0049 (beim Start eingespielt); `AufgabeAnlegen.AusfuehrenAsync`; `Aufgabenendpunkt` (Feld, Statusabbildung 200); Beschreibung des Wegs (`Beschreibe`).

**Klassen-Entwurf:**
- `Schluesselregel` (Kalkulator, pur) — macht aus rohem Text die Speicherform über `Einzeiler`, 1–128 Codepunkte.
  - `string? Pruefe(string? roh)`
- `SchluesselRepository` (Repository, wirft) — sucht und fügt ein in der Transaktion des Aufrufers; erkennt nur `PK_AufgabeSchluessel`.
  - `Task<Guid?> SucheAsync(SqlTransaktion tx, int boardId, string schluessel, CancellationToken ct)`
  - `Task<Schluesseleinfuegung> FuegeEinAsync(SqlTransaktion tx, int boardId, Guid aufgabeId, string schluessel, CancellationToken ct)`
- `Schluesseleinfuegung` (Ergebnis, immutable) — `Eingefuegt` oder `SchluesselBereitsVergeben`.
- `Aufgabenanlageergebnis.SchluesselGetroffen` (DTO) — gespeicherter Stand der getroffenen Karte; dazu `SchluesselAbgelehnt` für 400.

### Änderungen an bestehenden Klassen
- `AufgabeAnlegen`: Schlüssel prüfen, suchen, einfügen, Wettlauf; Haken `NachDerSchluesselsuche` (internal, wie `NachDerAufloesung`).
- `Aufgabenanfrage`, `Aufgabeneingabe(pruefung)`: Feld Schlüssel.
- `Aufgabenendpunkt`: Feld `key`, 200 für `SchluesselGetroffen`, `key.ungueltig`; Beschreibung.
- `Aufgabenanlegeschritt` bzw. Ereignis `aufgabe.angelegt`: `key` in `Neu`.

## Tests
Nach Skill `test-pyramide`; Akzeptanzkriterien laufen als Integrationstests gegen den Interactor, der Weg selbst über den API-Treiber (keine Oberfläche, kein Browser-E2E).

**Kandidaten für Unit Tests:** `Schluesselregel` (pure Form, Ränder aus „Form des Schlüssels“).

**Integration (SQL Server, Ebene je Kriterium):** Schema und Fang (B1495, B1497); Interactor mit Zählern vor/nach samt Positivkontrolle (Kriterium des Features, Abschlussspalte, Historie); Wettlauf deterministisch über den Haken und 20 gleichzeitige Aufrufe mit Mutanten „Fang entfernt“, „Fang fängt jede 2627“, „Fang antwortet 409“, „Wiederholung ohne Grenze“.

**Akzeptanz (API-Treiber):** Feld und Statuscodes, Form an der Tür, Kein Orakel (byte-gleich, Mutant „Suche vor der Rechteprüfung“), `PATCH`, Protokoll mit Markenwort, Beschreibung und Größen, Körpergrenze.

## Abhängigkeiten
- Abhängig von: I0031 und I0094 (WBS-Vorbedingungen von I0039); ADR-0100, A00155.
- Blockiert: F0119 „Archivierte Karte wieder öffnen“ (Braucht I0111, F0118); F0113 „Filter Schlüssel“ (I0035, auf main); I0040 „Befund erledigt sich“ (Braucht I0039).

## Umfang
F0118: 8 Bubbles (B1495–B1502), 6 klar zu je 2 h und 2 unklar (B1498 Interactor, B1499 Wettlauf) zu je 2–4 h — Rest 12 h klar + 4–8 h unklar (Richtwerte, ungemessen). Nicht enthalten: F0119 (nur bis Feature geplant, Braucht I0111).

## Offene Fragen
- keine an den Auftraggeber; Zuschnitt, Recht und Festlegungen entschied der product-owner (PO #39 (1)–(3)).

## Manuelle Vorbereitungstätigkeiten
- Nummer der Migration (0049) vor dem Bau gegen main und alle `karte/*` prüfen.

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Ein Sensor, der heute `key` sendet, erzeugt bei jeder Wiederholung eine neue Karte, weil `POST /api/aufgaben` das Feld ignoriert — nach einer verlorenen Antwort oder einem Neustart steht derselbe Befund mehrfach auf dem Board. Wenn der Schlüssel je Board in einer eigenen Tabelle mit Primärschlüssel liegt und eine Wiederholung nur liest, dann führt jede Wiederholung — auch gleichzeitig — zu derselben Karte, und die Datenbank verhindert die Dublette selbst dann, wenn der Programmcode die Vorabfrage vergäße. Dadurch kann ein Agent ohne eigenes Gedächtnis sicher wiederholen, und I0040 („Befund erledigt sich“) findet die Karte über ihren Schlüssel wieder. Der Hebel liegt am Anlegen selbst und nicht beim Sensor: nur kanbanE sieht alle Aufrufe und kann den Wettlauf entscheiden.

## Missing-Docs
- Glossar: „Schlüssel (einer Karte)“ fehlt und ist vom API-Key abzugrenzen.

## Notizen
Verworfene Alternativen (ADR-0100):
- Schlüssel als Spalten an der Aufgabe: bliebe nach dem Verlassen des Boards belegt und würde zum Orakel.
- Schlüssel an `dbo.Platz`: fremde Datenhoheit (`Boards`).
- Nur Vorabfrage ohne Fang: Dublette oder 500 im Wettlauf; Bereichssperre oder `sp_getapplock`: zusätzliche Sperrart ohne Gewinn.
- 409 oder Upsert bei abweichendem Inhalt: bricht die Idempotenz bzw. umgeht die Regeln des `PATCH`.
- Groß-/Kleinschreibung falten oder Zeichen einschränken: erfindet Identität bzw. ist unnötig eng.
