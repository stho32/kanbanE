---
id: R00014
status: Neu
datum: 2026-11-29
---

# R00014: Karte bewegen

## Beschreibung

Eine Mitarbeiterin zieht eine Karte auf ihrem Board in eine andere Spalte oder an eine andere Stelle derselben Spalte, mit der Maus, dem Stift oder dem Finger. Die Karte bleibt genau dort, wo sie abgelegt wurde, und alle anderen Karten behalten ihre Reihenfolge. Ein Client bewegt über die API dieselbe Karte; nennt er keine Stelle, liegt sie oben in der Zielspalte. Jeder Wechsel der Spalte steht genau einmal in der Historie, mit Person und Zeitpunkt. Ein Umsortieren innerhalb einer Spalte und ein Zug an die Stelle, an der die Karte schon liegt, stehen dort nicht.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Menschen und Agenten gleichberechtigt über Oberfläche und API), Zielbild 4 (jede Aktion eine Transaktion, unveränderliche Historie als Grundlage der Berichte), Zielbild 7 (barrierefrei, auf Desktop, Tablet und Handy), Leitplanken 3 (Oberfläche nur über die API), 7 (Integrität), 10 (derselbe Testfall gegen API und Browser) und 12 (API p95 unter 300 ms).

Hinweis zur Vision und zum Domänenwissen: [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) heißt dort „das vollständige Archiv aller schreibenden Aktionen“. Diese Anforderung schreibt für ein Umsortieren innerhalb einer Spalte keinen Eintrag (ADR-0022 Entscheidung 3). Der Auftrag nennt als Inhalt der Historie nur die Spaltenwechsel und die Ereignisse einer Aufgabe, ein Umsortieren steht dort nicht. Ein Eintrag für das Umsortieren lässt sich später ergänzen, ohne die vorhandenen Tabellen zu ändern (Offene Fragen).

### Domänenbezug
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md)
- [Board-Reihenfolge](../Dokumentation/Domaenenwissen/D00021-board-reihenfolge.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md)
- [Umsortieren](../Dokumentation/Domaenenwissen/D00046-umsortieren.md)

## User Stories

Als Mitarbeiterin `mi`, die auf ihrem Board die Arbeit nach Fortschritt und Dringlichkeit ordnet,
möchte ich eine Karte an genau die Stelle ziehen, an die sie gehört, auch auf dem Handy,
damit das Board zeigt, woran gerade gearbeitet wird und was als Nächstes dran ist, und damit die Berichte jeden Wechsel der Spalte zählen.

### US-1

**Karte an eine Stelle einer anderen Spalte ziehen**

**Szenario: Mit der Maus an Platz 2**
- **Gegeben** ich bin als `mi` auf „Entwicklung“ angemeldet, in „In Arbeit“ liegen von oben „Anmeldung prüfen“, „Bericht schreiben“ und „Server warten“ (angelegt über „+“ im Spaltenkopf), in „Zu erledigen“ liegt „Login reparieren“
- **Wenn** ich „Login reparieren“ mit der Maus greife und zwischen „Anmeldung prüfen“ und „Bericht schreiben“ loslasse
- **Dann** liegen in „In Arbeit“ von oben „Anmeldung prüfen“, „Login reparieren“, „Bericht schreiben“, „Server warten“, der Kopf von „In Arbeit“ zeigt 4 und der von „Zu erledigen“ 0
- **Und** nach dem Neuladen sehe ich dasselbe

**Szenario: Mit dem Finger auf dem Handy**
- **Gegeben** dasselbe Board vor dem Ziehen auf einem Handy mit 360 px Breite
- **Wenn** ich „Login reparieren“ gedrückt halte, bis sie sich hebt, und über „In Arbeit“ zwischen der ersten und zweiten Karte loslasse
- **Dann** liegt sie dort an Platz 2

**Szenario: Wischen scrollt, statt zu ziehen**
- **Gegeben** dasselbe Board vor dem Ziehen auf einem Handy mit 360 px Breite
- **Wenn** ich auf „Login reparieren“ aufsetze und sofort wische
- **Dann** scrollt die Spalte, und keine Karte bewegt sich

