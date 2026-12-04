---
id: R00053
status: Neu
datum: 2026-12-03
---

# R00053: Karte zeigen — Klasse in Farbe, Labels, Fälligkeit und Herkunft auf der Karte

## Beschreibung

Wer ein Board ansieht, erkennt an jeder Karte ohne Öffnen, worum es geht und wie dringend es ist: Neben Nummer, Titel und Zuständigen (heute schon da) stehen die Klasse in ihrer Farbe, die Labels, die Fälligkeit und die Herkunft der Aufgabe (Auftrag „Karte“). Die Klasse ist die Fläche der Karte: eine Karte mit bekannter Klasse liegt auf dem Grund ihrer Farbe, trägt an der Startkante die Linienfarbe und nennt die Bezeichnung der Klasse in einem Chip — wie in kanbanD, dazu der Text, weil Farbe allein die Klasse nicht trägt (PO 2026-12-04). Eine Klasse, die das Board nicht führt, steht als Schlüssel ohne Farbe und ohne Fläche (Auftrag „Klassen“). Ändert jemand diese Angaben im Aufgabenfenster, zeigt die Karte darunter sofort den neuen Stand. Diese Anforderung deckt Karte #52 (I0052) ab, mit zwei Slices: F0017 (Klasse, Labels, Fälligkeit — sofort baubar) und F0018 (Herkunft — erst nach I0108).

Nicht Teil (Zielknoten in der WBS): Signalzeichen (I0110, B0594), Pulsieren, `due` und Überfälligkeit (I0069), erste Teilaufgabe (I0053), Σ-Zeit und Alter (I0054), Kosten und geschätzte Zeit (I0055), Bedienen an der Karte (I0056), Kontextmenü (I0057), Schloss (I0074), „wartet auf“ (I0109), eigene Klassen eines Boards (I0077), Filter nach Klasse, Label und Herkunft (I0066, I0067), Änderungen live in anderen offenen Sichten (I0070), DOM-Obergrenze großer Spalten (I0061), Kürzel ändern mit Folgenwarnung (#202), Name der Zuständigen (bleibt im Fenster, I0099).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 7 (barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), Leitplanke 12 (Board unter 1 s bedienbar).

### Domänenbezug
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)

„Klasse“, „Label“, „Fälligkeit“, „Herkunft“ und „Anwendung“ haben noch keinen Glossareintrag (offen seit R00045 und R00047).

## User Stories

„Eingerichtete Instanz“ wie in R00045 und R00047: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ (Spalten „Zu erledigen“ und „In Arbeit“), die Vorgabe der Instanz mit `bug` („Fehler“) und `feature` („Funktion“) mit Farbe (I0023), das Register mit `kd` „kanbanD“ und `gw` „gitreviewA“ (I0024). `entwicklung#1` „Login reparieren“ liegt in „In Arbeit“ mit Zuständiger `mi`. Klasse, Labels und Fälligkeit setzt `mi` über die Anwendung (I0101), Herkünfte ebenso (I0108).

### US-1

**Angaben der Aufgabe auf der Karte**

Als Mitarbeiterin `mi` möchte ich auf dem Board an jeder Karte Klasse, Labels und Fälligkeit sehen, damit ich Fehler von Funktionen unterscheide und Fälliges finde, ohne jede Karte zu öffnen.

**Szenario: Alle Angaben**
- **Gegeben** `entwicklung#1` hat die Klasse `bug`, die Labels `ui` und `team:web` und die Fälligkeit 24.12.2026
- **Wenn** `mi` das Board „Entwicklung“ ansieht
- **Dann** zeigt die Karte `#1`, „Login reparieren“, „Fehler“ (die Bezeichnung der Klasse `bug`) in der Farbe der Klasse, `mi`, `ui`, `team:web` und „24.12.2026“

**Szenario: Klasse, die das Board nicht führt**
- **Gegeben** `entwicklung#2` „Rechnung prüfen“ hat die Klasse `feature`, und der Superadmin nimmt `feature` aus der Vorgabe
- **Wenn** `mi` das Board ansieht
- **Dann** steht `feature` auf der Karte als Text ohne Farbe

