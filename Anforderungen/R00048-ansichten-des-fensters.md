---
id: R00048
status: Neu
datum: 2026-12-02
---

# R00048: Ansichten des Fensters — Inhalt, Zeiten, Details und Verlauf als Ansichtsmenü, per Klick und Tastatur

## Beschreibung

Das Aufgabenfenster bietet über ein Ansichtsmenü die Ansichten an, die der Server für die Aufgabe nennt (`ansichten` der Leseantwort): heute Inhalt, Zeiten, Details und Verlauf, Verlauf zuletzt. Wer das Fenster öffnet, wechselt die Ansicht per Klick oder mit den Pfeiltasten; jede Ansicht ohne Daten zeigt ihren Leerzustand. Ein Entwurf im Inhalt bleibt beim Wechsel erhalten, und die gewählte Ansicht bleibt beim Nachlesen stehen.

Diese Anforderung deckt Karte #100 mit I0100 ab. Sie baut nur die Oberfläche: die Regel, welche Ansichten eine Aufgabe hat, rechnet der Server schon (B0473, R00042). Kosten, Commits und Läufe kommen mit den Interactions ihrer Daten (I0119/I0120, I0122/I0124, I0125/I0126); die Inhalte von Zeiten, Details und Verlauf ebenso (I0114/I0117, I0121/I0151, I0113). Sie melden ihr Modul am Rahmen an; der Rahmen ändert sich dafür nicht.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 6 (die Arbeit hinter der Karte als Verweis: Zeiten, Kosten, Commits und Läufe an der Karte), Zielbild 7 (vollständig per Tastatur, barrierefrei, hell und dunkel, auf dem Handy), Leitplanke 3 (Oberfläche nur über die REST-API, Gestaltung vor dem Bau freigegeben).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md) (Grundlage des späteren Verlaufs)
- „Aufgabenfenster“ und „Ansicht“ fehlen im Glossar (WBS, Offene Fragen „Begriffe ‚Aufgabenfenster‘ und ‚Ansicht‘“)

## User Stories

„Eingerichtete Instanz“ wie in R00042: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ in „In Arbeit“, ohne Preisetikett, Kosteneintrag, Commit-Verweis und Transkript (das ist heute jede Aufgabe; über die Anwendung lässt sich keines davon anlegen).

### US-1

**Zwischen den Ansichten einer Aufgabe wechseln**

Als Mitarbeiterin `mi` möchte ich im Fenster einer Aufgabe zwischen Inhalt, Zeiten, Details und Verlauf wechseln, mit der Maus und mit der Tastatur, damit ich die Seiten einer Karte finde, ohne das Fenster zu verlassen.

**Szenario: Menü und Leerzustände**
- **Gegeben** `entwicklung#1` ohne Kosten, Commits und Läufe
- **Wenn** `mi` das Fenster öffnet und nacheinander Zeiten, Details und Verlauf wählt
- **Dann** bietet das Fenster genau Inhalt, Zeiten, Details und Verlauf in dieser Reihenfolge an, beim Öffnen ist Inhalt gewählt
- **Und** Zeiten und Details zeigen je ihren Leerzustand, der Verlauf zeigt den Eintrag „Aufgabe angelegt.“

**Szenario: Nur mit der Tastatur**
- **Gegeben** der Fokus liegt auf der gewählten Ansicht Inhalt im Ansichtsmenü
- **Wenn** `mi` dreimal Pfeil rechts und danach noch einmal Pfeil rechts drückt
- **Dann** ist erst Verlauf gewählt und fokussiert, danach wieder Inhalt

### US-2

**Nichts verlieren, wenn ich die Ansicht wechsle**

Als Mitarbeiterin `mi` möchte ich, dass ein angefangener Entwurf im Inhalt und meine gewählte Ansicht stehen bleiben, wenn ich wechsle oder jemand anders speichert, damit ich weiterarbeite, wo ich war.

**Szenario: Entwurf übersteht den Wechsel**
- **Gegeben** `mi` hat den Stift der Beschreibung gewählt und „Plan B“ getippt
- **Wenn** `mi` nach Zeiten und zurück nach Inhalt wechselt
- **Dann** steht „Plan B“ unverändert im Feld, und nichts wurde gesendet

**Szenario: Esc in einer anderen Ansicht mit Entwurf**
- **Gegeben** derselbe Entwurf, gewählt ist Zeiten
- **Wenn** `mi` Esc drückt
- **Dann** wechselt das Fenster nach Inhalt und fragt „Entwurf verwerfen?“, statt den Entwurf ungesehen zu verwerfen

