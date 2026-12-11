# ADR-0076: Spalte zusammenklappen — Betrachterzustand je Gerät und Board nach Spalten-Id im Browserspeicher hinter einer Zugriffsstelle, ein Schalter im Spaltenkopf, der Streifen ist der Aufklapper, kein Ablageziel

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Karte #60, Lauf 60-architekt-1)
**Kontext-Anforderung**: — (WBS I0060 Spalte zusammenklappen, D0007; kein Requirement)
**Erprobt durch**: — (Bestand am Quelltext von `karte/60` = `main` f6ba751d gelesen; nichts gebaut; Mechanik ist je Bubble im Test prüfbar)
**Ergänzt**: ADR-0030 (Lage je Betrachter), ADR-0060 (Entscheidung 5: Betrachterzustand bleibt je Gerät, Server-Variante wäre eine eigene Interaction mit Kindtabelle), ADR-0075 (Spaltenmenü: Eingeladene sehen kein Menü)

## Kontext

Fertig-Kriterium I0060: „Gegeben eine Spalte mit 7 Karten, wenn sie zusammengeklappt wird, dann steht sie als Streifen mit gedrehtem Namen und der Zahl 7, und nach dem Neuladen bleibt sie zugeklappt.“

Bestand (gelesen):

- Spalte = `section.bahn[data-spalte=<Id>]` mit `div.bahn-kopf` (Titel `h2`, „+“ nur für `recht !== "eingeladen"`, Menüknopf nur mit Recht) und `ul.karten` (`board-sicht.js` `baueBahn`, `baueKopf`; `spalten-menue.js`). Eine Bahn wird bei jeder Änderung als Ganzes neu gebaut (`ersetzeBahn`), der Fokus über `merkeFokusInDerBahn`/`stelleFokusWiederHer` gehalten.
- Die Zahl im Kopf (`spalte.anzahl`) kommt aus jeder Lesung der Spalte (Board, `…/spalten/{id}/karten`); Live-Ereignisse lösen `liesSpalte` aus (`beiFremdemZug`, `beiAufgabenaenderung`). Eine Lesung hält Zahl und erste Seite im Modell, unabhängig vom Zeichnen.
- Betrachterzustand liegt im Haus je Gerät im Browser: `kanbanE.info.<slug>` (`info-lage.js`, `Infolage`, ADR-0030: Länge vor `JSON.parse` prüfen, Müll → Vorgabe) und `kanbanE.teilaufgaben.ausgeblendet`. ADR-0060 Entscheidung 5 und die Antwort des PO auf Frage 1 haben beides ausdrücklich je Gerät gelassen; wer es je Benutzer will, bekommt „eine eigene Interaction mit eigener Tabelle je Board hinter den bestehenden Zugriffsfunktionen“.
- `dbo.Benutzervorliebe` (A00107) ist eine Zeile je Benutzer mit typisierten Spalten, „nie ein Schlüssel-Wert-Raum“; Spaltenzustände je Board wären eine Kindtabelle.
- Ziehen: `listeAmPunkt` liefert `bahn.querySelector(".karten")`; ohne Liste ist die Einfügestelle `null`, es gibt keine Marke (`karte-ziehen.js` `liesEinfuegestelle`).
- Spaltenmenü (ADR-0075): Eingeladene sehen keinen Menüknopf, ein Eintrag „Spalte zuklappen“ im Menü würde das ändern.
- Handy (I0073, rot): Zielgröße `--kd-ziel` (44 px bei grobem Zeiger, 48 px in den 360-px-Artboards); das Handy-Layout ist noch nicht entschieden.

Qualitätsszenarien:

1. **Wieder da nach Neuladen** — `mi` klappt „Erledigt“ (7 Karten) zu, lädt neu: sie bleibt ein Streifen mit „7“, ohne Flackern im offenen Zustand.
2. **Zahl lebt** — ein anderer legt eine Karte in die zugeklappte Spalte: die Zahl im Streifen steigt innerhalb der üblichen Live-Zeit, ohne Ansage und ohne dass sich die Spalte öffnet.
3. **Ohne Maus bedienbar** — Tastatur und Bildschirmleser schalten um und wissen Zustand und Zahl; der Fokus geht beim Umschalten nie auf `body`.
4. **Schwach beschädigter Speicher** — ein leerer, riesiger oder verfälschter Eintrag im Browserspeicher zeigt alle Spalten offen, nie einen Fehler.

## Optionen