**Szenario: Karte ohne Angaben**
- **Gegeben** `entwicklung#3` hat weder Klasse noch Labels noch Fälligkeit
- **Wenn** `mi` das Board ansieht
- **Dann** zeigt die Karte Nummer, Titel und Zuständige wie bisher, ohne leere Zeile

### US-2

**Karte folgt dem Fenster**

Als Mitarbeiterin `mi` möchte ich, dass die Karte unter dem Aufgabenfenster zeigt, was ich dort gerade geändert habe, damit das Board nach dem Schließen stimmt, ohne dass ich neu lade.

**Szenario: Klasse im Fenster gesetzt**
- **Gegeben** das Fenster von `entwicklung#1` ohne Klasse ist über dem Board offen
- **Wenn** `mi` dort die Klasse `bug` wählt und das Fenster schließt
- **Dann** trägt die Karte `#1` „Fehler“ in der Farbe der Klasse, und der Fokus liegt auf der Karte

### US-3

**Herkunft auf der Karte**

Als Mitarbeiterin `mi` möchte ich an der Karte sehen, aus welcher Anforderung die Aufgabe stammt, damit ich vom Board zur Planung zurückfinde.

**Szenario: Zwei Herkünfte**
- **Gegeben** `entwicklung#1` hat die Herkünfte `kd:I0007` und `kd:R00014`
- **Wenn** `mi` das Board ansieht
- **Dann** stehen `kd:I0007` und `kd:R00014` als Text auf der Karte, in dieser Reihenfolge

**Szenario: Herkunft im Fenster entfernt**
- **Gegeben** das Fenster von `entwicklung#1` mit beiden Herkünften
- **Wenn** `mi` `kd:I0007` entfernt
- **Dann** zeigt die Karte darunter nur noch `kd:R00014`
- **Und** wählt `mi` „Rückgängig“, steht `kd:I0007` wieder auf der Karte

## Funktionale Anforderungen

- Board-Antwort und Kartenseite nennen je Karte `klasse` (Schlüssel oder `null`), `labels` (Liste, Reihenfolge der Aufgabe), `faellig` (`JJJJ-MM-TT` oder `null`) und `herkunft` (Liste `{anwendung, verweis}` in der Form und Reihenfolge der Leseantwort der Aufgabe).
- Die Klasse wird über die Identität der Klasse gelesen (`KlasseId`), die Herkunft über den Primärschlüssel der Anwendung, die Zuständigen über `PersonId` — nie über einen Schlüssel oder ein Kürzel (Betreiber-Regel 2026-12-02); die Karte nennt immer das heutige Kürzel.
- Die Farbe der Klasse kommt aus `klassen` der Board-Antwort über die eine Farbregel der Klassen `kanbanE.klassen.setzeFarbe` (Palettenname oder geprüfter Hexwert → `--klasse-grund`, `--klasse-linie`), dieselbe wie Kartenvorschau (D0004) und Aufgabenfenster (D0011); kein zweiter Farbweg. Eine Karte mit bekannter Klasse liegt auf `--klasse-grund`, trägt an der Startkante 3 px `--klasse-linie` (Rand sonst 1 px `--kd-line`) und zeigt in der Zeile der Klasse den Klassenchip: Farbfeld 10 px in `--klasse-linie` mit 1 px Rand `--kd-text`, daneben die **Bezeichnung** als Text (nie der Schlüssel). Nennt `klassen` den Schlüssel nicht (fremde Klasse), steht der Schlüssel in `--kd-mono` mit gestricheltem 1 px Rand `--kd-line-strong`, ohne Farbfeld und ohne getönte Fläche; die Karte liegt dann wie eine Karte ohne Klasse auf `--kd-surface`. Ohne Klasse: `--kd-surface`, kein Chip, keine Startkante. Ein Signal (I0110) färbt die Fläche nicht; sie gehört der Klasse allein (PO 2026-12-04).
- Die Fälligkeit steht als `TT.MM.JJJJ`, gerechnet aus den Ziffern, unabhängig von der Zeitzone des Browsers.
- Labels und Herkunft stehen als Text, nie als Link oder Markup; jede Angabe hat einen zugänglichen Vorspann („Klasse:“, „Label:“, „Fällig:“, „Herkunft:“), Folge nach Artboard D0007; der Klassenchip heißt damit „Klasse: Fehler“ bzw. bei fremder Klasse „Klasse: feature“, das Farbfeld ist für Hilfstechnik verborgen.
- Nach jedem eigenen gespeicherten Ändern von Klasse, Labels, Fälligkeit oder Herkunft im Fenster liest die Board-Sicht die Spalte der Karte einmal nach.

