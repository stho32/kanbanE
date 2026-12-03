---
id: R00063
status: Neu
datum: 2026-12-03
---

# R00063: Spaltenlisten auf schmalen Breiten mit zugänglichen Spaltenüberschriften

## Beschreibung

Wer mit Hilfstechnik (Screenreader) auf einem Telefon oder in einem schmalen Fenster eine Spaltenliste von kanbanE liest — Benutzer, Verlauf eines Benutzers, Personen, Rechte eines Boards, Eigene API-Keys —, hört zu jedem Wert, zu welcher Spalte er gehört. Heute blenden die Benutzer, die Personen und die Rechte unter 600 px ihre Überschriftenzeile mit `display:none` aus und verbergen die sichtbaren Feldnamen vor der Hilfstechnik; der Screenreader liest dort Zellen ohne Spaltenbezug (WCAG 1.3.1). Sichtbar ändert sich nichts: unter 600 px bleibt die Kartenansicht mit Feldnamen, ab 600 px die Überschriftenzeile; Eigene API-Keys bleibt auf jeder Breite eine Tabelle mit sichtbarer Überschriftenzeile.

Diese Anforderung deckt die Befundkarte #205 ab (Herkunft: Nacharbeit #20, Muss des ux-reviewer im Verlauf, dort mit einer Sonderregel behoben; der entwickler nannte dieselbe Lücke in der Benutzerliste). Sie enthält **keine Server-Änderung, keine Migration und keine Token-Änderung**.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (vollständig per Tastatur, barrierefrei, hell und dunkel, auf Desktop, Tablet und Handy).

