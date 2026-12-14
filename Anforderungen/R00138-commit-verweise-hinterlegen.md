---
id: R00138
status: Erledigt
datum: 2026-12-14
---

# R00138: Commit-Verweise hinterlegen — ein wiederholbarer Sammelaufruf, alles oder nichts

## Beschreibung

Ein Agent (der Merge-Schritt der Software Factory) und jeder Mensch mit `bearbeiten` auf einem Board der Aufgabe hinterlegen an einer Aufgabe Verweise `<kürzel>:<hash>` auf Commits — in **einem** Aufruf, der alles oder nichts speichert und nach einem Abbruch beliebig oft wiederholt werden kann (Auftrag „Commits“). kanbanE prüft Form und Kürzel, nie den Commit selbst; ein Verweis, dessen Hash Präfix eines schon hinterlegten derselben Anwendung ist (oder umgekehrt), gilt als schon da (F30). Ab dem ersten Verweis bietet die Aufgabe die Ansicht `commits` an; die Ansicht selbst baut I0124.

Gespeichert wird die Anwendung per Primärschlüssel (Betreiber-Regel 2026-12-02, ADR-0049): die Aufgabe zeigt immer das heutige Kürzel. Weil Commit-Verweise eine Anwendung festhalten, lässt sich eine Anwendung, auf die nur Commit-Verweise zeigen, nicht mehr entfernen — wie bei der Herkunft (PO #108, PO #122). Diese Anforderung deckt Karte #122 (I0122) ab.

Nicht Teil (Zielknoten in der WBS): Ersetzen nach einem Rebase (I0123), Ansicht Commits mit Kopieren, Eintragen und Entfernen im Fenster (I0124), Verlauf zeigen (I0113), Transkripte (I0125).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 6 (die Arbeit hinter der Karte als Verweis), Leitplanke 6 (Mensch und Agent gleichberechtigt), 7 (jede Aktion eine Transaktion, Historie unveränderlich), 11 (nie Inhalte im Protokoll) und 12 (grobe Schranken für Last).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md) und [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md) und [abgelöstes Kürzel](../Dokumentation/Domaenenwissen/D00056-abgeloestes-kuerzel.md) — hier im Namensraum der Anwendungen (ADR-0040)

„Anwendung“ und „Commit-Verweis“ haben noch keinen Glossareintrag (Offene Fragen der WBS).

## User Stories

„Eingerichtete Instanz“ wie in R00047: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. Im Register stehen `kd` „kanbanD“ und `gw` „gitreviewA“. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ ohne Commit-Verweise, „Gehalt prüfen“ nur auf „Personal“. Der Agent arbeitet mit dem API-Key von `mi`.

### US-1

**Commits nach dem Merge hinterlegen, auch wiederholt**

Als Agent der Software Factory, der nach dem Merge die Commits einer Karte meldet, möchte ich alle Commit-Verweise in einem Aufruf hinterlegen und diesen Aufruf nach einem Abbruch einfach wiederholen, damit jede Karte die Arbeit nennt, die zu ihr gehört — nie halb und nie doppelt.

**Szenario: Hinterlegen und wiederholen**
- **Gegeben** `entwicklung#1` ohne Commit-Verweise in Stand 1
- **Wenn** der Agent `kd:3f2a9c1` und `gw:9c6b91f` hinterlegt
- **Dann** nennt die Aufgabe `kd:3f2a9c1` und `gw:9c6b91f` in dieser Reihenfolge, bleibt in Stand 1, und `ansichten` enthält `commits` vor `verlauf`
- **Und** derselbe Aufruf noch einmal antwortet mit demselben Stand, ohne neuen Verlaufseintrag

**Szenario: Ein unbekanntes Kürzel verhindert alles**
- **Gegeben** `xx` steht nicht im Register
- **Wenn** der Agent `kd:3f2a9c1` und `xx:9c6b91f` in einem Aufruf hinterlegt
- **Dann** wird der Aufruf mit dem Grund `commits.anwendung-unbekannt` abgewiesen, und `entwicklung#1` hat keinen Commit-Verweis

