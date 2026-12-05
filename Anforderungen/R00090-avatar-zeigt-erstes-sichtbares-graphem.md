---
id: R00090
status: Erledigt
datum: 2026-12-05
---

# R00090: Avatar in der Personenliste zeigt das erste sichtbare Graphem

## Beschreibung

In der Liste „Personen“ zeigt jede Zeile vor dem Namen einen Avatar mit dem Anfangsbuchstaben. Beginnt ein gespeicherter Name mit Füllzeichen (Hangul-Füller U+115F, U+1160, U+3164, U+FFA0, Braille-Leerzeichen U+2800), bleibt der Avatar heute leer, weil die Oberfläche nur Leerraum am Rand entfernt und dann das Füllzeichen selbst zeigt. Künftig zeigt der Avatar das erste sichtbare Graphem des Namens, großgeschrieben; ein Name ohne sichtbares Zeichen zeigt „?“ wie ein leerer Name heute.

Betroffen sind nur Altwerte: Namen, die vor R00081 gespeichert wurden. Neue Namen mit führendem Füllzeichen weist die Einzeilerregel seither ab, der Name selbst wird nicht umgeschrieben. Die Füllzeichenliste steht im Client genau einmal und wird durch einen Test gegen die Liste des Servers (`KanbanE.BL/Fremdtext/Zeichenklasse.cs`) gehalten.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 „barrierefrei“ (die Anzeige zeigt ehrlich, was ist) und Zielbild 2 (Personen sind auf einen Blick unterscheidbar); dazu R00081, dessen Ziel „nichts sieht anders aus, als es ist“ hier die Anzeige der Altwerte erreicht.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)

## User Stories

Die Füllzeichen und unsichtbaren Zeichen stehen hier in der Schreibweise `\uXXXX` bzw. `\u{XXXXX}`; gemeint ist jeweils das eine Zeichen. „Altwert“ heißt: ein Name, den die Anwendung heute abweisen würde und der deshalb nur über die Testumgebung entsteht (SQL in der Test-Datenbank, wie R00081 K7) — über die Anwendung ist er seit R00081 nicht mehr herstellbar.

### US-1
**Anfangsbuchstabe trotz Füllzeichen**

Als Mira Imhof (`mi`, angemeldet, kein Superadmin) möchte ich bei jeder Person der Liste „Personen“ einen lesbaren Anfangsbuchstaben sehen, auch wenn ihr Name mit Füllzeichen beginnt, damit ich Personen auch am Avatar unterscheide und keinen leeren Kreis sehe.

**Szenario: ein Füllzeichen am Anfang**
- **Gegeben** die Person `pa` mit dem Altwert-Namen `\u3164Mira Imhof`
- **Wenn** `mi` die Liste „Personen“ öffnet
- **Dann** zeigt der Avatar von `pa` „M“
- **Und** daneben steht der Name Zeichen für Zeichen wie gespeichert

**Szenario: mehrere Füllzeichen hintereinander**
- **Gegeben** die Person `pb` mit dem Altwert-Namen `\u3164\u2800\uFFA0Kai Lenz`
- **Wenn** `mi` die Liste „Personen“ öffnet
- **Dann** zeigt der Avatar von `pb` „K“

### US-2
**Ein Graphem, nicht ein halbes**

Als Mira Imhof möchte ich, dass der Avatar nach den Füllzeichen eine ganze sichtbare Einheit zeigt (Buchstabe mit Akzent, Flagge), damit er nicht kaputt aussieht.

**Szenario: Buchstabe mit Kombinationszeichen**
- **Gegeben** die Person `pc` mit dem Altwert-Namen `\u3164e\u0301mile Roth`
- **Wenn** `mi` die Liste „Personen“ öffnet
- **Dann** zeigt der Avatar von `pc` `E\u0301` (E mit Akut, zwei Codepunkte, ein Graphem)

**Szenario: Flagge**
- **Gegeben** die Person `pd` mit dem Altwert-Namen `\u3164\u{1F1E9}\u{1F1EA} Team`
- **Wenn** `mi` die Liste „Personen“ öffnet
- **Dann** zeigt der Avatar von `pd` die ganze Flagge `\u{1F1E9}\u{1F1EA}`, nicht nur `\u{1F1E9}`

