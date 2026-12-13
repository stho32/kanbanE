# ADR-0093: Hauptnavigation und Seitenkürzel — Seiten melden ihr Ziel selbst an (nur Gebautes und Erlaubtes wird angeboten), Menü „Mehr“ und g-Folgen aus einer Liste, Folgezustand und seitenweiter Ort im Tastenregister, Rechte nur als Anzeige

**Status**: Akzeptiert — getragen vom Bestand am Quelltext von `karte/161` (= `main` 3e037113); gebaut und gemessen ist nichts. Zwei Fragen an den product-owner (Zuschnitt des Fertig-Kriteriums, Kürzel an/aus) stehen im Bericht; keine hält die Wahl auf.
**Datum**: 2026-12-14
**Entscheider**: Claude (autonom, architekt, Karte #161, Lauf 161-architekt-1)
**Kontext-Anforderung**: — (WBS I0161 Hauptnavigation und Seitenkürzel, D0018; kein Requirement)
**Erprobt durch**: —
**Ergänzt**: ADR-0016 (Tastenregister der Oberfläche; offene Frage in A00034: „Folgen aus mehreren Tasten (`g b`) bringt D0018“), ADR-0044 (Eintrag „Personen“ im Kontomenü ist ein Behelf bis I0161), ADR-0081 (Einstiege `#/boards`: Menü „Mehr“ und `g b`), ADR-0077 (Breitenbudget der Kopfzeile)

## Kontext

Fertig-Kriterium I0161: „Gegeben die Seite Board, wenn `g a`, `g p`, `g s`, `g z`, `g v`, `g e`, `g d`, `g u`, `g w`, `g f` oder `b` gedrückt wird, dann öffnet die jeweilige Seite; Aufgaben, Personen und Einrichten stehen im Menü „Mehr“, und eine Seite ohne Recht wird nicht angeboten.“ Die Notiz der WBS fügt `g b` (Boardübersicht, ADR-0081, PO #268 (1)) und den Eintrag „Alle Boards“ hinzu; F17 (Betreiber 2026-11-28) fügt `g o` für das Portfolio hinzu.

Bestand (gelesen, `main` 3e037113):

- **Die Hauptnavigation gibt es nicht.** `index.html:93-95` hat `<nav id="signale-hauptnavigation" hidden>` mit `<a>Board</a>` und drei `<span>` (Berichte, Portfolio, Mehr) als Platzhalter; nur `signale.js:112/131` blendet sie ein, und nur auf der Seite der Instanzeinstellungen (`signale.css:63`: unter 600 px ganz weg).
- **Von den zwölf Kürzeln des Kriteriums (plus `g b`, `g o`) hat heute nur ein Teil eine Seite**: `#/boards` (D0020, grün), `#/benutzer` (I0232, grün; `#/personen` leitet dorthin, `personen.js:8-10`), `#/board/<slug>/allgemein` (Einrichten, grün). Die Aufgabenliste (I0128), Stundenzettel (I0138), Zeiten nach Aufgabe und Person (I0140), Burndown (I0141), Durchlaufzeit (I0142), Wie lange noch (I0143), Projekt-Fever (I0146), Durchsatz (I0148) und das Portfolio (I0154) sind in der WBS `rot`; im Code gibt es keine Route dafür. `b` (Board-Umschalter öffnen) ist im Wireframe `Board.html:313` benannt („Board wechseln, Kürzel b“) und im Code nicht registriert.
- **Tastenregister** (`tasten.js`, A00034, ADR-0016): ein `keydown`-Hörer am Dokument; Einträge gelten nur im `ort` (heute `board`, vom Router mit `setzeOrt` gesetzt, `board-sicht.js:420/1804`) oder im offenen Fenster; Eingabefelder, `repeat`, `isComposing`, fremde Menüs und Dialoge sperren (`tasten.js:62-110`). Es gibt **keinen Ort für „jede Seite“** und **keine Folge aus zwei Tasten**; auf `#/benutzer`, `#/boards`, den Einrichten-Seiten ist der Ort leer, also gälte dort kein Kürzel.
- **Menü-Baustein** `menue.js` (A00123) liefert Tastaturvertrag, Fokusrückgabe, ≥ 44 px; der Vertrag nennt `kuerzel?` je Eintrag, **`menue.js` setzt es nicht um** (kein Treffer für „kuerzel“).
- **Rechte im Client**: `board.recht` aus dem Lese-Weg des Boards (`board-sicht.js:1713`, `"administrator"` gilt auch für den Superadmin), `GET /api/wer` (`darfSignalePflegen`, `darfKuerzelAendern`). `karte/89` und `karte/90` (I0089, I0090) ändern `wwwroot` **nicht** (`git diff main...karte/89 -- Source/KanbanE.Web/wwwroot` leer); sie legen die Wand auf den Server (403/404, Umschalter und Listen nur mit Sichtbarem). Die Sichtprüfung wirkt hier also nur mittelbar: `GET /api/boards` und die Boardübersicht liefern schon nur Sichtbares; ein Menüeintrag ist Anzeige, kein Schutz.
- **Verlegung**: „Benutzer“ steht als Behelf im Kontomenü (`index.html:104`, ADR-0044: „I0161 verlegt ihn“, Test auf genau einen Eintrag); „Einrichten“ steht als Kopflink (`index.html:98`), unter 600 px im Kontomenü (`anmeldung.js:588-620`, ADR-0077 Rückfall C).
- **Artboard D0018** zeichnet bisher nur „Anzeige“ (I0163). Die Auftragsvorlagen `Board.html:315-320` (Kopf mit Board, Berichte, Portfolio, Mehr ▾) und `BoardHandy.html:312` („≡“) zeigen Kopf und Menüknopf, nicht den geöffneten Menüinhalt.

Qualitätsszenarien:

1. **Ehrliches Angebot** — jedes angebotene Menüeintrag- und Kürzelziel öffnet seine Seite; jedes nicht gebaute oder nicht erlaubte Ziel taucht weder im Menü noch in der Kürzelhilfe auf noch löst es etwas aus. Maß: Abtastung über alle 13 Ziele × vier Rollen (Superadmin, Administrator, Bearbeiter, Eingeladener) + Zustand „kein Board bekannt“, Positivkontrolle je Ziel.
2. **Änderbar ohne Zentraldatei** — eine neue Seite (I0138 …) schaltet ihr Kürzel durch eine Zeile in ihrem eigenen Modul frei. Maß: eine Datei, ein Test; weder `navigation.js` noch `tasten.js` ändern sich.
3. **Tastatur stört nicht** — kein Kürzel löst in Feld, Auswahl, editierbarem Bereich, offenem Fenster oder Menü aus; ein halbes `g` bleibt höchstens 1,5 s liegen und hinterlässt nichts. Maß: Modulprobe (Tastenprobe) mit gesteuerter Uhr.
4. **Barrierefrei** — Menü nach WAI-ARIA „Menüknopf“ (A00123); Kürzel sind sichtbar und zugänglich genannt; ein Kürzel stört Screenreader nicht (kein Live-Text bei `g`). Maß: Rollen/Namen im Accessibility-Snapshot, `aria-keyshortcuts` nur dort, wo die Syntax stimmt.
5. **Kopfzeile bleibt im Budget** — bei 320 px scrollt nichts quer (ADR-0077). Maß: die Messung B1165 plus Administrator und Superadmin.

## Optionen

Die Wahl betrifft zwei Fragen; erst der Katalog der Ziele (Entscheidung 1), dann die Tastenmechanik (Entscheidung 2).

**Katalog der Ziele**

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Feste Tabelle in `navigation.js`: 13 Zeilen mit Flag `gebaut` | alles an einem Ort, Reihenfolge klar | jede spätere Seite muss `navigation.js` ändern; ein vergessenes Flag ist ein totes oder ein fehlendes Kürzel — genau der Fehler, den Szenario 1 verbietet |
| **B** | **Jede Seite meldet ihr Ziel an** (`navigation.registriereZiel({ id, text, kuerzel, hash, rang, sichtbar })` im eigenen Modul); `navigation.js` hält die Liste, baut Menü, Kopf und registriert die Folgen im Tastenregister | nicht geladene oder nicht gebaute Seite ist nie angeboten (kein Flag); neue Seite = eine Zeile; doppeltes Kürzel fällt beim Laden | die Reihenfolge im Menü hängt an `rang`, nicht an der Ladereihenfolge; die Sollmenge (13 Kürzel) steht nirgends als Ganzes — ein Wächter-Test hält sie (Konsequenzen) |
| C | Browser-`accesskey` statt eigener Folgen | kein eigener Code | keine Folge aus zwei Tasten, je Browser und System anderer Modifikator, kollidiert mit Menüs des Betriebssystems; trägt F17 (g-Folgen von kanbanD) nicht |
| D | Server liefert das Navigationsmodell (`GET /api/navigation` mit den angebotenen Zielen je Benutzer) | Rechte nur an einer Stelle | der Server müsste wissen, welche Seiten der Oberfläche es gibt (Kopplung gegen A00006: Oberfläche besitzt ihre Routen); ein Roundtrip je Board-Wechsel für ein Menü; die Kürzel gehören der Oberfläche |

**Tastenmechanik**

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **E** | **Folgezustand im Tastenregister** (`kombination: "g p"`, Zeitfenster 1500 ms) und Ort `"*"` für „jede Seite ohne offenes Fenster“ | ein Hörer, Schutzregeln an einer Stelle (A00034: „ein Modul ruft nie `addEventListener('keydown')`“); Hilfe (I0162) liest dieselbe Liste; erfüllt die offene Frage in A00034 | das Register wächst um Zustand und Zeit (Zeitfenster braucht gesteuerte Uhr im Test) |
| F | `navigation.js` hängt eigenen Hörer am Dokument | schnell gebaut | bricht die Grenze von A00034; zwei Stellen entscheiden über Eingabefeld und Fenster — die Schutzregeln laufen auseinander |
| G | Befehlspalette („Gehe zu“) statt Folgen | eine Taste, durchsuchbar | neuer Dialog mit eigener Fokusführung und Hilfe; ersetzt F17 statt es zu erfüllen |

Pre-Mortem der Wahl B + E (je Früh-Indikator, Gegenmaßnahme steht im Entwurf):

1. *Totes Kürzel*: eine Seite wird umbenannt oder umgezogen, ihr Hash im Ziel bleibt. Früh: Wächter-Test öffnet **jedes angebotene** Ziel und prüft, dass die Seite ihren Titel zeigt und kein Hinweis „nicht gefunden“ steht (Allquantor, nicht Beispiel).
2. *Altes Recht*: der Kontext (`{ slug, recht }`) stammt vom letzten Laden des Boards; ein Recht wurde inzwischen entzogen, „Einrichten“ steht noch im Menü. Wirkung: der Klick landet auf der bestehenden Sperrseite (403), nichts wird geschrieben. Früh: Test „Recht entzogen, Klick → Sperrseite statt leerer Seite“. Das Menü liest den Kontext beim Öffnen, nicht beim Laden der Seite.
3. *Kürzelkollision*: ein späteres Modul registriert `g` allein oder `g p` im Ort `board`. Früh: `registriere` wirft beim Laden (Präfix-Konflikt, gleiche Kombination in `*` und Seitenort), die Seite startet nicht — der Fehler zeigt sich in jedem Test.
4. *Breite*: Kopf mit Board, Mehr, Rechte, Info, Konto sprengt 320 px. Früh: B1165 (ADR-0077) läuft auf der echten Kopfzeile; die Navigation ist unter 600 px **ein** Knopf.

## Entscheidung

**1. Seiten melden ihr Ziel selbst an (Variante B).** Neuer Baustein `wwwroot/navigation.js` (A00148). Ein Ziel hat `id`, `text`, `kuerzel` (`"g p"`, `"b"` oder leer), `hash` oder `oeffne()` (für `b`: den Umschalter öffnen, kein Hash), `rang` (Reihenfolge im Menü) und `sichtbar(kontext)` (rein, wirft nie; wirft sie doch, gilt das Ziel als nicht angeboten und die Konsole bekommt `navigation.ziel-fehlgeschlagen <id>`). Das Menü, die Kürzel im Register und die Hilfe (I0162) lesen **dieselbe** Liste; es gibt keine zweite Aufzählung der Seiten. Ein Ziel ohne gebaute Seite wird nicht angemeldet — es gibt keine Platzhalter, keine ausgegrauten Einträge, keine Seite „kommt bald“.

**2. Ziele, Erlaubnis, heutiger Stand** (die Spalte „Recht“ ist die Anzeigeregel, nicht der Schutz):

| Kürzel | Eintrag in „Mehr“ | Ziel | Seite heute | angeboten, wenn |
|---|---|---|---|---|
| `b` | — (Umschalter im Kopf) | Board-Umschalter öffnen | gebaut (A00054) | Sitzung, Umschalter sichtbar |
| `g b` | Alle Boards | `#/boards` | gebaut (A00132) | Sitzung |
| `g p` | Benutzer (WBS-Wort „Personen“; die Seite heißt seit I0232 „Benutzer“, Ziel `#/benutzer`) | `#/benutzer` | gebaut | Sitzung |
| `g e` | Einrichten | `#/board/<slug>/allgemein` | gebaut | ein Board bekannt **und** `recht === "administrator"` |
| `g a` | Aufgaben | `#/aufgaben` | **fehlt** (I0128) | Sitzung |
| `g s` | Stundenzettel | I0138 | **fehlt** | Sicht auf das Board (Vermutung) |
| `g z` | Zeiten nach Aufgabe und Person | I0140 (kanbanD `kreuz`, H480) | **fehlt** | wie `g s` |
| `g v` | Burndown | I0141 (kanbanD `verlauf`, H480) | **fehlt** | wie `g s` |
| `g d` | Durchlaufzeit | I0142 | **fehlt** | wie `g s` |
| `g u` | Durchsatz | I0148 | **fehlt** | wie `g s` |
| `g w` | Wie lange noch | I0143 | **fehlt** | wie `g s` |
| `g f` | Fever-Chart | I0146 | **fehlt** | wie `g s` |
| `g o` | Portfolio (Betreiber 2026-11-28, F17) | I0154 | **fehlt** | Sitzung (Vermutung) |

Heute bietet die Navigation also vier Ziele an (`b`, `g b`, `g p`, `g e`) und das Menü „Mehr“ drei Einträge (Alle Boards, Benutzer, Einrichten für Administratoren). Die Berichte erscheinen mit ihren Seiten, die Platzhalter „Berichte“ und „Portfolio“ im Kopf entfallen bis dahin.

**3. Kontext und Rechte.** `board-sicht.js` meldet nach jedem erfolgreichen Lesen `navigation.setzeBoard({ slug, recht })`, beim Verlassen nicht (das letzte Board bleibt der Kontext für `g e` auf Nicht-Board-Seiten, bis die Sitzung endet); `anmeldung.js` ruft `navigation.aktiviere()` nach `zeigeAngemeldet` und `navigation.sperre()` bei Abmeldung, Passwortpflicht, Anmeldeseite, Einrichtung (`passwortpflicht.js:38` blendet die Platzhalter heute schon dort aus). Ohne Sitzung gilt kein Kürzel und es gibt kein Menü. Die Anzeige ist **kein Schutz**: `g e` für einen entzogenen Administrator öffnet die bestehende Sperrseite, der Server antwortet 403 (ADR-0046, `karte/89`, `karte/90`).

**4. Tastenregister (A00034) wächst um zwei Dinge.** (a) Ort `"*"`: Einträge gelten an jedem Seitenort (`aktuellerOrt`, auch leer), **nie** bei offenem Fenster oder fremdem Menü (die Sperre der bestehenden `geltenderOrt` bleibt), `liste(ort)` hängt sie an, wenn `ort` der gerade geltende Seitenort ist — die Hilfe im Aufgabenfenster zeigt sie also nicht. (b) Folge: eine `kombination` mit Leerzeichen (`"g p"`); die erste Taste (`g`) stellt einen Folgezustand `{ präfix, bis }` her, **1500 ms** gültig; die nächste Taste löst den Eintrag aus oder verwirft den Zustand, ohne selbst etwas auszulösen; reine Umschalttasten (Umschalt, Strg, Alt, Meta) verwerfen nicht; `Escape` verwirft ohne `preventDefault`. Die Schutzregeln (Feld, `repeat`, Fenster) gelten für **beide** Tasten. `registriere` weist ab: gleiche Kombination in `*` und im Seitenort, Einzeltaste, die Präfix einer Folge ist (`g` neben `g p`), Folge mit mehr als zwei Tasten. Das Zeitfenster kommt aus `Date.now()`/`setTimeout` des Fensters, damit die Tastenprobe mit gesteuerter Uhr (Playwright `Clock`) arbeitet.

**5. Kopf, Menü, Verlegung.** Ab 600 px: `Board` (Link auf `#/`) und `Mehr ▾` (Menüknopf, `aria-haspopup="menu"`, Inhalt über `menue.oeffne` mit `kuerzel` je Eintrag); unter 600 px: **ein** Knopf „≡“ (44 px, `aria-label="Menü"`), der Board und die Einträge von „Mehr“ trägt (Wireframe `BoardHandy.html:312`). `menue.js` setzt `kuerzel` um (sichtbarer `<kbd>` rechts im Eintrag, `aria-hidden`; die Folge steht im zugänglichen Namen als Beschreibung „Kürzel g dann p“). „Benutzer“ wandert aus dem Kontomenü ins Menü „Mehr“ — **genau ein Eintrag**; „Einrichten“ wandert aus dem Kopf (und aus dem Rückfall ins Kontomenü nach ADR-0077 C, der damit für diesen Eintrag entfällt) ins Menü „Mehr“; „Rechte“ und „Info“ bleiben im Kopf (nicht Teil von I0161). Der Platzhalter `signale-hauptnavigation` entfällt; die echte Navigation zeigt sich auf jeder Seite mit Sitzung, auch den Instanzseiten.

**6. Barrierefreiheit der Kürzel.** `aria-keyshortcuts` trägt nur Einzeltasten (`b` am Umschalter). Die Syntax kennt keine Folge — ein Leerzeichen trennt **Alternativen**; `aria-keyshortcuts="g p"` würde „g oder p“ melden und ist verboten. Folgen stehen als sichtbares `<kbd>` im Menü und in der Hilfe. Der Folgezustand zeigt einen sichtbaren Hinweis „g …“ (kleine Marke am Kopf, 1500 ms), **ohne** Live-Region: ein Screenreader, der `g` an die Seite durchreicht, soll nichts hören.

## Konsequenzen

- **Gewonnen**: das Angebot ist ehrlich (Szenario 1) ohne Pflegeaufwand an einer Zentraldatei (Szenario 2); die g-Folgen stehen im einen Register mit einer Schutzregel für alle Kürzel; I0162 (Hilfe) bekommt die Listen geschenkt.
- **Akzeptierte Schwäche 1**: das Fertig-Kriterium von I0161 lässt sich heute nicht erfüllen — elf von dreizehn Kürzeln hätten kein Ziel. Die Karte baut den Mechanismus und die vier gebauten Ziele; jede spätere Seite bringt ihr Kürzel mit (Vorschlag unten, Frage an den product-owner). Eine Kürzeltabelle als Ganzes steht nur in dieser ADR und im Wächter-Test.
- **Akzeptierte Schwäche 2**: ein Kürzel aus einem Zeichen ist nach WCAG 2.1.4 (Level A, „Character Key Shortcuts“) abschaltbar oder umbelegbar zu halten, sobald es auf der Seite ohne Fokus gilt. `n` am Board tut es schon; mit `b` und den Folgen kommen mehr dazu. Eine Vorliebe „Tastenkürzel an/aus“ (A00107) löst es und ist nicht Teil dieser Karte (Frage an den product-owner, nicht blockierend).
- **Akzeptierte Schwäche 3**: der Kontext `{ slug, recht }` ist der Stand des letzten Ladens; er kann veralten. Der Server ist die Wand (Entscheidung 3), das Menü liest den Kontext beim Öffnen.
- **Durchsetzung**: (a) Wächter-Test „Allquantor Ziele“: je Rolle (Superadmin, Administrator, Bearbeiter, Eingeladener) und für „kein Board bekannt“ die **Soll-Liste** der angebotenen Ziele (Menü und Kürzelhilfe) gegen die tatsächliche; jedes angebotene Ziel wird geöffnet (Titel sichtbar, kein „nicht gefunden“); (b) `registriere` wirft bei Kollision und Präfixkonflikt; (c) Review-Punkt für den code-reviewer: kein `document.addEventListener("keydown")` außerhalb von `tasten.js`, kein `aria-keyshortcuts` mit Leerzeichen; (d) die Messung B1165 (ADR-0077) läuft mit der echten Navigation.
- **Erster Test** (Modul im Browser mit der `Tastenprobe`, ohne Programm): zwei Einträge `g p` und `g b` im Ort `*`; `g`, `p` → ausgelöst `*:g p`; `g`, 1600 ms vergehen, `p` → nichts; `g`, `x`, `p` → nichts (Zustand verworfen); `g` im `<input>` → nichts, danach `p` im Feld → nichts; bei offenem Menü → nichts; `Strg+g` → nichts; Positivkontrolle: dieselbe Folge außerhalb des Felds löst aus. Die Uhr steuert Playwright (`Clock`), kein Test wartet wirklich. Zweiter Test (Modul `navigation`, `angebotene(kontext)` als reine Funktion): Ziel mit `sichtbar: () => false` fehlt; Ziel mit werfender `sichtbar` fehlt und die Konsole hat die Zeile.
- **Betrieb**: keine Konfiguration, kein Start, keine Migration; Fehlerpfad Konsole `navigation.ziel-fehlgeschlagen <id>`; kein neuer Weg, keine Eingabe, kein Server (keine Angriffsmatrix nötig); Texte nur über `textContent`, Hashes aus fester Tabelle, `slug` über `encodeURIComponent`.

### Folgeaufgaben (Vorschläge für Anforderungen, nicht Arbeitsliste des architekt)

1. I0161 zuschneiden (planer): Fertig-Kriterium auf die gebauten Ziele und den Mechanismus (Menü, Folge, Ort `*`, Angebot nach Recht und Bestand).
2. Je Seiten-Interaction (I0128, I0138, I0140, I0141, I0142, I0143, I0146, I0148, I0154) ein Kriterium „sein Kürzel `g x` öffnet sie und steht in ‚Mehr‘ bzw. im Kopf“.
3. Vorliebe „Tastenkürzel an/aus“ (D0018, A00107) — nur nach Antwort des product-owner.
4. Artboard D0018 „Hauptnavigation“ (gestalter, Freigabe product-owner): Kopf, Menü „Mehr“ offen (Administrator, Bearbeiter), „≡“ bei 360 px, Folgemarke „g …“, hell und dunkel.

Quellen: `Source/KanbanE.Web/wwwroot/{tasten.js, menue.js, index.html:58-110, board-sicht.js:420/1713/1804, anmeldung.js:73-130/588-620/791, personen.js:8-10, signale.js:112/131, signale.css:58-63}`; `Dokumentation/Planung/kanbane.md` (I0161, I0162, Zeile 1648); `Dokumentation/Vorgaenger/kanband/{herkunft.md H480, offene-fragen.md F17}`; `Dokumentation/Auftrag/Wireframes/{Board.html:313-320, BoardHandy.html:312}`; ADR-0016, 0044, 0046, 0077, 0081; A00006, A00030, A00034, A00123, A00132; `karte/89`, `karte/90` (Diff `wwwroot` leer); WAI-ARIA 1.2 `aria-keyshortcuts` (Syntax: Leerzeichen trennt Alternativen), WCAG 2.1 Erfolgskriterium 2.1.4.