**Szenario: Kurzer und langer Hash desselben Commits**
- **Gegeben** `entwicklung#1` nennt `kd:3f2a9c1`
- **Wenn** der Agent `kd:3f2a9c1d44e0` hinterlegt
- **Dann** bleibt es bei `kd:3f2a9c1`, und die Antwort ist eine gewöhnliche Wiederholung

### US-2

**Nur wer bearbeiten darf, und nur, was existiert**

Als Mitarbeiterin `mi` möchte ich, dass nur Personen mit `bearbeiten` Commit-Verweise an Aufgaben hinterlegen, die sie sehen, damit Eingeladene den Stand nicht verändern und niemand über unsichtbare Aufgaben etwas erfährt.

**Szenario: Eingeladen heißt nur sehen**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` mit Sitzung oder mit eigenem Key `kd:3f2a9c1` an `entwicklung#1` hinterlegen will
- **Dann** wird das mit `recht.fehlt` abgewiesen, und die Aufgabe bleibt ohne Commit-Verweis

### US-3

**Eine Anwendung mit Commit-Verweisen bleibt im Register**

Als Superadmin `sa` möchte ich, dass eine Anwendung, auf die Commit-Verweise zeigen, nicht entfernt werden kann und die Oberfläche mir sagt, warum, damit kein Verweis ins Leere zeigt.

**Szenario: Entfernen abgewiesen**
- **Gegeben** `entwicklung#1` nennt `kd:3f2a9c1` und keine Herkunft auf `kd`
- **Wenn** `sa` „kanbanD“ unter „Anwendungen“ entfernen will
- **Dann** bleibt „kanbanD“ im Register, und die Seite sagt „1 Aufgabe verwendet kanbanD in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.“

## Funktionale Anforderungen
- Ein Aufruf hinterlegt 1 bis 500 Verweise `<kürzel>:<hash>` an einer Aufgabe, alles oder nichts.
- Ein Hash ist 7 bis 64 Zeichen aus `0-9a-f` und wird gespeichert, wie er kam — nie gefaltet, nie gekürzt.
- Ein Verweis, der einen schon hinterlegten oder im selben Aufruf früheren Verweis derselben Anwendung deckt (Präfix in einer der beiden Richtungen), wird übersprungen; die Antwort bleibt 200.
- Eine Aufgabe trägt höchstens 500 Commit-Verweise, gezählt nach dem Überspringen.
- Hinterlegen ändert den Stand (`version`) der Aufgabe nicht; ein Aufruf mit Neuem schreibt genau einen Verlaufseintrag und meldet die Änderung je Board.
- Die Aufgabe zeigt Commit-Verweise in Aufnahmereihenfolge mit dem heutigen Kürzel der Anwendung.
- Eine Anwendung mit Herkunft **oder** Commit-Verweisen lässt sich nicht entfernen.

## Nicht-funktionale Anforderungen
- Performance: die Zahl der Datenbankaufrufe je Aufruf ist gleich bei 1, 10, 100 und 500 Verweisen; die Leseantwort braucht bei 0, 1 und 500 Verweisen gleich viele Abfragen (Zähler, keine Wanduhr; Leitplanke 12).
- Sicherheit: Körper höchstens 64 KiB (65 536 Byte), abgewiesen vor dem Lesen; Prüfung der Sichtbarkeit vor dem Recht, eine unsichtbare Aufgabe antwortet wie eine unbekannte.
- Protokoll: nur Kennungen und Zahlen, nie Hash, Kürzel oder Körper (Leitplanke 11).

## Akzeptanzkriterien

