---
id: R00122
status: Erledigt
datum: 2026-12-11
---

# R00122: Boardübersicht über die API lesen

## Beschreibung

Ein angemeldeter Mensch liest mit seiner Sitzung die Boards, die er sieht, als Verwaltungsliste: je Board eine Zeile mit Titel, Adresse, eigener Rolle, Kartenzahl, Kennung des Nummernkreises und eigener letzter Nutzung, getrennt nach aktiven und archivierten Boards, seitenweise, sortiert nach letzter Nutzung oder Titel und durchsuchbar. Die Liste zeigt nie etwas über ein Board, das er nicht sieht, und bleibt auch bei 10 000 Boards und großen Boards schnell. Sie ist der Server-Weg, auf dem die Seite „Boardübersicht“ (I0247, I0248) aufbaut; diese Anforderung umfasst nur das Lesen, keine Oberfläche und keine Aktion.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 12 (Last und Antwortzeiten: 1000 Boards, API p95 unter 300 ms) und die Regel „Rechte und Sichtbarkeit an einer Stelle“ (nur Sichtbares, überall); Wunsch des Auftraggebers nach einer Übersicht über alle Boards (Auftrag #268).

Nicht Umfang (ADR-0081, PO #268): Seite, Reiter und Einstiege (I0247, I0248, I0161); Aktionen je Zeile; Lesen mit API-Key; Rollenfilter und Sortierung nach Kartenzahl (PO #268 (5)); Sammelaktionen (PO #268 (6)); eine Gesamtzahl der aktiven Boards; Rückbau von `GET /api/archivierte-boards` (I0249).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Zuletzt benutztes Board](../Dokumentation/Domaenenwissen/D00020-zuletzt-benutztes-board.md)

„Boardübersicht“ und „eigene Rolle (auf einem Board)“ fehlen im Glossar — Eintrag durch den fachspezialisten. „Rolle“ heißt hier die eigene Stufe auf dem Board (`eingeladen`, `bearbeiten`, `administrator`).

## User Stories

Personen und Daten: 1000 aktive Boards; `mi` Mira Imhof sieht 40 davon (Administratorin auf 3, darunter „Bau“; bearbeiten auf 30; eingeladen auf 7); das archivierte Board „Altsystem“ (`altsystem`, 3 Karten, eigener Nummernkreis mit Kennung `altsystem`) mit `mi` als Administratorin und `tk` Tom Kraus als Bearbeiter; `jb` Jonas Bauer eingeladen auf „Altsystem“; der Superadmin ohne eigenes Recht auf irgendeinem Board. Weg: `GET /api/board-uebersicht` mit `zustand` (`aktiv` | `archiviert`), `sortierung` (`zuletzt` | `titel`), `q`, `seite`, `proSeite` (A00131).

### US-1

**Meine Boards mit dem, was ich über sie wissen muss**

Als `mi`, die viele Boards in verschiedenen Rollen nutzt, möchte ich meine Boards als Liste mit eigener Rolle, Kartenzahl, Kennung und meiner letzten Nutzung lesen, damit ich erkenne, welche ich verwalte und welche veraltet sind.

**Szenario: erste und zweite Seite**
- **Gegeben** `mi` sieht 40 aktive Boards von 1000
- **Wenn** sie die Boardübersicht ohne Parameter liest
- **Dann** enthält die erste Seite 25 Boards und meldet `weiter`
- **Und** die zweite Seite enthält 15 Boards ohne `weiter` (25 + 15 = 40), zusammen genau ihre 40

**Szenario: eine Zeile**
- **Gegeben** „Bau“ (`bau`) mit 12 Karten und eigenem Nummernkreis, `mi` als Administratorin, zuletzt von ihr am 2026-12-10 10:00 geöffnet und von `tk` am 2026-12-11 09:00
- **Wenn** `mi` die Boardübersicht liest
- **Dann** trägt die Zeile „Bau“ Adresse `bau`, Rolle `administrator`, 12 Karten, Kennung `bau`, zuletzt benutzt 2026-12-10 10:00 und `ueberSuperadmin` falsch
- **Und** ein Board, das `mi` nie geöffnet hat, trägt keine letzte Nutzung und steht hinter allen benutzten

### US-2

**Sortieren und Suchen wie im Umschalter**

Als `mi` möchte ich die Liste nach Titel sortieren und nach Titel oder Adresse durchsuchen, damit ich ein Board unter vielen schnell finde.

**Szenario: Titelsortierung**
- **Gegeben** `mi` sieht „Bau“ (Id 7), „Bau“ (Id 3) und „Anlage“
- **Wenn** sie mit `sortierung=titel` liest
- **Dann** lautet die Folge „Anlage“, „Bau“ (Id 3), „Bau“ (Id 7)

**Szenario: Suche wie im Umschalter**
- **Gegeben** `mi` sucht „al“
- **Wenn** sie die Boardübersicht mit `q=al` und den Umschalter mit `q=al` liest
- **Dann** nennen beide dieselben aktiven Boards in derselben Folge

### US-3

**Archivierte, die ich verwalte**

Als `mi` möchte ich im Zustand „archiviert“ die archivierten Boards sehen, die ich verwalte, mit Wann und Wer, und ihre Zahl kennen, damit die Übersicht das Archiv als Reiter tragen kann.

**Szenario: Administratorin und Bearbeiter**
- **Gegeben** „Altsystem“ wurde am 2026-12-09 von `mi` archiviert
- **Wenn** `mi` mit `zustand=archiviert` liest
- **Dann** enthält die Seite genau „Altsystem“ mit „archiviert am 2026-12-09 von `mi` (Mira Imhof)“, Rolle `administrator`, 3 Karten, und `archivierte` ist 1
- **Und** `tk` (bearbeiten) und `jb` (eingeladen) bekommen mit `zustand=archiviert` keine Zeile, `archivierte` ist 0

**Szenario: Superadmin**
- **Gegeben** der Superadmin hat auf keinem Board ein eigenes Recht
- **Wenn** er die Boardübersicht in beiden Zuständen liest
- **Dann** bekommt er alle 1000 aktiven und alle archivierten Boards, jede Zeile mit Rolle `administrator` und `ueberSuperadmin` wahr

### US-4

**Nichts über Unsichtbares, keine Tür für Keys**

Als `mi` möchte ich, dass die Boardübersicht mir und jedem anderen nur zeigt, was wir sehen, und nur mit einer Sitzung antwortet, damit Titel, Adressen und Kartenzahlen fremder Boards nicht über diesen Weg bekannt werden.

**Szenario: Suche nach einem fremden Board**
- **Gegeben** das Board „Gehaltsrunde“ (`gehalt`), auf dem `mi` kein Recht hat
- **Wenn** `mi` mit `q=Gehaltsrunde`, `q=gehalt` oder `zustand=archiviert` liest
- **Dann** ist die Antwort Byte für Byte gleich der Antwort auf einen Suchtext ohne Treffer bzw. enthält „Gehaltsrunde“ nicht

**Szenario: Key und ungültige Parameter**
- **Gegeben** der API-Key von `mi`
- **Wenn** er die Boardübersicht liest, auch mit Sitzungs-Cookie daneben
- **Dann** antwortet das Programm 403 `anmeldung.sitzung-erforderlich`
- **Und** `mi` mit Sitzung und `proSeite=51` bekommt 400 `lesen.pro-seite-ungueltig`, mit `zustand=geloescht` 400 `lesen.zustand-ungueltig`

## Funktionale Anforderungen

- Der Weg liefert nur Boards aus denselben Sichtbarkeitsquellen wie Umschalter und Archivliste; der Superadmin sieht alle aktiven und alle archivierten.
- Je Zeile: Adresse, Titel, eigene Rolle, „über Superadmin“, Kartenzahl, Kennung, eigene letzte Nutzung; bei archivierten zusätzlich „archiviert am“ und „von“ (Kürzel, Name).
- Die Antwort nennt `weiter` und die Zahl der Archivierten, die der Benutzer verwaltet, aber keine Gesamtzahl der aktiven Boards.
- Seiten zu 25 Boards (Vorgabe), 1 bis 50 erlaubt; Sortierung „zuletzt benutzt“ (Vorgabe) oder „Titel“; Suche nach Titel oder Adresse mit dem Prädikat und der Trefferfolge des Umschalters.
- Nur mit Sitzung; ein Key bekommt 403, ungültige Parameter 400 mit dem Grund der bestehenden Leseform, neu nur `lesen.zustand-ungueltig`.
- Der Weg schreibt nichts: keine Nutzung, kein Ereignis, kein Weckruf.

## Nicht-funktionale Anforderungen

- Performance (Messung, kein Gate-Assert): p95 unter 300 ms für (a) 1000 Boards, Superadmin, Seite 1 zu 25; (b) 10 000 Boards, Superadmin, Titelsortierung, Seite 50 zu 50; (c) eine Seite mit 50 Boards, von denen 5 je 10 000 Karten tragen. Reißt (c), wird `proSeite` auf höchstens 25 gesenkt, bevor die Seite (I0247) gebaut wird.
- Sicherheit: keine Auskunft über unsichtbare Boards über Inhalt, Suche, Zustand, Seitengrenze oder Antwortzeit; die Kartenzählung läuft nur für die Zeilen der Seite.
- Betrieb: Protokollzeile `boards.uebersicht benutzerId zustand seite proSeite zeilen suche_laenge`, nie Titel oder Suchtext; Datenbankfehler → 500 mit Protokollzeile.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor (Integration gegen SQL Server, Uhr gestellt) bzw. über den API-Treiber; kein Browser (kein Hot Path, keine Oberfläche).

### Sichtbarkeit (I0246)

Fertig-Kriterium (wörtlich): Gegeben 1000 aktive Boards, von denen `mi` 40 sieht (3 davon verwaltet sie), und das archivierte „Altsystem“, das sie verwaltet, wenn sie mit ihrer Sitzung die Boardübersicht liest, dann bekommt sie seitenweise genau ihre 40 aktiven Boards je mit eigener Rolle, Kartenzahl, Kennung und eigener letzter Nutzung, im Zustand „archiviert“ genau „Altsystem“, und kein Titel, keine Adresse, keine Kennung und keine Zahl eines der übrigen 960 Boards erscheint — auch nicht über Suche, Zustand oder Seitengrenze.

- [x] **Erster Test** (Integration, A00131): Gegeben 1000 aktive Boards, von denen `mi` 40 sieht, wenn sie ohne Parameter liest, dann bekommt sie Seite 1 mit 25 und `weiter`, Seite 2 mit 15 ohne `weiter`, zusammen genau ihre 40; Seite 3 ist leer.
- [x] Gegeben die 960 Boards, die `mi` nicht sieht, wenn sie nach dem Titel und nach der Adresse jedes einzelnen sucht, dann bekommt sie jedes Mal keine Zeile, gleich dem Ergebnis eines Suchtexts ohne Treffer. (Integration, abgetastet über alle 960)
- [x] Gegeben ein fremdes Board „Gehaltsrunde“, wenn `mi` mit `q=Gehaltsrunde` liest, dann ist die Antwort Byte für Byte gleich der Antwort auf `q=zzzz`. (API-Treiber)
- [x] Gegeben „Altsystem“ archiviert, wenn `mi` mit `zustand=archiviert` liest, dann genau „Altsystem“; wenn `tk` oder `jb`, dann keine Zeile; „Altsystem“ steht in keinem Zustand bei einem Benutzer ohne Recht. (Integration)
- [x] Gegeben ein gelöschtes Board, auf dem `mi` Administratorin war, dann erscheint es in keinem Zustand, auch nicht beim Superadmin. (Integration)

### Die Zeile: Rolle × Feld (I0246)

- [x] Gegeben je ein Benutzer jeder Rolle auf „Bau“ und „Altsystem“ (eingeladen, bearbeiten, administrator, Superadmin ohne Recht, Superadmin mit eigenem Recht „eingeladen“, ohne Recht), wenn jeder beide Zustände liest, dann trägt jede Zeile in jedem Feld (Adresse, Titel, Rolle, über Superadmin, Karten, Kennung, zuletzt benutzt, archiviert am, archiviert von) den erwarteten Wert bzw. es gibt keine Zeile — abgetastet über die ganze Tabelle Rolle × Feld × Zustand, nicht an Beispielen. (Integration)
- [x] Gegeben „Altsystem“ mit 3 Karten und ein leeres Board, dann tragen sie 3 und 0 Karten — dieselbe Zahl wie die Archivliste (`GET /api/archivierte-boards`) für „Altsystem“. (Integration)
- [x] Gegeben `mi` öffnete „Bau“ am 2026-12-10 10:00 und `tk` am 2026-12-11 09:00, wenn `mi` liest, dann zuletzt benutzt 2026-12-10 10:00; ein nie geöffnetes Board trägt keinen Wert. (Integration, Uhr gestellt)
- [x] Gegeben der Superadmin ohne eigenes Recht, dann trägt jede Zeile Rolle `administrator` und „über Superadmin“ wahr; mit eigenem Recht `administrator` auf „Bau“ ist „über Superadmin“ dort falsch. (Integration)

### Sortierung, Seiten, Suche (I0246)

- [x] Gegeben `mi` öffnete „C“ vor „A“ und nie „B“ und „D“, wenn sie ohne Sortierung liest, dann lautet die Folge „A“, „C“, „B“, „D“ (zuletzt benutzt absteigend, dann nie benutzte nach Titel). (Integration)
- [x] Gegeben „Bau“ (Id 7), „Bau“ (Id 3), „Anlage“, wenn `sortierung=titel`, dann „Anlage“, „Bau“ (3), „Bau“ (7). (Integration)
- [x] Gegeben die Suchtexte „al“, „Bau“, „ENTW“, „entwicklung“ und „%“, wenn `mi` die Boardübersicht und den Umschalter (`GET /api/boards?q=`) liest, dann nennen beide dieselben aktiven Boards in derselben Folge; „%“, „_“ und „[“ finden wörtlich. (Integration)
- [x] Gegeben `proSeite` 1 und 50, dann 200 mit höchstens 1 bzw. 50 Zeilen; Gegeben `seite=2147483647` und `proSeite=50`, dann 200 mit leerer Seite, ohne Fehler. (Integration bzw. API-Treiber)

### Zugang und Parametergrenzen (I0246)

- [x] Gegeben keine Anmeldung, dann 401 `anmeldung.erforderlich`; Gegeben der Key von `mi`, auch mit Sitzungs-Cookie daneben, dann 403 `anmeldung.sitzung-erforderlich` — vor jeder Prüfung der Parameter. (API-Treiber)
- [x] Gegeben `proSeite` 0, 51, `-1`, `025`, `abc` oder `1000000`, dann 400 `lesen.pro-seite-ungueltig`; `seite=0` → 400 `lesen.seite-ungueltig`; `zustand=geloescht` → 400 `lesen.zustand-ungueltig`; `sortierung=karten` → 400 `lesen.sortierung-ungueltig`; Suchtext aus 101 Codepunkten oder mit Zeilenumbruch → 400 `lesen.suche-ungueltig`, aus 100 Codepunkten → 200; Suchtext mit `sortierung=titel` → 400 `lesen.sortierung-mit-suche`. (Unit für die Leseform, je Grund ein Fall über den API-Treiber)
- [x] Gegeben die Abtastung der Zugangsgrenzen aller Wege, dann führt sie `GET /api/board-uebersicht` als „nur Sitzung“. (Integration)
- [x] Gegeben eine Suche nach „Markenwort“, dann steht in der Protokollzeile `boards.uebersicht` die Länge 10, aber weder „Markenwort“ noch ein Boardtitel. (Integration)

### Last (I0246)

- [x] Gegeben eine Seite mit 25 Boards, wenn sie gelesen wird, dann ist es genau eine Datenbankabfrage; Gegeben zusätzlich 5 Boards mit je 10 000 Karten außerhalb der Seite (für `mi` unsichtbar oder auf einer späteren Seite), dann sind die logischen Lesevorgänge der Seite auf den Plätzen gleich wie ohne sie. (Integration, deterministisch, Rot-Beleg mit der Mutante „Zählung vor dem Fenster“)
- [x] Gegeben die drei Bestände (a), (b), (c) aus den nicht-funktionalen Anforderungen, wenn je 200 Läufe nach dem Aufwärmen gemessen werden, dann liegt p95 jeweils unter 300 ms; Zahlen und Last (`uptime`) stehen im Bericht. (Messung, nicht im Gate)

## Betroffene Verzeichnisstruktur

- Logik: `Source/KanbanE.BL/Boards/Uebersicht/` (Interactor, Lese-Repository, Seite, Zeile, Leseform), Leseform neben `Source/KanbanE.BL/Boards/Ansicht/Leseformpruefung.cs`.
- Adapter: `Source/KanbanE.Web/Boards/Uebersichtsendpunkt.cs` (und Antwort-DTO daneben), Registrierung wie `Boardleseendpunkt`.
- Tests: `Source/KanbanE.BL.Tests/Boards/` (Leseform), `Source/KanbanE.BL.IntegrationTests/Boards/Uebersicht/` (Interactor, Repository, Leseaufwand, Messung), `Source/KanbanE.AcceptanceTests/` (API-Treiber, Testsprache `Boards`).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B1241–B1248); welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Testfall „Nur Sichtbares“ zuerst rot** (B1241) — Welt mit 1000 Boards, Massenanlage per SQL.
2. **Seite der aktiven Boards** (B1242) — eine Abfrage über `Sichtbarkeitsfilter.QuelleMitBoardrecht`/`QuelleFuerSuperadmin` und `Boardzustand.Aktiv`
   - 2.1 Fenster mit `proSeite + 1` Zeilen (Sortierung `zuletzt` oder `titel`, `OFFSET` ohne Überlauf)
   - 2.2 danach `CROSS APPLY` je Zeile: Kartenzahl über `dbo.Platz`, Kennung des Nummernkreises, eigene `BoardNutzung`
3. **Messprobe** (B1243) — vor allem anderen Messbaren; reißt (c), `proSeite` auf 25 senken und die Leseform anpassen.
4. **Archivierte Seite und Anzahl** (B1244) — `QuelleArchivierteVerwaltbar`, `BoardarchivAnzahlRepository`.
5. **Suche** (B1245) — Prädikat und Trefferfolge aus `BoardsSuchen` gemeinsam genutzt.
6. **Leseform** (B1246) — `Leseformpruefung.PruefeBoarduebersicht`.
7. **Interactor** (B1247) — `BoardUebersichtLesen`, Allquantor Rolle × Feld.
8. **Endpunkt** (B1248) — dünner Adapter, nur Sitzung, Protokollzeile.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** neuer Weg `GET /api/board-uebersicht` (ohne `.AuchMitKey()`), registriert neben `Boardleseendpunkt`; kein Start, keine Konfiguration, keine Migration.

- `BoardUebersichtLesen` (Interactor) — prüft die Leseform, wählt Zustand und Quelle, liest Seite und Anzahl.
  - `Task<Boarduebersichtergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Abfragewert zustand, Abfragewert sortierung, Abfragewert seite, Abfragewert proSeite, Abfragewert q, CancellationToken ct)`
- `Boarduebersichtergebnis` (geschlossene Ergebnisform) — `Gefunden(Boarduebersichtsseite seite, int archivierte)` | `FalscheLeseform(string grund)`.
- `Boarduebersichtsform` (DTO, immutable) — Zustand, Sortierung oder Suchtext, Seite, proSeite.
- `BoarduebersichtRepository` (Operation/Ressourcenzugriff) — eine Abfrage je Seite und Zustand.
  - `Task<Boarduebersichtsseite> LiesAsync(AngemeldeterBenutzer benutzer, Boarduebersichtsform form, CancellationToken ct)`
- `Boarduebersichtsseite` (benannte Collection) — Zeilen der Seite und `Weiter`.
- `Boarduebersichtszeile` (DTO, immutable) — Slug, Titel, Rolle, über Superadmin, Karten, Kennung, zuletzt benutzt, archiviert am, archiviert von.
- `Uebersichtsendpunkt` (Adapter) — bildet Abfrage → Interactor → JSON/400/403, schreibt die Protokollzeile.

### Änderungen an bestehenden Klassen

- `Leseformpruefung` — neue Methode `PruefeBoarduebersicht`; gemeinsame Teile mit `PruefeBoardauswahl` (Suchtext, Ziffernspanne) wiederverwendet.
- `BoardsuchRepository`/`BoardsSuchen` — das Suchprädikat und die Trefferfolge an einer Stelle, von beiden Wegen genutzt (kein Kopieren).
- Abtastung der Zugangsgrenzen (ADR-0064) — neuer Eintrag „nur Sitzung“.

## Tests

Nach `test-pyramide`; Interactor je Interaction, kein Browser-E2E (kein Hot Path, keine Oberfläche).

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Leseformpruefung.PruefeBoarduebersicht` — reine Abbildung Abfragewerte → Form oder Grund.

**Integration:** Interactor und Repository gegen SQL Server (Sichtbarkeit über die echte Rechtetabelle, Uhr gestellt), Allquantor Rolle × Feld × Zustand, Leseaufwand (eine Abfrage, Lesevorgänge unabhängig von Karten außerhalb der Seite), Messprobe als eigener, nicht im Gate gewerteter Lauf.
**E2E:** keine im Browser; Zugang, Antwortform, Byte-Gleichheit und Protokoll über den API-Treiber gegen das echte Programm.

## Abhängigkeiten

- Abhängig von: I0085 Board archivieren und zurückholen (gruen, R00108) — Archivzustand, `QuelleArchivierteVerwaltbar`, Anzahl der Archivierten; I0051 Board wechseln (gruen, R00013) — Suchprädikat, Leseform, Nutzung; I0086 Board löschen (Bubbles gruen, R00110) — gelöschte Boards bleiben draußen.
- Blockiert: I0247 Alle eigenen Boards auf einer Seite verwalten, I0248 Archivierte Boards im Reiter der Boardübersicht.

## Offene Fragen

- Rolle des Superadmin mit eigenem, kleinerem Recht (WBS „Boardübersicht“ (1)): Empfehlung `rolle` = `administrator`, „über Superadmin“ wahr, sobald die eigene Stufe unter Administrator liegt. Vorläufig gilt die Empfehlung; Frage an den architekt.
- Glossar „Boardübersicht“, „eigene Rolle“: Auftrag an den fachspezialisten; hält nichts auf.

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix des security-reviewer für den neuen Weg vor dem Bau (Auskunft über Unsichtbares über Titel, Adresse, Kennung, Zähler, Suche und Seitengrenze; Archivrecht; Key; Parametergrenzen; Antwortgröße; Zeitkanal der Zählung).

## Manuelle Nachbereitungstätigkeiten

- Ergebnis der Messprobe (p95 je Bestand, Entscheidung zu `proSeite`) vor dem Bau von I0247 an planer und gestalter.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Frage des Auftraggebers, ob eine Übersicht über alle Boards geplant sei, an der auch das Archivieren Sinn ergäbe: heute erreicht man Boards nur über den Umschalter, der Titel und Adresse zeigt, aber weder Rolle noch Kartenzahl noch letzte Nutzung. Wenn ein eigener Lese-Weg diese Angaben je Zeile liefert, dann kann die Seite (I0247) sie mit einem Aufruf je Seite zeigen, statt für jedes Board die Boardsicht samt Karten zu laden, was bei 1000 Boards nicht trägt. Weil der Weg die Sichtbarkeit aus denselben Quellen wie Umschalter und Archivliste bezieht und nur für die Zeilen der Seite zählt, bleibt die Regel „nur Sichtbares“ an einer Stelle und die Antwortzeit hängt nicht an unsichtbaren oder großen Boards. Der Hebel sitzt am Server und nicht in der Oberfläche, weil Rolle, Zählung und Sortierung über Seiten nur dort richtig und schnell entstehen; die Oberfläche bleibt danach reine Darstellung.

## Missing-Docs

- Messung der logischen Lesevorgänge je Abfrage im Testcode (Mittel der Wahl für die deterministische Leseaufwand-Probe) ist im Projekt nur für Abfragezahl und gelieferte Zeilen belegt (`KartenmetadatenLeseaufwandTests`).

## Notizen

Optionen nach ADR-0081 Entscheidung 2 (gewählt C, neuer Lese-Weg nur mit Sitzung):

- Verworfen A — Felder in `GET /api/boards`: der Umschalter zahlte bei jedem Öffnen die Zählung, und Keys bekämen Bedienzustand.
- Verworfen B — Zusammensetzen in der Oberfläche: N+1 Anfragen, keine Rolle, keine Sortierung über Seiten.
- Verworfen D — `GET /api/archivierte-boards` verallgemeinern: der Name lügt, und ein gebauter Vertrag bräche.

Umfang (`/planung zaehlen I0246`): Boardübersicht über die API lesen (I0246) = 8 Bubbles: 5 Standard (~10h), 3 unklar (6–12h). Rest: 10h klar + 6–12h unklar · Richtwerte (ungemessen). Nicht enthalten: I0247, I0248, I0249 — nur bis Interaction geplant.
