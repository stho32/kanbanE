---
id: R00064
status: Neu
datum: 2026-12-03
---

# R00064: Info-Text per Tastatur lesen, Fokus beim Live-Neuzeichnen halten

## Beschreibung

Wer den Info-Text eines Boards per Tastatur liest, erreicht breite Tabellen und Codeblöcke mit Tab und scrollt sie mit den Pfeiltasten; ein Link in einer breiten Tabelle verbreitert die Seite nicht mehr; und setzt ein Skript den Info-Text, während der Fokus darin liegt, bleibt er am unveränderten Link und fällt nie auf das Seitenende (`BODY`). Damit hat der Info-Bereich dieselben drei Eigenschaften wie die Beschreibung im Aufgabenfenster (Nacharbeit #102), gebaut aus einem gemeinsamen Baustein für beide Orte.

Diese Anforderung deckt die Befundkarte #210 ab (Herkunft: Nacharbeit #102, 102-entwickler-2). Sie enthält **keine Server-Änderung, keine Migration und keine neue HTML-Senke**.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (vollständig per Tastatur, barrierefrei, auf Desktop, Tablet und Handy).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- „Info-Text“ (ein Text je Board, mit letztem Bearbeiter) steht noch nicht im Glossar — offene Frage der WBS (I0176, I0178) an den fachspezialist.

## User Stories

„Entwicklung“ ist ein Board, auf dem `mi` „Mira Imhof“ `bearbeiten` hat und `jb` „Jonas Bauer“ eingeladen ist. Den Info-Text setzt ein Skript über die API (`PUT /api/boards/entwicklung/info`, R00022). „Breiter Info-Text“ heißt in allen Szenarien:

- eine Überschrift `# Limits` und der Link `[Limits](https://example.org/limits)`,
- eine Tabelle mit 20 Spalten („Spalte 1“ … „Spalte 20“) und einer Zeile („Wert1“ … „Wert19“, in der letzten Spalte der Link `[Doku](https://example.org/doku)`),
- ein Codeblock mit einer Zeile aus 200 × „x“.

### US-1

**Breite Inhalte per Tastatur lesen**

Als eingeladener Leser `jb`, der nur mit der Tastatur arbeitet, möchte ich breite Tabellen und Codeblöcke im Info-Text mit Tab erreichen und mit den Pfeiltasten scrollen, damit ich die rechten Spalten und das Zeilenende lesen kann.

**Szenario: Tabelle und Codeblock bei 1280 px**
- **Gegeben** der breite Info-Text auf „Entwicklung“, ein Browser mit 1280 px Breite, der Info-Bereich rechts mit 320 px eingeblendet
- **Wenn** `jb` vom Info-Text aus mit Tab weitergeht
- **Dann** erreicht er nacheinander den Link „Limits“, den Bereich „Tabelle“, den Link „Doku“ und den Bereich „Codeblock“, jeweils mit sichtbarem Fokusring
- **Und** Pfeil rechts auf „Tabelle“ und auf „Codeblock“ scrollt diese waagerecht; die Seite selbst scrollt nicht waagerecht

**Szenario: Codezeile bleibt ganz** (Grenze)
- **Gegeben** der breite Info-Text, 320 px Breite
- **Wenn** `jb` den Info-Bereich einblendet
- **Dann** steht die Codezeile aus 200 Zeichen in einer Zeile und ist in ihrem Bereich scrollbar, nicht umbrochen

**Szenario: Text ohne Tabelle und Code** (Leerfall)
- **Gegeben** der Info-Text besteht nur aus `# Limits` und dem Link „Limits“
- **Wenn** `jb` vom Info-Text aus mit Tab weitergeht
- **Dann** erreicht er den Link „Limits“ und danach das nächste Bedienelement nach dem Info-Text — keinen weiteren Halt im Text

### US-2

**Ein Link in einer breiten Tabelle verbreitert die Seite nicht**

Als `mi`, die das Board auf dem Telefon und am Desktop mit eingeblendetem Info-Bereich nutzt, möchte ich, dass ein Link in einer breiten Tabelle die Seite nicht seitlich verschiebbar macht, damit Board und Kopfzeile an ihrem Platz bleiben.

**Szenario: 320 px und 1280 px**
- **Gegeben** der breite Info-Text (Link „Doku“ in der letzten Spalte)
- **Wenn** `mi` den Info-Bereich bei 320 px (Lage unten) und bei 1280 px (Lage rechts, 320 px) einblendet und die Tabelle bis ans rechte Ende scrollt
- **Dann** ist die Seite vorher und nachher nicht waagerecht scrollbar (Breite des Dokuments = Breite des Fensters)
- **Und** der Link heißt für Hilfstechnik weiterhin „Doku (öffnet in einem neuen Tab)“

### US-3

**Fokus bleibt beim Live-Neuzeichnen**

Als `jb`, der den Info-Text per Tastatur liest, während ein Skript ihn aktualisiert, möchte ich, dass mein Fokus an der Stelle bleibt, an der ich war, damit ich nicht vom Seitenanfang neu tabben muss.

**Szenario: Link bleibt**
- **Gegeben** der breite Info-Text ist eingeblendet und `jb` hat per Tab den Link „Limits“ fokussiert
- **Wenn** ein Skript den Info-Text setzt, in dem der Link „Limits“ unverändert steht und darunter ein neuer Absatz „Stand 3.12.“
- **Dann** steht der neue Absatz da, und der Fokus liegt sichtbar am Link „Limits“

**Szenario: Link fällt weg** (Fehlerpfad)
- **Gegeben** `jb` hat den Link „Limits“ fokussiert
- **Wenn** ein Skript einen Info-Text ohne diesen Link setzt
- **Dann** liegt der Fokus sichtbar auf dem Info-Text, nicht auf dem Seitenende

**Szenario: Fokus außerhalb des Info-Bereichs**
- **Gegeben** `jb` hat den Knopf „Info“ fokussiert, der Bereich ist eingeblendet
- **Wenn** ein Skript den Info-Text setzt
- **Dann** bleibt der Fokus am Knopf „Info“

## Funktionale Anforderungen

- Jede Tabelle und jeder Codeblock des Info-Texts ist ein benannter Bereich („Tabelle“, „Codeblock“) mit eigenem Tab-Halt und eigener waagerechter Scrollfläche; Codezeilen werden nicht umbrochen.
- Nichts im Info-Text macht die Seite breiter als das Fenster, auch nicht der unsichtbare Ansagezusatz eines Links.
- Zeichnet der Info-Bereich seinen Lesestand neu (Meldung `info.geaendert`, „Erneut versuchen“), bleibt ein Fokus im Info-Text am Element mit gleichem Inhalt (Art, Adresse, Text, bei Gleichheit das gleiche Vorkommen); fehlt es, liegt er auf dem Info-Text; ein Fokus außerhalb des Info-Texts bleibt, wo er ist.
- Info-Text und Beschreibung nutzen für Hüllen und Fokus denselben Baustein; die Beschreibung verhält sich danach wie bisher, mit einer Ausnahme: bei zwei gleichen Links bleibt der Fokus am selben Vorkommen statt am ersten.

## Nicht-funktionale Anforderungen

- Barrierefreiheit: WCAG 2.1.1 (Tastatur), 2.4.3 (Fokusreihenfolge), 2.4.7 (sichtbarer Fokus, `:focus-visible`, 2 px-Ring aus `kd-tokens.css`), 1.4.10 (Umfließen bei 320 px). Fokusregel PO #101: nie `BODY`, bei Tastaturbedienung sichtbar, nach Mausklick kein Ring erzwungen.
- Sicherheit: keine neue HTML-Senke; die Senke setzt nach dem Rendern nur Attribute (`tabindex`, `role`, `aria-label`). Der Architekturtest `HtmlSenkenTests` (R9) bleibt unverändert grün.

## Akzeptanzkriterien

Alle Kriterien laufen als Browser-Tests (Browser-Eigenes: Tastatur, Fokus, Darstellung; `gemeinsam/regeln.md`, „Interactor je Interaction, E2E nur für den Hot Path“). Jedes war vor dem Bau rot; der heutige Stand steht dahinter.

### Tastatur und Darstellung
- [ ] **K1** Gegeben der breite Info-Text bei 1280 px (Bereich rechts, 320 px), wenn `jb` vom Info-Text aus mit Tab weitergeht, dann erreicht er „Limits“, den Bereich „Tabelle“, „Doku (öffnet in einem neuen Tab)“ und den Bereich „Codeblock“ in dieser Folge, jeweils mit sichtbarem Fokus, und Pfeil rechts scrollt beide Bereiche (waagerechter Versatz > 0); ein Text nur mit `# Limits` und dem Link hat keinen weiteren Halt. *Heute rot: die Tabellenhülle hat keinen Tab-Halt und keinen Namen.*
- [ ] **K2** Gegeben der breite Info-Text bei 320 px, wenn der Bereich eingeblendet ist, dann steht die Codezeile aus 200 Zeichen in einer Zeile (Höhe des Codeblocks = eine Textzeile plus Innenabstand) und ihr Bereich ist waagerecht scrollbar. *Heute rot: die Zeile bricht um (statische Probe: 121 px hoch, nicht scrollbar).* Vorbehaltlich der offenen Frage 1.
- [ ] **K3** Gegeben der breite Info-Text mit dem Link „Doku“ in der letzten von 20 Spalten, wenn der Bereich bei 320 px (unten) und bei 1280 px (rechts, 320 px) eingeblendet ist, dann ist die Breite des Dokuments gleich der Fensterbreite, vor und nach dem Scrollen der Tabelle ans rechte Ende; Positivkontrolle: dieselbe Tabelle ohne Link. *Heute rot: 611 px statt 320 px und 1571 px statt 1280 px; ohne Link 320 bzw. 1280 px (statische Probe).*

### Fokus beim Neuzeichnen
- [ ] **K4** Gegeben `jb` hat per Tab den Link „Limits“ fokussiert, wenn ein Skript den Info-Text mit unverändertem Link und neuem Absatz „Stand 3.12.“ setzt, dann steht „Stand 3.12.“ da und der Fokus liegt mit `:focus-visible` am Link „Limits“; ebenso am Bereich „Tabelle“, wenn er fokussiert war und die Tabelle bleibt; bei zwei gleichen Links „Doku“ am zweiten, wenn der zweite fokussiert war. *Heute rot: Fokus auf `BODY`.*
- [ ] **K5** Gegeben `jb` hat den Link „Limits“ fokussiert, wenn ein Skript einen Info-Text ohne diesen Link setzt, dann liegt der Fokus sichtbar auf dem Info-Text (Bereich „Info-Text“); lag der Fokus am Knopf „Info“ oder auf dem Board, bleibt er dort; in keinem Fall `BODY`. *Heute rot im ersten Teil (`BODY`), grün im zweiten (Bestandskontrolle).*

### Ein Baustein
- [ ] **K6** Gegeben derselbe breite Text als Info-Text von „Entwicklung“ und als Beschreibung der Aufgabe `entwicklung#1`, wenn `mi` beide per Tab durchgeht und der Text in beiden neu gesetzt wird, dann haben beide dieselben Bereiche mit denselben Namen in derselben Folge, die Seite scrollt in beiden nicht waagerecht, und der Fokus bleibt in beiden am selben Vorkommen des unveränderten Links (Ersatzziel: Info-Text bzw. Stift „Beschreibung bearbeiten“). *Heute rot: der Info-Text hat keine Bereiche.*

## Betroffene Verzeichnisstruktur

- Oberfläche: `Source/KanbanE.Web/wwwroot/` — `markdown-senke.js` (Hüllen und Fokusbaustein), `info-bereich.js` (Neuzeichnen mit Fokus), `aufgabe-beschreibung.js` (nutzt den Baustein statt eigener Funktionen), Hüllen-CSS einmal für `.md-text` und `.beschr-lesetext` (heute getrennt in `info-bereich.css` und `aufgabe-beschreibung.css`).
- Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/` neben `BoardInfoImBrowserTests.cs`, Treiber `Treiber/Boardinfo*.cs`; Zuordnung in `Werkzeuge/Testauswahl/zuordnung.toml`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0716–B0719); welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Hüllen in der Senke** (B0716)
   - 1.1 `zeige(ziel, text, stufe)` rendert wie bisher; nach dem Rendern bekommt jede `.md-tab` und jedes `pre` `tabindex="0"`, `role="region"` und den Namen „Tabelle“ bzw. „Codeblock“.
   - 1.2 Wirft der Renderer, steht der Rohtext da und keine Hülle entsteht (wie heute).
   - 1.3 CSS: Hülle `overflow:auto; max-width:100%; position:relative`; Code `white-space:pre; overflow-wrap:normal` (das geerbte `overflow-wrap:anywhere` von `.info-inhalt` bricht sonst um).
2. **Fokusbaustein** (B0717)
   - 2.1 Vor dem Zeichnen: liegt der Fokus im Ziel, Schlüssel = Art, Adresse, Text und Vorkommen unter gleichen Schlüsseln.
   - 2.2 Nach dem Zeichnen: Element mit gleichem Schlüssel fokussieren (`preventScroll`), sonst das Ersatzziel; lag der Fokus außerhalb, nichts tun.
3. **Info-Bereich** (B0718)
   - 3.1 `zeichneInfo` umschließt `markdownSenke.zeige` mit 2.1/2.2, Ersatzziel `#info-inhalt`.
4. **Beschreibung** stellt `macheErreichbar`, `merkeFokus`, `inhaltsschluessel`, `stelleFokusHer` auf den Baustein um (Ersatzziel Stift).

### Grobentwurf

**Einstiegsstellen:** `markdown-senke.js` (die eine Senke, A00083, ADR-0048 Festlegung 6); `info-bereich.js` `zeichneInfo`; `aufgabe-beschreibung.js` `zeichneLesen` und Neuzeichnen bei neuem Stand.

- `kanbanE.markdownSenke.zeige(ziel, text, ueberschriftstufe)` — unverändert in der Signatur; markiert zusätzlich die Hüllen.
- `kanbanE.markdownSenke.merkeFokus(ziel)` → Fokusschlüssel oder `null`.
- `kanbanE.markdownSenke.stelleFokusHer(ziel, fokusschluessel, ersatzziel)` — fokussiert das Element mit gleichem Schlüssel, sonst das Ersatzziel.

Name und Ort sind Vorschlag; ein eigenes Modul ginge auch, braucht aber einen neuen Eintrag in `index.html` (Bauhinweis zu #100).

### Änderungen an bestehenden Teilen
- `aufgabe-beschreibung.js`: `macheErreichbar`, `merkeFokus`, `inhaltsschluessel`, `stelleFokusHer` entfallen zugunsten des Bausteins; Wortlaute „Tabelle“, „Codeblock“ ziehen in die Senke.
- `info-bereich.css`: `.md-text pre` und `.md-tab` bekommen die Hüllenregeln; `aufgabe-beschreibung.css` verweist auf dieselben Regeln, statt sie zu wiederholen.

## Tests

Nach Skill `test-pyramide` und `gemeinsam/regeln.md`:

**Unit:** keiner — Fokus, Tab-Folge und Überlauf sind Browser-Eigenes; der Schlüssel allein wäre ein Test ohne Aussage.
**Integration:** keiner — keine Server-Änderung; der Info-Text wird im Test über den API-Treiber gesetzt (R00022).
**E2E (Browser):** K1–K6, je zuerst rot; Mutanten: ohne `tabindex` (K1, K6), ohne `position:relative` (K3), `pre-wrap` statt `pre` (K2), Herstellen des Fokus aus (K4), Ersatzziel aus (K5), Vorkommen aus (K4, Fall zwei gleiche Links). Bestehende Tests der Beschreibung (`K4_UX1…`, `K7_UX3…` in `BeschreibungImBrowserTests`) bleiben grün.

## Abhängigkeiten
- Abhängig von: R00022 Info-Bereich am Board (I0176, I0178 grün), R00043 Beschreibung lesen und bearbeiten (Muster aus I0102, Code auf main).
- Blockiert: keine.

## Offene Fragen
1. **Codeblock im Info-Text umbrechen oder scrollen?** Heute bricht der Info-Bereich Codezeilen um, die Beschreibung scrollt sie in ihrer Hülle (PO #102, `#beschreibung-breit`). Empfehlung: wie die Beschreibung — ein Baustein, Einrückung bleibt lesbar. Frage an den product-owner; bis zur Antwort gilt die Empfehlung. Entscheidet er für Umbrechen, entfällt K2, und der Codeblock bekommt im Info-Text keinen Tab-Halt (K1, K6 ohne „Codeblock“).

## Manuelle Vorbereitungstätigkeiten
- Keine.

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Nacharbeit #102: dort wurden drei Lücken nur im Abschnitt „Beschreibung“ geschlossen, obwohl der Info-Bereich dieselbe Senke nutzt — eine statische Probe mit den echten CSS- und JS-Dateien zeigt heute die nicht erreichbare Tabellenhülle, eine Seite von 611 statt 320 px und den Fokus auf `BODY` nach dem Neuzeichnen. Wenn die Senke die Hüllen selbst markiert und begrenzt und ein gemeinsamer Fokusbaustein das Neuzeichnen umschließt, dann erreicht ein Tastaturnutzer jede breite Tabelle, die Seite verschiebt sich nicht, und ein Live-Update lässt ihn an seiner Stelle. Der Hebel liegt in der Senke und nicht in den beiden Abschnitten, weil jeder neue Ort mit Markdown (Kommentare, Notizen) sonst die drei Lücken ein drittes Mal mitbringt. Das zahlt auf Zielbild 7 ein: vollständig per Tastatur, barrierefrei, auf dem Handy.

## Missing-Docs
- Verhalten absolut positionierter Elemente in einer Scrollhülle ohne positionierten Vorfahren (Containing Block, Überlauf) — belegt hier nur durch Probe, nicht durch eine Fundstelle der CSS-Spezifikation.

## Notizen

**Optionen**

| | A: Baustein an der Senke (Empfehlung) | B: Muster in `info-bereich.js` kopieren | C: eigenes Modul `markdown-huellen.js` |
|---|---|---|---|
| Wiederholung | keine; ein Ort für beide | zweite Fassung derselben Regel | keine |
| Konflikt mit #100 | keiner (`index.html` unberührt) | keiner | neuer `<script>` in `index.html`, die #100 ebenfalls ändert |
| Risiko | Senke ist Sicherheitsort; nur Attribute, R9 bleibt Wächter | Fassungen laufen auseinander (wie jetzt) | gering |
| Testbarkeit | K6 prüft beide Orte mit derselben Eingabe | K6 deckt das Auseinanderlaufen nur stichprobenhaft | wie A |

**Verworfene Alternativen**
- B: die semantisch gleiche Regel stünde zweimal; genau dieses Auseinanderlaufen hat #210 erzeugt.
- C: gleichwertig zu A, aber mit einer Änderung an `index.html`, die mit #100 kollidiert; nach dem Merge von #100 ohne Nachteil — Wahl des entwicklers.

**Außerhalb des Umfangs**
- Scrollversatz einer Hülle über das Neuzeichnen halten (nach dem Setzen steht die Tabelle wieder links).
- Weitere Orte mit Markdown (Kommentare I0105) — sie bekommen den Baustein, wenn sie gebaut werden.