**Szenario: Jemand anders speichert**
- **Gegeben** `mi` hat Verlauf gewählt
- **Wenn** `sa` in einer zweiten Sitzung die Beschreibung von `entwicklung#1` ändert
- **Dann** bleibt bei `mi` Verlauf gewählt, und Inhalt zeigt beim Zurückwechseln die neue Beschreibung

### US-3

**Ansichten auf dem Handy**

Als Mitarbeiterin `mi` am Handy möchte ich alle Ansichten erreichen, ohne dass das Fenster seitlich verrutscht, damit ich unterwegs dieselben Seiten der Karte sehe.

**Szenario: 320 px**
- **Gegeben** das Fenster von `entwicklung#1` bei 320 px Breite
- **Wenn** `mi` mit Pfeil rechts bis Verlauf geht
- **Dann** ist Verlauf ganz sichtbar und gewählt, und das Fenster scrollt nicht waagerecht

## Funktionale Anforderungen

- Das Ansichtsmenü zeigt die Ansichten aus `ansichten` der Leseantwort in deren Reihenfolge, Inhalt immer zuerst; ein Name, zu dem keine Ansicht angemeldet ist, erscheint nicht.
- Beim Öffnen einer Aufgabe, nach Schließen und erneutem Öffnen, nach „Erneut versuchen“ und nach Neuladen ist Inhalt gewählt; die Adresse nennt die Ansicht nie (ADR-0048 Festlegung 1).
- Ein Wechsel fragt den Server nicht; eine Ansicht wird beim ersten Wählen gezeichnet und danach nur gezeigt oder versteckt, nie neu gebaut.
- Pfeil rechts und links wählen die nächste bzw. vorige Ansicht umlaufend, Pos1 und Ende die erste bzw. letzte; im Menü gibt es genau einen Tab-Halt, den gewählten Reiter.
- Nach einer Meldung `aufgabe.geaendert` bleibt die gewählte Ansicht gewählt; jede gezeichnete Ansicht bekommt den neuen Stand.
- Esc, ✕ und Zurück-Taste mit geändertem Entwurf in einer anderen Ansicht als Inhalt wählen erst Inhalt und zeigen dort die Rückfrage aus R00043 K11; ohne Entwurf schließt Esc das Fenster wie bisher.
- Scheitert das Zeichnen einer Ansicht, steht in ihrem Bereich eine Meldung (`role="alert"`, nur im Bereich der Ansicht, ohne Knopf); Menü und übrige Ansichten bleiben bedienbar; eine Ansicht, deren Zeichnen scheiterte, wird beim erneuten Wählen noch einmal gezeichnet, eine erfolgreich gezeichnete nie neu.
- Die Leerzustände von Zeiten und Details sind schlichter Text im Bereich der Ansicht (`tabpanel`, ein Tab-Halt in den Bereich), ohne Ladezustand und ohne Knopf, wie gezeichnet; der Verlauf hat seine Zustände nach R00170.

### Wortlaute (freigegeben, product-owner 2026-12-02, Karte #100)