### US-2

**Ein Client bewegt über die API**

**Szenario: Ohne Index nach oben**
- **Gegeben** ein Client mit der Sitzung von `mi` und das Board aus US-1 vor dem Ziehen
- **Wenn** er `POST /api/boards/entwicklung/bewegen` mit der Aufgabe „Login reparieren“ und der Spalte „In Arbeit“ ohne Index sendet
- **Dann** antwortet kanbanE 200 mit `bewegt: true`, von „Zu erledigen“ nach „In Arbeit“, und „Login reparieren“ liegt oben in „In Arbeit“

**Szenario: Derselbe Zug noch einmal**
- **Gegeben** „Login reparieren“ liegt nach diesem Zug oben in „In Arbeit“
- **Wenn** der Client denselben Zug noch einmal sendet
- **Dann** antwortet kanbanE 200 mit `bewegt: false`, und die Reihenfolge in „In Arbeit“ bleibt

### US-3

**Innerhalb einer Spalte umsortieren**

- **Gegeben** in „In Arbeit“ liegen von oben „Anmeldung prüfen“, „Bericht schreiben“ und „Server warten“
- **Wenn** ich „Server warten“ über „Anmeldung prüfen“ ziehe und loslasse
- **Dann** liegen dort von oben „Server warten“, „Anmeldung prüfen“, „Bericht schreiben“, die Zahl im Kopf bleibt 3, und nach dem Neuladen sehe ich dasselbe

### US-4

**Ziehen abbrechen**

- **Gegeben** ich ziehe „Login reparieren“ über „In Arbeit“
- **Wenn** ich Escape drücke oder die Karte außerhalb jeder Spalte loslasse
- **Dann** liegt „Login reparieren“ wieder oben in „Zu erledigen“, und nach dem Neuladen auch

### US-5

**Ablegen scheitert, die Karte springt zurück**

- **Gegeben** ich ziehe „Login reparieren“ über „In Arbeit“, und das Programm ist inzwischen beendet worden
- **Wenn** ich zwischen der ersten und zweiten Karte loslasse
- **Dann** liegt „Login reparieren“ zuerst an der neuen Stelle, springt dann an ihre alte Stelle in „Zu erledigen“ zurück, und eine Meldung sagt, dass die Bewegung nicht bestätigt werden konnte
- **Und** nach dem Neustart des Programms zeigt das Board sie weiter in „Zu erledigen“

### US-6

**Ohne Recht keine Bewegung**

- **Gegeben** `mi` hat „Entwicklung“ angelegt, und ich bin als `jb` ohne Recht darauf angemeldet
- **Wenn** ich über die API eine Karte auf `entwicklung` und auf `gibtsnicht` bewegen will
- **Dann** ist beide Male die Antwort 404 mit demselben Inhalt, und `mi` sieht ihre Karten unverändert

## Funktionale Anforderungen