## Nicht-funktionale Anforderungen

- Arbeit begrenzt: je Lesen eine Abfrage, gleich bei 1 und 50 Karten mit je 20 Labels und 20 Herkünften (Zähler an der Lesestelle, kein N+1). Die Antwortzeit (Board unter 1 s, Leitplanke 12) gehört der Lastmessung, nicht dem Gate.
- Sicherheit: keine neue Zugriffsgrenze und kein neuer Schreibweg; neue Senke für Fremdtext auf der Karte (Labels, Herkunft, Klassenschlüssel) nur über `textContent`.
- Darstellung: hell und dunkel, 360 und 320 px ohne waagerechtes Scrollen, auch mit 20 Labels zu je 50 Zeichen und einem Verweis aus 100 Zeichen; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Fokus nach Schließen, veraltete Antworten, Fremdtext); Gestalt nach Artboard D0007 `#aufgabe-kartenmetadaten` in der an kanbanD angeglichenen Fassung (PO 2026-12-04: Fläche, Startkante, Chip mit Bezeichnung, gestrichelte fremde Klasse), Material 3 nur als Lesart (Assist chip: Bezeichnung als Text, Farbfeld als führendes Symbol). Kontrast: Kartentext auf dem Klassengrund ≥ 4,5:1 (Kontrastprobe I0023), Farbfeld mit Rand gegen den Klassengrund ≥ 3:1, Fokusring der Karte und Signalzeichen auf dem Klassengrund ≥ 3:1 für die 16 Palettenfarben und eine Hexfarbe in hell und dunkel — Nachweis als Tabelle im Artboard (gestalter). Labels, Klasse, Fälligkeit und Herkunft stehen vollständig und brechen um, ohne Kürzung und ohne „+n“; höchstens das Signalzeichen (I0110) ist auf zwei Zeilen begrenzt. Reihenfolge der Zeilen: Nummer und Titel als ein Link, Signalzeile, Klasse, Zuständige, Labels, Fälligkeit, Herkunft; fehlende Angaben erzeugen keine Leerzeile (PO 2026-12-03, `AI-Team/po-entscheidungen.md`).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Vor dem Bau waren die Kriterien rot (damals geprüft auf `karte/52` = `main` 4408caf: `Kartenantwort` trägt nur Aufgabe, Nummer, Titel, Zuständige; `uebernimmGespeichert` liest die Karte nur nach dem Titel nach; `AufgabeHerkunft` gibt es erst auf `karte/108`).

### Klasse, Labels und Fälligkeit (F0017)