### Entscheidung 1 — Wo liegt „zugeklappt“

| Option | Stärke | Schwäche |
|---|---|---|
| A Browserspeicher je Gerät und Board (`kanbanE.spalten.<slug>`, Spalten-Ids), hinter einer Zugriffsstelle `Spaltenlage` | Nach dem Muster von Infolage/ADR-0030, ADR-0060 Entscheidung 5 und PO-Frage 1; kein Server-Weg, keine Migration, keine Angriffsmatrix; erfüllt „bleibt nach Neuladen zu“; ein Streifen zeigt sofort, ohne Antwort abzuwarten | Anderes Gerät oder anderer Browser derselben Person sieht die Spalte offen („Warum sieht mein Tablet das anders?“); Speicher löschen setzt zurück |
| B Server je Benutzer und Board (Kindtabelle `Benutzer × Spalte`, `GET`/`PUT`) | Gleich an jedem Gerät | Neue Tabelle, Weg, Recht (auch Eingeladene schreiben), Angriffsmatrix, Aufräumen beim Entfernen von Spalte oder Board, erstes Zeichnen wartet auf den Server oder flackert; Gegenläufer zu ADR-0060 Entscheidung 5 ohne neuen Anlass |
| C Server je Board für alle (Spalteneinstellung aus I0076) | Ein Ort | Falsch geschnitten: Zuklappen ist Sicht des Betrachters, nicht Eigenschaft des Boards; ein Mensch würde Spalten für alle zuklappen; verlangt Recht `bearbeiten` |
| D Zustand nur im Arbeitsspeicher der Sicht | Billigste | Verfehlt das Fertig-Kriterium („nach dem Neuladen“) |

Gewählt: **A**. Akzeptierte Schwäche: die Lage ist an das Gerät gebunden, wie Info-Lage und Ausblenden erledigter Teilaufgaben. Kippt das (PO will je Benutzer), ist B eine eigene Interaction mit Kindtabelle; umzustellen ist allein `Spaltenlage` (Entscheidung 2).

### Entscheidung 2 — Form und Zugriffsstelle

- Eine Stelle `kanbanE.spaltenlage` (`spaltenlage.js`, wie `info-lage.js`): `lade(slug, spaltenIds)` → Menge zugeklappter Ids, `setze(slug, spalteId, zu)` → schreibt.
- Schlüssel `kanbanE.spalten.<slug>`, Wert `{ "zu": [<Spalten-Id>, …] }`. Verweis **per Primärschlüssel (Spalten-Id), nie per Name**, weil Spalten umbenannt werden und ihre Identität behalten (I0075).
- Lesen ist defensiv: Länge vor `JSON.parse` (höchstens 2048 Zeichen), Typprüfung, nur ganze positive Zahlen, höchstens 100 Einträge, nur Ids, die das Board zeigt (fremde und entfernte Spalten werden verworfen und beim nächsten Schreiben nicht mehr gespeichert); Speicher gesperrt oder voll → die Lage gilt für die offene Sicht, kein Fehler.
- Lesen geschieht beim Aufbau der Boardsicht (`zeigeBoard`), nicht beim Zeichnen jeder Bahn; die Sicht hält die Menge im Modell, das Neuzeichnen einer Bahn (`ersetzeBahn`) liest daraus.
- Ein anderer Tab folgt über das `storage`-Ereignis (Sollte, wie die Vorlieben).

### Entscheidung 3 — Auslöser

| Option | Stärke | Schwäche |
|---|---|---|
| A Ein Schalter im Spaltenkopf, im offenen Zustand neben „+“ und Menü, im zugeklappten Zustand ist der ganze Streifen dieser Schalter | Für alle Rechte, auch Eingeladene (Betrachterzustand braucht kein Recht); ein Ziel, ein Tabstopp; Disclosure-Muster mit `aria-expanded` | Ein Knopf mehr im ohnehin vollen Kopf (Artboard) |
| B Eintrag „Spalte zuklappen“ im Spaltenmenü | Kopf bleibt schlank | Eingeladene haben kein Menü (ADR-0075, Kriterium I0058) — der Eintrag verlangte, das Menü auch ohne Recht zu zeigen; im Streifen wäre das Menü weg, Aufklappen bräuchte einen zweiten Weg |
| C Tastenkürzel | Schnell | Neues Kürzel im Tastenregister (A00034) ohne Anlass; Kürzel ohne sichtbaren Auslöser ist nicht auffindbar |