- Bewegt wird per Ziehen (Maus, Stift, Touch) oder über `POST /api/boards/{slug}/bewegen` mit `{aufgabe, spalte, index?}`; die Tastatur kommt mit I0063, das Kontextmenü mit I0057.
- Der Index zählt die Karten der Zielspalte ohne die bewegte, beginnend bei 0: Index 1 ist Platz 2. Ein fehlender Index oder 0 heißt oben, ein Index ab der Zahl der anderen Karten heißt unten.
- Ein Zug ändert nur die Stelle der bewegten Karte; alle anderen Karten behalten ihre Reihenfolge, in der Quell- wie in der Zielspalte.
- Eine neu angelegte Aufgabe liegt auch nach beliebig vielen Bewegungen oben in ihrer Spalte (R00009).
- Ein Wechsel der Spalte schreibt genau einen Spaltenwechsel mit Aufgabe, Board, von Spalte, nach Spalte, Zeitpunkt, Benutzer und Person. Umsortieren, ein Zug an die eigene Stelle und ein gescheiterter Zug schreiben keinen Eintrag in die Historie.
- Die Antwort ist 200 `{bewegt, aufgabe, von, nach}` ohne Position; `bewegt` ist `false`, wenn die Karte schon an der verlangten Stelle lag. Ein Wiederholen nach verlorener Antwort schadet darum nicht.
- Bewegen verlangt die Stufe „bearbeiten“; ein unsichtbares und ein nicht vorhandenes Board ergeben dieselbe Antwort 404, „eingeladen“ ergibt 403. Der Superadmin bewegt ohne Rechtezeile.
- Ein Zug ist eine Transaktion: scheitert ein Teil, liegt die Karte an ihrer alten Stelle, und die Historie ist unverändert.
- Ab dieser Anforderung trägt jede neue Historienzeile die Person des handelnden Benutzers, auch beim Anlegen einer Aufgabe (Nachtrag an R00009); ältere Zeilen bleiben, wie sie sind.
- Das Ziehen zeigt die gegriffene Karte und eine Einfügemarke; die Karte steht nach dem Loslassen sofort an der neuen Stelle und springt bei einem Fehler zurück. Hält der Benutzer die gegriffene Karte an den Rand der Bahnen oder einer Spalte, scrollt die Sicht dort von selbst, solange er hält, damit jede Spalte und jede Stelle erreichbar ist, auch bei 360 px. Jeder Zug, jeder Abbruch und jeder Fehler wird in der Ansagezone der Board-Sicht gesprochen.

## Nicht-funktionale Anforderungen

- Nebenläufigkeit: 20 gleichzeitige Beweger und 4 Anleger auf einem Board laufen ohne Verklemmung und ohne Wiederholungsschleife; jede Karte steht danach genau einmal auf dem Board (ADR-0022 Qualitätsszenario 1).
- Arbeit: Die Spalte wird nur neu geordnet, wenn zwischen zwei Nachbarn kein Platz mehr frei ist; gezählt an der einzigen Stelle, die neu ordnet (Akzeptanzkriterien „Reihenfolge“).
- Leistung: Ein Zug antwortet im 95. Perzentil unter 300 ms, auch in der Abschlussspalte mit 10 000 Karten des Messbestands (Leitplanke 12; Probe ADR-0022: p95 271 ms bei 21 gleichzeitigen Verbindungen auf einem Board, Neuordnung von 10 000 Karten 320–590 ms). Das ist eine grobe Schranke ohne Gate; abgenommen werden die Zähler.
- Sicherheit: Der Weg verlangt eine Anmeldung und gilt der Herkunftsprüfung aus R00005; die Rechte prüft allein der Helfer von `Rechte` (ADR-0007). Der Anfragekörper ist auf 16 KiB begrenzt, vor dem Lesen (ADR-0022 Punkt 5). Titel erscheinen in Ansagen nur als Text.
- Bedienung: Jedes Ziehen hat einen Weg ohne Ziehen (WCAG 2.2, Erfolgskriterium 2.5.7); in dieser Anforderung ist das die API, für Menschen kommt er mit I0063. Auf Touch beginnt ein Zug erst nach Halten, damit das Scrollen der Spalte bleibt.
- Protokoll: Jede Antwort des Bewegens nennt Board, Aufgabe, von, nach und Ergebnis, nie den Titel (Leitplanke 11).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. In allen Beispielen ist `mi` (Kürzel `mi`) angemeldet und hat „Entwicklung“ mit den Spalten „Zu erledigen“, „In Arbeit“, „Erledigt“ angelegt; `jb` hat darauf kein Recht, außer ein Beispiel nennt es. Karten entstehen über das Anlegen (R00009), nie mit von Hand gesetzten Plätzen. „Platz n“ zählt von oben ab 1; der API-Treiber rechnet in Index = n − 1 um. Die Historie liest bis I0043 die Testumgebung.

### Bewegen