- [x] **K1** Gegeben `entwicklung#1` mit Klasse `bug`, den Labels `ui`, `team:web` und `a,b` und Fälligkeit 2026-12-24 und `entwicklung#2` ohne Angaben, wenn ein Skript das Board „Entwicklung“ und die Kartenseite von „In Arbeit“ liest, dann nennt `#1` `klasse` `bug`, `labels` `[ui, team:web, a,b]` (drei Labels, `a,b` eines) und `faellig` `2026-12-24`, `#2` `null`, `[]`, `null`; nimmt der Superadmin `bug` aus der Vorgabe, nennt `#1` weiter `bug`; die Zahl der Abfragen je Lesen ist bei 1 und bei 50 Karten mit je 20 Labels dieselbe (1 = 1). (Integrationstest mit Zähler; Akzeptanztest über den API-Treiber)
- [x] **K2** Gegeben dieselben Aufgaben, die Klasse `bug` mit der Bezeichnung „Fehler“ und der Farbe `red`, und `entwicklung#3` mit der Klasse `feature`, die nicht mehr in der Vorgabe steht, wenn `mi` das Board ansieht, dann liegt `#1` auf dem Klassengrund von `red` mit 3 px Startkante in der Linienfarbe von `red` — berechnete Hintergrund- und Startkantenfarbe gleich der Kartenvorschau der Klassenpflege (D0004) für `red`, und ebenso gleich der Vorschau, wenn `bug` stattdessen die Hexfarbe `#b04a8c` trägt —, zeigt den Klassenchip „Fehler“ mit Farbfeld (Rand 1 px in Textfarbe) und dem zugänglichen Namen „Klasse: Fehler“, nicht den Schlüssel `bug`, dazu `mi`, `ui`, `team:web`, `a,b` und „24.12.2026“; `#3` liegt auf der Fläche einer Karte ohne Klasse (keine Startkante) und zeigt `feature` in fester Schrift mit gestricheltem Rand, ohne Farbfeld, zugänglicher Name „Klasse: feature“; `#2` liegt wie heute auf `--kd-surface`, ohne Chip und ohne leere Zeile; trägt `#1` zusätzlich das Signal `fragen`, sind Fläche und Startkante dieselben wie ohne Signal; ein Label `<img src=x onerror="window.__x=1">` steht als Text, `window.__x` bleibt ungesetzt; die Fälligkeit 2026-01-05 steht als „05.01.2026“ auch in den Zeitzonen `Pacific/Honolulu` und `Pacific/Kiritimati`; mit 20 Labels zu je 50 Zeichen scrollt das Board bei 320 px nicht waagerecht, und alle 20 Labels zu je 50 Zeichen sowie ein Verweis aus 100 Zeichen stehen vollständig, umbrochen und ohne waagerechtes Scrollen bei 320 und 360 px, ohne Kürzung (Zähler: sichtbare Labelelemente = 20); alles in hell und dunkel. (Browser: Darstellung und DOM-Sicherheit)
- [x] **K3** Gegeben das Fenster von `entwicklung#1` ohne Klasse über dem Board bei `mi` und ein Server, der 2 s braucht, wenn `mi` die Klasse `bug`, das Label `ui` und die Fälligkeit 24.12.2026 speichert und das Fenster schließt, dann liegt die Karte `#1` ohne Neuladen des Boards auf dem Klassengrund mit Startkante und zeigt den Chip „Fehler“, `ui` und „24.12.2026“; wählt `mi` danach „Keine Klasse“, liegt die Karte wieder ohne Klassengrund, ohne Startkante und ohne Chip, und es steht nie mehr als ein Chip auf der Karte; je gespeichertem Feld wurde die Spalte genau einmal nachgelesen (3 Felder + „Keine Klasse“ → 4 Lesungen), nach einer Abweisung (400) keine, und der Fokus liegt sichtbar auf der Karte. (Browser mit verzögertem Server)

### Herkunft (F0018, nach I0108)

- [x] **K4** Gegeben `entwicklung#1` mit den Herkünften `kd:I0007`, `kd:R00014`, `kd:i0007` und `gw:a,b`, wenn ein Skript das Board und die Kartenseite liest, dann nennt die Karte `herkunft` `[gw:a,b, kd:I0007, kd:R00014, kd:i0007]` — dieselbe Folge wie `GET /api/aufgaben/<guid>`; schreibt die Testumgebung das Kürzel `kd` auf `kdx` um, nennt die Karte `kdx:I0007`, ohne dass die Aufgabe geändert wurde; die Zahl der Abfragen ist bei 1 und 50 Karten mit je 20 Herkünften dieselbe. (Integrationstest mit Zähler; Akzeptanztest über den API-Treiber)
- [x] **K5** Gegeben `entwicklung#1` mit `kd:I0007` und `kd:R00014`, wenn `mi` das Board ansieht, dann stehen beide als Text nach der Fälligkeit auf der Karte, kein Link; ein über die API gesetzter Verweis `<b>x</b>` steht als Text, die Karte enthält kein `b`-Element; ein Verweis aus 100 Zeichen ohne Leerzeichen bricht bei 320 px um, ohne waagerechtes Scrollen. (Browser: Darstellung und DOM-Sicherheit)
- [x] **K6** Gegeben das Fenster von `entwicklung#1` mit `kd:I0007` und `kd:R00014` bei `mi`, wenn `mi` `kd:I0007` entfernt, danach „Rückgängig“ wählt und danach `gw:9` hinzufügt, dann zeigt die Karte darunter nacheinander `[kd:R00014]`, `[kd:I0007, kd:R00014]`, `[gw:9, kd:I0007, kd:R00014]` ohne Neuladen des Boards, je Änderung genau eine Spaltenlesung (3 → 3), und Hinweis, Entwurf und Fokus im Fenster bleiben dabei unverändert. (Browser mit verzögertem Server)

