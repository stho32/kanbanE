# ADR-0048: Aufgabenfenster — Dialog über dem Board, eine Leseantwort je Aufgabe, PATCH mit freiwilliger Version, Verweise per Primärschlüssel, Meldung je Board

**Status**: Akzeptiert (Entscheidung 8 gilt nach Empfehlung bis zur Antwort des product-owner)
**Datum**: 2026-12-02
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #52)
**Kontext-Anforderung**: — (Karten #52 I0052, #100 I0100, #101 I0101, #102 I0102, #103 I0103 als Gruppe, mit Blick auf #99 I0099, #104 I0104, #105 I0105, #108 I0108, #110 I0110; Auftrag Abschnitte „Aufgabe“, „Aufgabenfenster“, „Inhalt“, „Klassen“, „Anwendungen“, „Identität“, „API“; Vision Zielbild 1, 3, 4, Leitplanken 3, 7, 11, 12)
**Erprobt durch**: — (kein Build im Auftrag; die tragenden Teile stehen auf Bestand mit Probe: Renderer und Version aus [ADR-0030](0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md), Abschnitt „Erprobt“)

## Kontext

Der Betreiber will die Anwendung selbst benutzen, „wenn genug Funktionalität da ist“ (Kommentar an #52, 2026-12-02): die Aufgabe soll mehr tragen als Titel und Zuständige. Belege aus dem Bestand (`main` e4be67d):

- **Aufgabe**: `dbo.Aufgabe` hat nur `Id`, Nummer, `Titel`, Audit-Spalten (`0006_aufgabe.sql`); `AufgabeZustaendige` verweist per Fremdschlüssel auf `Person.Kuerzel`; `AufgabeEreignis` (`Art`, `AufgabeId`, `BoardId NULL`, `AlterWert`, `NeuerWert`) ist nur anhängend, `aufgabe.angelegt` trägt die Zuständigen als Kürzel (`Ereignisse/EreignisRepository.cs:47`). Es gibt keinen Lese- und keinen Änderungsweg für eine einzelne Aufgabe; `POST /api/aufgaben` legt an ([ADR-0016](0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md)).
- **Klassen, Signale, Register** haben ihren fachlichen Schlüssel als Primärschlüssel (`Klassenvorgabe.Schluessel`, `Signal.Schluessel`, `Anwendung.Kuerzel`; `0010`, `0011`, `0013`). Seit 2026-12-02 gilt die Betreiber-Regel (Factory `gemeinsam/gelerntes.md`, „Datenmodell“): Fremdschlüssel und gespeicherte Ereignisinhalte zeigen auf den Surrogat-Primärschlüssel, ein Kürzel ist nur ein eindeutiges, änderbares Attribut.
- **Auftrag zur Klasse**: „Die Aufgabe behält ihren einen Schlüssel; kennt das Board ihn nicht, steht er als Text ohne Farbe auf der Karte“; Klassen gelten je Board, eigene beginnen als Kopie der Vorgabe.
- **Darstellung fremden Textes**: Renderer `markdown.js` ([A00083](../Architektur/A00083-markdown-renderer.md)) mit fester Elementliste, nie `img`, Adressen nur `http(s)`; `innerHTML` nur in `info-bereich.js:116` und einer SVG-Zeile, bewacht von `HtmlSenkenTests` ([X00013](../Architektur/Aspekte/X00013-darstellung-fremden-textes.md)).
- **Live**: ein Verteiler im Prozess, Strom je Board (`GET /api/ereignisse?board=<slug>`), Ereignis als Weckruf ohne Inhalt ([X00012](../Architektur/Aspekte/X00012-live-ereignisse-und-stroeme.md)); `GeschriebenesEreignis` trägt genau eine `BoardId`. Eine Aufgabe kann auf mehreren Boards liegen.
- **Router**: `board-sicht.js` (`bestimmeZiel`) kennt nur `#/` und `#/board/<slug>`; der Dialog „Neue Aufgabe“ ist ein `<dialog>` mit `showModal()` ([A00033](../Architektur/A00033-neue-aufgabe-dialog.md)).
- **Vorbild kanbanD**: `PATCH /api/aufgaben/{nr}` mit Teilfeldern `{titel?, beschreibung?, klasse?, labels?, faellig?, herkunft?, signale?}`; ein unverändert mitgeschickter Wert wird nicht geprüft.

Qualitätsszenarien, die den Schnitt treiben:

1. **Nutzbar früh** — Nach der ersten Karte dieser Gruppe öffnet ein Mensch eine Aufgabe aus dem Board oder über einen weitergegebenen Link und sieht alles, was die Aufgabe heute trägt; jede weitere Karte fügt einen sichtbaren Teil hinzu, ohne das Fenster umzubauen.
2. **Kein stiller Verlust** — Zwei Menschen bearbeiten dieselbe Aufgabe; wer gerade die Beschreibung schreibt, verliert seinen Entwurf weder an ein Ereignis noch an ein 409; ein Agent, der nur ein Feld setzen will, braucht keine Vorkenntnis.
3. **Fremdtext** — Beschreibung, Titel, Labels und Herkunft eines Agenten führen in keinem Browser Code aus und laden nichts nach.
4. **Integrität und Nachvollziehbarkeit** — Jede Änderung ist eine Transaktion mit genau einer Historienzeile je geändertem Feld, die Person und Zeitpunkt nennt; eine Umbenennung von Kürzel oder Schlüssel ändert keinen Verlaufseintrag.
5. **Antwortzeit** — Lesen und Ändern einer Aufgabe im 95. Perzentil unter 300 ms (Leitplanke 12); die Boardsicht bleibt mit Klasse, Labels, Fälligkeit und Herkunft auf den Karten ohne Abfrage je Karte.

## Optionen

### Entscheidung 1: Form und Adresse des Fensters

**A: Modaler `<dialog>` über dem Board, Adresse `#/board/<slug>/aufgabe/<guid>`; auf schmalen Bildschirmen Vollbild.** Vorteile: genau die Auftragsform („Fenster über dem Board“, Link weitergebbar); dasselbe Bauteil wie der Dialog „Neue Aufgabe“; Fokusfalle und Esc gibt `<dialog>` her; das Board darunter bleibt geladen, sein Strom offen. Schwäche: das Board ist hinter dem Fenster nicht bedienbar.
**B: Seitenleiste neben dem Board (nicht modal).** Vorteil: Board und Aufgabe gleichzeitig bedienbar. Schwäche: bei 360 px bleibt kein Board übrig; zwei aktive Bereiche verdoppeln die Fokusführung (Barrierefreiheit im Auftrag); der Auftrag sagt „über dem Board“.
**C: Eigene Seite `#/aufgabe/<guid>` statt des Boards.** Vorteil: unabhängig vom Board, einfachster Router. Schwäche: verlässt das Board, Strom und Lage gehen verloren; widerspricht der Auftragsadresse.

### Entscheidung 2: Lesen

**A: Eine Antwort je Aufgabe `GET /api/aufgaben/{guid}` mit allen eigenen Feldern, der Beschreibung als Rohtext, den für den Aufrufer sichtbaren Boards samt Spalte, `version` und der Liste `ansichten`.** Vorteile: ein Aufruf öffnet das Fenster (300 ms), Agenten lesen dasselbe Objekt („ein Objekt kommt direkt“); die Regel, welche Ansichten erscheinen, steht einmal im Interactor. Schwäche: die Antwort wächst mit jeder Folgekarte; die Beschreibung (bis 80 KB) kommt auch, wenn nur der Kopf gebraucht wird.
**B: Kopf und Teile getrennt (`…/beschreibung`, `…/teilaufgaben` …).** Vorteil: kleine Antworten. Schwäche: das Fenster braucht vier bis sechs Aufrufe zum Öffnen; mehrere Stände, die nicht zusammenpassen.
**C: Fenster aus der Kartenseite des Boards füllen.** Vorteil: kein neuer Weg. Schwäche: ein Link ohne geladenes Board öffnet nichts; Agenten haben kein Einzelobjekt.

### Entscheidung 3: Schreiben

**A: `PATCH /api/aufgaben/{guid}` mit Teilfeldern `{titel?, beschreibung?, klasse?, labels?, faellig?, version?}` (fehlend = bleibt, `null` = entfernen bei optionalen Feldern); die Spalte über den bestehenden Weg `POST /api/boards/{slug}/bewegen`; Mengen, die mehrere Handelnde unabhängig ändern (Zuständige, Signale, Herkunft), über Elementwege `PUT`/`DELETE /api/aufgaben/{guid}/<menge>/<element>`.** Vorteile: ein Weg für alle Felder einer Person, mehrere Felder in einer Transaktion (Schnelleingabe, Übernahme aus kanbanD); Elementwege sind wiederholbar und kennen kein Lesen-Ändern-Schreiben-Rennen zwischen zwei Agenten; der Platz bleibt beim Topic, das ihn besitzt ([A00055](../Architektur/A00055-karte-bewegen.md)). Schwäche: zwei Formen nebeneinander; Labels als ganze Liste im PATCH haben das Rennen doch (hingenommen: die Version schützt den Menschen).
**B: Ein Weg je Feld (`PUT …/titel`, `PUT …/beschreibung` …).** Vorteil: Grenzen und Rechte je Weg einzeln. Schwäche: viele Wege; mehrere Felder nicht atomar.
**C: `PUT /api/aufgaben/{guid}` ersetzt das Ganze.** Vorteil: eine Form. Schwäche: jeder Schreiber muss erst lesen; wächst mit jeder Folgekarte; ein Agent überschreibt Felder, die er nicht kennt.

### Entscheidung 4: Gleichzeitiges Bearbeiten

**A: `Aufgabe.Version`, freiwillig im PATCH — mit Version Prüfung (409 `aufgabe.veraltet`), ohne Version gewinnt der letzte; die Oberfläche schickt sie immer, liest bei 409 nach und wiederholt ohne Rückfrage, wenn ihr Feld seit dem Beginn des Entwurfs unverändert ist; sonst bleibt der Entwurf mit „Meine Fassung speichern“.** Vorteile: dieselbe Regel wie der Info-Bereich (ADR-0030, Entscheidung 9, geprobt); eine atomare `UPDATE … WHERE Version = @v` ohne Sperre; falsche Konflikte (anderes Feld geändert) kosten nur einen Leseaufruf. Schwäche: ein Skript ohne Version überschreibt still.
**B: Vergleich je Feld (`{titel: {vorher, nachher}}`).** Vorteil: nie ein falscher Konflikt. Schwäche: eigenwillige API, die Beschreibung doppelt im Körper (bis 160 KB).
**C: Letzter gewinnt ohne Prüfung.** Vorteil: am einfachsten. Schwäche: verletzt Szenario 2.
**D: Sperre beim Öffnen des Stifts.** Vorteil: kein Konflikt. Schwäche: verwaiste Sperren, Agenten blockiert; Reservierung ist ein anderes Ding (I0037).

### Entscheidung 5: Verweise auf Klasse, Anwendung und Person

**A: Jeder Verweis zeigt auf einen Surrogat-Primärschlüssel; die Klasse bekommt eine instanzweite Identität `dbo.Klasse (Id, Schluessel)`, auf die Vorgabe, künftige Board-Klassen und `Aufgabe.KlasseId` zeigen; `Anwendung` und `Signal` bekommen eine `Id`; Labels bleiben Werte (Text), weil sie auf nichts verweisen.** Vorteile: erfüllt die Betreiber-Regel; der Auftrag bleibt erfüllt — die Aufgabe behält ihre eine Klasse, auch wenn ein Board oder die Vorgabe sie nicht (mehr) führt (Text ohne Farbe aus der Identität); eine spätere Umbenennung eines Schlüssels ändert keinen Verlaufseintrag. Schwäche: eine Tabelle mehr; Identitätszeilen werden nie gelöscht.
**B: Schlüssel als Wert an der Aufgabe (`Aufgabe.Klasse VARCHAR(24)`, `Herkunft (Kuerzel, Verweis)`).** Vorteil: wörtlich die Auftragsformulierung, kein Umbau der Vorgabe. Schwäche: verletzt die Betreiber-Regel; eine Umbenennung verlangt das Umschreiben aller Aufgaben und lässt den Verlauf auf einen Schlüssel zeigen, den es nicht mehr gibt.
**C: `Aufgabe.KlassenvorgabeId` auf eine Zeile der Vorgabe.** Vorteil: keine neue Tabelle. Schwäche: bricht mit eigenen Board-Klassen (Kopien sind andere Zeilen) und mit dem Entfernen aus der Vorgabe.

### Entscheidung 6: Beschreibung

**A: Eigene Tabelle `dbo.AufgabeBeschreibung (AufgabeId PK/FK, Text NVARCHAR(MAX))`, höchstens 20 000 Unicode-Codepunkte, Zeilenenden `\n`, kein U+0000, keine unpaarigen Ersatzzeichen; Körper des PATCH-Wegs höchstens 256 KiB; Darstellung nur über den vorhandenen Renderer durch eine einzige Senke.** Vorteile: die Kartenseiten des Boards lesen `Aufgabe` ohne breite Zeilen (Szenario 5); die Grenze trägt eine Kartenbeschreibung der Factory mit Kriterien und Kontext (Info-Text: 10 000); 20 000 Codepunkte als `\uXXXX\uXXXX` maskiert sind 240 000 Byte und passen unter 262 144; kein Fremdcode, Belegliste und Wächter schon da. Schwäche: ein Verbund mehr beim Lesen einer Aufgabe; der Renderer kann kein vollständiges GFM (hingenommen wie in ADR-0030).
**B: Spalte `Aufgabe.Beschreibung`.** Vorteil: kein Verbund. Schwäche: Zeilen bis 8 000 Byte liegen im gruppierten Index und verbreitern jede Kartenseite.
**C: Rendern auf dem Server (Markdig).** Vorteil: ein Ort für Browser und API. Schwäche: neues Fremdpaket, verworfen schon in ADR-0030, Entscheidung 4.

### Entscheidung 7: Historie und Live

**A: Je geändertem Feld genau eine Zeile `AufgabeEreignis` (`Art` `aufgabe.titel`, `aufgabe.beschreibung`, `aufgabe.klasse`, `aufgabe.labels`, `aufgabe.faellig`; `BoardId NULL`), Werte als JSON mit Primärschlüsseln (Klasse als `klasseId`, später Person als `personId`, Herkunft als `anwendungId` + Verweis); bei der Beschreibung nur der volle neue Text (`AlterWert NULL`, der alte ist der Vorgänger); unverändert mitgeschickte Werte schreiben nichts. Nach dem Commit je Board, auf dem die Aufgabe liegt, genau eine Meldung `aufgabe.geaendert` (Weckruf mit `aufgabe`, ohne Inhalt).** Vorteile: der Verlauf (I0113) zeigt je Feld alt und neu; die Beschreibung wird nur einmal gespeichert; jede offene Sicht jedes Boards der Aufgabe erfährt die Änderung, ohne dass der Verteiler Aufgaben kennt. Schwäche: eine Aufgabe auf 20 Boards erzeugt 20 Meldungen; eine Aufgabe ohne Board meldet nichts (bis I0159).
**B: Eine Zeile je PATCH mit allen Feldern.** Vorteil: weniger Zeilen. Schwäche: der Verlauf muss Felder wieder auseinandernehmen; Filter „wer hat die Klasse gesetzt“ wird teuer.
**C: Eigener Strom je Aufgabe (`/api/ereignisse?aufgabe=<guid>`).** Vorteil: das Fenster bekommt nur seine Aufgabe. Schwäche: ein zweiter Strom je Betrachter (Grenze 10 je Benutzer, X00012); die Karte auf dem Board erfährt nichts.

### Entscheidung 8: Wer darf

**A: Lesen, wer mindestens ein Board der Aufgabe sieht (Superadmin immer); Ändern, wer auf mindestens einem Board der Aufgabe `bearbeiten` hat. Nicht sichtbar → 404 wie unbekannt, sichtbar ohne Bearbeitungsrecht → 403; die Antwort nennt nur sichtbare Boards.** Vorteile: folgt „keine Rechte unterhalb eines Boards“ und der bestehenden Antwortregel (PO #49); wer an einer Aufgabe arbeitet, kann sie pflegen, auch wenn sie zusätzlich auf einem fremden Board liegt. Schwäche: ein Bearbeiter von „A“ ändert den Titel, den „B“ zeigt, auf dem er nur eingeladen ist.
**B: Ändern nur mit `bearbeiten` auf allen Boards der Aufgabe.** Vorteil: strengste Lesart. Schwäche: eine Aufgabe auf einem zusätzlichen Board wird für alle Bearbeiter unveränderlich.
**C: Das Board der Adresse entscheidet.** Vorteil: anschaulich. Schwäche: Agenten haben keine Adresse; dieselbe Aufgabe hätte je Link andere Rechte.

## Entscheidung

1-A, 2-A, 3-A, 4-A, 5-A, 6-A, 7-A, 8-A. Festlegungen:

1. **Adresse und Router.** `#/board/<slug>/aufgabe/<guid>` (GUID, nicht Nummer: Links zwischen Aufgaben nutzen die GUID, Auftrag „Nummernkreise“). Der Router in `board-sicht.js` erkennt den Zusatz; wechselt nur er, lädt das Board nicht neu und der Strom bleibt. Schließen (Esc, ✕) geht zu `#/board/<slug>` und gibt den Fokus an die Karte zurück. Eine Adresse mit ungültiger GUID ist „Seite nicht gefunden“ ohne API-Aufruf. Geöffnet wird per Klick auf die Karte unterhalb der Zugschwelle ([A00057](../Architektur/A00057-karte-ziehen.md)) oder Enter auf der fokussierten Karte. Die Ansicht steht nicht in der Adresse; das Fenster öffnet in „Inhalt“. `#/aufgaben/aufgabe/<guid>` (Aufgabe ohne Board) kommt mit der Aufgabenliste (I0128).
2. **Leseantwort** `GET /api/aufgaben/{guid}` → `200 {id, nummer: {kreis, nummer, anzeige}, titel, beschreibung, klasse: {schluessel} | null, labels, faellig: "JJJJ-MM-TT" | null, herkunft: [{anwendung, verweis}], zustaendige: [{kuerzel, name}], boards: [{slug, titel, spalte: {id, name}}], version, angelegtAm, geaendertAm, geaendertVon, ansichten: ["inhalt", "zeiten", "details", "verlauf"]}` mit `Cache-Control: no-store`; Felder erscheinen mit der Karte, die sie baut. `400 aufgabe.ungueltig` (keine GUID), `401`, `404 aufgabe.nicht-gefunden` byte-gleich für unbekannt und nicht sichtbar. `ansichten` rechnet der Interactor (Kosten, Commits, Läufe nur mit Daten); das Menü des Fensters zeigt genau diese Liste.
3. **PATCH** `PATCH /api/aufgaben/{guid}` mit `application/json`, unbekanntes Feld → `400 anfrage.ungueltig`; Codes `titel.ungueltig`, `beschreibung.ungueltig`, `beschreibung.zu-lang`, `klasse.unbekannt` (kein Board der Aufgabe führt den Schlüssel; ein unverändert mitgeschickter Wert wird nicht geprüft), `labels.ungueltig`, `faellig.ungueltig`, `version.ungueltig`; `403 recht.fehlt`, `404 aufgabe.nicht-gefunden`, `409 aufgabe.veraltet` ohne Inhalt, `413 anfrage.zu-gross` vor dem Puffern (256 KiB, Content-Length und chunked; je Weg übergeben, nicht im Helfer angehoben), `415`. Antwort `200` mit der Leseantwort. Formregeln: Titel wie beim Anlegen (1–200 Codepunkte, ohne Steuerzeichen); Labels höchstens 20, je 1–50 Codepunkte, getrimmt, ohne Steuerzeichen und Zeilenumbruch, doppelte (ohne Groß-/Kleinschreibung) zusammengefasst, Reihenfolge der Eingabe; Fälligkeit ein Datum ohne Uhrzeit. Die handelnde Person kommt aus `AngemeldeterBenutzer` (`BenutzerId`, `PersonId`); `X-KanbanE-Wer` (I0032) kommt ohne Änderung an diesem Weg hinzu.
4. **Version.** `Aufgabe.Version INT NOT NULL DEFAULT 1`; jede Änderung der eigenen Daten der Aufgabe erhöht sie samt `GeaendertAm`/`GeaendertVonBenutzerId` — PATCH und die Elementwege (Zuständige, Signale, Herkunft); nicht der Platz (Bewegen) und nicht Teilaufgaben, Kommentare, Zeiten, Anhänge (eigene Ressourcen). Ein PATCH ohne Änderung erhöht nichts.
5. **Schlüssel.** `dbo.Klasse (Id INT IDENTITY PK, Schluessel VARCHAR(24) BIN2 UNIQUE)` gehört dem Topic Klassen ([A00088](../Architektur/A00088-klassen-vorgabe.md)); die Migration von I0101 legt je vorhandenem Vorgabeschlüssel eine Identität an und hängt `Klassenvorgabe.KlasseId` daran; `Aufgabe.KlasseId INT NULL` mit Fremdschlüssel auf `Klasse.Id`. Die Karte zeigt den Schlüssel in der Farbe der für ihr Board wirksamen Klasse, sonst als Text ohne Farbe. `Anwendung.Id` (I0108) und `Signal.Id` (I0110) entstehen mit ihrer Karte; `AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)`, `AufgabeSignal (AufgabeId, SignalId)`. `AufgabeLabel (AufgabeId, Label NVARCHAR(100) CI, PK (AufgabeId, Label))` mit Index `(Label, AufgabeId)` für den Filter.
6. **Beschreibung.** Tabelle wie 6-A, `CHECK (DATALENGTH(Text) <= 80000)`; eine Zeile erst ab der ersten nicht leeren Beschreibung, leer heißt Zeile entfernt. Die Oberfläche setzt Renderer-Ausgabe nur über eine Senke (eine Funktion in einer Datei, die auch der Info-Bereich benutzt); der Architekturtest der HTML-Senken nennt danach genau diese Stelle und die SVG-Zeile.
7. **Live.** Die Integration liest im selben Lauf die Boards der Aufgabe (`Platz`) und meldet nach dem Commit je Board einmal `aufgabe.geaendert`. Das Fenster liest bei einer Meldung zu seiner Aufgabe nach und überschreibt nie einen offenen Entwurf (Hinweis „geändert“); die eigene Sicht liest nach einem eigenen 200 die Spalte der Karte neu; andere Sichten folgen mit I0070.
8. **Speichern je Feld.** Jedes Feld im Fenster wird einzeln bearbeitet: Enter (Beschreibung Strg+Enter) oder „Speichern“ sendet nur dieses Feld, Esc verwirft den Entwurf, eine abgewiesene Eingabe bleibt mit Meldung stehen (Auftrag „Aufgabenfenster“).
9. **Fenster als Rahmen mit Ansichten.** `aufgabe-fenster.js` besitzt Dialog, Kopf, Kopfmenü, Ansichtsmenü, Laden, Fehler und Adresse; jede Ansicht und jeder Abschnitt von „Inhalt“ (Beschreibung, Felder, Teilaufgaben, Kommentare …) ist ein eigenes Modul, das sich beim Rahmen anmeldet — Folgekarten fügen ein Modul hinzu, statt den Rahmen zu ändern.

## Begründung

Was überwiegt: das Fenster ist die Auftragsform, ein Aufruf öffnet es, und alle Schreibregeln (Version, Grenzen, Historie, Meldung) entstehen einmal im Topic Aufgaben und gelten für Mensch und Agent gleich. Die Verweise per Primärschlüssel kosten jetzt eine Identitätstabelle für Klassen; später ersparen sie das Umschreiben von Aufgaben und lassen den Verlauf gültig, wenn ein Schlüssel umbenannt wird.

Was ich bewusst in Kauf nehme:

- Ein Skript ohne `version` überschreibt still (wie beim Info-Text) — wer das nicht will, schickt die Version.
- Labels als ganze Liste im PATCH: zwei Agenten, die gleichzeitig je ein Label setzen, können einander überschreiben.
- Die Leseantwort wächst mit jeder Folgekarte; wird sie messbar langsam, trennt eine neue ADR Teile ab.
- Eine Aufgabe auf vielen Boards erzeugt je Änderung so viele Meldungen wie Boards.
- Ein Bearbeiter eines Boards ändert Titel und Beschreibung auch für ein Board, auf dem er nur eingeladen ist (Entscheidung 8; Frage an den product-owner).

## Konsequenzen

- Neue Bausteine: [A00098 Aufgabe lesen](../Architektur/A00098-aufgabe-lesen.md), [A00099 Aufgabe ändern](../Architektur/A00099-aufgabe-aendern.md), [A00100 Aufgabenfenster der Oberfläche](../Architektur/A00100-aufgabenfenster-der-oberflaeche.md); geändert: A00031, A00026, A00030, A00083, A00088, X00012, X00013.
- Migrationen entstehen je Karte mit der nächsten freien Nummer zum Bauzeitpunkt (heute `0014` auf `karte/87`).
- **Durchsetzung** (Makro): (a) Architekturtest über das Schema: jeder Fremdschlüssel zeigt auf den Primärschlüssel der Zieltabelle (`sys.foreign_keys` gegen `sys.key_constraints`, Mutant: Fremdschlüssel auf `Person.Kuerzel` → rot; der Bestand `FK_AufgabeZustaendige_Person` ist die bekannte Abweichung, bis die Umbaukarte ihn ablöst); (b) `HtmlSenkenTests` mit der einen Senke; (c) Zähler am Meldeort: je geänderter Aufgabe genau ein `MeldenAsync` je Board, je 400/403/404/409/413 und je unverändertem Wert keiner; (d) Review-Punkt des architektur-reviewer bei jedem neuen Feld der Aufgabe: Wert oder Verweis per Primärschlüssel, Historienzeile, Version.

## Offene Fragen

1. **Schreibrecht** (product-owner): `bearbeiten` auf mindestens einem Board der Aufgabe (Empfehlung, Entscheidung 8-A) oder auf allen? Bis zur Antwort gilt die Empfehlung.
2. **Umbenennen von Schlüsseln und Kürzeln** (Betreiber-Regel 2026-12-02): die Pflegemasken für Klassen, Signale, Register und Personen nennen vorher die Folgen (Zahl der Aufgaben, gespeicherte Filter, Agenten-Köpfe) — eigene Karten, nicht Teil dieser Gruppe.

## Folgeentscheidungen / Aufgaben

- [ ] Umbaukarte „Verweise per Primärschlüssel im Bestand“: `AufgabeZustaendige` auf `PersonId`, neue `aufgabe.angelegt` mit `personId` (alte Zeilen bleiben, der Leser kennt beide Formen) — vor I0106.
- [ ] Schema-Architekturtest aus „Durchsetzung“ (a).
- [ ] `#/aufgaben/aufgabe/<guid>` mit I0128.