- [ ] Gegeben „In Arbeit“ mit A, B, C und X in „Zu erledigen“, wenn `mi` X an Platz 2 von „In Arbeit“ legt, dann zeigt „In Arbeit“ A, X, B, C mit der Zahl 4, „Zu erledigen“ die Zahl 0, nach dem Neuladen dasselbe, und die Historie trägt genau einen Spaltenwechsel von „Zu erledigen“ nach „In Arbeit“ mit der Person `mi` und dem Zeitpunkt der gestellten Uhr; derselbe Ausgangszustand, X ohne Index bewegt, ergibt X, A, B, C und ebenfalls genau einen Wechsel. (Browser-E2E per Ziehen mit der Maus als Hot Path; derselbe Testfall gegen den API-Treiber mit `index: 1` bzw. ohne Index)
- [ ] Gegeben „In Arbeit“ mit A, B, C, wenn `mi` C an Platz 1 legt, dann C, A, B; legt sie B an Platz 3 (Index 2, also nach den beiden anderen), dann A, C, B; legt sie B an Platz 2, wo sie schon liegt, dann antwortet kanbanE `bewegt: false` und nichts ändert sich; Index 3 und Index 99 legen B ans Ende; Index −1, 1.5, `"1"` und 2 147 483 648 ergeben 400 `index.ungueltig`. Keine Antwort enthält eine Position. (Unit für die Platzvergabe und die Form; Integrationstest gegen `KarteBewegen`; Akzeptanztest über den API-Treiber)

### Reihenfolge

- [ ] Gegeben drei Spalten mit zusammen 40 Karten, wenn 3000 zufällige Züge laufen (oben, Platz 2, Mitte, Ende, über das Ende hinaus; Wechsel und Umsortieren), dann ist die Reihenfolge nach jedem Zug dieselbe wie in einer Liste, auf der dieselben Züge ausgeführt werden; eine danach angelegte Aufgabe liegt oben in ihrer Spalte. (Integrationstest gegen SQL Server, Listenmodell als Orakel)
- [ ] Gegeben eine Spalte mit 50 Karten, wenn 1000 zufällige Züge in ihr laufen, dann ordnet kanbanE die Spalte höchstens 5-mal neu; wenn 100 Züge jeweils eine Karte an Platz 2 legen, höchstens 6-mal (⌈100 / 20⌉ + 1 = 6, eine Lücke trägt 20 Halbierungen). Mit einem Raster von 1024 statt 2^20 wird der zweite Fall rot. (Integrationstest mit Zähler an der einzigen Stelle, die neu ordnet; Mutant)

### Gleichzeitig und ganz oder gar nicht

- [ ] Gegeben ein Board mit 300 Karten in drei Spalten, wenn 20 Beweger (Wechsel und Umsortieren) und 4 Anleger gleichzeitig arbeiten und jeder zehnte Zug nach dem Verlegen scheitert, dann liegt jede Karte genau einmal auf dem Board, es gibt keine Verklemmung und keine Wiederholung, jede Karte eines gescheiterten Zuges liegt an ihrer alten Stelle, und für sie steht kein Wechsel in der Historie; derselbe Lauf ohne Fehler bewegt alle Züge (Positivkontrolle); ohne die Sperre des Boards wird der Test rot. Wird die Zielspalte entfernt, während ein Zug sie gelesen hat, wartet das Entfernen bis zum Ende des Zuges; ein Zug danach in diese Spalte ergibt 400 `spalte.ungueltig`. (Integrationstest gegen SQL Server mit Haken am Repository; Mutant ohne `UPDLOCK`)

### Historie

- [ ] Gegeben X wurde in „Zu erledigen“ angelegt, wenn `mi` X nach „In Arbeit“, dort an Platz 1, dann nach „Erledigt“ und noch einmal an dieselbe Stelle bewegt, dann trägt die Historie für X drei Spaltenwechsel: den Zugang beim Anlegen (von keiner Spalte nach „Zu erledigen“), „Zu erledigen“ → „In Arbeit“ und „In Arbeit“ → „Erledigt“ — zwei Bewegungen, ein Zugang; Umsortieren und Zug an dieselbe Stelle schreiben nichts, auch nicht als Ereignis der Aufgabe. Ein abgewiesener Zug (400, 403, 404) und ein gescheiterter Zug schreiben nichts. Benachrichtigt wird erst nach dem Speichern: je Wechsel genau eine Meldung „bewegt“ mit der Nummer seines Eintrags, je Umsortieren eine Meldung „umgeordnet“, sonst keine. (Integrationstest mit aufzeichnendem Verteiler und Positivkontrolle)
- [ ] Gegeben `mi` legt nach dieser Änderung „Login reparieren“ an, wenn die Historie gelesen wird, dann tragen das Ereignis „angelegt“ und der Zugang die Person `mi`; Einträge von vor dieser Änderung bleiben ohne Person. (Integrationstest)