### Belege des Worktree-Gates (2026-12-04)

- **K1/K4:** `KartenmetadatenTests` (3 API-Fälle) und `KartenmetadatenLeseaufwandTests` (2 SQL-Integrationsfälle): alle drei Leseformen je eine Abfrage, mit 1 bzw. 50 Karten zu je 20 Labels und 20 Herkünften.
- **K2/K5:** `KartenmetadatenImBrowserTests.Wenn_mi_das_Board_ansieht_dann_bleiben_Farben_und_alle_Angaben_lesbar` (4 Fälle): Farben wie die Klassenpflege, Signalzeile, 320/360 px, hell/dunkel, Zeitzonen und Fremdtext.
- **K3/K6:** dieselbe Browser-Klasse, Fälle `Wenn_mi_Felder_speichert_dann_liest_die_Karte_je_Erfolg_einmal_nach_und_behaelt_den_Fokus` und `Wenn_mi_Herkunft_entfernt_wiederherstellt_und_hinzufuegt_dann_zieht_die_Karte_jeweils_nach`: 4 bzw. 3 Spaltenlesungen; Feldabweisung bleibt ohne Lesung, der Fokus überlebt die verspätete Neuzeichnung.
- `dotnet test Source/kanbanE.sln --no-build` mit Worktree-Filter und 2 NUnit-Workern: 2419 Unit-, 2 Integrations- und 28 API-/Browser- bzw. API-Beschreibungsprüfungen grün, Exit 0. Die beiden Mutanten ohne Klassenfarbe bzw. Herkunftsnachlesen wurden im Browser rot.

## Betroffene Verzeichnisstruktur