| Ort | Wortlaut |
|---|---|
| Name des Menüs (für Hilfstechnik) | „Ansichten“ |
| Reiter | „Inhalt“, „Zeiten“, „Details“, „Verlauf“ |
| Leerzustand Zeiten | „Noch keine Zeiten erfasst.“ |
| Leerzustand Details | „Noch keine Durchläufe erfasst.“ |
| Verlauf (seit I0113, PO #113 Frage 4) | kein Platzhalter mehr — die Einträge und Zustände nach R00170; der Satz „Der Verlauf wird noch nicht angezeigt.“ entfällt |
| Fehler einer Ansicht | „Diese Ansicht konnte nicht angezeigt werden.“ |

## Nicht-funktionale Anforderungen

- Barrierefreiheit: Muster „Tabs“ (Rollen `tablist`, `tab`, `tabpanel`, `aria-selected`, verbundene Bereiche), Fokus jederzeit sichtbar, Reitertext mit Kontrast ≥ 4,5:1, Markierung des gewählten Reiters ≥ 3:1, hell und dunkel.
- Darstellung: Reiter mindestens 48 px hoch (Artboard-Notiz „Ziele 48 px bei Touch“, M3 Tabs 48 dp); bei 320 und 360 px scrollt nur das Menü in sich waagerecht.
- Last: ein Wechsel erzeugt keinen Aufruf an den Server; Öffnen liest die Aufgabe genau einmal wie bisher.
- Sicherheit: kein neuer Schreibweg, keine neue Fremdtext-Senke; Namen aus `ansichten` sind nur Schlüssel zum Nachschlagen, nie Text, Attribut oder Selektor.

## Akzeptanzkriterien

Die Ebene je Kriterium steht in Klammern. Alle sind heute rot: das Fenster zeigt einen festen Reiter „Inhalt“ ohne Menü (`aufgabe-fenster.js`, `baueReiter`).

### Ansichtsmenü (I0100)

- [ ] **K1** Gegeben `entwicklung#1` ohne Kosten, Commits und Läufe, wenn `mi` das Fenster öffnet, dann bietet das Ansichtsmenü genau Inhalt, Zeiten, Details und Verlauf in dieser Reihenfolge an, Inhalt ist gewählt und zeigt Nummer, Titel, Boards mit Spalte und Zuständige wie bisher; `jb` (eingeladen) sieht dieselben vier Ansichten. (Browser; die Liste `ansichten` der API ist mit R00042 K1 schon belegt)
- [ ] **K2** Gegeben dasselbe Fenster, wenn `mi` nacheinander Zeiten, Details, Verlauf und Inhalt per Klick wählt, dann ist jeweils genau diese Ansicht gewählt und sichtbar, Zeiten zeigt „Noch keine Zeiten erfasst.“, Details „Noch keine Durchläufe erfasst.“, Verlauf den Eintrag „Aufgabe angelegt.“, und während des ganzen Wechsels geht kein weiterer Aufruf an `/api/aufgaben/<guid>` (gezählt: genau einer beim Öffnen; die Wahl von Verlauf liest genau einmal `/api/aufgaben/<guid>/verlauf`, R00170). (Browser, abgetastet über alle Ansichten)
- [ ] **K3** Gegeben der Fokus auf der gewählten Ansicht Inhalt im Ansichtsmenü, wenn `mi` dreimal Pfeil rechts drückt, dann ist Verlauf gewählt und fokussiert; ein weiteres Pfeil rechts wählt Inhalt, Pfeil links von Inhalt wählt Verlauf, Pos1 und Ende wählen Inhalt bzw. Verlauf, Pfeil hoch und runter ändern nichts; im Menü gibt es genau einen Tab-Halt, und Tab führt von dort in die gezeigte Ansicht; der Fokus ist jederzeit sichtbar. Rechenbeispiel: vier Ansichten, Start auf Platz 1, dreimal rechts → Platz 4, einmal rechts → Platz 1 (umlaufend), von Platz 1 einmal links → Platz 4. (Browser, Tastatur)

### Nichts verlieren (I0100)

- [ ] **K4** Gegeben `mi` hat im Inhalt den Stift der Beschreibung gewählt und „Plan B“ getippt, wenn sie nach Zeiten und zurück wechselt, dann steht „Plan B“ unverändert im Feld und nichts wurde gesendet; drückt sie in Zeiten Esc oder wählt ✕, wechselt das Fenster nach Inhalt und zeigt „Entwurf verwerfen?“ mit dem Fokus auf „Weiter bearbeiten“ (R00043 K11), der Entwurf bleibt; ohne Entwurf schließt Esc in Zeiten das Fenster. (Browser, Tastatur)
- [ ] **K5** Gegeben `mi` hat Verlauf gewählt, wenn `sa` in einer zweiten Sitzung die Beschreibung von `entwicklung#1` auf „Neu von sa“ ändert, dann bleibt bei `mi` ohne Neuladen Verlauf gewählt und fokussiert, und Inhalt zeigt beim Zurückwechseln „Neu von sa“; schließt `mi` das Fenster und öffnet es wieder, öffnet sie eine andere Aufgabe oder lädt sie neu, ist Inhalt gewählt, und die Adresse ist in jedem Fall `#/board/entwicklung/aufgabe/<guid>` ohne Ansicht. (Browser, zwei Sitzungen)

### Schmale Breite (I0100)

- [ ] **K6** Gegeben das Fenster von `entwicklung#1` bei 320 und bei 360 px Breite, hell und dunkel, wenn `mi` mit Pfeil rechts von Inhalt bis Verlauf geht, dann liegt die gewählte Ansicht jeweils ganz im sichtbaren Teil des Menüs, das Fenster scrollt nicht waagerecht (nur das Menü in sich), und jeder Reiter ist mindestens 48 px hoch. (Browser, Darstellung)

## Betroffene Verzeichnisstruktur

- Oberfläche: Rahmen `Source/KanbanE.Web/wwwroot/aufgabe-fenster.js` (+ `aufgabe-fenster.css`) — Ansichtsmenü, Wahl, Tastatur, Bereiche, Esc-Weg; neue Datei `Source/KanbanE.Web/wwwroot/aufgabe-ansichten.js` mit den Modulen Zeiten, Details und Verlauf (Leerzustände), eingebunden in `index.html` nach `aufgabe-fenster.js`.
- Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Oberflaeche/` samt Testsprache, Treiber `Treiber/Aufgabenfenster.cs` erweitert; die pure Auswahl der angebotenen Ansichten als Modul-Test ohne Server (wie `bestimmeZiel`, B0477).
- Server: keine Änderung (`ansichten` rechnet B0473, A00098).
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html) — `#ansichten-*` freigegeben (product-owner 2026-12-02); `#ansichten-ausblick` nicht Umfang von I0100 und wird nicht gebaut; `#ansichten-notiz` ist die Bauanleitung.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (I0100: B0547–B0553, kein Feature nötig); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Angebotene Ansichten bestimmen** (B0547) — pur: `ansichten` + angemeldete Module → Liste in Menüreihenfolge.
2. **Menü zeichnen und wählen** (B0548)
   - 2.1 Reiterband und Bereiche aus der Liste; Inhalt-Bereich = das bisherige Raster mit Feldern und Abschnitten
   - 2.2 Klick wählt; Bereich beim ersten Wählen zeichnen (`zeige(bereich, aufgabe)`), danach nur zeigen; Fehlerpfad je Ansicht
3. **Tastatur** (B0549) — Pfeile, Pos1, Ende, ein Tab-Halt; Fokusfalle des Fensters nur über sichtbare Ziele.
4. **Wahl halten** (B0550)
   - 4.1 `beiAenderung` → `beiNeuemStand` auch an gezeichnete Ansichten, Wahl bleibt
   - 4.2 `leere()` setzt die Wahl auf Inhalt zurück
   - 4.3 Esc: an die Abschnitte nur bei gewähltem Inhalt; sonst `wuenscheSchliessen`; hält ein Abschnitt auf, wählt der Rahmen vorher Inhalt
5. **Leerzustände** (B0551) — drei Module in `aufgabe-ansichten.js`.
6. **Schmale Breite** (B0552) — CSS des Menüs, Scrollen in sich, gewählten Reiter in den sichtbaren Teil holen.
7. **Testfälle** (B0553) — K1 bis K6.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Rahmen `kanbanE.aufgabenfenster.ansicht(…)` (heute ohne Leser); `zeigeAufgabe` und `baueReiter` in `aufgabe-fenster.js`; `cancel`-Behandlung und `halteDenFokusImFenster`; `beiAenderung` (Nachlesen nach `aufgabe.geaendert`).

- `ansicht({name, titel, zeige(bereich, aufgabe), beiNeuemStand?(aufgabe), vergiss?()})` (Anmeldung eines Moduls, Muster wie `abschnitt`) — `titel` neu; `name` ist der Schlüssel aus `ansichten`.
- `bestimmeAngeboteneAnsichten(ansichtenDerAntwort, angemeldeteAnsichten)` (Operation, pur) → Liste `{name, titel}` in Menüreihenfolge, Inhalt zuerst; Nachschlagen über eine `Map`, nicht über Objekt-Eigenschaften.
- `baueAnsichtsmenue(angeboteneAnsichten)` (Oberfläche) → Reiterband mit Bereichen; Kennungen der Elemente aus festen Präfixen und dem Modulnamen, nie aus Serverwerten.
- `waehleAnsicht(name, mitFokus)` (Integration im Rahmen) — markiert, zeigt, zeichnet beim ersten Mal.
- Module in `aufgabe-ansichten.js`: `zeiten`, `details`, `verlauf` mit je einem Leerzustand; Folgekarten ersetzen das jeweilige Modul.

### Änderungen an bestehenden Klassen

- `aufgabe-fenster.js`: `baueReiter` → Ansichtsmenü; `zeigeAufgabe` legt das Raster in den Bereich „Inhalt“; `ansicht()` speichert `titel`, `beiNeuemStand`, `vergiss`; `leere()` setzt die Wahl zurück und ruft `vergiss` der Ansichten; `beiAenderung` gibt den Stand auch an gezeichnete Ansichten; `cancel` und `haeltAuf` beachten die gewählte Ansicht; `halteDenFokusImFenster` zählt nur sichtbare Ziele und nur den gewählten Reiter.
- `aufgabe-fenster.css`: Menü, gewählter Reiter, Scrollen in sich.
- `index.html`: Einbindung von `aufgabe-ansichten.js`.

## Tests

Nach `test-pyramide`: Es gibt keinen neuen Interactor; die Regel `ansichten` ist am Server mit B0473 als Unit- und mit R00042 als Akzeptanztest belegt. Alle sechs Kriterien prüfen Browser-Eigenes (Rollen und Zustände des Menüs, Tastatur, Fokus, Darstellung) und laufen deshalb im Browser; das ist kein Hot Path, aber jedes Kriterium ist ohne Browser nicht prüfbar.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `bestimmeAngeboteneAnsichten` — Reihenfolge aus dem Server, Name ohne Modul, Modul ohne Namen, unbekannte Namen (`__proto__`, `constructor`, Markup), doppelte Namen, fehlende oder falsche Liste, Inhalt immer zuerst.

**Integration:** entfällt (keine Ressource neu).
**E2E:** K1 bis K6 durch die Oberfläche; zwei Browser-Kontexte für K5; Breiten 320 und 360 px hell und dunkel für K6; die Fehlerpfade „Ansicht wirft“ und „sieben Ansichten bei 320 px“ über Test-Module im Browser-Test der Bubbles (B0548, B0552), nicht als Kriterium, weil über die Anwendung nicht herstellbar; der B0548-Browsertest deckt auch die Wiederholung: Test-Ansicht wirft, wird erneut gewählt, ihr Erfolg ersetzt die Meldung, und eine gelungene Ansicht wird beim Wechsel nicht neu gezeichnet (kein neues Kriterium).

## Abhängigkeiten

- Abhängig von: I0099 Aufgabe über ihre Adresse öffnen (R00042, auf `main`), I0103 Beschreibung bearbeiten (R00043, auf `main` — K4 braucht den Entwurf); Abschnitt „Ansichten“ im Artboard D0011 (erfüllt: gezeichnet vom gestalter, freigegeben vom product-owner 2026-12-02).
- Blockiert: nicht hart — I0113 Verlauf der Karte, I0114/I0117 Zeiten, I0121 Durchläufe, I0151 Zählen in Berichten, I0120 Kosteneinträge, I0124 Ansicht Commits und I0126 Ansicht Läufe zeigen ihre Daten in einer Ansicht dieses Menüs; ohne I0100 müssten sie den festen Reiter selbst ersetzen.

**Umfang (Zählung aus der WBS, Richtwerte, ungemessen):** I0100: 7 Bubbles · 5 klar (10 h) · 2 unklar (Bandbreite 4–8 h) · zusammen 14–18 h. Nicht enthalten: Abschnitt „Ansichten“ im Artboard D0011 (gestalter).

## Offene Fragen

Bis zur Antwort gilt die Empfehlung; sie steht auch in der WBS unter „Offene Fragen“.

- Entschieden: „Der Verlauf wird noch nicht angezeigt.“ bis I0113 (po-entscheidungen 2026-12-02); mit I0113 entfallen (PO #113 Frage 4, `AI-Team/po-entscheidungen.md` Zeile 583).
- **Ansicht ohne Modul** (architekt): ADR-0048 Festlegung 2 sagt „das Menü zeigt genau diese Liste“. Empfehlung: ein Name aus `ansichten` ohne angemeldetes Modul erscheint nicht — so dürfen I0122 und I0125 ihren Namen vor I0124 bzw. I0126 liefern, ohne einen leeren Reiter zu erzeugen.

## Manuelle Vorbereitungstätigkeiten

1. Erledigt: Abschnitt „Ansichten“ im Artboard D0011 durch den gestalter, Freigabe samt Wortlauten durch den product-owner (2026-12-02).

## Manuelle Nachbereitungstätigkeiten

- A00100 um die Anmeldung mit `titel` und die Regel „Name ohne Modul erscheint nicht“ nachziehen (architekt).
- Glossar: „Aufgabenfenster“ und „Ansicht“ (fachspezialist, WBS „Offene Fragen“).

## Warum löst diese Anforderung das Problem?

Nach #99 und #102 zeigt das Fenster einen festen Reiter „Inhalt“; der Auftrag verlangt aber sieben Seiten einer Aufgabe (Inhalt, Zeiten, Details, Kosten, Commits, Läufe, Verlauf), und sechs Folge-Interactions brauchen einen Ort, an dem ihre Daten erscheinen. Wenn der Rahmen ein Ansichtsmenü aus `ansichten` baut und jede Ansicht als Modul anmeldet, dann füllt jede Folgekarte nur ihr Modul, statt den Rahmen zu ändern oder auf eine andere Karte zu warten — und der Server bleibt die eine Stelle, die entscheidet, welche Ansichten eine Aufgabe hat. Dass Wechsel und Nachlesen weder Entwürfe noch die Wahl verlieren, ist der Hebel für den täglichen Gebrauch: wer zwischen Beschreibung und Verlauf springt, verliert sonst Getipptes, und genau das wäre der erste Grund, das Fenster zu meiden. Die Tastaturbedienung gehört hierher und nicht später, weil Zielbild 7 „vollständig per Tastatur“ verlangt und ein Menü ohne sie bei jeder Folgekarte nachgebaut werden müsste.

## Missing-Docs

- Zusammenspiel der Fokusfalle des Fensters (`halteDenFokusImFenster`) mit versteckten Bereichen und einem Reiterband mit nur einem Tab-Halt ist im Projekt nicht erprobt (B0549, unklar).
- Ob `scrollIntoView` des gewählten Reiters im Vollbild-Dialog bei 320 px das Fenster selbst verschiebt, ist nicht gemessen (B0552).

## Notizen

**Optionen (Umfang der Karte #100):**

| Option | Komplexität | Testbarkeit | Risiko | Wahl |
|---|---|---|---|---|
| A Menü, Wechsel, Halten der Wahl und Leerzustände; kein Feature, 7 Bubbles; Verlauf mit Platzhalter bis I0113 | gering | jedes Kriterium über die Anwendung herstellbar | Platzhaltertext bei Verlauf, bis I0113 kommt | **gewählt** |
| B I0100 mit I0113 (Verlauf mit Daten) in einer Karte, wie die Übergabe des architekt #52 andeutet | hoch | gut, aber über der Faustregel von etwa acht Bubbles | I0113 bringt Ereignisse in Alt- und Neuform (ADR-0049) mit; die Karte würde zwei Interactions bündeln, die getrennt fertig werden | verworfen |
| C Ansichten ohne Daten ausblenden, Menü erst ab zwei Ansichten | gering | kaum prüfbar, solange keine Daten herstellbar sind | widerspricht Auftrag („Verlauf, immer zuletzt“) und ADR-0048 Festlegung 2 | verworfen |

Verworfen außerdem: die Ansicht in der Adresse (ADR-0048 Festlegung 1: „Die Ansicht steht nicht in der Adresse; das Fenster öffnet in ‚Inhalt‘“); Zahl am Reiter („Commits 3“, „Läufe 2“) schon hier — gehört I0124 und I0126, weil es ohne Daten keine Zahl zu prüfen gibt; Tasten über das Tastenregister (A00034) — die Pfeile gelten nur mit Fokus im Menü.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** aufgenommen: umlaufend an beiden Enden (K3), Pfeil hoch/runter ohne Wirkung (K3), Esc in einer anderen Ansicht mit und ohne Entwurf (K4), Neuladen und andere Aufgabe beginnen in Inhalt (K5), 320 und 360 px (K6), kein Serveraufruf beim Wechsel (K2). Als Bubble statt Kriterium (über die Anwendung nicht herstellbar): unbekannter Name und Name ohne Modul (B0547), Ansicht wirft beim Zeichnen (B0548), sieben Ansichten bei 320 px (B0552). Verworfen: Zahl der Ansichten 1 (Inhalt allein) — der Server liefert immer mindestens vier.

**Nachtrag 2026-12-16** (Karte #113, Lauf 113-planer-1, über `/anforderung review`; PO `AI-Team/po-entscheidungen.md` Zeile 583, Bericht 113-product-owner-1): der Platzhalter des Verlaufs entfällt mit I0113 (R00170). Geändert: Story-Satz in US-1 „Menü und Leerzustände“ (Verlauf zeigt „Aufgabe angelegt.“), Funktionale Anforderung der Leerzustände (Verlauf ausgenommen), Wortlauttabelle (Zeile Verlauf), K2 (Wortlaut Verlauf; Zählung der Aufrufe auf `/api/aufgaben/<guid>`, die Lesung des Verlaufs genau einmal), Rückfrage-Zeile „Entschieden“. Abhaken bleibt; den Browser-Test von K2 (B0551) zieht der entwickler mit F0161 nach (B1820).