### Rechte und Grenzen

- [ ] Gegeben `jb` ohne Recht auf „Entwicklung“, wenn er dort und auf `gibtsnicht` eine Karte bewegt, dann sind beide Antworten 404 mit Byte für Byte demselben Rumpf `{"fehler": "board.nicht-gefunden"}`; ist `jb` eingeladen, ist die Antwort 403 `recht.fehlt`; ohne Sitzung 401; der Superadmin bewegt ohne Rechtezeile (200). Eine unbekannte Aufgabe und eine Aufgabe, die nicht auf diesem Board liegt, ergeben dieselbe 404 `aufgabe.nicht-gefunden`; eine Spalte eines anderen Boards 400 `spalte.ungueltig`; keine GUID 400 `aufgabe.ungueltig`; kein JSON 415. Ein Körper mit `Content-Length: 16385` und ein chunked gesendeter Körper von 1 MiB ergeben 413 `anfrage.zu-gross`, ohne dass der Speicher des Prozesses um 1 MiB wächst; ein gültiger Körper von 16 000 Bytes bewegt. Keine abgewiesene Anfrage ändert die Reihenfolge oder die Historie. (Akzeptanztest über den API-Treiber, Reihenfolge und Historie vorher und nachher verglichen)

### Ziehen

- [ ] Gegeben „In Arbeit“ mit A, B, C und X in „Zu erledigen“, wenn `mi` X über die zweite Lücke von „In Arbeit“ zieht und loslässt, dann steht X sofort an Platz 2, auch wenn die Antwort 2 s braucht. Für jede Kombination aus Ausgang und Eingabeart (Maus, Touch): 200 → X bleibt, die Ansage nennt Spalte und Platz; 200 mit `bewegt: false` → X bleibt, die Ansage lautet „„X“ bleibt in „<Spalte>“ an Platz <n>.“; 403, 404, 400 `spalte.ungueltig` und 500 → X steht wieder an der alten Stelle, eine Meldung und die Ansage nennen den Ausgang; Netzabbruch und keine Antwort nach 15 s → X steht wieder an der alten Stelle, die Meldung sagt „nicht bestätigt“, und die Sicht liest beide Spalten neu; 401 → Anmeldeseite. Für jede Kombination aus Abbruchweg (Escape, Loslassen außerhalb einer Spalte, `pointercancel`, Neuladen während des Ziehens) und Eingabeart: kein Aufruf, X an der alten Stelle. Zwei schnelle Züge enden im Stand des zweiten. Auf Touch scrollt kurzes Wischen die Spalte, ein Zug beginnt erst nach Halten. Auf einer Breite von 360 px mit X in „Zu erledigen“ gegriffen scrollen die Bahnen, wenn der Zeiger am rechten Rand gehalten wird, bis „Erledigt“ sichtbar ist; lässt er dort los, liegt X oben in „Erledigt“; mit der Maus bei 1120 px in einer Spalte mit 50 Karten ebenso senkrecht bis zur 50. Karte (Browser-E2E, Browser-Eigenes). Ein Titel `<b>x</b>` erscheint in der Ansage als Text. Die Kombinationen sind aus Aufzählungen erzeugt, nicht von Hand. (Browser-E2E, Browser-Eigenes, mit verzögert antwortendem Server; die Frist ist im Test verkürzbar)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0009 und ADR-0022:

