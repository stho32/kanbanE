# ADR-0039: Klassen-Vorgabe der Instanz pflegen — eigene Tabelle, freie Farbe als `#rrggbb` mit Kontrastprobe gegen die abgeleitete Kartenfläche, Vorgabe gilt live für Boards ohne eigene Klassen, Entfernen lässt Karten unberührt

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #23)
**Kontext-Anforderung**: — (WBS I0023; Auftrag „Klassen“ und „Superadmin“; Vision Leitplanken 2, 11)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; die Kontrastprobe prüft ein Test mit austauschbaren Themenwerten, die Konstanten ein Test gegen `kd-tokens.css`; Wegwerfrechnung `gemeinsam/scratchpad/arch-23/kontrast.py` der Factory-Ablage)
**Ergänzt**: ADR-0038 (gleiche Form, Rechte und Entfernen-Verhalten; löst dessen Frage „freie Farbe mit geklärter Kontrastprobe“), ADR-0020 (gleiche Rechtelinie)

## Kontext

Der Auftrag: „Eine Klasse hat Schlüssel, Bezeichnung und Farbe. Ein Board ohne eigene Klassen zeigt die Klassen der Instanz als Vorgabe. Trägt das Board eigene Klassen, gelten nur diese … Eigene Klassen beginnen als Kopie der Vorgabe. Die Aufgabe behält ihren einen Schlüssel; kennt das Board ihn nicht, steht er als Text ohne Farbe auf der Karte.“ Nur der Superadmin pflegt die Vorgabe. Fertig-Kriterium I0023: er setzt `bug` und `feature` mit Bezeichnung und Farbe, dann zeigt jedes Board ohne eigene Klassen genau diese; die Farbe ist ein Name der 16 Klassenfarben **oder frei** und besteht „4,5:1 in beiden Themen“, sonst 400.

Bestand: ADR-0038 (Signale, dieselbe Seite D0004; Topic, Rechte, Schlüssel, Obergrenze, Entfernen), `Instanzrecht`, Körpergrenze 16 KiB (`Jsonanfrage`), Palette in `kd-tokens.css` (`--kd-c-<name>` Grund, `-line` Linie, je Thema), `--kd-klasse-anteil` (hell 14 %, dunkel 30 %). Das Board hat keine Klassen im Code; Board-eigene Klassen sind I0077, das Setzen der Klasse an der Aufgabe I0099/I0069, die Anzeige auf der Karte I0069. Referenz kanbanD (`web/ansicht.js` `cv`, `web/kd-app.css`): Palettenname → `--c`/`--cl` aus den Tokens; freie Farbe → `--c: color-mix(in srgb, <farbe> var(--kd-klasse-anteil), var(--kd-surface))`, `--cl: <farbe>`; **aller Kartentext** einer Karte mit freier Farbe ist `--kd-text` (`.ka[data-eigen] … {color: var(--kd-text)}`). kanbanD prüft keinen Kontrast; die Probe ist neu.