### Hinterlegen über die API
- [x] Gegeben `entwicklung#1` ohne Commit-Verweise und `xx` nicht im Register, wenn der Agent `kd:3f2a9c1` und `xx:9c6b91f` in einem Aufruf hinterlegt, dann antwortet die API 400 `commits.anwendung-unbekannt`, die Aufgabe hat keinen Commit-Verweis, keinen neuen Verlaufseintrag, und keine Sicht bekommt eine Meldung.
- [x] Gegeben `entwicklung#1` ohne Commit-Verweise in Stand 1, wenn der Agent `kd:3f2a9c1` hinterlegt, dann antwortet die API 200 mit der Aufgabe, die `kd:3f2a9c1` nennt, Stand 1, `ansichten` = `inhalt, zeiten, details, commits, verlauf` (vorher ohne `commits`), und der Verlauf hat einen Eintrag mit `mi`; derselbe Aufruf noch einmal antwortet 200 mit demselben Inhalt, ohne weiteren Verlaufseintrag und ohne Meldung.
- [x] Gegeben `entwicklung#1` nennt `kd:3f2a9c1`, wenn der Agent `kd:3f2a9c1d44e0`, `gw:3f2a9c1` und `gw:3f2a9c1d` in einem Aufruf hinterlegt, dann nennt die Aufgabe danach `kd:3f2a9c1` und `gw:3f2a9c1` (Rechnung: der erste deckt den vorhandenen, der dritte den zweiten — 1 neu, 2 übersprungen).
- [x] Gegeben `entwicklung#1`, wenn der Agent `kd:3F2A9C1`, `kd:3f2a9c` (6 Zeichen), einen Hash mit 65 Zeichen, `kd:3f2a9c1:ab`, `:3f2a9c1`, `kd:` oder eine leere Liste schickt, dann 400 `commits.ungueltig` und nichts gespeichert; ein Hash mit genau 64 Zeichen wird gespeichert, wie er kam.
- [x] Gegeben `entwicklung#1` mit 499 Commit-Verweisen, wenn der Agent 2 neue hinterlegt, dann 400 `commits.zu-viele` und es bleibt bei 499; mit 1 neuen sind es 500, und derselbe Aufruf noch einmal antwortet 200. Ein Aufruf mit 501 Verweisen bekommt 400 `commits.zu-viele`, einer mit 500 auf einer leeren Aufgabe 200.
- [x] Gegeben `entwicklung#1`, wenn der Agent einen Körper mit 65 537 Byte schickt (mit Längenangabe oder in Stücken ohne Längenangabe), dann 413 `anfrage.zu-gross` und nichts gespeichert.

### Lesen und heutiges Kürzel
- [x] Gegeben der Agent hat erst `kd:bbbbbbb`, dann `kd:aaaaaaa` hinterlegt, wenn `mi` `entwicklung#1` liest, dann steht `kd:bbbbbbb` vor `kd:aaaaaaa`; ändert `sa` danach das Kürzel `kd` in `kx`, nennt die Aufgabe `kx:bbbbbbb` und `kx:aaaaaaa`, und ein Aufruf mit `kd:ccccccc` bekommt 400 `commits.anwendung-unbekannt`.

### Rechte und Mensch im Fenster
- [x] Gegeben `entwicklung#1` ohne Commit-Verweise, wenn `jb` mit Sitzung oder mit seinem Key `kd:3f2a9c1` hinterlegen will, dann 403 `recht.fehlt` und nichts gespeichert; will `mi` an „Gehalt prüfen“ hinterlegen, dann 404 `aufgabe.nicht-gefunden`, dieselbe Antwort wie für eine Aufgabe, die es nicht gibt; ohne Anmeldung 401.
- [x] Gegeben `mi` hat `entwicklung#1` in Stand 1 im Fenster offen, wenn der Agent `kd:3f2a9c1` hinterlegt und `mi` danach den Titel ändert, dann wird der Titel gespeichert, ohne Abweisung als veraltet.