- Topic `Boards`: `Source/KanbanE.BL/Boards/Bewegen/` mit `KarteBewegen` und der Prüfung der Form (A00055); `Source/KanbanE.BL/Boards/Platzierung/` mit `Platzvergabe` (A00056) und dem erweiterten `PlatzRepository` (A00032).
- Topic `Ereignisse`: Spaltenwechsel anhängen, Umsortieren melden (A00026); Topic `Benutzer`: `PersonId` im angemeldeten Benutzer.
- Keine Migration: `Platz`, `Spaltenwechsel`, `PlatzOben` und `EreignisNr` bestehen.
- Host: `Source/KanbanE.Web/Boards/` mit `POST /api/boards/{slug}/bewegen`.
- Oberfläche: `Source/KanbanE.Web/wwwroot/karte-ziehen.js` (A00057), Board-Sicht `board-sicht.js` und `board-sicht.css` (A00030).
- Tests: `Source/KanbanE.BL.Tests/Boards/` (Platzvergabe, Form), `Source/KanbanE.BL.IntegrationTests/Boards/` (Repository, Orakel, Zähler, Gleichzeitigkeit, Historie) und `Source/KanbanE.AcceptanceTests/` (Testfälle „Karte bewegen“, Treiber, Testumgebung).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0186–B0199). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Ziehen** (B0195, B0196, B0198): Zeigergeste erkennen (5 px Maus und Stift, 350 ms Halten bei Touch) → Einfügestelle aus Zeigerpunkt und Kartenrechtecken → Darstellung mit gegriffener Karte und Einfügemarke; die erste Bubble ist zugleich die Probe im Browser (ADR-0022 Punkt 7)
2. **Senden** (B0197): `bewegeKarte(aufgabe, spalte, index)` → sofort zeichnen → Kette je Board → `POST /api/boards/{slug}/bewegen` → zwei Spalten neu lesen bzw. zurücksetzen → Ansage
3. **Endpunkt** (B0194): Anmeldung → Rumpf (Größe, Typ, Form) → `KarteBewegen`
4. **Bewegen** `KarteBewegen.AusfuehrenAsync(benutzer, slug, rohwerte)` (B0193)
   - 4.1 Form prüfen (B0187): ungültig → 400
   - 4.2 Recht „bearbeiten“ über `Rechte`: unsichtbar → 404, eingeladen → 403
   - 4.3 eine Transaktion: Board-Zeile sperren, Zielspalte und Ort der Karte lesen (B0188) → Stelle bestimmen und verlegen, wenn nötig vorher neu ordnen (B0186, B0189, B0190) → bei Wechsel Spaltenwechsel anhängen (B0192) → Commit
   - 4.4 nach dem Commit `IEreignisverteiler.MeldenAsync`: `aufgabe.bewegt` bzw. `aufgabe.umgeordnet`, sonst nichts
5. **Person** (B0191): `AngemeldeterBenutzer.PersonId`, auch für das Anlegen aus R00009
6. **Akzeptanztest** (B0199): Testsprache „Karte bewegen“, derselbe Testfall gegen API- und Browser-Treiber