### Domänenbezug
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md) und [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt (zentrale Hilfe der Testsprache). `mi` „Mira Imhof“ legt das Board „Entwicklung“ an und ist seine Administratorin; `jb` „Jonas Bauer“ hat darauf `bearbeiten`. „Spaltenliste“ heißt: eine Liste der Oberfläche mit Spaltenüberschriften (Tabelle); Listen ohne Spalten (Signale, Klassen, Anwendungen) gehören nicht dazu.

### US-1

**Benutzerliste auf dem Telefon mit Screenreader**

Als Superadmin `sa`, der unterwegs auf dem Telefon mit Screenreader die Benutzer prüft, möchte ich zu jedem Wert die Spalte hören, damit ich „jb“ als Kürzel und nicht als Anmeldename verstehe.

**Szenario: Benutzerliste bei 360 px** (Abnahme-Probe der Karte #205)
- **Gegeben** die Benutzer `sa`, `mi` und `jb`, ein Browser mit 360 px Breite, helles Thema
- **Wenn** `sa` die Benutzer öffnet
- **Dann** nennt die Hilfstechnik „Name“, „Kürzel“, „Anmeldename“, „Zustand“, „Angelegt am“ und „Aktionen“ als Spaltenüberschriften der Liste
- **Und** im dunklen Thema und bei 599 px ebenso; bei 600 und 1280 px wie bisher

**Szenario: Nach dem Neuzeichnen**
- **Gegeben** 41 Benutzer (40 je Seite), 360 px Breite
- **Wenn** `sa` auf Seite 2 wechselt
- **Dann** nennt die Hilfstechnik weiterhin alle sechs Spaltenüberschriften
- **Und** auf den Rechten von „Entwicklung“ gilt dasselbe, nachdem `mi` die Stufe von `jb` auf „eingeladen“ geändert hat

### US-2

**Jede Spaltenliste auf jeder Breite**

Als Administratorin `mi`, die mit Screenreader zwischen Personen, Rechten und Eigenen API-Keys wechselt, möchte ich, dass jede Spaltenliste auf jeder Breite ihre Spalten nennt, damit ich mich nicht je Liste und Gerät neu orientieren muss.

**Szenario: Abtastung über alle Spaltenlisten**
- **Gegeben** jede Spaltenliste der ausgelieferten Oberfläche ist gefüllt (heute 5: Benutzer, Verlauf von `jb`, Personen, Rechte von „Entwicklung“, Eigene API-Keys von `mi` mit einem Key)
- **Wenn** jede bei 320, 360, 599, 600, 1120 und 1280 px, je hell und dunkel, angezeigt wird
- **Dann** nennt die Hilfstechnik in allen 60 Fällen (5 Listen × 6 Breiten × 2 Themen) dieselben Spaltenüberschriften in derselben Reihenfolge wie bei 1280 px, und keine Zeile hat mehr Zellen als Überschriften

**Szenario: Eine neue Spaltenliste**
- **Gegeben** die Oberfläche bekommt eine weitere Spaltenliste
- **Wenn** die Abtastung läuft
- **Dann** schlägt sie fehl und nennt die Liste, bis die Liste in der Abtastung steht

### US-3

**Sichtbar bleibt alles, wie es ist**

Als Mitarbeiterin `mi` ohne Screenreader möchte ich die Listen auf dem Telefon weiter als Karten mit Feldnamen sehen, damit die Änderung für mich nichts verschiebt.

**Szenario: Gestalt unverändert**
- **Gegeben** die Personen bei 320 px
- **Wenn** `mi` sie ansieht
- **Dann** ist keine Überschriftenzeile zu sehen, jede Karte zeigt ihre Feldnamen („Kürzel“, „Art“), und die Seite scrollt nicht waagrecht
- **Und** die Hilfstechnik liest in der Zelle „Kürzel“ von `mi` nur „mi“, nicht „Kürzel mi“ (der Feldname kommt über die Spaltenüberschrift, nicht doppelt)

## Funktionale Anforderungen

- Jede Spaltenliste behält ihre Überschriftenzeile auf jeder Breite im Zugänglichkeitsbaum; unter 600 px ist sie unsichtbar, aber nicht ausgeblendet.
- Die sichtbaren Feldnamen der Kartenansicht bleiben für Hilfstechnik verborgen (keine Doppelansage).
- Die Menge der Spaltenlisten, die die Abtastung prüft, kommt aus der ausgelieferten Oberfläche, nicht aus einer festen Liste.

## Nicht-funktionale Anforderungen

- Benutzerfreundlichkeit: Feldnamen und Überschriften mit Kontrast mindestens 4,5:1 hell und dunkel (heute `--kd-muted` auf `--kd-surface` 6,44:1 hell und 6,94:1 dunkel, gerechnet aus `kd-tokens.css`; der ux-reviewer maß im Verlauf 6,47:1 und 6,97:1); kein waagrechtes Scrollen ab 320 px.
- Keine zusätzliche Anfrage an den Server.

## Akzeptanzkriterien

### Spaltenüberschriften für Hilfstechnik
- [ ] Gegeben die Benutzer `sa`, `mi`, `jb`, wenn `sa` sie bei 360 px hell und dunkel sowie bei 599 px öffnet, dann nennt die Hilfstechnik „Name“, „Kürzel“, „Anmeldename“, „Zustand“, „Angelegt am“, „Aktionen“ als Spaltenüberschriften (heute 0 von 6; bei 600 und 1280 px heute 6 von 6).
- [ ] Gegeben jede gefüllte Spaltenliste der ausgelieferten Oberfläche (heute 5), wenn sie bei 320, 360, 599, 600, 1120 und 1280 px je hell und dunkel angezeigt wird, dann nennt die Hilfstechnik dieselben Spaltenüberschriften in derselben Reihenfolge wie bei 1280 px, und keine Zeile hat mehr Zellen als Überschriften — 60 von 60 Fällen (5 × 6 × 2; heute rot 18 = Benutzer, Personen, Rechte × 320/360/599 × hell/dunkel), abgetastet über die Menge, eine nicht erfasste Spaltenliste lässt die Abtastung fehlschlagen.
- [ ] Gegeben 41 Benutzer bei 360 px, wenn `sa` auf Seite 2 wechselt, dann nennt die Hilfstechnik weiterhin 6 Spaltenüberschriften; gegeben die Rechte von „Entwicklung“ bei 360 px, wenn `mi` die Stufe von `jb` ändert, dann nennt sie weiterhin „Name“, „Kürzel“, „Stufe“, „Seit“, „Aktion“.

### Gestalt unverändert
- [ ] Gegeben jede Spaltenliste mit Kartenansicht (heute 4: Benutzer, Verlauf, Personen, Rechte) unter 600 px (320, 360, 599 px, hell und dunkel), wenn sie angezeigt wird, dann nimmt die Überschriftenzeile höchstens 1 × 1 px ein, jede Zelle mit Feldnamen zeigt ihn sichtbar mit Kontrast mindestens 4,5:1, und die Seite scrollt bei 320 px nicht waagrecht; ab 600 px ist die Überschriftenzeile sichtbar wie bisher; Eigene API-Keys zeigt ihre Überschriftenzeile auf jeder Breite sichtbar wie bisher.
- [ ] Gegeben die Personen bei 360 px, wenn die Hilfstechnik die Zelle „Kürzel“ von `mi` liest, dann lautet ihr Text „mi“ und nicht „Kürzel mi“; ebenso je eine Zelle mit Feldnamen in Benutzer, Verlauf und Rechten (heute erfüllt; Wache gegen die Doppelansage, sobald die Überschriften zurück sind).

## Betroffene Verzeichnisstruktur

Oberfläche in `Source/KanbanE.Web/wwwroot/` (`kd-base.css` für eine gemeinsame Regel; `benutzer.css`, `personen.css`, `board-rechte.css` verlieren ihr `display:none`); Akzeptanztests in `Source/KanbanE.AcceptanceTests/` (Testfälle in der Fachsprache, Treiber Browser, Themenordner der Listen bzw. ein Querschnittsordner für die Abtastung). Keine Änderung in `KanbanE.BL`, keine Migration, keine Token-Änderung in `kd-tokens.css`.

## Technische Überlegungen

### Ablauf
1. **Spaltenliste anzeigen** (bestehend: `benutzer.js`, `benutzer-verlauf.js`, `personen.js`, `board-rechte.js` `zeichneListe`, `api-keys.js`)
   - 1.1 Überschriftenzeile (`role="row"` mit `role="columnheader"`) steht im Markup bzw. wird beim Zeichnen gebaut — unverändert
   - 1.2 unter 600 px: Überschriftenzeile visuell versteckt, im Zugänglichkeitsbaum (Muster aus #20: `position:absolute`, 1 × 1 px, `clip-path:inset(50%)`, Behälter `position:relative`) statt `display:none`
   - 1.3 Feldnamen der Zellen bleiben `aria-hidden` und sichtbar unter 600 px
2. **Neu zeichnen** (Seitenwechsel, Stufe ändern): dieselbe Regel greift, weil sie an der Klasse der Überschriftenzeile hängt, nicht an einem Zustand

### Grobentwurf (Vorplanung — die Bubbles entscheidet der Entwickler)

**Wichtige Einstiegsstellen:** `kd-base.css` (eine Regel für die Überschriftenzeilen aller Spaltenlisten unter 600 px, z. B. eine gemeinsame Klasse neben `.benutzer-spalten`, `.personen-spalten`, `.rechte-spalten`), die drei Seiten-CSS und die Sonderregel `#benutzer-verlauf-tabelle .benutzer-spalten` in `benutzer.css`, die in der gemeinsamen Regel aufgeht.

Bubbles aus der WBS (I0210), als Datenfluss:
- B0710 Testfall „Benutzerliste schmal nennt Spaltenüberschriften“: Testsprache → Testfall gegen das echte Programm (Abnahme-Probe der Karte)
- B0711 Inventar der Spaltenlisten: ausgelieferte `index.html` → Menge der Spaltenlisten (Kennung, Route, Gegeben)
- B0712 Abtasttest „Spaltenüberschriften auf jeder Breite“: Spaltenlisten × Breiten × Thema → je Fall Befund
- B0713 Überschriftenzeile schmal nur für Hilfstechnik: Seiten-CSS mit `display:none` → eine Regel für alle Spaltenlisten
- B0714 Probe „Gestalt unverändert“: Spaltenlisten × Breiten × Thema → Maße, Kontrast, Zelltext
- B0715 Testfall „Nach dem Neuzeichnen“: Neuzeichnen → Überschriften im Zugänglichkeitsbaum

**Umfang** (`/planung zaehlen I0210`, gezählt): Spaltenlisten auf schmalen Breiten (I0210) = 6 Bubbles: 5 Standard (~2h), 1 unklar (2–4h). Rest: 10h klar + 2–4h unklar · Richtwerte (ungemessen). Nicht enthalten: nichts — I0210 ist bis Bubble geplant.

Artboards: `Dokumentation/Wireframes/D0004.dc.html` (Benutzer, Verlauf), `D0015.dc.html` (Personen), `D0009.dc.html` (Rechte), `D0005.dc.html` (Eigene API-Keys) — gelten unverändert, weil sich die sichtbare Gestalt nicht ändert; kein Nachtrag.

### Änderungen an bestehenden Klassen
- `benutzer.css`, `personen.css`, `board-rechte.css`: `…-spalten{display:none}` unter 600 px entfällt; die Sonderregel des Verlaufs geht in der gemeinsamen Regel auf.
- `personen.css`: `.personen-tabelle` wird unter 600 px zum Raster ohne Rahmen; der Behälter der versteckten Zeile braucht `position:relative`, damit die Zeile nicht an den Seitenrand springt.
- Skripte unverändert; `board-rechte.js` baut die Überschriftenzeile mit der Klasse `rechte-spalten` bei jedem Zeichnen neu — die Regel muss dort greifen (B0715).

## Tests

Nach der Projektregel „Interactor je Interaction, E2E nur für den Hot Path“: diese Interaction hat **keinen Interactor**, weil sie keine Fachlogik trägt. Alle fünf Kriterien sind Browser-Eigenes (Zugänglichkeitsbaum, Darstellung, Kontrast) und laufen darum als Browser-Akzeptanztests.

**Unit:** keine Kandidaten (keine pure Logik).
**Integration:** keine; das Inventar (B0711) liest die ausgelieferte `index.html` ohne Browser.
**E2E (Browser):** Kriterium 1 als Testfall mit Aria-Snapshot (Vorbild `BenutzerVerlaufBrowserTests.Wenn_der_verlauf_gefuellt_ist_dann_nennt_der_zugaenglichkeitsbaum_zeit_art_und_durch_als_spaltenueberschriften`); Kriterien 2, 4, 5 als Abtastung über das Inventar, je Liste eine Anmeldung, Breite und Thema in derselben Seite umgeschaltet (Viewport, `prefers-color-scheme` emuliert), damit 60 Fälle im Gate-Rahmen bleiben; Kriterium 3 als zwei Testfälle. Mutanten: „Überschriftenzeile wieder `display:none` in einer Liste“ (rot nur für diese Liste, Meldung nennt Liste, Breite, Thema), „Feldname ohne `aria-hidden`“ (Kriterium 5 rot), „Inventar-Eintrag entfernt“ (Abtastung rot).

## Abhängigkeiten
- Abhängig von: I0185 Benutzer auflisten (R00035, gruen), I0020 Passwort eines Benutzers neu setzen (R00036, gruen — Verlauf); Personen (I0190, R00038) und Rechte (I0087, R00040) stehen auf main und werden mit abgetastet, obwohl ihr WBS-Status rot ist.
- Blockiert: keine. Künftige Spaltenlisten (z. B. Aufgabenliste D0014, Berichte D0016) fallen unter die Abtastung, sobald sie in der ausgelieferten Oberfläche stehen.

## Offene Fragen

- keine an den Auftraggeber.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist das Muss WCAG 1.3.1 des ux-reviewer in #20: bei 360 px fehlten im Verlauf alle Spaltenüberschriften im Zugänglichkeitsbaum, weil die Überschriftenzeile mit `display:none` verschwand und die sichtbaren Feldnamen `aria-hidden` tragen — dieselbe Bauart steht in Benutzer, Personen und Rechten. Wenn die Überschriftenzeile unter 600 px nur visuell verschwindet, statt aus dem Baum zu fallen, dann bleibt die Tabellenstruktur für die Hilfstechnik vollständig, was jedem Wert wieder seine Spalte zuordnet — ohne dass sich das Bild für Sehende verschiebt. Der Hebel ist eine gemeinsame Regel statt drei weiterer Sonderregeln: der Fehler entstand je Seite neu, weil jede Seite ihre Kartenansicht selbst baute; eine Regel und eine Abtastung über die Menge aller Spaltenlisten verhindern, dass die nächste Liste ihn wiederholt.

## Missing-Docs

- Keine Projektregel, wie eine Spaltenliste auf schmalen Breiten gebaut wird (Kartenansicht, Feldnamen, Überschriftenzeile); diese Anforderung legt sie mit der gemeinsamen Regel fest — Kandidat für die Prüfliste Oberfläche in `AI-Team/entwickler.md`.

## Notizen

### Verworfene Alternativen
- **Feldnamen für Hilfstechnik sichtbar machen, Überschriftenzeile ausgeblendet lassen**: die Liste bleibt eine Tabelle ohne Spaltenüberschriften (1.3.1 weiter verletzt), und in der Tabellennavigation fehlen die Spaltenansagen.
- **Unter 600 px die Tabellenrollen entfernen (Liste mit beschrifteten Feldern)**: braucht je Liste Skript, das Rollen nach Breite umschaltet, und ändert die Struktur je Gerät; mehr Code, mehr Risiko, kein Gewinn für die Prüfbarkeit.
- **Drei Sonderregeln wie im Verlauf**: behebt den Befund, lässt aber die Ursache (Regel je Seite) stehen; die Abtastung würde bei der nächsten Liste wieder rot.

### Außerhalb des Umfangs
- Listen ohne Spalten (Signale, Klassen, Anwendungen, `role="list"`).
- Feldrand-Kontrast (#204).