### Anwendung in Gebrauch
- [x] Gegeben `entwicklung#1` nennt `kd:3f2a9c1` und keine Aufgabe hat eine Herkunft auf `kd`, wenn `sa` „kanbanD“ entfernen will, dann antwortet die API 409 `anwendung.verwendet` mit `aufgaben: 1`, „kanbanD“ bleibt im Register, die Seite sagt „1 Aufgabe verwendet kanbanD in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.“, und der Entfernen-Dialog sagt nur noch „Sie wird keinem Board und keiner Aufgabe mehr zum Binden angeboten.“; eine Aufgabe mit Herkunft und Commit-Verweis auf `kd` zählt einmal, drei Aufgaben ergeben „3 Aufgaben verwenden kanbanD in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.“

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Aufgaben/Commits/` (A00147), Lesen in `Source/KanbanE.BL/Aufgaben/Lesen/`, Zählung in `Source/KanbanE.BL/Anwendungsregister/`; Endpunkt in `Source/KanbanE.Web/Aufgaben/`, Wortlaute in `Source/KanbanE.Web/wwwroot/anwendungen.js` und `index.html`; Migration `0045_aufgabe_commit.sql` bei den übrigen Migrationen; Tests spiegeln die Themenordner, Akzeptanztests im Akzeptanztest-Projekt.

## Technische Überlegungen

Entscheidungen: [ADR-0092](../Dokumentation/ADRs/0092-commit-verweise-hinterlegen-eigene-tabelle-je-aufgabe-mit-anwendungs-id-und-hash-ein-sammelweg-alles-oder-nichts-praefix-gilt-als-doppelt-ohne-versionssprung-mit-historienzeile-und-meldung.md) (Festlegungen 1–11, Pre-Mortem), Baustein [A00147](../Dokumentation/Architektur/A00147-aufgabe-commit-verweise.md) mit dem ersten Test und den Kontrollpaaren unter „Notizen“; PO-Entscheidungen #122 (`AI-Team/po-entscheidungen.md`, Zeilen 515–518).

### Ablauf
1. **Adapter** `POST /api/aufgaben/{guid}/commits`: Körper begrenzt lesen (64 KiB vor dem Puffern), JSON-Tür.
2. **Vor der Datenbank**: Liste lesen (1–500), je Element `Commitverweis.Pruefe`; Kürzel in **einer** Abfrage zu Ids.
3. **Eine Transaktion**: Sperre der Aufgabe (ohne Versionssprung) → sichtbar (404) → Recht (403) → Anwendungen in aufsteigender Id sperren → Bestand lesen → je Element `Deckt` gegen Bestand und bisher Angenommene → Obergrenze 500 → alle Neuen mit einer Anweisung einfügen → Historienzeile `aufgabe.commits`.
4. **Nach dem Commit**: je Board eine Meldung `aufgabe.geaendert`; Antwort 200 mit der Leseantwort.
5. **Anwendung entfernen** zählt `DISTINCT AufgabeId` über Herkunft und Commit-Verweise.

### Grobentwurf

Vorplanung aus der WBS (I0122, B1397–B1409) — welche Bubbles es am Ende werden, entscheidet der entwickler:

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B1397 Migration 0045 `AufgabeCommit` | Stand 0044 → Stand 0045 | 2 |
| B1398 `Commitverweis.Pruefe` und `Deckt` | Element → Verweis oder ungültig; Paar → deckt ja/nein | 2 |
| B1399 Körper `commits` lesen und Liste prüfen | JSON-Körper → 1–500 Verweise oder Abweisung | 2 |
| B1400 Ids der Kürzel in einer Abfrage | Kürzel → AnwendungId | 2 |
| B1401 `AufgabeCommitRepository` | AufgabeId → Bestand; Neue → eingefügt | 2-4 |
| B1402 Neue auswählen, Obergrenze | Bestand + Verweise → Neue oder zu viele | 2 |
| B1403 `CommitsHinterlegen` (Interactor) | Benutzer, Aufgabe, Elemente → Ergebnis | 2-4 |
| B1404 Historienzeile, Meldung, Protokoll | Neue → Ereignis, Meldungen, Protokollzeile | 2 |
| B1405 Leseantwort mit `commits` und `ansichten` | AufgabeId → Aufgabenbild | 2-4 |
| B1406 Entfernen zählt Commit-Verweise | AnwendungId → Zahl der Aufgaben | 2-4 |
| B1407 Wortlaute D0004 | 409 + Anwendung → Meldung | 2 |
| B1408 Endpunkt `POST …/commits` | HTTP → Antwort | 2-4 |
| B1409 Treiber und Testfälle | Testumgebung → API-Treiber | 2 |

Artboard: `Dokumentation/Wireframes/D0004.dc.html`, Zustände `#anwendungen-entfernen` (Dialogsatz) und `#anwendungen-in-gebrauch` (Meldung, Einzahl und Mehrzahl) — freigegeben vom product-owner (Commit c6729f10). Kein neues Artboard für I0122; D0013 folgt mit I0124.