Artboard: `Dokumentation/Wireframes/D0007.dc.html` (Board-Sicht, Zustand `#zustand-board-aufgaben`). Die Zustände des Ziehens (`#ziehen-gegriffen`, `-einfuegemarke`, `-leere-spalte`, `-abgewiesen`, `-unbestaetigt`, je hell, dunkel und 360 px) sind gezeichnet und vom product-owner freigegeben (PO #62); Randzone und Geschwindigkeit des Randscrollens entscheiden gestalter und entwickler (Richtwert: Zone von der Zielgröße `--kd-ziel`, gleichmäßig, ohne Animation, auch bei `prefers-reduced-motion`).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** der Weg `POST /api/boards/{slug}/bewegen` in `KanbanE.Web/Boards/`; `karte-ziehen.js`, eingebunden in die Board-Sicht.

- `Bewegungsanfrage` (DTO, immutable): Aufgabe-GUID, Spalte-Id, Index (optional).
- `Bewegungsformpruefung` (Operation, pur): Rohwerte → `Bewegungsanfrage` oder `BewegungsformUngueltig`.
- `Platzvergabe` (Operation, pur): `Platzentscheidung Bestimme(int index, long? links, long? rechts, long? hoechste)` mit `Oben`, `Mitte`, `Ende`, `Neuordnen`.
- `Bewegungsort` (DTO, immutable): Board-Id, Von-Spalte, Zielspalte, Zahl der anderen Karten.
- `PlatzRepository` (Operation, Ressourcenzugriff): `LiesPlatzAsync`, `LiesNachbarnAsync`, `LiesHoechsteAsync`, `NeuordnenAsync`, `VerlegeAsync`.
- `KarteBewegen` (Integration, Interactor der Interaction): `Task<Bewegungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, Bewegungsrohwerte rohwerte, CancellationToken ct)` mit `Bewegt`, `UngueltigeForm`, `OhneSichtbaresBoard`, `OhneBearbeitungsrecht`, `UnzulaessigeSpalte`, `AufgabeNichtGefunden`.
- `karte-ziehen.js` (Oberflächenmodul): Zeigergeste und Einfügestelle; ruft `bewegeKarte(aufgabe, spalte, index)` der Sicht, kennt nie eine Position.

### Änderungen an bestehenden Klassen

- `AngemeldeterBenutzer` (Topic `Benutzer`): zusätzlich `PersonId`; `Sitzung.Aufloesen` liest sie mit.
- `EreignisRepository` (Topic `Ereignisse`): Spaltenwechsel mit Herkunft, `PersonId` in jeder neuen Zeile, `Nr` ohne Zeile für das Umsortieren; `GeschriebenesEreignis` zusätzlich `VonSpalteId`.
- `PlatzRepository` (Topic `Boards/Platzierung`): die Lese- und Schreibwege für das Bewegen neben `PlatziereObenAsync`.
- Board-Sicht (`board-sicht.js`): Kette der eigenen Züge, Zurücksetzen bei Fehler, Ansage.
- Testumgebung: Baustein „Karte bewegen“; Karten über das Anlegen statt über von Hand gesetzte Plätze, soweit praktisch.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. Platzvergabe, Prüfung der Form, Zeigergeste und Einfügestelle sind pure Logik. Reihenfolge, Neuordnung, Sperre, Historie und Fehlerpfade laufen gegen den Interactor auf einer echten Test-Datenbank. Antwortform, Rechte, 404-Rümpfe und Körpergrenze laufen über den API-Treiber gegen das echte Programm. Der Browser kommt für den Hot Path (Ziehen an Platz 2) und für das Ziehen selbst zum Einsatz: Ausgänge, Abbrüche, Touch und Ansage sind Browser-Eigenes.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Platzvergabe`: oben, Mitte, Ende, Lücke 0, 1 und 2, negative Nachbarn, `long`-Grenzen.
- `Bewegungsformpruefung`: GUID, Spalte, Index 0, 1, 2 147 483 647, −1, 1.5, `"1"`, 2 147 483 648.
- Zeigergeste und Einfügestelle in `karte-ziehen.js` (Modultest ohne Browser).

**Integration:** Repository mit Sperren und Neuordnung, Orakel über 3000 Züge, Zähler der Neuordnungen mit Mutant, Interactor mit Rechten, Haken und 20 gleichzeitigen Bewegern, Historie mit aufzeichnendem Verteiler.
**E2E:** Der API-Treiber prüft Antwortform, Fehlercodes, Rechte, 404-Rümpfe Byte für Byte und 413. Der Browser-Treiber prüft das Ziehen an Platz 2 und das Kreuzprodukt aus Ausgang, Abbruchweg und Eingabeart mit verzögertem Server.

## Abhängigkeiten

- Abhängig von: R00009 Aufgabe im Dialog anlegen (I0094, auf `main`) mit `Platz`, `PlatzOben`, `Spaltenwechsel` und dem Zugang; R00007 Board ansehen (I0050, auf `main`) mit Board-Sicht, Spaltenlesungen und Ansagezone; R00012 Benutzer anlegen (I0019, auf `main`) mit `Person` und `Benutzer.PersonId`; R00005 Anmelden und abmelden (I0014) mit Anmeldepflicht und Herkunftsprüfung; ADR-0022, A00055–A00057.
- Blockiert: I0063 Karte per Tastatur bewegen, I0064 Mehrfachauswahl, I0065 Rückgängig, I0070 Änderungen live in allen Sichten, I0043 Spaltenwechsel und Ereignisse lesen, die Berichte I0141–I0148 und weitere mit `Braucht` I0062.

## Offene Fragen

- Keine blockierenden. Entschieden (product-owner, Karte #62, `AI-Team/po-entscheidungen.md`):
  - Ein Umsortieren innerhalb einer Spalte steht nicht in der Historie; nachrüstbar als Ereignis der Aufgabe, ohne die Tabellen zu ändern — bestätigt (PO #62).
  - Die API nimmt einen Index, keinen Anker (`vor`/`nach`), bis I0065 oder I0070 zeigt, dass der Index nicht reicht — bestätigt (PO #62).
  - Die Wortlaute der Meldungen und Ansagen sind freigegeben (PO #62, `AI-Team/po-entscheidungen.md`, Zeile „Wortlaute der Meldungen und Ansagen“); die Kriterien nennen sie dort, wo sie geprüft werden.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Nach R00009 legt `mi` Aufgaben an, aber jede bleibt dort, wo sie entstanden ist: oben in ihrer Spalte. Ein Kanban, auf dem sich keine Karte bewegt, zeigt weder Fortschritt noch Vorrang. Zieht sie eine Karte an genau die Stelle, an die sie gehört, und bleibt sie dort, auch wenn gleichzeitig andere ziehen, dann zeigt das Board den echten Stand. Schreibt jeder Wechsel der Spalte genau einen Eintrag mit Person und Zeitpunkt, dann zählen Durchsatz, Durchlaufzeit und kumulativer Fluss später richtig, ohne Filter. Weil die Platzvergabe meist nur eine Zeile schreibt und die Sperre je Board alle Züge eines Boards ordnet, gibt es keine Wiederholungsschleife. Der Hebel ist dieser eine Schreibweg: Tastatur, Mehrfachauswahl, Rückgängig und der Ereignisstrom rufen ihn, statt eigene zu bauen.

## Missing-Docs

- Wie Chromium in Playwright Touch-Zeigerereignisse mit Halten und Wischen nachahmt (`pointerType: "touch"`, `touch-action`), damit die Probe der ersten Bubble verlässlich ist.
- WCAG 2.2, Erfolgskriterium 2.5.7 „Dragging Movements“ ist in ADR-0022 aus dem Gedächtnis zitiert, nicht abgerufen.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Optionen stehen in ADR-0022):
- Zwei Features „Zug über die API“ und „Ziehen in der Oberfläche“: verworfen, weil Ziehen und API ein Ablauf auf zwei Wegen sind und derselbe Testfall gegen beide läuft (WBS „Ein Ablauf, zwei Wege“, Leitplanke 10). Das Ziehen allein wäre ohne den Schreibweg nicht prüfbar und hätte über `Braucht` keinen parallelen Wert.
- Tastatur als Weg ohne Ziehen schon hier: verworfen, weil I0063 sie trägt. Die API ist der Weg ohne Ziehen dieser Anforderung, und die Schnittstelle `bewegeKarte` ist so geschnitten, dass die Tastatur sie nur aufruft.
- Umsortieren als Eintrag in der Historie: verworfen für diese Anforderung (Rauschen beim Priorisieren, Berichte zählen nur Wechsel); additiv nachrüstbar.

**Außerhalb dieses Slices:** Tastatur (I0063), Mehrfachauswahl (I0064), Rückgängig (I0065), live in fremden Sichten (I0070), Spaltenwechsel lesen (I0043), Nachtragen mit früherem Zeitpunkt (I0041), WIP-Grenze und Menschen-Spalte für Agenten (I0044, I0045, dort 409), Kontextmenü (I0057), Karten auf ein anderes Board legen (I0129), eigene Änderungen nach Verbindungsfehler (I0072).

**Umfang:** Karte bewegen (I0062) = 14 Bubbles: 7 Standard (~2h), 7 unklar (2–4h). Rest: 14h klar + 14–28h unklar · Richtwerte (ungemessen).