**Klärung der Kontrastprobe** (Befund des architekt zu #22: „4,5:1 für eine freie Farbe gegen die Seitenfläche ist nicht erfüllbar“). Eine einzelne Farbe gegen die Seitenfläche beider Themen braucht Luminanz ≥ 0,27 (dunkel) und ≤ 0,18 (hell) zugleich — unerfüllbar. Maßgeblich ist, **was auf der Farbe steht**: die freie Farbe ist nie Schrift, sie ist (a) der Grund der Karte, abgeleitet durch Mischen mit `--kd-surface`, und (b) die Linie am Rand. Gelesen wird Text, also gilt die Probe dem Text auf dem Grund. Damit ist sie erfüllbar und eindeutig:

> Je Thema: Kontrastverhältnis (WCAG 2.x, relative Luminanz) von `--kd-text` gegen `mix_sRGB(farbe, anteil, --kd-surface)` ≥ 4,5, in **beiden** Themen.

`mix_sRGB` rechnet wie `color-mix(in srgb, …)` mit den kodierten Kanalwerten (kein Linearisieren vor dem Mischen). Gemessen (Wegwerfrechnung): `--kd-surface`/`--kd-text` hell `#fcfdff`/`#192029`, dunkel `#1d2228`/`#e1e5ea`. Über ein Raster von 4096 sRGB-Farben liegt das Minimum bei 4,68:1 (`#ffffff`, dunkel). **Mit den heutigen Tokens weist die Probe keine Farbe ab**; sie ist die Wache dafür, dass eine spätere Erhöhung von `--kd-klasse-anteil` oder ein anderer `--kd-text` keine unlesbare Karte zulässt. Das ist ehrlich zu benennen (Frage an den PO 1), nicht zu verschleiern.

Die Karte öffnet **keine neue Zugriffsgrenze** (Superadmin, Sitzung, kurze Texte; dieselbe Grenze wie ADR-0038). Eine Besonderheit: der Farbwert landet in einem `style`-Attribut — die strenge Form (`^#[0-9a-f]{6}$` nach Kleinschreibung) ist daher Sicherheitsgrenze, kein Schönheitsmerkmal. Keine Angriffsmatrix; der security-reviewer prüft Rechte und diese Einfügung im Bau-Review.

## Optionen

### Frage 1 — Speicherung und Pflege

**A: Tabelle `dbo.Klassenvorgabe`, eine Zeile je Klasse, Pflege je Klasse wie bei Signalen. Gewählt.**
- Stärke: dieselbe Form, derselbe Weg und dieselben Wertregeln wie ADR-0038 (ein Muster für die Seite D0004); Eindeutigkeit und Obergrenze hält die Datenbank; Datenhoheit bei einem Topic; I0077 liest über eine Stelle.
- Schwäche: das Kriterium „setzt `bug` und `feature`“ sind zwei Aufrufe; zwischen ihnen sieht ein Board eine Zwischenstufe (nur `bug`).

**B: Die ganze Liste in einem Aufruf ersetzen (`PUT /api/klassen`).** Stärke: atomar, Reihenfolge ausdrücklich, ein Aufruf für das Kriterium. Schwäche: Wettlauf zweier Fenster überschreibt unbemerkt die ganze Liste; eigene Ersetzungslogik und eigene Fehlerform (welche Zeile war schlecht?); zweites Muster neben den Signalen. Verworfen — nur ein Superadmin, aber zwei Fenster genügen.

**C: Ein JSON-Dokument in einer Einstellungszeile.** Schwäche wie in ADR-0038 B (Eindeutigkeit im Code, Wettlauf). Verworfen.

### Frage 2 — Wirkung auf Boards und Karten

**A: Die Vorgabe gilt live für jedes Board ohne eigene Klassen; Entfernen lässt Karten unberührt. Gewählt.**
- Eine Änderung der Vorgabe (Bezeichnung, Farbe, Entfernen) wirkt sofort auf alle Boards ohne eigene Klassen; Boards mit eigenen Klassen (ab I0077, Kopie zum Zeitpunkt des Wählens) bleiben unberührt. Es gibt **keinen Fremdschlüssel** von der Aufgabe auf `dbo.Klassenvorgabe`; die Aufgabe behält ihren Schlüssel, ein dem Board unbekannter Schlüssel steht als Text ohne Farbe (Auftrag).
- Stärke: Entfernen und Ändern sind nie blockiert, kein Schreiben in fremde Aufgaben, Tippfehler durch Wiederanlegen heilbar.
- Schwäche: Entfernen entfärbt Karten auf allen Boards ohne eigene Klassen, die diese Klasse tragen; Wiederverwendung eines Schlüssels mit anderer Bedeutung trifft alte Karten. Benannt, die Entfernen-Bestätigung sagt es.

**B: Entfernen verweigern, solange eine Aufgabe die Klasse trägt (409).** Zählung über alle Boards, blockiert die Pflege. Verworfen (wie ADR-0038).

**C: Beim Entfernen von allen Aufgaben abziehen.** Schreibt in fremde Aufgaben, Historienflut. Verworfen.

### Frage 3 — wo „jedes Board zeigt genau diese“ abnehmbar wird

**A: `GET /api/klassen` liefert die Vorgabe (eine Lesestelle `KlassenAuskunft`); die Antwort von `GET /api/boards/{slug}` wächst um `klassen` (die **wirksamen** Klassen: heute immer die Vorgabe, ab I0077 die eigenen des Boards, sonst die Vorgabe). Gewählt.** Das Kriterium wird über die Board-Antwort wörtlich abgenommen; I0077 ändert nur die Auflösung hinter `KlassenAuskunft.WirksamFuerBoard(boardId)`.
- Schwäche: die Board-Antwort wächst um ein Feld (nach A00028 vorgesehen: „wächst nur um Felder“); die Antwort liest eine Tabelle mehr.

**B: Nur `GET /api/klassen`, die Board-Antwort bleibt.** Das Kriterium „zeigt jedes Board genau diese“ bliebe unbewiesen bis I0077. Verworfen.

### Frage 4 — Farbe

**A: Palettenname **oder** `#rrggbb`; freie Farbe nur in dieser Form; Kontrastprobe wie oben. Gewählt.**
- Form: Palettenname (16, wie ADR-0038) | `#` + 6 Hexziffern, beliebige Groß-/Kleinschreibung, **gespeichert und ausgegeben kleingeschrieben**. Keine Kurzform (`#abc`), keine Namen außer der Palette, kein `rgb()`, `oklch()`, keine Alphakanäle, keine Leerzeichen — alles andere 400 `klasse.farbe-ungueltig`. Besteht die Form, aber nicht die Probe: 400 `klasse.farbe-kontrast` (Wortlaut der Oberfläche: „Auf dieser Farbe ist Text in einem der beiden Themen schlecht lesbar.“; kein Zahlenwert in der Antwort — die Regel liegt nur auf dem Server, die Oberfläche rechnet nicht mit).
- Palettennamen sind von der Probe ausgenommen (ihre Tokens sind je Thema abgestimmt); ein Test fährt die Probe trotzdem einmal über die aufgelösten Paletten als Querprobe und über das 4096-Raster als Wegwerfprobe, nicht als Gate.
- Die Themenwerte des Servers (`--kd-surface`, `--kd-text`, `--kd-klasse-anteil` je Thema) sind eine **zweite Quelle** neben `kd-tokens.css`; ein Test liest die Tokens (oklch → sRGB) und hält beide innerhalb ±1/255.
- Stärke: erfüllbar, eindeutig, am Server entschieden, die Oberfläche zeigt mit demselben CSS wie die Karte; Signale bleiben bei der Palette (keine Änderung an ADR-0038).
- Schwäche: die Probe weist heute nichts ab (siehe Kontext); zwei Quellen für die Themenwerte.

**B: Palette only (Kriterium „oder frei“ unerfüllt).** Verworfen: wörtlich verletztes Kriterium.

**C: Strenger — die Linie (`--cl`) muss gegen `--kd-surface` in beiden Themen 3:1 halten (WCAG 1.4.11).** Erfüllbar nur für Farben mit Luminanz etwa 0,16–0,30, also mittlere Töne; weist viele Farben ab. Über das Kriterium hinaus; nicht gewählt, als Frage an den PO 1.

**D: Server rechnet gegen die Seitenfläche `--kd-bg`/`--kd-surface` direkt.** Unerfüllbar (Kontext). Verworfen.

### Entschieden ohne echte Wahl

- **Recht und Weg wie ADR-0038**: Lesen jeder angemeldete Aufrufer (Sitzung oder Key), Pflegen nur Superadmin mit Sitzung, Key → 403 `recht.fehlt`; `Instanzrecht.DarfKlassenvorgabePflegen(benutzer)` rein (`IstSuperadmin`).
- **Schlüssel fest** (kein Umbenennen des Schlüssels): `^[a-z]([a-z0-9-]{0,22}[a-z0-9])?$`, höchstens 24 Zeichen; **reserviert** `none` (Filter „ohne Klasse“, `class:none`). `bug` und `feature` sind gewöhnliche Schlüssel, **keine** eingebauten Klassen und **keine Vorbelegung**: eine neue Instanz hat eine leere Vorgabe, die Boards zeigen dann keine Klassen (Frage an den PO 2).
- **Bezeichnung**: nach Trimmen 1–60 Zeichen, keine Steuer- und Zeilenumbruchzeichen, eindeutig ohne Beachtung von Groß/Klein; überall Text, nie Markup. **Obergrenze** 50 (409 `klasse.zu-viele`). **Reihenfolge**: Anlegereihenfolge (`Position`), kein Umsortieren.
- **Keine Historie, kein Ereignisstrom** wie ADR-0038; Protokollzeilen `klasse.angelegt/geaendert/entfernt` (Schlüssel, Benutzer, nie die Bezeichnung) und `klasse.abgewiesen grund=<code>`. Lesen `Cache-Control: no-cache`; offene Boards sehen die Änderung beim nächsten Laden.
- **Letzter Schreiber gewinnt** beim Ändern; Anlegen und Entfernen durch Schlüssel und Index geordnet.

## Entscheidung

**Gewählt: 1 A (Tabelle, Pflege je Klasse), 2 A (live, Karten unberührt), 3 A (`GET /api/klassen` und `klassen` in der Board-Antwort), 4 A (Palettenname oder `#rrggbb`, Probe Text auf abgeleiteter Fläche).**

### Form der Schnittstelle (Topic `Klassenvorgabe`, Host `Klassenvorgabe/Klassenendpunkt`)

| Aufruf | Antwort |
|---|---|
| `GET /api/klassen` | 200 `{ "klassen": [ {schluessel, bezeichnung, farbe} … ] }` in Anlegereihenfolge |
| `POST /api/klassen` `{schluessel, bezeichnung, farbe}` | 201 die angelegte Klasse |
| `PUT /api/klassen/{schluessel}` `{bezeichnung, farbe}` | 200 die geänderte Klasse (beide Felder Pflicht) |
| `DELETE /api/klassen/{schluessel}` | 204 |
| `GET /api/boards/{slug}` | wie bisher, zusätzlich `klassen: [ {schluessel, bezeichnung, farbe} … ]` (wirksame Klassen) |

`farbe` ist eine Zeichenkette: ein Palettenname oder `#rrggbb` (klein). Abweisungen (Reihenfolge 401, 403, 413/415, 400, 404, 409; alle `{code}`): 401 ohne Sitzung (Lesen auch mit Key); 403 `recht.fehlt` für Nicht-Superadmin und für einen Key beim Pflegen; 413 `anfrage.zu-gross` (Bestand 16 KiB, vor dem Lesen); 415 `anfrage.kein-json`; 400 `anfrage.ungueltig`, `klasse.schluessel-ungueltig`, `klasse.schluessel-reserviert`, `klasse.bezeichnung-ungueltig`, `klasse.farbe-ungueltig`, `klasse.farbe-kontrast`; 404 `klasse.unbekannt`; 409 `klasse.schluessel-vergeben`, `klasse.bezeichnung-vergeben`, `klasse.zu-viele`. Unbekannte Felder: 400 `anfrage.ungueltig`. Body-Grenze nach Projektregel: Bestand 16 KiB, Grenzprobe fürs Gate `Content-Length: 16385` und chunked 1 MiB.

### Ablauf (Interaktor je Operation im Topic `Klassenvorgabe`)

Recht prüfen → Eingabe prüfen (rein: `Klassenschluessel`, `Klassenbezeichnung`, `Klassenfarbe` mit `Kontrastprobe`) → eine Transaktion: Zählen und Einfügen mit `UPDLOCK, HOLDLOCK` bzw. Ändern/Löschen der Zeile; Verletzung des Unique-Index (2627/2601) wird 409, nie 500 → Protokollzeile → Ergebnis. Lesestelle `KlassenAuskunft`: `LiesVorgabeAsync()` und `WirksamFuerBoardAsync(boardId)` (heute = Vorgabe). Zeit über `TimeProvider`.

### Datenmodell

`dbo.Klassenvorgabe (Schluessel VARCHAR(24) PK, Bezeichnung NVARCHAR(60) NOT NULL, Farbe VARCHAR(16) NOT NULL, Position INT NOT NULL, GeaendertAm DATETIMEOFFSET NOT NULL, GeaendertVonBenutzerId INT NOT NULL → Benutzer)`; `UX_Klassenvorgabe_Bezeichnung` mit `Latin1_General_100_CI_AS_SC`; Schlüssel `_BIN2`. Migration: nächste freie Nummer beim Bau (nach #13 und #22 prüfen). **Kein** Fremdschlüssel von Aufgaben. Die Palette (16 Namen) liegt **einmal** in einer gemeinsamen reinen Wertprüfung (`Farbpalette`), die `Signalfarbe` (ADR-0038) und `Klassenfarbe` nutzen; das Heben aus `Signalfarbe` ist Teil des Baus.

### Oberfläche

Dialog D0004 „Superadmin: Einstellungen der Instanz“, Abschnitt „Klassen-Vorgabe“ (Vorlage `Wireframes/Instanz.html`, Navigationseintrag besteht). **Das Artboard D0004 ist um den Abschnitt zu ergänzen** (der gestalter vor dem Bau der Oberfläche): Liste mit Farbfeld und Karten-Vorschau je Thema, Anlegen/Ändern mit Palette (16 Felder) **und** „Eigene Farbe“ (`<input type="color">` plus Hex-Feld), Zustände 400 (Form), 400 (Kontrast), 403, 409, Entfernen mit Bestätigung („Karten mit dieser Klasse zeigen sie auf Boards ohne eigene Klassen als Text ohne Farbe“). Die Oberfläche schreibt den Farbwert nie in Markup oder CSS-Text, ohne ihn gegen `^#[0-9a-f]{6}$` oder die Palette zu prüfen (zweite Wache neben dem Server).

## Konsequenzen

- Neues Topic `Klassenvorgabe` (A00088), Datenhoheit über `dbo.Klassenvorgabe`; I0077, I0069, I0099 lesen über `KlassenAuskunft`, schreiben nie.
- `Instanzrecht` bekommt `DarfKlassenvorgabePflegen`; `GET /api/boards/{slug}` bekommt das Feld `klassen` (A00028).
- I0077 setzt `WirksamFuerBoard` um (eigene Klassen vor Vorgabe, Kopie beim Wählen); I0099 weist unbekannte Klassenschlüssel beim Setzen ab oder lässt sie als Text stehen (Entscheidung dort); I0069 zeigt unbekannte Schlüssel als Text ohne Farbe.
- Die Themenwerte der Probe sind eine zweite Quelle neben `kd-tokens.css`; ein Test hält beide gleich. Ändert jemand `--kd-klasse-anteil` oder `--kd-text`, schlägt dieser Test an und die Konstanten folgen.
- Bau nach #13: die Einrichtungssperre lässt `/api/klassen` erst im Zustand `abgeschlossen` durch; die zentrale Testhilfe „eingerichtete Instanz“ aus #13 ist der Ausgangszustand aller Tests dieser Karte.

## Pre-Mortem

- *Es ist gescheitert, weil* die Kontrastprobe nie rot wurde und niemand es merkte (Wache ohne Zähne). Gegenmittel: Einheitstest mit austauschbaren Themenwerten (Anteil 100 %, `#808080` → dunkel 3,12:1, hell 4,16:1 → abgewiesen) und Grenzwerte 4,5 gegen 4,49 (nie auf 4,5 gerundet).
- *…weil* der Server `color-mix` anders rechnet als der Browser (Mischen im linearen statt im kodierten Raum). Gegenmittel: Rechenvorschrift wörtlich im Test (`mix_sRGB`), Querprobe gegen die Wegwerfrechnung (`#ffffff` dunkel 4,68).
- *…weil* ein Farbwert Markup oder CSS einschleuste (`#fff;background:url(…)`). Gegenmittel: Form streng, Prüfung vor dem Speichern, zweite Wache in der Oberfläche, Test mit Anführungszeichen, `;`, `)`, Zeilenumbruch, Unicode-Ziffern (`#１２３４５６`), 7 und 5 Hexziffern.
- *…weil* zwei parallele Anlegungen desselben Schlüssels 500 lieferten. Gegenmittel: Unique-Verletzung wird 409, Test mit Haken zwischen Zählen und Einfügen.
- *…weil* das Entfernen einer Klasse alle Karten entfärbte und niemand warnte. Gegenmittel: Bestätigung nennt es; PO-Frage 3.
- *…weil* die Board-Antwort ohne `klassen` blieb und I0077 die Auflösung in den Adapter schob. Gegenmittel: eine Lesestelle `KlassenAuskunft`, der Endpunkt ruft sie, enthält keine Auswahl.

## Fragen an den PO (mit Empfehlung)

1. Die Kontrastprobe weist mit den heutigen Tokens keine Farbe ab (Minimum 4,68:1); sie schützt gegen künftige Token-Änderungen. Genügt das, oder soll sie strenger sein (Linie 3:1 gegen die Seitenfläche, erlaubt nur mittlere Töne)? Empfehlung: genügt.
2. Eine neue Instanz hat eine **leere** Vorgabe (kein `bug`/`feature` vorbelegt)? Empfehlung: ja leer; die Einrichtung soll nichts erfinden, der Superadmin legt an.
3. Darf Entfernen und Ändern der Vorgabe sofort alle Boards ohne eigene Klassen betreffen (Karten ohne Farbe)? Empfehlung: ja, die Bestätigung weist darauf hin.

## Quellen / Bezuege

`Dokumentation/Auftrag/kanbanE-auftrag.md` (Klassen, Superadmin, Barrierefreiheit „Kontrast 4,5:1 in beiden Themen“), WBS I0023, I0077, I0069, I0099, Vorlage `Dokumentation/Auftrag/Wireframes/Instanz.html`, Referenz kanbanD `web/ansicht.js` (`cv`, `PAL`), `web/kd-app.css` (`.ka[data-eigen]`), `kd-tokens.css`, WCAG 2.x Kontrastverhältnis (relative Luminanz; Definition W3C), ADR-0038, ADR-0020.