**Wirkung nach ADR-0088**: liegt auf `karte/89`, noch nicht auf `main`. Wer von #89 und #122 als zweiter auf `main` kommt, nimmt `.Wirkung(Wirkungen.AufgabeBearbeiten)` am neuen Weg auf; der Start verweigert den Weg sonst (gewollt).

### Änderungen an bestehenden Klassen
- `AnwendungRepository` — Zählung beim Entfernen über beide Tabellen.
- `Ansichtenliste.Rechne` — nimmt einen Befund `{hatKosten, hatCommits, hatLaeufe}`.
- `AufgabenleseRepository` / Leseantwort — Feld `commits`.
- `Anwendungsauskunft` — Ids einer Menge von Kürzeln.
- `anwendungen.js`, `index.html` — Wortlaute D0004.

## Tests
Ebenen je Kriterium (Vorschlag): alle Kriterien unter „Hinterlegen“, „Lesen“, „Rechte“ als Integrationstest gegen den Interactor bzw. den API-Treiber (413 nur über den API-Treiber, weil der Adapter die Grenze trägt); „Anwendung in Gebrauch“ als Integrationstest für 409 und Zählung, die Wortlaute als Modultest, ein Browserfall für die sichtbare Meldung. Kein weiterer Browser-E2E: Hinterlegen ist kein Hot Path der Oberfläche. Reine Unit-Tests: `Commitverweis`, Listenleser, Auswahl der Neuen, `Ansichtenliste`.

## Abhängigkeiten
- Abhängig von: I0031 Mit API-Key aufrufen (gruen), I0024 Register der Anwendungen pflegen (gruen), I0099 Aufgabe über ihre Adresse öffnen (gruen).
- Blockiert: I0123 Commit-Verweise nach Rebase ersetzen, I0124 Ansicht Commits.

## Offene Fragen
- keine; die drei Fragen des architekt hat der product-owner am 2026-12-13 nach Empfehlung entschieden (Meldung, Sperre, Grenzen), das Artboard D0004 am 2026-12-14 freigegeben.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- Nach dem Merge der zweiten von #89 und #122: `.Wirkung(Wirkungen.AufgabeBearbeiten)` am Weg prüfen (der Start zeigt es).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann der Merge-Schritt der Factory an einer kanbanE-Aufgabe nicht festhalten, welche Commits zu ihr gehören; damit fehlt der Faden von der Karte zum Code, den gitreviewA (I0124) und das Ersetzen nach einem Rebase (I0123) brauchen. Ein Sammelaufruf mit alles oder nichts und Überspringen des Vorhandenen macht den Merge-Schritt wiederholbar: bricht die Verbindung ab, sendet er dieselbe Liste noch einmal, und es entsteht weder ein halber noch ein doppelter Stand. Weil der Verweis per Primärschlüssel der Anwendung gespeichert wird, überlebt er einen Kürzelwechsel, und weil das Entfernen der Anwendung die Commit-Verweise mitzählt, endet es mit einer klaren Meldung statt mit einem Serverfehler. Der Hebel liegt genau hier, weil alle drei Folge-Interactions (Ersetzen, Ansicht, Verlauf) auf Tabelle, Reihenfolge und Deckungsregel dieses Schritts aufbauen.

## Missing-Docs
- Glossareinträge „Anwendung“ und „Commit-Verweis“ fehlen (WBS, Offene Fragen „Begriffe Anwendung …“).

## Notizen
- Verworfene Alternativen: siehe ADR-0092, Optionen zu Speicherung (JSON-Spalte, Herkunftstabelle mit Art, Kürzeltext), Weg (Elementwege, Feld im PATCH) und Wirkung (Versionssprung, ohne Historie).
- Grenzfälle, Kontrollpaare und Mutanten stehen in den Fertig-Kriterien der Bubbles B1397–B1409 und in A00147 „Notizen“, nicht hier (Projektregel „Schlank planen“: höchstens etwa zehn Kriterien).
- Umfang (`/planung zaehlen I0122`): 13 Bubbles, 8 Standardmuster (2h) und 5 unklar (2–4h), gezählt 26–36h (Richtwerte, ungemessen).