- Topic `Boards`, Leseweg der Board-Sicht: `Source/KanbanE.BL/Boards/Ansicht/` (`BoardleseRepository` mit drei Abfragen, `Platzzeile`, `Karte`, `Spaltenbildung`).
- Host: `Source/KanbanE.Web/Boards/Kartenseitenantwort.cs` (Board-Antwort und Kartenseite), API-Beschreibung und `/api/endpunkte`.
- Oberfläche: `Source/KanbanE.Web/wwwroot/board-sicht.js` (`baueKarte`) und `board-sicht.css`; `aufgabe-felder.js` (Nachlesen nach Klasse, Labels, Fälligkeit); `aufgabe-herkunft.js` aus #108 (Nachlesen nach Herkunft).
- Tests: `Source/KanbanE.BL.IntegrationTests/Boards/`, `Source/KanbanE.AcceptanceTests/Testfaelle/` (Boards, Oberfläche) samt Testsprache und Treibern.
- Wireframe: [D0007](../Dokumentation/Wireframes/D0007.dc.html), Abschnitt `#aufgabe-kartenmetadaten` (freigegeben mit #99, PO 2026-12-02; Klasse angeglichen an kanbanD nach PO 2026-12-04, Nachzeichnung beim gestalter) — Folge und Gestalt der Angaben, bekannte und unbekannte Klasse, Überlänge.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0017: B0627–B0631, F0018: B0632–B0636); welche Bubbles es beim Bauen werden, entscheidet der entwickler.

1. **Klasse, Labels und Fälligkeit** (F0017)
   - 1.1 Kartenzeile lesen: Join `dbo.Klasse` über `Aufgabe.KlasseId`, Labels per `FOR JSON PATH` wie `AufgabenleseRepository.LiesFelder` (B0627)
   - 1.2 Kartenantwort um `klasse`, `labels`, `faellig` (B0628)
   - 1.3 Karte zeigt die Angaben: Klassengrund, Startkante und Klassenchip mit Bezeichnung über `kanbanE.klassen.setzeFarbe` und `klassen` der Board-Antwort, fremde Klasse gestrichelt ohne Fläche (B0629)
   - 1.4 Nachlesen nach eigenem Speichern im Fenster (B0630); Testfälle K1–K3 (B0631)
2. **Herkunft** (F0018, nach dem Merge von #108)
   - 2.1 Kartenzeile um die Herkunft, Join per `AnwendungId` (B0632); Kartenantwort (B0633)
   - 2.2 Karte zeigt die Herkunft (B0634); Nachlesen nach Herkunftsänderung (B0635); Testfälle K4–K6 (B0636)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die drei Lesewege der Board-Sicht (`GET /api/boards/{slug}`, `…/spalten/{id}/karten` mit und ohne Cursor); `baueKarte` in `board-sicht.js`; `kanbanE.boardsicht.aktualisiereSpalte` als einziger Weg, die eigene Sicht nachzulesen.

- `Karte` (DTO, immutable) — erweitert um Klasse (Schlüssel oder keine), `Kartenlabels`, Fälligkeit (`DateOnly?`), `Kartenherkunft`.
- `Kartenlabels`, `Kartenherkunft` (benannte Collections, wie `Kartenzustaendige`).
- `BoardleseRepository` (Ressource) — dieselben drei Abfragen, je um die Spalten erweitert; keine weitere Abfrage je Karte.
- `Kartenseitenantwort.Kartenantwort` (Adapter) — `klasse`, `labels`, `faellig`, `herkunft`.

### Änderungen an bestehenden Klassen

- `BoardleseRepository`, `Platzzeile`, `Karte`, `Spaltenbildung`: neue Felder.
- `aufgabe-felder.js` `uebernimmGespeichert`: Nachlesen auch nach `klasse`, `labels`, `faellig` (heute nur `titel`).
- `aufgabe-herkunft.js` (aus #108): Nachlesen nach jedem eigenen 200.

**Bauhinweis Kollision:** I0110 (#110, B0594) erweitert dieselben Stellen (`BoardleseRepository`, `Kartenantwort`, `baueKarte`) um die Signale; wer später auf `main` kommt, führt zusammen — die gemeinsame Zeilenfolge der Karte nach D0007 `#aufgabe-kartenmetadaten`: Nummer und Titel als ein Link, Signalzeile, Klasse, Zuständige, Labels, Fälligkeit, Herkunft, keine Leerzeilen (PO 2026-12-03). Das Signal baut #110; #52 baut die übrigen Zeilen in dieser Folge.

## Tests

Nach Skill `test-pyramide`: Integration gegen SQL Server für die drei Lesewege mit Zähler (K1, K4), Akzeptanz über den API-Treiber (K1, K4), Browser für Darstellung, Fremdtext, Zeitzone und Überlänge (K2, K5) und für das Nachlesen mit verzögertem Server (K3, K6). Unit nur, wenn die Datumsformung eine eigene reine Funktion wird.

## Abhängigkeiten

- Abhängig von: R00045 (I0101, Klasse, Labels, Fälligkeit; gruen, auf `main`), R00042 (I0099, Fenster und Kartenlink; auf `main`), R00047 (I0108, Herkunft; auf `karte/108` in Nacharbeit) — nur F0018.
- Blockiert: I0056 Karte direkt bedienen, I0057 Kontextmenü der Karte, I0066 Board filtern.

## Offene Fragen

- Entschieden (PO 2026-12-03, `AI-Team/po-entscheidungen.md`): Die Karte zeigt alle bis zu 20 Labels vollständig und umbrochen, ohne „+n“; D0007 `#aufgabe-kartenmetadaten` mit Überlänge und Zeilenfolge ist freigegeben (Commit cc4d9e8).
- Entschieden (PO 2026-12-04 nach Betreiber, Referenz kanbanD; Zeilen „#52 I0052 (Karte, D0007)“ und „#52 I0052 / #231 I0101“): Klasse als Fläche mit Startkante und Chip mit Bezeichnung, fremde Klasse gestrichelter Schlüssel ohne Fläche, Signal färbt die Fläche nicht; US-1, US-2, K2, K3 und die Funktionalen Anforderungen sind danach berichtigt (vor dem Bau). Bis D0007 nachgezeichnet und vom PO freigegeben ist, gilt für die Klasse diese Anforderung, nicht die alte Zeichnung.
- **fachspezialist**: Glossareinträge „Klasse“, „Label“, „Fälligkeit“, „Herkunft“, „Anwendung“ (offen seit R00045 und R00047).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute zeigt eine Karte nur Nummer, Titel und Zuständige, obwohl Klasse, Labels und Fälligkeit seit I0101 gespeichert werden; wer wissen will, ob eine Karte ein Fehler ist oder morgen fällig, muss sie öffnen — bei 50 Karten je Spalte ist das der Engpass beim Lesen des Boards. Wenn die Board-Sicht diese Angaben in derselben einen Abfrage mitliest und die Karte sie zeigt, dann sieht der Betreiber Art, Dringlichkeit und Herkunft auf einen Blick, und die Filter (I0066) und das Bedienen an der Karte (I0056) bekommen eine Fläche, die sie erweitern. Weil die Karte über Identitäten liest (Klasse, Anwendung, Person), bleibt sie richtig, wenn Kürzel oder Vorgabe sich ändern, und eine Klasse, die das Board nicht mehr führt, geht nicht still verloren, sondern steht als Text da. Das Nachlesen nach dem Speichern im Fenster schließt die Lücke, dass heute nur der Titel auf der Karte nachzieht — ohne sie zeigte das Board nach dem Schließen einen alten Stand.

## Missing-Docs

- Glossar: Klasse, Label, Fälligkeit, Herkunft, Anwendung.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`):

- *Klasse nur als kleiner Chip mit blassem Grund* (D0007 bis 2026-12-03): verworfen vom PO 2026-12-04 — unter 20 Labels zu leise; die Kontrastprobe (I0023) und die Vorschau in D0004 setzen die Fläche schon voraus.
- *Schlüssel statt Bezeichnung bei bekannter Klasse*: verworfen — der Schlüssel ist ein Kennzeichen für Skripte und Filter (`class:bug`), die Bezeichnung die Anzeige für Menschen.
- *Signal mischt die Fläche wie in kanbanD*: verworfen — die Fläche gehört der Klasse; das Signal bleibt ein Zeichen in der Signalzeile (I0110).

- *Herkunft an #108 anhängen*: verworfen — #108 ist in Nacharbeit; neuer Umfang brächte neue Prüfungen in eine fast fertige Karte, und die Karte ändert andere Stellen (Board-Leseweg) als #108 (Leseantwort, Fenster).
- *Herkunft auf der Karte erst mit einer eigenen späteren Karte*: verworfen — das Fertig-Kriterium von I0052 nennt die Herkunft; zwei Features in einer Anforderung lassen F0017 sofort bauen und F0018 nach #108 folgen.
- *Angaben je Karte nachladen* (eine Anfrage je Karte oder `GET /api/aufgaben/{guid}` je Karte): verworfen — N+1 bei 50 Karten je Spalte; die Board-Sicht liest alles in ihrer einen Abfrage.
- *Labels per `STRING_AGG` mit Komma* wie die Zuständigen: verworfen — Labels und Verweise dürfen Kommas tragen; `FOR JSON PATH` wie in der Leseantwort.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** Label mit Komma aufgenommen (K1); Klasse aus der Vorgabe entfernt aufgenommen (K1, K2); Zeitzone weit vor und hinter UTC aufgenommen (K2); Karte ohne Angaben aufgenommen (K2); Nachlesen nach Abweisung aufgenommen als „keine Lesung“ (K3); umbenanntes Kürzel der Zuständigen verworfen, bis #202 Kürzel änderbar macht (heute sperrt die Datenbank die Änderung; der Leseweg liest schon per `PersonId`).