### US-3
**Kein sichtbares Zeichen**

Als Mira Imhof möchte ich bei einem Namen ohne sichtbares Zeichen dasselbe Zeichen sehen wie bei einem leeren Namen, damit ein leerer Avatar nie wie ein Fehler der Seite aussieht.

**Szenario: nur Füllzeichen**
- **Gegeben** die Person `pe` mit dem Altwert-Namen `\u115F\u1160`
- **Wenn** `mi` die Liste „Personen“ öffnet
- **Dann** zeigt der Avatar von `pe` „?“

## Funktionale Anforderungen
- Der Avatar überspringt am Anfang des Namens jedes Füllzeichen und jedes Zeichen, das nicht Buchstabe, Ziffer, Satzzeichen oder Symbol ist (Leerraum, Formatzeichen, Kombinationszeichen ohne Träger), wie `Zeichenklasse.IstSichtbar`.
- Vom Rest zeigt er das erste Graphem (`Intl.Segmenter`, ohne ihn der erste Codepunkt), großgeschrieben nach `de-DE`.
- Bleibt nichts, zeigt er „?“.
- Die Füllzeichenliste steht im Client an genau einer Stelle; ein Test hält sie gleich der Liste des Servers.

## Nicht-funktionale Anforderungen
- Sicherheit: unverändert — Name und Avatar werden nur als Text eingesetzt.
- Benutzerfreundlichkeit: der Avatar bleibt für Hilfstechnik verborgen (`aria-hidden`), der Name daneben ist die zugängliche Angabe.

## Akzeptanzkriterien

Rechenregel für alle Beispiele: führende Codepunkte überspringen, solange einer Füllzeichen ist oder nicht in `L`, `N`, `P`, `S` liegt; dann vom Rest das erste Graphem, großgeschrieben; Rest leer → „?“. Die Reihenfolge zählt: erst überspringen, dann segmentieren — `\u115F` verschmilzt sonst mit einer folgenden Hangul-Silbe zu einem Graphem (K3, dritter Fall).

Heute: K1–K4 rot (der Avatar zeigt das führende Füllzeichen bzw. das Kombinationszeichen; Probe mit der heutigen Funktion `anfangsbuchstabe` unter node 20, nicht im Browser), K5 grün und bleibt grün, K6 rot (`fremdtext.js` fehlt). Ebene: K1–K5 Browser — reine Darstellung ohne Server-Bau und ohne Interactor (Browser-Eigenes nach `gemeinsam/regeln.md`), die Regeltabelle zusätzlich als Browser-Einheitstest über die Client-Funktion; K6 Architekturtest.

### Füllzeichen am Anfang
- [x] **K1** Gegeben je eine Person mit dem Altwert-Namen `\u115FMira Imhof`, `\u1160Mira Imhof`, `\u3164Mira Imhof`, `\uFFA0Mira Imhof` und `\u2800Mira Imhof`, wenn ein angemeldeter Benutzer die Personen auflistet, dann zeigt der Avatar jeder dieser fünf Personen „M“, und ihr Name steht Zeichen für Zeichen wie gespeichert.
- [x] **K2** Gegeben die Personen `\u3164\u2800\uFFA0Kai Lenz` und `\u3164 \u200B\u2800Kai Lenz` (Füllzeichen, Leerzeichen und Formatzeichen gemischt), wenn ein angemeldeter Benutzer die Personen auflistet, dann zeigt der Avatar beider Personen „K“.

### Graphem
- [x] **K3** Gegeben die Personen `\u3164e\u0301mile Roth`, `\u3164\u{1F1E9}\u{1F1EA} Team`, `\u115F\u{AE40}\u{BBFC}\u{C218}` und `\u3164\u0301Mira Imhof`, wenn ein angemeldeter Benutzer die Personen auflistet, dann zeigt der Avatar `E\u0301` (ein Graphem aus zwei Codepunkten), `\u{1F1E9}\u{1F1EA}` (beide Regionalzeichen), `\u{AE40}` (die Silbe ohne den Füller) und „M“ (Kombinationszeichen ohne Träger übersprungen).