Gewählt: **A**; B und C entfallen. Der Menüeintrag kann später als zusätzlicher Zugang folgen, ohne die Wahl zu ändern.

### Entscheidung 4 — Darstellung

- Zugeklappt: die Bahn bleibt ein `section.bahn[data-spalte]` mit dem `h2` des Namens (Überschriftennavigation bleibt); sie baut **keine** Kartenliste und keinen Fuß, „+“ und Menüknopf entfallen. Die Karten bleiben im Modell der Sicht, nur das Zeichnen entfällt.
- Der Streifen ist ein einziger `<button>` mit `aria-expanded="false"`; er trägt die Zahl und den Namen gedreht über `writing-mode: vertical-rl` (nicht `transform`, sonst stimmt die Trefferfläche nicht), Breite `var(--kd-ziel)`, Höhe wie die Bahn. Zugänglichkeitsname „Spalte „In Arbeit“, 7 Karten“ (Einzahl „1 Karte“); Zustand und Name nie nur über Farbe oder Drehung. Fokusring sichtbar (`:focus-visible`).
- Aufgeklappt: Schalter im Kopf mit `aria-expanded="true"` und Name „Spalte „In Arbeit““; sein Symbol ist ein Pfeil, nie der einzige Träger der Information.
- Die Zahl im Streifen ändert sich still (keine `aria-live`-Ansage je Karte; die Live-Fläche der Sicht bleibt dem Ziehen vorbehalten).
- Gestalt (Maße, Pfeil, Zahl oben oder unten, hell/dunkel, Fokus, Handy-Zustand) zeichnet der gestalter als Artboard in D0007.

### Entscheidung 5 — Fokus

Beim Umschalten ersetzt `ersetzeBahn` die Bahn; der Fokus kehrt auf den **Schalter derselben Spalte** zurück (aufgeklappt wie zugeklappt derselbe Selektor), nie auf `body`. Das erweitert `merkeFokusInDerBahn` um den Schalter. Eine Karte per Adresse oder nach Anlage, deren Spalte zugeklappt ist: `fokussiereKarteDerAufgabe` findet keine Karte und setzt den Fokus auf den Schalter dieser Spalte; die Spalte klappt **nicht** von selbst auf (der Zustand ist der Wille des Betrachters).

### Entscheidung 6 — Live, Ziehen, neue Karten

- **Live**: unverändert; Ereignisse lesen die Spalte weiter (Zahl und erste Seite aus derselben Lesung), nur das Zeichnen zeigt den Streifen. Eine Lesung nur der Zahl wäre eine Optimierung (Sollte, gehört zu I0061).
- **Ziehen**: der Streifen ist **kein Ablageziel**; `listeAmPunkt` liefert dort `null`, es entsteht keine Marke, das Loslassen dort ist ein Abbruch mit der vorhandenen Ansage. Wer in diese Spalte verschieben will, klappt sie vorher auf; der Tastaturweg „Karte bewegen“ (I0063) wählt die Zielspalte aus der Liste aller Spalten und braucht den Streifen nicht (Prüfpunkt dort).
- **Neue Karten**: wachsen die Zahl im Streifen, öffnen nichts.
- **Handy (I0073)**: der Zustand ist derselbe, die Darstellung entscheidet das Handy-Layout (stapeln sich die Spalten, wird aus dem senkrechten Streifen eine einzeilige Leiste mit waagerechtem Namen und demselben Schalter). Zielgröße mindestens `--kd-ziel`. I0073 erbt den Zustand, nicht die Gestalt.

## Entscheidung

1. Zustand je Gerät und Board im Browserspeicher, nach Spalten-Id, hinter `kanbanE.spaltenlage` (Entscheidungen 1, 2).
2. Ein Schalter im Spaltenkopf für alle Rechte, der Streifen ist selbst der Aufklapper; kein Menüeintrag, kein Kürzel (Entscheidung 3).
3. Streifen = Bahn ohne Kartenliste, ein Knopf mit `aria-expanded`, Zahl und Name, Breite `--kd-ziel` (Entscheidung 4).
4. Fokus bleibt am Schalter; Zuklappen und neue Karten klappen nie von selbst auf (Entscheidungen 5, 6).
5. Der Streifen ist kein Ablageziel; kein neuer Server-Weg, keine Migration.

## Konsequenzen

