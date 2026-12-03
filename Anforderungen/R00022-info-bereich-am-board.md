---
id: R00022
status: Neu
datum: 2026-11-30
---

# R00022: Info-Bereich am Board

## Beschreibung

Jedes Board bekommt einen Info-Bereich: einen freien Markdown-Text, den Menschen über „Bearbeiten“ und Skripte oder Agenten über die API setzen und den jeder Betrachter des Boards gerendert sieht, mit dem letzten Bearbeiter und dem Zeitpunkt der letzten Änderung. Jeder Betrachter blendet den Bereich für sich ein oder aus und legt ihn oben, unten, links oder rechts an, in der Größe, die er zieht. Ändert sich der Text, sehen ihn alle offenen Sichten des Boards sofort, ohne neu zu laden. Eine Historie gibt es dafür nicht.

Die Anforderung klammert zwei Interactions der WBS: **I0176** „Info-Bereich lesen, bearbeiten und per API setzen“ (US-1 bis US-5) und **I0178** „Info live in allen Sichten“ (US-6). I0176 trägt für sich: der Text steht nach dem Neuladen da. I0178 macht ihn sofort sichtbar und baut dafür den gemeinsamen Ereignisstrom.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „jede Änderung sofort in allen offenen Sichten“, Mensch und Agent gleichberechtigt über Oberfläche und API (Leitplanken 3, 6). Zielbild 4 („jede Aktion … unveränderliche Historie“) gilt hier ausdrücklich nicht: Der Betreiber wünscht für den Info-Text keine Historie (Wortlaut der Karte #176, PO #176). Den Satz für die Vision schlägt der product-owner über `/vision fortschreiben` vor.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md), [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md): Der Info-Text schreibt **kein** Ereignis. Die Meldung `info.geaendert` im Ereignisstrom ist keine Zeile der Historie.
- [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md), [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)
- Fehlen im Glossar: „Info-Text“ und „Ereignisstrom“ (Offene Fragen).

## User Stories

`mi` hat „Entwicklung“ angelegt und ist dort Administratorin. `jb` ist auf „Entwicklung“ eingeladen. Bis I0087 (Rechte vergeben) stellt die Testumgebung dieses Recht her, wie in R00013.

### US-1
**Ein Skript schreibt die Credits in den Info-Bereich**

Als Betreiber der Software Factory möchte ich die aktuellen Credits und Limits der Quellen per Skript in den Info-Bereich von „Entwicklung“ schreiben, damit jeder auf dem Board sieht, wie viel noch übrig ist, ohne dass ein Mensch es abtippt.

**Szenario: Skript setzt den Text**
- **Gegeben** „Entwicklung“ ohne Info-Text und ein Skript mit der Sitzung von `mi`
- **Wenn** das Skript `PUT /api/boards/entwicklung/info` mit `{"text": "## Credits\n\n| Quelle | Rest |\n|---|---|\n| Opus | 12,40 $ |"}` sendet
- **Dann** antwortet kanbanE 200 mit Version 1, Bearbeiter `mi` und dem Zeitpunkt
- **Und** `mi` blendet auf „Entwicklung“ den Info-Bereich ein und sieht die Überschrift „Credits“ und eine Tabelle mit der Zeile „Opus | 12,40 $“, darunter `mi` und den Zeitpunkt

**Szenario: zu schnell hintereinander**
- **Gegeben** das Skript hat den Text eben gesetzt
- **Wenn** es innerhalb derselben Sekunde einen anderen Text sendet
- **Dann** antwortet kanbanE 503 mit `Retry-After: 1`, und der Bereich zeigt weiter den ersten Text

**Szenario: nichts geändert**
- **Gegeben** der Text steht seit 16:45 so
- **Wenn** das Skript um 16:50 denselben Text noch einmal sendet
- **Dann** antwortet kanbanE 200, und Version, Bearbeiter und „16:45“ bleiben

### US-2
**Den Text über „Bearbeiten“ ändern**

Als Administratorin `mi` möchte ich den Info-Text im Board über „Bearbeiten“ ändern, damit ich Hinweise für das Team ohne Skript setzen kann.

**Szenario: speichern**
- **Gegeben** der Info-Bereich ist eingeblendet und zeigt „## Credits“
- **Wenn** `mi` „Bearbeiten“ wählt, eine Zeile „Gate: 28 min“ anfügt und speichert
- **Dann** zeigt der Bereich die neue Zeile gerendert mit `mi` und dem Zeitpunkt, und nach dem Neuladen steht dasselbe da

**Szenario: inzwischen geändert**
- **Gegeben** `mi` hat „Bearbeiten“ geöffnet, und das Skript hat den Text danach neu gesetzt
- **Wenn** `mi` speichert
- **Dann** sieht sie die Meldung, dass der Text inzwischen geändert wurde, ihr Entwurf steht unverändert im Feld, und sie kann ihre Fassung speichern oder den neuen Text laden

**Szenario: abbrechen**
- **Gegeben** `mi` hat einen Entwurf geschrieben
- **Wenn** sie Escape drückt
- **Dann** zeigt der Bereich wieder den gespeicherten Text

### US-3
**Eingeladen: lesen, nicht ändern**

Als eingeladener Benutzer `jb` möchte ich den Info-Text sehen, damit ich weiß, was das Team gerade wissen muss, auch wenn ich nichts ändern darf.

**Szenario: lesen ohne Bearbeiten**
- **Gegeben** „Entwicklung“ trägt einen Info-Text von `mi`
- **Wenn** `jb` das Board öffnet und den Bereich einblendet
- **Dann** sieht er den Text mit `mi` und dem Zeitpunkt, und „Bearbeiten“ wird ihm nicht angeboten

**Szenario: über die API setzen**
- **Gegeben** dasselbe Board
- **Wenn** `jb` über die API einen Text setzt
- **Dann** antwortet kanbanE 403, und der Text bleibt

### US-4
**Lage und Größe nach eigenem Geschmack**

Als `mi` möchte ich den Info-Bereich auf meinem Wandbildschirm oben über die ganze Breite haben, damit die Credits dauernd sichtbar sind und die Spalten ihre Breite behalten.

**Szenario: oben, 300 px, bleibt nach dem Neuladen**
- **Gegeben** `mi` hat den Bereich auf „Entwicklung“ nie eingeblendet
- **Wenn** sie ihn einblendet (er erscheint rechts, 320 px breit), die Lage „oben“ wählt und ihn am Griff auf 300 px Höhe zieht
- **Dann** steht er oben mit 300 px, und nach dem Neuladen ebenso
- **Und** auf „Personal“ ist der Bereich weiter ausgeblendet

### US-5
**Fremder Text ist nur Text**

Als `jb` möchte ich, dass ein Info-Text, den irgendein Bearbeiter oder Agent gesetzt hat, in meinem Browser nichts ausführt, damit ich das Board gefahrlos offen lassen kann.

**Szenario: Skript und gefährlicher Link**
- **Gegeben** der Info-Text lautet `<script>alert(1)</script> [Limits](javascript:alert(2)) [Doku](https://example.org/doku)`
- **Wenn** `jb` den Bereich einblendet
- **Dann** steht `<script>alert(1)</script>` als lesbarer Text da, es erscheint kein Dialog, „Limits“ ist kein Link, und „Doku“ öffnet `https://example.org/doku` in einem neuen Tab

### US-6
**Sofort bei allen** (I0178)

Als `jb` möchte ich, dass eine Änderung des Info-Textes in meiner offenen Sicht erscheint, ohne dass ich neu lade, damit die angezeigten Credits stimmen, während das Board an der Wand hängt.

**Szenario: zwei Sichten, ein Skript**
- **Gegeben** `mi` und `jb` haben „Entwicklung“ offen, bei `mi` ist der Bereich eingeblendet, bei `jb` ausgeblendet
- **Wenn** das Skript den Text auf „Opus: 9,10 $“ setzt
- **Dann** zeigt die Sicht von `mi` innerhalb einer Sekunde „Opus: 9,10 $“ mit dem Bearbeiter, ohne Neuladen
- **Und** der Knopf „Info“ bei `jb` zeigt an, dass Text da ist, der Bereich bleibt zu, und beim Einblenden steht „Opus: 9,10 $“ da

**Szenario: Entwurf geht vor**
- **Gegeben** `mi` hat „Bearbeiten“ offen und tippt
- **Wenn** das Skript den Text setzt
- **Dann** bleibt ihr Entwurf stehen, und ein Hinweis nennt, wer den Text um welche Uhrzeit geändert hat

## Funktionale Anforderungen

- Je Board gibt es genau einen Info-Text. Er ist zu Beginn leer (Version 0, ohne Bearbeiter) und hat keine Historie.
- Lesen darf, wer das Board sieht (ab `eingeladen`). Setzen darf, wer es bearbeiten darf (ab `bearbeiten`), auch ein Agent, denn der Text ist keine Board-Einstellung (PO #176). Der Superadmin darf beides ohne Recht auf das Board.
- `GET /api/boards/{slug}/info` liefert `{text, version, geaendertAm, geaendertVon}`, `geaendertVon` als `{kuerzel, name}` oder `null`. `PUT` mit `{text, version?}` antwortet mit demselben Rumpf. Beide Wege stehen in der API-Beschreibung.
- Der Text hat höchstens 10 000 Unicode-Codepunkte. Zeilenenden werden zu `\n`. U+0000 ist verboten (`info.text-ungueltig`); ein unpaariges Ersatzzeichen ist 400 `anfrage.ungueltig` (R00060, PO 2026-12-03). Der leere Text ist erlaubt und wird nicht getrimmt.
- Wer eine `version` mitschickt, setzt nur, wenn sie noch gilt. Sonst kommt 409 `info.veraltet`. Ohne `version` gewinnt der letzte.
- Je Board höchstens ein Setzen je Sekunde, sonst 503 `info.zu-schnell` mit `Retry-After: 1`.
- Derselbe Text noch einmal ändert nichts: keine neue Version, Bearbeiter und Zeitpunkt bleiben, keine Meldung (PO #176).
- Die Oberfläche rendert den Text mit dem aus kanbanD übernommenen Renderer. Erlaubt sind nur Elemente einer festen Liste, Links nur mit `http(s)://` und Rechner, keine Bilder. Die Lizenzzeile steht in `LIZENZEN.md`.
- Der Knopf „Info“ in der Kopfzeile der Board-Sicht steht jedem Betrachter zur Verfügung und zeigt an, ob Text da ist. Ohne gemerkte Lage ist der Bereich ausgeblendet. Beim ersten Einblenden liegt er rechts und ist 320 px breit.
- Sichtbarkeit, Seite und Größe merkt sich der Browser je Board (PO #176, Lage je Gerät).
- Nach jeder Änderung meldet kanbanE `info.geaendert` an den Ereignisstrom des Boards, ohne den Text mitzuschicken. Jede offene Sicht liest den Text dann nach (I0178).
- `GET /api/ereignisse?board=<slug>` liefert den Ereignisstrom eines sichtbaren Boards. Alle Schreibwege melden an denselben Strom.

## Nicht-funktionale Anforderungen

- Performance: Eine Änderung erscheint in jeder offenen Sicht in unter 1 s, gemessen ab der Antwort 200 des Setzens (Leitplanke 12; Probe ADR-0030: p95 6,2 ms bei 100 Strömen, ohne Nachlesen). Ein Skript in Dauerschleife erzeugt höchstens eine Meldung je Sekunde und Board.
- Sicherheit: Fremder Text führt nie Code aus und lädt nichts nach. HTML aus Text setzt nur der Info-Bereich (X00013). Der Ereignisstrom trägt keinen Inhalt. Ein entzogenes Recht beendet den Strom spätestens beim nächsten Herzschlag (20 s). Gelesen wird immer mit frischer Rechteprüfung.
- Betrieb: Das Programm beendet sich mit offenen Strömen in unter 2 s (Strg+C). Ein abgebrochener Strom gibt seinen Platz frei. Ein Abonnent, der nicht liest, wird geschlossen, statt Speicher zu binden. Höchstens 10 offene Ströme je Benutzer.
- Protokoll: `board.info-gesetzt` mit Board, Benutzer, Länge und Version, `board.info-abgewiesen` mit Grund, `strom.geoeffnet` und `strom.beendet` mit Grund. Nie den Text (Leitplanke 11).
- Benutzerfreundlichkeit: Der Griff lässt sich mit Zeiger und Tastatur bedienen. Ein offener Entwurf geht nie still verloren, weder durch eine Meldung noch durch einen Fehlerausgang. Hell und dunkel, 360 px (Artboard D0007).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium. Die endgültige nennt der entwickler im Bericht. „Integrationstest“ heißt: gegen die Interactoren `BoardInfoLesen`/`BoardInfoSetzen` mit SQL Server, in-process. „Akzeptanztest API“ heißt: über den API-Treiber gegen das echte Programm.

Beteiligte in allen Beispielen:

| Benutzer | Recht auf „Entwicklung“ |
|---|---|
| `mi` | Administratorin |
| `st` | `bearbeiten` |
| `jb` | eingeladen |
| `ka` | keines |

Fremde Rechte stellt bis I0087 die Testumgebung her. Zwischen zwei Setzen auf dasselbe Board liegt mindestens eine Sekunde auf der gestellten Uhr, außer ein Beispiel prüft den Takt.

### Setzen und lesen (I0176)

- [ ] Gegeben „Entwicklung“ ohne Info-Text, wenn `st` ihn liest, dann bekommt er `{text: "", version: 0, geaendertAm: null, geaendertVon: null}`; setzt `st` danach `# Limits`, dann bekommt er 200 mit Version 1, `geaendertVon` `{kuerzel: "st", …}` und dem Zeitpunkt der gestellten Uhr mit Versatz, und ein Lesen liefert genau das; ein anderer Text eine Sekunde später ergibt Version 2; derselbe Text noch einmal ergibt 200 mit Version 2 und unverändertem Bearbeiter und Zeitpunkt; beide Wege stehen in `/api/endpunkte`. (Integrationstest; Akzeptanztest API)
- [ ] Gegeben derselbe Bestand, wenn `jb` liest, dann 200, wenn er setzt, dann 403 `recht.fehlt`; `ka` bekommt auf „Entwicklung“ beim Lesen und Setzen 404 `board.nicht-gefunden` mit Byte für Byte demselben Rumpf wie für `gibtsnicht`; ohne Sitzung 401; `mi` und der Superadmin ohne Rechtezeile setzen (200); nach jeder Abweisung ist der Text unverändert. (Akzeptanztest API)
- [ ] Gegeben `st` setzt einen Text, wenn er 10 000 Zeichen hat, ob als BMP-Zeichen, als Zeichen außerhalb der BMP (jedes als `\ud83d\ude00` geschrieben, Körper rund 120 040 Byte) oder mit `\r\n` als Zeilenende, dann 200, und das Lesen liefert 10 000 Zeichen mit `\n`; mit 10 001 Zeichen 400 `info.text-zu-lang`; mit U+0000 400 `info.text-ungueltig`, mit einem einzelnen `\ud83d` 400 `anfrage.ungueltig` (R00060, PO 2026-12-03); mit `version: -1` oder `"1"` 400 `info.version-ungueltig`; ohne JSON 415; mit `Content-Length: 131073` oder einem chunked gesendeten Körper von 1 MiB 413 `anfrage.zu-gross`, ohne dass der Speicher des Prozesses um 1 MiB wächst; der leere Text ist erlaubt. (Einheitstest der Prüfung; Akzeptanztest API)
- [ ] Gegeben der Text hat Version 3, und zwei Sichten haben Version 3 gelesen, wenn die erste mit `version: 3` setzt (200, Version 4) und die zweite eine Sekunde später ebenfalls mit `version: 3`, dann bekommt die zweite 409 `info.veraltet` ohne Text im Rumpf, und gelesen wird der Text der ersten; ein Setzen ohne `version` gelingt immer (Version 5); `version: 0` auf das gesetzte Board ergibt 409. (Integrationstest nacheinander, ohne Threads; Akzeptanztest API)
- [ ] Gegeben die gestellte Uhr steht, wenn zehn Setzen mit verschiedenen Texten innerhalb einer Sekunde kommen, dann gelingt das erste (200), die neun anderen bekommen 503 `info.zu-schnell` mit `Retry-After: 1`, gelesen wird der erste Text, und genau eine Meldung `info.geaendert` geht erst nach dem Speichern hinaus; 20 gleichzeitige Setzen ergeben 1 × 200 und 19 × 503. Derselbe Text, 400, 403, 409 und 503 melden nichts. Nach jedem Setzen hat die Historie gleich viele Einträge wie vorher (Board-Ereignisse, Aufgaben-Ereignisse, Spaltenwechsel; Positivkontrolle: Board anlegen schreibt einen), und der Änderungszeitpunkt des Boards bleibt. Ein Markenwort im Text steht danach nicht im Protokoll, wohl aber die Zeile `board.info-gesetzt` mit der Länge. (Integrationstest mit aufzeichnendem Verteiler und gestellter Uhr)

### Anzeigen und bearbeiten (I0176)

- [ ] Gegeben der Text enthält `### Credits`, eine Liste, eine Tabelle mit 3 Zeilen und 2 Spalten, einen Codeblock und den Link `[Limits](https://example.org/limits)`, wenn der Bereich eingeblendet ist, dann erscheinen Überschrift, Liste, Tabelle, Code und Link als solche, und der Link öffnet einen neuen Tab ohne Verweis auf die Seite (`rel="noopener"`). Für jede Eingabe der Belegliste gilt: kein Skript läuft, kein Dialog erscheint, nur Elemente der festen Liste entstehen, und jeder Link führt auf `http://` oder `https://` mit Rechner. Die Belegliste umfasst mindestens die 34 feindlichen Texte der Probe aus ADR-0030 und die Adressen aus `markdown-adressen.test.js` (`<script>`, `<img onerror>`, `javascript:` in allen Schreibweisen, `data:`, `//host`, relative und `mailto:`-Adressen, `![x](…)`, Attributausbrüche). Außer dem Info-Bereich setzt kein Teil der Oberfläche HTML aus Text. (Browser-E2E, Browser-Eigenes: die ganze Belegliste in einer Seite; Einheitstests des Renderers; Architekturtest der HTML-Senken)
- [ ] Gegeben „Entwicklung“ trägt einen Text von `st`, wenn `jb` das Board zum ersten Mal öffnet, dann ist der Bereich ausgeblendet, und der Knopf „Info“ zeigt an, dass Text da ist. Eingeblendet steht der Bereich rechts, 320 px breit, mit dem gerenderten Text und darunter Kürzel `st` und Zeitpunkt in Ortszeit im deutschen Format. „Bearbeiten“ wird `jb` nicht angeboten. Wählt `jb` die Lage „oben“ und stellt die Höhe am Griff auf 300 px, mit dem Zeiger und ebenso mit den Pfeiltasten, dann steht der Bereich nach dem Neuladen oben mit 300 px, und auf „Personal“ gilt dessen eigene Lage. Ohne Text zeigt der Knopf keinen Hinweis, und der Bereich zeigt den Leerzustand ohne Bearbeiter. Ein ungültiger gemerkter Wert (Lage „mitte“, Größe 99 999) ergibt die Vorgabe bzw. 60 % des Fensters. (Browser-E2E; Einheitstest der gemerkten Lage)
- [ ] Gegeben `st` hat Version 3 gelesen und unter „Bearbeiten“ einen Entwurf geschrieben, wenn er speichert, dann zeigt der Bereich den neuen Text mit `st` und dem Zeitpunkt; Escape oder „Abbrechen“ verwerfen den Entwurf und zeigen den gespeicherten Text. Für jede Kombination aus Ausgang des Speicherns (409, 503, 400 `info.text-zu-lang`, 403 nach Rechteentzug, 413, Netzabbruch, keine Antwort nach 15 s) und Weg aus dem Bereich mit erneutem Einblenden (Schließen im Bereich, Knopf „Info“) steht der Entwurf danach wörtlich da, und eine Meldung nennt den Ausgang. Bei 409 sendet „Meine Fassung speichern“ den Entwurf mit der neuen Version (200), und „Neuen Text laden“ zeigt den fremden Text im Feld und den Entwurf daneben als Kopie, bis sie verworfen wird. 401 führt zur Anmeldeseite. Der Zähler zählt `😀` als ein Zeichen, und das Feld schneidet nichts selbst ab. (Browser-E2E mit verzögert antwortendem Server; die Fälle sind aus Aufzählungen erzeugt nach der Projektregel „Formular in einem flüchtigen Behälter“; die Frist ist im Test verkürzbar)

### Live (I0178)

- [ ] Gegeben `mi` und `jb` haben „Entwicklung“ offen (bei `mi` ist der Bereich eingeblendet, bei `jb` ausgeblendet), `ka` hat ein eigenes Board offen, und ein API-Client von `st` liest `GET /api/ereignisse?board=entwicklung`, wenn ein Skript mit der Sitzung von `st` den Text setzt, dann zeigt `mi` den neuen Text mit Bearbeiter und `jb` den Hinweis am Knopf, beide ohne Neuladen und in unter 1 s ab der Antwort 200. Der Client bekommt genau eine Meldung `info.geaendert` mit Board, Nummer und Zeit, ohne Text, und die Sicht von `ka` bekommt nichts. Derselbe Text noch einmal erzeugt keine Meldung. Hat `mi` einen Entwurf offen, bleibt er stehen, und ein Hinweis nennt Bearbeiter und Uhrzeit. Nach einem Abriss und dem Wiederverbinden zeigt die Sicht den Text, der während des Abrisses gesetzt wurde. (Browser-E2E, Hot Path: ein Testfall mit drei Kontexten, ereignisgenau gemessen; Entwurf und Abriss als Browser-Test mit verzögert antwortendem Server)
- [ ] Gegeben `st` hat zehn Ströme auf „Entwicklung“ offen, wenn er einen elften öffnet, dann 503 mit `Retry-After`; schließt er einen, öffnet der nächste innerhalb 1 s (200). Ohne Sitzung kommt 401, für `gibtsnicht` und für ein Board, das `st` nicht sieht, 404 `board.nicht-gefunden` wie beim Lesen. Wird `st` das Recht entzogen, endet sein Strom spätestens beim nächsten Herzschlag (im Test auf 1 s gestellt). Ein Kartenzug auf „Entwicklung“ erreicht denselben Strom als `aufgabe.bewegt`. Wird das Programm mit drei offenen Strömen beendet, ist es in unter 2 s weg. (Integrationstest gegen das echte Programm)

## Betroffene Verzeichnisstruktur

- **Logik**: `Source/KanbanE.BL/Boards/Info/` (Topic `Boards`, Unterordner `Info`: Prüfung, Takt, Repository, Interactoren `BoardInfoLesen`, `BoardInfoSetzen`); Migration unter `Source/KanbanE.BL/Migrationen/` (nächste freie Nummer).
- **Host**: Endpunkte in `Source/KanbanE.Web/Boards/`; Verteiler, Stromgrenze und Ereignisstrom-Endpunkt in `Source/KanbanE.Web/Strom/` (A00080, A00081).
- **Oberfläche**: `Source/KanbanE.Web/wwwroot/markdown.js`, `info-bereich.js`, `info-bereich.css`, `strom.js`; Knopf in der Kopfzeile über `board-sicht.js` und `index.html`; Lizenzzeile über den Generator aus I0165.
- **Tests**: Einheitstests in `KanbanE.BL.Tests/Boards/Info/`, die Renderer-Tests in Node neben den Browser-Modulen (wie in kanbanD), Architekturtest der HTML-Senken in `KanbanE.BL.Tests/Architektur/`; Integrationstests in `KanbanE.BL.IntegrationTests/Boards/Info/`; Akzeptanztests in `KanbanE.AcceptanceTests` (Testsprache „Info-Bereich“, „Info live“).

## Technische Überlegungen

Grundlage ist [ADR-0030](../Dokumentation/ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) mit den Bausteinen A00079–A00084 und den Aspekten X00012, X00013. Die Gestaltung steht im Artboard [D0007](../Dokumentation/Wireframes/D0007.dc.html): `#info-knopf`, `#info-lage`, `#info-leer`, `#info-gesetzt`, `#info-bearbeiten`, `#info-ohne-recht`, `#info-veraltet`, `#info-zu-schnell`. Der product-owner hat sie freigegeben, mit Änderung: eine Kopie des Entwurfs bei 409 und ein Hinweis bei Live-Änderung während des Bearbeitens (`#info-veraltet-kopie`, `#info-live-hinweis`), dazu die Wortlaute für 409 und 503 (PO #176). Für den Leerzustand gilt der Wortlaut des Artboards. Die Bilder sind Vorgabe und kein Kriterium. Wo sie etwas offenlassen, etwa die Wahl der Lage, gilt Material 3.

### Ablauf

1. **Setzen** (`PUT /api/boards/{slug}/info`)
   - 1.1 Anmeldung (401) → Körper bis 128 KiB lesen (413, 415) → Text und Version prüfen (400)
   - 1.2 Board sichtbar (404) → Recht `bearbeiten` (403) → Takt je Board reservieren (503)
   - 1.3 Eine Transaktion: `UPDATE … WHERE BoardId = @b AND (@v IS NULL OR Version = @v)`. Ohne Zeile folgt `INSERT` mit Version 1, bei einem Doppelschlüssel einmal erneut. Ist der Text gleich, ändert sich nichts. Trifft die Version nicht, kommt 409.
   - 1.4 Nach dem Commit, nur bei geändertem Text: `IEreignisverteiler.MeldenAsync(info.geaendert)` mit `Nr` aus `EreignisNr`, ohne Zeile in der Historie
   - 1.5 Protokollzeile, Antwort 200 mit dem Stand
2. **Lesen** (`GET …/info`): Anmeldung → sichtbar → Stand oder Version 0
3. **Strom** (`GET /api/ereignisse?board=<slug>`)
   - 3.1 Anmeldung → Board sichtbar → Platz je Benutzer (503) → Abo beim Verteiler
   - 3.2 Meldungen und Herzschlag schreiben, bis `RequestAborted` oder `ApplicationStopping`
   - 3.3 Beim Herzschlag die Sichtbarkeit prüfen, beim Ende Platz und Abo freigeben
4. **Oberfläche**
   - 4.1 Die Board-Sicht öffnet eine `EventSource` je Board. `info.geaendert` und „neu verbunden“ lösen höchstens ein Lesen je Sicht aus (Laufnummer).
   - 4.2 Ein offener Entwurf wird nie ersetzt, er bekommt nur einen Hinweis.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Webanwendung.BindeEndpunkteAn` erzeugt genau einen Verteiler für alle Integrationen und bindet die drei neuen Wege. Die Kopfzeile der Board-Sicht bekommt den Knopf „Info“. `index.html` lädt `markdown.js`, `info-bereich.js` und `strom.js`.

Vorplanung aus den Bubbles B0295–B0312. Welche es beim Bauen werden, entscheidet der entwickler.

- `Infotext` (DTO, immutable): geprüfter Text mit `\n` als Zeilenende
- `Infotextpruefung` (Operation, pur): `Infotextergebnis Pruefe(string? rohtext, JsonElement? rohversion)`
- `Infostand` (DTO): Text, Version, Zeitpunkt, Bearbeiter (Kürzel, Name) oder keiner
- `Infotakt` (Operation, Zustand im Speicher, `TimeProvider`): `bool Reserviere(int boardId)`
- `BoardInfoRepository` (Ressourcenzugriff, wirft): `Task<Infostand> LiesAsync(…)`, `Task<Infoschreibergebnis> SchreibeAsync(Transaktion, int boardId, Infotext, int? version, AngemeldeterBenutzer)`
- `BoardInfoLesen` (Interactor): `Task<Infolesergebnis> LiesAsync(AngemeldeterBenutzer, string slug)`
- `BoardInfoSetzen` (Interactor): `Task<Infosetzergebnis> SetzeAsync(AngemeldeterBenutzer, string slug, Inforohwerte)`. Die Ergebnisse sind `Gesetzt`, `Unveraendert`, `UngueltigeForm`, `OhneSichtbaresBoard`, `OhneBearbeitungsrecht`, `ZuSchnell` und `Veraltet`, keine Ausnahme über die Grenze.
- `Ereignisverteiler` (Host, implementiert `IEreignisverteiler`): `Abo Abonniere(int boardId)`, je Abo ein Kanal mit 32 Plätzen, Überlauf schließt das Abo
- `Stromplaetze` (Host, Operation): `bool Belege(int benutzerId)`, `void Gib(int benutzerId)`
- Oberfläche: `Infolage.lade(slug)`/`speichere(slug, lage)`, `kanbanE.infoBereich`, `kanbanE.strom.oeffne(slug)`

### Änderungen an bestehenden Klassen

- `Jsonanfrage.LiesBegrenztAsync`: Die Grenze kommt als Parameter. Die Vorgabe von 16 KiB bleibt, 128 KiB steht als Konstante am Info-Weg.
- `Webanwendung`: ein `Ereignisverteiler` statt dreier `LeererEreignisverteiler` für `BoardAnlegen`, `AufgabeAnlegen` und `KarteBewegen`. `LeererEreignisverteiler` bleibt für Tests.
- `board-sicht.js`: Knopf in der Kopfzeile, Rahmen für den Bereich, Anschluss an `strom.js`. Die SVG-Zeile mit `innerHTML` bleibt die einzige außer dem Info-Bereich.
- Lizenz-Generator (I0165): eine Zeile für `markdown.js` aus kanbanD (MIT) unter „Übernommene Gestaltung“.

## Tests

Nach der Test-Pyramide und der gemeinsamen Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Unit**: `Infotextpruefung`, `Infotakt` mit gestellter Uhr, `Stromplaetze`, `Ereignisverteiler` (Abo, Überlauf), Lage im Browser-Modul, Renderer in Node (Tests aus kanbanD, die 21 geänderten Fixturen im Commit genannt), Architekturtest der HTML-Senken (`innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write`, `createContextualFragment`).

**Integration**: `BoardInfoRepository` gegen SQL Server, auch das Rennen um die erste Zeile mit 20 Schreibern ohne Takt. Dazu `BoardInfoLesen`/`BoardInfoSetzen` mit aufzeichnendem Verteiler, gestellter Uhr und Zeilenzählern der Historie. Der Ereignisstrom-Endpunkt läuft gegen das echte Programm (Grenzen, Herzschlag, Stopp, Kartenzug am selben Strom).

**E2E**: Der Hot Path aus dem ersten Kriterium unter „Live“ (drei Browser-Kontexte, ein API-Client). Browser-Eigenes: die Belegliste in einer Seite, Lage und Griff, Bearbeiten mit dem Kreuzprodukt aus Ausgang und Weg (verzögert antwortender Server). Der API-Treiber prüft die Wege. Den Testfall „`mi` setzt `# Limits`“ fahren API- und Browser-Treiber gleich.

## Abhängigkeiten

- Abhängig von: I0050 Board ansehen (R00007: Board-Sicht, Kopfzeile, Sichtbarkeit), I0062 Karte bewegen (R00014: Kartenzug für den gemeinsamen Strom), I0165 Lizenzhinweise (R00017: Generator der `LIZENZEN.md`). I0178 braucht I0176.
- Blockiert: I0070 Änderungen live in allen Sichten (braucht den Strom aus I0178), mittelbar I0071, I0072, I0159. Für I0102 (Beschreibung als Markdown) steht der Renderer danach bereit.
- Umfang (gezählt, Richtwerte ungemessen): I0176 = 12 Bubbles, davon 6 Standard (~2h) und 6 unklar (2–4h). I0178 = 6 Bubbles, davon 3 Standard und 3 unklar. Zusammen 18 Bubbles, Rest 18h klar + 18–36h unklar.

## Offene Fragen

- **Seitenwahl**: Das Artboard zeichnet kein Bedienelement für die Wahl der Lage. Empfehlung: ein Menü „Lage“ im Kopf des Bereichs nach Material 3. Frage an den gestalter, hält den Bau nicht auf.
- **Entwurf beim Board-Wechsel und Neuladen**: Empfehlung: verwerfen wie die übrigen Fenster. Ausblenden lässt den Entwurf stehen (Kriterium). Frage an den Betreiber, weil dabei ein Entwurf still verloren gehen kann.
- **Takt vor Version**: In ADR-0030 widersprechen sich zwei Beispiele. „20 gleichzeitige Erst-Setzen → 19 × 409“ kann über die API nicht eintreten, weil der Takt vorher 503 antwortet. Die Kriterien folgen der Reihenfolge der Abweisungen in ADR-0030 (503 vor 409). Das Rennen um die erste Zeile prüft der Integrationstest am Repository. Bestätigung durch den architekt.
- **Begriffe**: „Info-Text“ und „Ereignisstrom“ fehlen im Glossar. Frage an den fachspezialist.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Der Director legt im Board „Zum Test“ der Demo eine Testaufgabe an (sichtbare Änderung). Die Factory-Instanz kann danach Credits und Gate-Dauer in den Info-Bereich ihres Boards schreiben.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Wunsch des Betreibers, Zustände, die heute nur in Skripten und Köpfen stehen, am Board selbst zu sehen: Credits und Limits der Quellen, die Dauer des Gates. Ein Text je Board, den ein Skript mit dem Recht `bearbeiten` über einen einzigen `PUT` setzt, macht aus jeder Messung der Factory eine Zeile, die jeder Betrachter sieht. Weil derselbe Weg für Menschen über „Bearbeiten“ läuft, braucht es keinen zweiten Pflegeweg. Die Meldung im Ereignisstrom lässt jede offene Sicht nachlesen. So zeigt auch ein Board, das den ganzen Tag an der Wand hängt, den Stand von vor einer Sekunde und nicht den vom Morgen. Der Hebel liegt am Board und nicht in einem eigenen Dashboard: Dort schauen Menschen und Agenten ohnehin hin. Der gemeinsame Strom, der dabei entsteht, ist derselbe, den I0070 für die Karten braucht. Nichts davon wird später weggeworfen.

## Missing-Docs

- Verhalten von `EventSource` beim Wiederverbinden über HTTP/2 hinter Kestrel ist in der Probe nur mit `HttpClient` belegt (ADR-0030, Grenze der Probe).
- Gestellte Uhr im Kindprozess der Akzeptanztests: Es gibt noch keinen Weg, `TimeProvider` im echten Programm von außen zu stellen. Bis dahin prüft der Integrationstest den Takt.

## Notizen

**Schnitt (Entscheidung planer, Karte #176)**: Es gibt zwei Interactions und eine Anforderung.

| Option | Vorteil | Schwäche |
|---|---|---|
| **A: zwei Interactions, eine Anforderung (gewählt)** | I0176 trägt ohne Live (Muster „Qualität später“); I0070 kann auf I0178 zeigen; eine Karte, ein Dokument, etwa zehn Kriterien | zwei Arbeitspakete teilen ein Requirement |
| B: zwei Interactions, je eine Anforderung (R00022, R00023) | je Arbeitspaket ein Dokument | doppelte Pflichtabschnitte für eine Karte, die als Ganzes gebaut und abgenommen wird |
| C: eine Interaction | ein Knoten | 18 Bubbles; der Strom-Kern, den I0070 braucht, hätte keinen eigenen Knoten |
| D: drei Interactions (Strom-Kern ohne Info getrennt) | Strom für sich prüfbar | „Strom ohne Meldung“ hat keinen Nutzer, das wäre ein Schnitt nach Schichten |

**Verworfene Alternativen** (Technik, ADR-0030): Text am `Board` (Einstellung und Inhalt an derselben Zeile), Text als Ereignis (widerspricht „keine Historie“), Markdig auf dem Server, Bibliotheken im Browser, Polling, ein eigener Strom nur für den Info-Bereich, Lage je Board auf dem Server, `version` als Pflicht und eine Sperre. Die Gründe stehen in der ADR.

**Bewusst außerhalb**: Key-Weg für Agenten (I0031, Prüfpunkt dort), Einstellung der Stromgrenze (I0047), Anzeige des Abrisses (I0071), Lage je Benutzer (I0163), Karten-Meldungen in den Sichten (I0070).