### Kein sichtbares Zeichen
- [x] **K4** Gegeben die Personen `\u115F\u1160` und `\u3164 \u2800`, wenn ein angemeldeter Benutzer die Personen auflistet, dann zeigt der Avatar beider Personen „?“, und die Zeile steht mit Kürzel und Chip wie jede andere.

### Normale Namen
- [x] **K5** Gegeben die Personen „Jonas Bauer“, „mira Imhof“ und „Ömer Kaya“, wenn ein angemeldeter Benutzer die Personen auflistet, dann zeigt der Avatar „J“, „M“ und „Ö“ wie heute.

### Eine Liste im Client
- [x] **K6** Gegeben die Füllzeichenliste der Zeichenregel mit den fünf Zeichen U+115F, U+1160, U+3164, U+FFA0, U+2800, wenn die Liste im Client oder im Server um ein Zeichen geändert wird, ohne die andere mitzuändern (U+2800 im Client entfernt, U+200B im Client ergänzt, U+3164 im Server entfernt), dann wird der Architekturtest rot; mit gleichen Listen ist er grün, und die Füllzeichen stehen in den Oberflächendateien (`wwwroot/*.js`) nur in `fremdtext.js`.

## Betroffene Verzeichnisstruktur
- Oberfläche: neue Datei `Source/KanbanE.Web/wwwroot/fremdtext.js` (Topic Fremdtext im Client), Aufruf in `wwwroot/personen.js`, Ladereihenfolge in `wwwroot/index.html`.
- Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Personen/` (Browser), `Source/KanbanE.BL.Tests/Architektur/` (Drift-Wächter); Testauswahl in `Werkzeuge/Testauswahl/zuordnung.toml`.

## Technische Überlegungen

### Ablauf
Vorplanung aus F0033 (B0887–B0890); welche Bubbles es am Ende werden, entscheidet der entwickler.
Umfang (gezählt, `/planung zaehlen F0033`): F0033 Avatar zeigt das erste sichtbare Graphem: 4 Bubbles · 3 klar (6 h, Richtwert, ungemessen) · 1 unklar (B0890, Bandbreite 2–4 h).
1. **Regel im Client** (B0887): Name → führende Codepunkte überspringen → erstes Graphem des Rests (`Intl.Segmenter` wie `anmeldung.js` `kuerzeFuerKontoknopf`, sonst `Array.from`) → Graphem oder leer.
2. **Avatar** (B0888): `personen.js` `anfangsbuchstabe` ruft `kanbanE.fremdtext.ersterSichtbarer`, schreibt groß (`de-DE`), leer → „?“; `index.html` lädt `fremdtext.js` vor `personen.js`; `zuordnung.toml` bekommt eine Regel für `fremdtext.js` (Thema Personen, Fläche browser).
3. **Drift-Wächter** (B0889): Architekturtest liest die Liste aus `fremdtext.js` und vergleicht sie über alle Codepunkte mit `Zeichenklasse.IstFuellzeichen`.
4. **Testsprache und Testfälle** (B0890): Altwerte per parametrisiertem `UPDATE dbo.Person SET Name` in der Test-Datenbank (wie `FuellzeichenAltwerteTests`), Browser-Welt nach `KuerzelAendernImBrowserTests`.

### Grobentwurf

**Wichtige Einstiegsstellen:** `personen.js` `baueZeile` → `anfangsbuchstabe` (heute `Array.from(String(name).trim())[0]`); Modell A00095 (Notiz Avatar) und A00101 (Client-Spiegel mit Drift-Wächter).

- `kanbanE.fremdtext` (Client-Topic, pur) — hält die Füllzeichenliste einmal (als `\u`-Escape) und die Anzeigeseite von `IstSichtbar`.
  - `ersterSichtbarer(text) → string` (Graphem oder leer; Vorschlag: „?“ und Großschreibung bleiben beim Avatar)
- `anfangsbuchstabe(name)` in `personen.js` (bestehend, geändert) — ruft die Regel, schreibt groß, setzt „?“.
- Architekturtest `…Architektur/…` (Name nach Wahl des entwickler) — Menge der Client-Liste = Menge aus `IstFuellzeichen`.

### Änderungen an bestehenden Klassen
- `personen.js` `anfangsbuchstabe`: kein eigenes `trim()` mehr, Aufruf der Client-Regel.
- `index.html`: ein `<script src="/fremdtext.js">` vor `/personen.js`.

## Tests
- **Browser-Einheitstest** der Regel über `EvaluateAsync` im geladenen Programm: die Fälle aus K1–K5 und dazu `\u0301Mira`, `\u200BMira`, „ jb“, leer und drei Leerzeichen; Rückfall ohne `Intl.Segmenter` (Init-Skript entfernt ihn) liefert für die Fälle ohne Kombinationszeichen und Flagge dasselbe. Mutanten: „nur `trim()`“, „ein Füllzeichen fehlt“ (je Zeichen), „erst segmentieren, dann überspringen“ (K3 dritter Fall und `\u3164\u0301Mira` werden rot), „erster Codepunkt statt Graphem“ (K3 erster und zweiter Fall werden rot).
- **Browser-Abnahme** K1–K5 über die Liste „Personen“ mit Altwerten, abgetastet über alle Zeilen der Seite (Erwartung je Kürzel), Name daneben unverändert.
- **Architekturtest** K6 mit Positivkontrolle (gelesene Liste nicht leer) und den drei Mutanten aus K6 plus „Liste in der Datei umbenannt“ → rot, nie leer grün.
- Kein Integrationstest: kein Server-Bau, `GET /api/personen` liefert den Namen schon unverändert (R00081 K7).

## Abhängigkeiten
- Abhängig von: R00081 / F0020 Hangul-Füller und Braille-Leerzeichen als nicht sichtbar (gruen, Code auf main: `Zeichenklasse.IstFuellzeichen`, `IstSichtbar`); R00038 / I0190 Personen auflisten (Liste und Avatar, Code auf main).
- Blockiert: —

## Offene Fragen
- Keine an den Auftraggeber. Entschieden nach Empfehlung (Bericht planer #230): Avatar 1 bleibt Teil von B0425 und wird nicht als eigenes Feature nachgezogen (WBS „Offene Fragen“).

## Manuelle Vorbereitungstätigkeiten
- Keine.

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Bau #222 (Matrix-Sollte G9): ein Name, der vor R00081 mit `\u3164` gespeichert wurde, zeigt in der Liste „Personen“ einen leeren Avatar, weil `trim()` die fünf Füllzeichen nicht kennt und das erste Zeichen das Füllzeichen selbst ist. Wenn der Avatar dieselbe Sichtbarkeitsregel nutzt wie der Server (`IstSichtbar`), dann überspringt er genau die Zeichen, die R00081 als nicht sichtbar einstuft, und zeigt den ersten Buchstaben, den der Mensch im Namen daneben auch sieht. Weil er ein Graphem statt eines Codepunkts nimmt, zeigt er Akzent und Flagge ganz, wie der Kontoknopf (`kuerzeFuerKontoknopf`) schon heute. Der Hebel sitzt in der Anzeige und nicht im Bestand: die Namen bleiben, wie sie gespeichert sind (R00081: kein Löschen, keine Migration der Altwerte), und der Server bleibt unverändert. Der Drift-Wächter macht aus der zweiten Fassung der Liste einen roten Test statt einer stillen Abweichung, wenn die Zeichenregel wächst.

## Missing-Docs
- Grapheme-Segmentierung (Unicode UAX #29) im Browser: Verhalten von `Intl.Segmenter` bei Hangul-Füllern vor Silben ist hier nur mit node 20 geprobt, nicht gegen die Spezifikation nachgelesen.

## Notizen

### Verworfene Alternativen (architekt, 230-architekt-1)
- **A — Liste lokal in `personen.js`**: zweite Kopie ohne eigenen Ort; der nächste Verbraucher im Client kopiert wieder, und die Karte verlangt „im Client einmal“.
- **C — Server liefert den Anfangsbuchstaben in `GET /api/personen`**: API-Änderung (A00094, Beschreibung, Verträge) für eine Anzeigefrage; Graphem- und Sprachregeln gehören in den Client.

### Bewusst nicht Teil
- Die Kategorienregel (`L`, `N`, `P`, `S`) wird nicht gegen den Server bewacht — beide Seiten lesen Unicode-Eigenschaften; nur die feste Liste kann still auseinanderlaufen.
- Weitere Avatare gibt es heute nicht (`toLocaleUpperCase` nur in `personen.js`, architekt #230).