- **Kein Server-Teil**: keine Angriffsmatrix (keine neue Eingabe an den Server; die einzige nicht vertrauenswürdige Eingabe ist der Browserspeicher, geparst nach Entscheidung 2).
- **Durchsetzung**: (a) Einheitstest `spaltenlage` (Browser-Einheit): leer, kaputt, zu lang (>2048), Nicht-Zahlen, fremde Id, 101 Einträge, gesperrter Speicher → alle offen, nie Ausnahme; schreiben/lesen rundum; (b) Browsertest „Gegeben ‚Erledigt‘ mit 7 Karten, wenn zugeklappt, dann Streifen mit Name und ‚7‘, `aria-expanded=false`, Breite ≥ Zielgröße, nach Neuladen zu, nach Aufklappen die 7 Karten, Fokus am Schalter“; (c) „Zahl steigt durch einen Zug von außen“, „Ablegen auf den Streifen verändert nichts und wirft nichts“; (d) 320/360 px: kein Quer-Scrollen durch den Streifen, Ziel ≥ 44 px; (e) Kontrast des Streifens hell und dunkel (Muster `FeldkontrastImBrowser`); (f) Review-Punkt: kein Zugriff auf `localStorage` außerhalb von `spaltenlage.js`.
- Jede weitere Betrachtereinstellung am Board gehört hinter eine solche Zugriffsstelle; wer je Benutzer will, schreibt eine Folge-ADR.

## Pre-Mortem

- *Die Sicht läuft, aber niemand findet die Karte in der zugeklappten Spalte* — Karten per Adresse öffnen sich; Fokus fällt auf den Schalter (Entscheidung 5), nicht auf nichts.
- *Eine Spalte wird umbenannt und der Zustand geht verloren* — Schlüssel ist die Id (Entscheidung 2).
- *Das Neuzeichnen verliert den Fokus* — Selektor des Schalters in `merkeFokusInDerBahn`; Probe (b).
- *Zahl im Streifen steht still* — Lesung läuft weiter (Entscheidung 6), Probe (c).
- *Zugeklappte „Erledigt“-Spalte kann keine Karten annehmen* — bewusste Lücke für Maus und Touch, benannt in Frage 2.
- *Handy: senkrechter Streifen auf dem Telefon* — Darstellung gehört dem Handy-Layout (Entscheidung 6), Artboard zeigt beide.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. Bleibt „zugeklappt“ je Gerät (wie Info-Bereich und erledigte Teilaufgaben), oder soll es an jedem Gerät derselben Person gleich sein? Empfehlung: je Gerät (Entscheidung 1); je Benutzer wäre eine eigene Interaction mit Kindtabelle.
2. Soll man eine Karte auf einen zugeklappten Streifen ziehen können? Empfehlung: nein in I0060 — der Streifen ist kein Ablageziel; der Tastaturweg (I0063) erreicht jede Spalte. Wenn ja: ein Zusatz („auf den Streifen ablegen = ans Ende der Spalte“) braucht einen Zugpfad ohne Liste und eine eigene Interaction.
3. Soll eine zugeklappte Spalte aufklappen, wenn eine neue Karte hineinkommt oder man sie per Adresse öffnet? Empfehlung: nein (Entscheidung 5, 6).

## Quellen / Bezüge

- [ADR-0030](0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md), [ADR-0060](0060-anzeige-vorlieben-je-benutzer-eigene-tabelle-mit-typisierten-spalten-lesen-in-get-api-wer-aendern-per-patch-nur-mit-sitzung-thema-vor-dem-ersten-zeichnen-aus-geraetespiegel-server-gewinnt.md), [ADR-0075](0075-kontextmenue-des-spaltenkopfs-ein-menue-baustein-fuer-alle-menues-ausgeblendet-nach-recht-deaktiviert-nach-zustand-spalte-archivieren-als-ein-weg-mit-erwartungszahl-rueckgaengig-per-lauf-kennung.md)
- [A00030 Board-Sicht](../Architektur/A00030-board-sicht-der-oberflaeche.md), [A00125 Spaltenlage](../Architektur/A00125-spaltenlage-der-oberflaeche.md), [A00057 Karte ziehen](../Architektur/A00057-karte-ziehen.md), [A00124 Spaltenkopf-Menü](../Architektur/A00124-spaltenkopf-menue.md)
- Beleg im Code: `Source/KanbanE.Web/wwwroot/board-sicht.js` (`baueBahn`, `ersetzeBahn`, `merkeFokusInDerBahn`), `info-lage.js`, `karte-ziehen.js` (`listeAmPunkt`, `liesEinfuegestelle`), `spalten-menue.js`
