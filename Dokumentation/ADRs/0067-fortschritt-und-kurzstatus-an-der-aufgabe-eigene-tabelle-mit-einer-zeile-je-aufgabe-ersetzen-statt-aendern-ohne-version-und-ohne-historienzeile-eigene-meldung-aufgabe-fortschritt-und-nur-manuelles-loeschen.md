# ADR-0067: Fortschritt und Kurzstatus an der Aufgabe — eigene Tabelle mit einer Zeile je Aufgabe, Ersetzen statt Ändern, ohne Version und ohne Historienzeile, eigene Meldung `aufgabe.fortschritt`, nur manuelles Löschen

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #267, Lauf 267-architekt-1)
**Kontext-Anforderung**: — (Auftrag des Betreibers vom 2026-12-08 „Fortschritt und Kurzstatus an der Aufgabe“, noch ohne WBS-Knoten; Auftrag „Karte“, „Live“, „Agenten“; Vision Leitplanken 3, 6, 7, 11, 12)
**Erprobt durch**: — (Bestand per Lesen belegt; die Festlegungen sind je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0048 (Aufgabenfenster, Leseantwort, Meldung je Board), ADR-0014 (Historie), ADR-0064 (Key-Regel)

## Kontext

**Bestand (`main` 25871b20, gelesen 2026-12-08)**:

- Die Aufgabe trägt Titel, Klasse, Labels, Fälligkeit, Beschreibung (`AufgabeBeschreibung`), Zuständige, Signale, Herkunft, Teilaufgaben, Kommentare. Keines davon passt für einen kurzen, flüchtigen Stand mit Prozentwert: Kommentare und Historie sind dauerhaft und nur anhängend (INSTEAD-OF-Trigger werfen bei `UPDATE`/`DELETE`); Signale sind eingerichtete Schlüssel ohne Freitext; die Beschreibung ist Markdown bis 20 000 Zeichen mit Version und Historie.
- Felder der Aufgabe ändert `AufgabeAendern` (`PATCH`, `Version`, je geändertem Feld eine Historienzeile, `aufgabe.geaendert` je Board). Mengen und Einzelwerte mit eigenem Schreiber laufen über Elementwege (`PUT`/`DELETE …/signale/{s}`, `…/zustaendige/{k}`, `…/herkunft/{h}`), alle mit `.AuchMitKey()`; sie heben `Aufgabe.Version` und schreiben eine Historienzeile. Teilaufgaben ändern sich „ohne Versionssprung“ der Aufgabe (eigene Version je Eintrag); das Fenster kennt dafür den Zähler `meldeEigenenStand`.
- Der Ereignisstrom ist ein **Weckruf mit Kennungen, nie ein Inhalt** (`Strommeldung`, Angriffsmatrix I0070 R1–R3). Auf `aufgabe.geaendert` liest das Fenster die ganze Aufgabe nach, das Board liest die Aufgabe und dann die Spalte (`liesKarteNach`, `liesSpalte`); beide fassen Meldungen während einer Lesung zu genau einer weiteren zusammen (`liestNochmal`, `lauf.nochmals`). `aufgabe.umgeordnet` und `info.geaendert` melden ohne Historienzeile (Nr aus `EreignisNr`).
- Die Karte entsteht aus `Karte` (`Boards/Ansicht`: Nummer, Titel, Zuständige, Signale, Klasse, Labels, Fälligkeit, Herkunft) und `baueKarte` in `board-sicht.js` (alles `textContent`, Fremdtext als Text); ein Einzeiler-Feld prüft `Fremdtext.Einzeiler` (NFC, Trimmen, keine Steuer-/Richtungszeichen, mindestens ein sichtbares Zeichen, Länge in Codepunkten).
- Vision Leitplanke 7 („jede schreibende Aktion ist eine Transaktion; die Historie wird nie geändert“) verlangt keine Historienzeile je Aktion; 11 („Nie im Protokoll: Inhalte von Aufgaben“); 12 (Live unter 1 s, Flut 503 — I0047 ist noch rot, es gibt also keine Grenze je Key).
- Weder Vision noch Auftrag nennen Fortschritt oder Kurzstatus einer Aufgabe (Treffer „Fortschritt“ betreffen nur das Fever-Chart).

**Kräfte**: Ein Agent meldet **oft** (alle paar Sekunden während eines Laufs); ein Mensch selten. Die Meldung ist flüchtig („Teste …“, 75 %) und darf eine Aufgabe nicht mit Historie füllen oder Bearbeiter im Fenster durch Versionssprünge stören. Freier Text von Agenten ist nicht vertrauenswürdig (Anzeige, Länge, Zeichen). Die Karte hat wenig Platz; auf dem Board stehen bis zu 10 000 Karten in einer Spalte (nur 50 je Seite gelesen).

## Optionen

### Frage 1 — Wohin gehören die Daten

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigene Tabelle `dbo.AufgabeFortschritt`, höchstens eine Zeile je Aufgabe (Zeile da ⇔ gesetzt), eigener Schreibweg im Topic Aufgaben.** Gewählt | schreibt nicht in `Aufgabe` (keine Sperre gegen `PATCH`, keine Version, kein `GeaendertAm`); „nicht gesetzt“ ist keine Zeile, kein Sonderwert; Löschen ist `DELETE` einer Zeile; Lesen als `LEFT JOIN` auf den Primärschlüssel | eine Tabelle mehr, ein Baustein mehr |
| B | Zwei Spalten an `dbo.Aufgabe` | keine neue Tabelle | jeder Bericht eines Agenten schreibt die breite Aufgabenzeile (Sperre, Seiten); `GeaendertAm` oder `Version` müssten bewusst ausgenommen werden — ein Wächter gegen die eigene Tabelle |
| C | Kommentar, Signal oder Teilaufgabe wiederverwenden | kein neuer Baustein | Kommentar ist dauerhaft und nur anhängend (der „vorübergehende“ Text bliebe für immer); Signale haben keinen Freitext und keine Zahl; Teilaufgaben sind Mengen mit Reihenfolge |
| D | In `AufgabeBeschreibung` einbetten | eine Zeile | Markdown-Text mit Historie und 20 000 Zeichen; falsche Haltbarkeit |

### Frage 2 — Was „vorübergehend“ heißt

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Nur manuell: bleibt, bis ersetzt oder gelöscht; die Anzeige nennt das Alter („vor 3 Std.“), die Daten tragen `gesetztAm`.** Gewählt | nichts verschwindet ohne Ereignis; die Anzeige lügt nicht (das Alter ist sichtbar); später um eine Frist erweiterbar, ohne Daten zu verlieren | ein vergessener Stand bleibt stehen (Rauschen in der Abschlussspalte); Gegenmittel: Alter, Löschen mit einem Zug |
| B | Frist (zum Beispiel 24 Std. nach dem letzten Setzen), beim Lesen ausgeblendet | räumt von selbst auf | das Lesen hängt von der Uhr ab (zwei Lesewege plus Uhr im Test); ein offenes Fenster zeigt, was ein Nachlesen nicht mehr liefert, weil nichts meldet, dass die Frist abgelaufen ist; eine lange Handarbeit (Warten auf Kunden, 30 %) verschwindet nach einem Tag |
| C | Löschen beim Spaltenwechsel oder in der Abschlussspalte | passt zu „Teste …“ in der Testspalte | das Topic Platzierung müsste in die Tabelle des Topics Aufgaben schreiben (Datenhoheit) oder das Lesen vergleicht Zeitpunkte mit `Spaltenwechsel` je Karte (teuer in der 10 000er Spalte); „erledigt“ kennt das System nicht als Begriff |

Gewählt A, weil es keine Daten still verliert und die Frist/den Wechsel später als eigene Interaction aufnimmt (Frage 1 an den PO).

### Frage 3 — Historie

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Keine Historienzeile; die Tabelle trägt nur den letzten Stand samt `gesetztAm`/`gesetztVon`; eine Meldung nach dem Commit.** Gewählt | die Historie wird nie mit Zehntausenden Fortschrittsmeldungen gefüllt; ein „vorübergehender“ Freitext landet nicht unlöschbar in einer nur anhängenden Tabelle (Datenschutz, Leitplanke 7 bleibt gewahrt: nichts Historisches wird geändert); Präzedenz `aufgabe.umgeordnet` | „wer meldete um 14:03 noch 40 %“ ist nicht beantwortbar |
| B | Eine Zeile je Änderung (wie die Felder) | vollständige Spur | ein Agent mit einer Meldung je 5 Sekunden schreibt 700 Zeilen je Stunde und Aufgabe, nie löschbar; der Text steht für immer |
| C | Gedrosselte Zeile (höchstens eine je N Minuten oder nur bei Prozentsprung) | begrenzte Spur | eine Zustandsmaschine („letzte Zeile gelesen?“) in der Schreibtransaktion; die Wahl von N ist willkürlich; der Text steht trotzdem für immer |

### Frage 4 — Schreibweg und Antwort

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Ein Elementweg `PUT /api/aufgaben/{guid}/fortschritt` ersetzt den ganzen Stand (`{prozent?, kurzstatus?}`, mindestens eines gesetzt), `DELETE` auf denselben Pfad löscht; ohne `version`; Antwort `200 {fortschritt}` mit nur dem neuen Stand.** Gewählt | eine Aussage ist ein Stück („Teste … 75 %“): Ersetzen des Ganzen verhindert gemischte Paare aus zwei Schreibern; wiederholbar; kein Lesen-Ändern-Schreiben-Rennen, also keine Version; schlanke Antwort (kein Nachlesen der ganzen Aufgabe je Meldung eines Agenten) | die Antwort weicht von den Nachbarn ab (sie liefern die Leseantwort); das Fenster übernimmt den Stand aus der kleinen Antwort in seinen Abschnitt |
| B | `PATCH` der Aufgabe um zwei Felder erweitern | ein Weg | zieht Version, Historie und `aufgabe.geaendert` des Änderungsweges mit; Agenten stören Menschen im Fenster (409-Reihen) |
| C | Je Feld ein Weg (`…/fortschritt/prozent`, `…/kurzstatus`) | feine Schnitte | gemischte Paare; doppelte Wege, Meldungen und Prüfungen |

### Frage 5 — Live

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigene Meldungsart `aufgabe.fortschritt` (Felder `aufgabe`, nach dem Commit je Board der Aufgabe, Nr aus `EreignisNr`, keine Zeile, nie ein Inhalt).** Gewählt | das Board liest nur die eine Spalte der gezeigten Karte (kein Lesen der ganzen Aufgabe), das Fenster liest nur seinen Abschnitt nach; die vorhandene Zusammenlegung je Spalte und je Fenster begrenzt die Last; eine Art mehr in der Felderliste | zwei Zuhörer im Browser (`strom.js`, `board-sicht.js`, `aufgabe-fenster.js`) |
| B | `aufgabe.geaendert` wiederverwenden | kein Zuhörer neu | jede Meldung eines Agenten löst im Fenster das Nachlesen der ganzen Aufgabe aus und kollidiert mit dem Entwurfsschutz („Die Aufgabe wurde inzwischen geändert“); das Board liest erst die Aufgabe, dann die Spalte |

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A, 5 A.**

### Festlegungen

1. **Daten**: `dbo.AufgabeFortschritt (AufgabeId PK/FK, Prozent TINYINT NULL, Kurzstatus NVARCHAR(240) NULL, GesetztAm DATETIMEOFFSET NOT NULL, GesetztVonBenutzerId INT NOT NULL FK)`; `CHECK (Prozent BETWEEN 0 AND 100)`, `CHECK (Prozent IS NOT NULL OR Kurzstatus IS NOT NULL)`, `CHECK (Kurzstatus IS NULL OR DATALENGTH(Kurzstatus) BETWEEN 2 AND 480)`. Migration `0034_aufgabe_fortschritt.sql` (nur anlegen, kein Bestand, kein Übernehmen; „nicht gesetzt“ ist für alle vorhandenen Aufgaben schon richtig). **0 % ist gesetzt** (leerer Balken), nicht gesetzt ist keine Zeile; 100 % löscht nichts.
2. **Formregeln** (am Eingang, vor der Datenbank): `prozent` ganzzahlig 0–100 (`75.5`, `"75"`, `true`, `-1`, `101` ⇒ 400 `fortschritt.prozent-ungueltig`); `kurzstatus` ein Einzeiler (`Fremdtext.Einzeiler`), 1–120 Codepunkte (sonst 400 `fortschritt.kurzstatus-ungueltig`); weder noch ⇒ 400 `fortschritt.leer` (zum Löschen gibt es `DELETE`); Körper höchstens 4 KiB, vor dem Puffern (`413`); ein leerer oder nur aus Leerraum bestehender Text zählt als nicht mitgesandt. Die 120 gelten in Browser und Server **gleich** (Grenzprobe an 120/121, auch mit Zeichen außerhalb der Grundebene).
3. **Wer setzt**: `bearbeiten` auf mindestens einem Board der Aufgabe oder Superadmin (`Bearbeitungsrecht`, wie Signale und Zuständige); sichtbar-sonst-404 byte-gleich wie bei den Nachbarn; Zuständigkeit ist **nicht** verlangt (Tester, Reviewer und Planer melden an Karten, auf denen sie nicht zuständig sind). **Mit Key**: `.AuchMitKey()` — die drei Fragen aus ADR-0064 Frage 1 sind mit ja zu beantworten (Fachdaten unter Boardrecht; Agenten brauchen es nach Auftrag; Schaden eines gestohlenen Keys bleibt, was der Benutzer ohnehin darf); der Weg kommt in die feste Liste des Abtasttests. Kein Zweigwissen im Interactor über den Zugang.
4. **Schreibweg**: `AufgabeFortschrittSetzen` / `AufgabeFortschrittLoeschen` im neuen Ordner `Aufgaben/Fortschritt` (Interactor je Interaction, Adapter ohne Logik). Reihenfolge: Pfad (GUID) und Form vor Körper vor Datenbank → Aufgabe lesen (sichtbar? sonst 404) → Recht (403) → gleicher Stand ⇒ `Unveraendert` (nichts geschrieben, keine Meldung, `gesetztAm` bleibt) → `UPDATE`, sonst `INSERT` auf die eigene Zeile unter `HOLDLOCK` (zwei erste Schreiber ⇒ einer gewinnt, nie 500) → Commit → je Board der Aufgabe eine Meldung. Der Letzte gewinnt; es gibt keinen Stand. **Kein** `Version + 1`, kein `GeaendertAm`, keine Zeile in `AufgabeEreignis`. `DELETE` ohne Zeile ⇒ `204`/`Unveraendert` (wiederholbar). Zeit und Benutzer über die Provider.
5. **Lesen**: `Aufgabenbild.Fortschritt` (`null` oder `{prozent, kurzstatus, gesetztAm, von: {kuerzel, name}}`, additiv) in `GET /api/aufgaben/{guid}`; `Karte.Fortschritt` (`null` oder `{prozent, kurzstatus, gesetztAm}`) in der Board- und Kartenseitenantwort — ein `LEFT JOIN` auf den Primärschlüssel je Seite, keine Abfrage je Karte. `von` löst über `Benutzer → Person` auf (nie ein Anmeldename; Mensch oder Agent, Art ist an der Person ablesbar, wie bei Zuständigen).
6. **Live**: Meldungsart `aufgabe.fortschritt` mit dem Feld `aufgabe`; die Felderliste in `Strommeldung` und damit die Beschreibung des Stroms wachsen um eine Zeile. Das Board liest bei einer Meldung nur die Spalte der gezeigten Karte (`spalteDerGezeigtenKarte`, Zusammenlegung je Spalte bleibt), das Fenster liest die Aufgabe nach und gibt den Stand an den Abschnitt (ohne Versionssprung, wie bei den Teilaufgaben; ein Abschnitt, der „gleiche Version“ prüft, muss den Fortschritt ausnehmen). Die Meldung trägt nie Prozent oder Text.
7. **Drosselung**: keine auf dem Schreibweg (ein `UPDATE` einer Zeile, nichts wächst); gleiche Werte schreiben und melden nichts; die Leselast je Betrachter ist durch die vorhandene Zusammenlegung auf höchstens eine laufende und eine folgende Lesung je Spalte bzw. Fenster begrenzt. Die Schranke je Key und Sekunde ist I0047 (Flut) und gilt für diesen Weg wie für jeden anderen.
8. **Anzeige** (Entwurf für den gestalter, Gestaltung gibt der PO frei): Karte — Balken (`role="progressbar"`, `aria-valuenow`, `aria-valuemin/max`, Name „Fortschritt“; Zahl als Text daneben, nie nur Farbe) nur bei gesetztem `prozent`, Kurzstatus als Text höchstens zwei Zeilen (volle Fassung im `title` und im Fenster), Alter relativ („vor 3 Std.“, aus `gesetztAm`, ohne laufende Uhr; frisch gezeichnet bei jedem Zeichnen), nur Kurzstatus ohne Balken und nur Balken ohne Text sind gültig; Fenster — Abschnitt „Fortschritt“ im Lesebereich: Anzeige wie die Karte plus `von` und genauer Zeitpunkt, mit Recht Eingabe (Prozent, Kurzstatus, Speichern, „Entfernen“); alles `textContent`.
9. **Protokoll** (Leitplanke 11): `aufgabe.fortschritt aufgabeId prozent kurzstatusLaenge ergebnis`, nie der Text; Abweisungen nur mit Grund.

### Auswirkung auf die Bausteine

- Neu: [A00114](../Architektur/A00114-aufgabe-fortschritt.md) `KanbanE.BL/Aufgaben/Fortschritt` (eigener Schreiber von `AufgabeFortschritt`); Elternteil A00031 (die Aussage „kein anderes Topic schreibt in `Aufgabe` und `AufgabeZustaendige`“ gilt für die neue Tabelle gleichermaßen).
- Geändert: `Aufgabenbild` und `Karte` (je ein additives Feld), `BoardleseRepository`/`AufgabenleseRepository` (je ein `LEFT JOIN`), `Strommeldung` (eine Art), `board-sicht.js` (`baueKarte`, Zuhörer), `aufgabe-fenster.js` (Abschnitt, Zuhörer), ein Endpunkt `Aufgabenfortschrittsendpunkt` im Host.
- Unverändert: `AufgabeAendern`, Historie, Rechte, Zugangsgrenzen; keine neue Konfiguration, kein neuer Start-/Gesundheitsschritt.

## Konsequenzen

- **Neu zu planen** (Vorschlag an den planer, Interaction unter D0011 Aufgabenfenster; Karte auf dem Board gehört zu D0007): (1) Weg setzen/löschen mit Key, (2) Lesen in Aufgabe und Karte, (3) Anzeige und Eingabe im Fenster, (4) Meldung und Live. Details im Bericht und in A00114.
- **Artboard** (gestalter): Karte auf dem Board (D0007: mit Balken und Text, nur Text, nur Balken, nichts, lang, Dunkel, 360 px) und Abschnitt im Aufgabenfenster (D0011) mit Eingabe und Fehlerzuständen; Wortlaute bindend erst nach Freigabe durch den PO.
- **Angriffsmatrix**: keine neue Zugriffsgrenze (Weg unter ADR-0064 Regel 1–3, Meldung ohne Inhalt, Recht wie die Nachbarn). Der security-reviewer prüft im Code-Review vier Punkte: Anzeige nur als Text (Probe: `<img onerror>`, Richtungszeichen), Länge und Zeichen am Eingang, 404-Gleichheit für unsichtbare Aufgaben, kein Text in Protokoll und Meldung.
- **Messung am Bau**: Zähler am `LEFT JOIN` (Boardlesen mit 10 000 Fortschrittszeilen in einer Spalte: Zeilen gelesen ≤ k × Seitengröße, kein Scan); Zähler der Lesungen am Server bei 50 Meldungen binnen einer Sekunde mit verzögertem Server (höchstens eine laufende und eine folgende je Spalte und Fenster).
- **Durchsetzung**: Abtasttest der Key-Liste (Diff = Entscheidung), Architekturtest „`AufgabeFortschritt` schreibt nur `Aufgaben/Fortschritt`“.
- Betrieb: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen.

## Pre-Mortem

- *Es ist gescheitert, weil* das Fenster eine Meldung eines Agenten nicht zeichnete, da der Abschnitt „gleiche Version“ prüft. Früh-Indikator: Browser-Test „zweite Sitzung setzt 75 %, das offene Fenster zeigt es, die Version blieb gleich“ (Positivkontrolle mit Version). Gegenmittel: Fortschritt als eigener Strang wie die Teilaufgaben.
- *…weil* die Last eines meldefreudigen Agenten die Betrachter erdrückte. Früh-Indikator: der Zähler der Lesungen am Server. Gegenmittel: Zusammenlegung (besteht), gleiche Werte schreiben nichts; die Schranke je Key ist I0047.
- *…weil* ein vergessener Stand eine Karte in der Abschlussspalte für Wochen schmückte. Früh-Indikator: Rückmeldung des Betreibers. Gegenmittel: das Alter steht an der Anzeige; Frist oder Löschen bei Abschluss sind additive Folgekarten (Frage 1 an den PO).
- *…weil* zwei erste Schreiber zugleich einfügten und einer 500 bekam. Gegenmittel: `UPDATE` dann `INSERT` unter `HOLDLOCK`; deterministische Probe (Haken zwischen Prüfung und Einfügen).
- *…weil* ein Agent denselben Stand dauernd erneut sendet und das Alter nie erneuert wird (unverändert = keine Schreibung). Gegenmittel: bewusst; ein „Lebenszeichen“ ist keine Information dieses Feldes. Bei Bedarf eine eigene Frage.
- *…weil* ein Text mit Richtungszeichen die Karte umdrehte. Gegenmittel: `Einzeiler` (besteht) am Eingang, `textContent` an der Anzeige, beides mit Probe.

## Fragen an den PO (mit Empfehlung)

1. **„Vorübergehend“**: Empfehlung **nur manuell, mit sichtbarem Alter** (Variante 2 A). Alternativen: automatisch nach einer Frist (2 B) oder beim Wechsel in die Abschlussspalte (2 C); beide sind später additiv.
2. **Wer darf setzen**: Empfehlung **jeder mit `bearbeiten` an einem Board der Aufgabe, auch ohne Zuständigkeit** (Tester und Reviewer melden an fremden Karten); Alternative: nur Zuständige.
3. **Keine Historie** für Fortschritt und Kurzstatus: Empfehlung **ja** (3 A); wer „die Verläufe der Meldungen“ später braucht, bekommt sie aus einer eigenen Zeitreihe, nicht aus der Aufgabenhistorie.
4. **Länge des Kurzstatus** 120 Zeichen und **0 % zählt als gesetzt**: Empfehlung ja.

## Quellen / Bezüge

Auftrag des Betreibers 2026-12-08; `Dokumentation/Auftrag/kanbanE-auftrag.md` (Karte, Live, Regeln für Agenten); Vision Leitplanken 3, 6, 7, 11, 12; ADR-0007, ADR-0014, ADR-0022, ADR-0048, ADR-0049, ADR-0064; WBS D0006, D0007, D0011, I0106, I0110, I0047; `Source/KanbanE.BL/Aufgaben/` (Signale, Zustaendige, Teilaufgaben, Lesen), `Source/KanbanE.BL/Boards/Ansicht/Karte.cs`, `Source/KanbanE.BL/Ereignisse/Strommeldung.cs`, `Source/KanbanE.BL/Fremdtext/Einzeiler.cs`, `Source/KanbanE.Web/wwwroot/board-sicht.js`, `strom.js`, `aufgabe-fenster.js`; `gemeinsam/gelerntes.md` (Grenzwerte in zwei Sprachen, UI-Tests mit verzögertem Fake).
