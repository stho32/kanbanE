# ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (WBS I0094 Aufgabe im Dialog anlegen; Vision Leitplanken 3, 7, 10, 12; Auftrag Abschnitte Aufgabe → Grundlagen, Nummernkreise, Anlegen, Bewegen, Oberfläche → Tastatur)
**Erprobt durch**: Probe gegen die lokale SQL-Server-Instanz, Wegwerf-Datenbank `kanbanE_Test_arch94_<guid>` (gelöscht), Programm unter `gemeinsam/scratchpad/arch-94/probe/` der Factory-Ablage; Ergebnisse im Abschnitt „Erprobt“
**Ergänzt durch ADR-0031**: der Rückweg `READ_COMMITTED_SNAPSHOT` ist gegangen (Verklemmung Boardsicht gegen Anlegen, Karte #184); Nummer zuletzt und alle Festlegungen gelten unverändert

## Kontext

I0094 ist der erste Schreibweg für Aufgaben. Was hier entsteht, erben alle Karten-Interactions: die Tabelle `Aufgabe`, die Historientabellen `AufgabeEreignis` und `Spaltenwechsel` ([ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) überlässt ihre Spalten „der ersten Aufgabenkarte“), die Vergabe von Plätzen, der Fremdschlüssel von `Platz` auf `Aufgabe` ([ADR-0015](0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md), Punkt 6) und das erste Tastenkürzel der Oberfläche. Belege:

- Kriterium I0094: `mi` auf „Entwicklung“, `n`, Titel „Login reparieren“, Strg+Enter → die Aufgabe liegt oben in der ersten Spalte, `mi` ist Zuständiger, GUID und nächste Nummer `#n`; Umschalt+Strg+Enter lässt den Dialog offen (WBS `Dokumentation/Planung/kanbane.md`, I0094; Vorgänger F19: Vorbelegung mit dem Benutzer, Betreiber 2026-11-28).
- Eine Aufgabe ist boardunabhängig, hat eine GUID, eine Nummer aus dem Default-Kreis des Boards, auf dem sie angelegt wird; ohne Board keine Nummer; Nummer atomar, nie doppelt, nie wiederverwendet (Auftrag, Aufgabe → Nummernkreise; I0098). Eindeutig sind Kreis und Nummer zusammen ([ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Punkt 10).
- Ein Zug über die API ohne Index setzt die Karte „oben“ in die Zielspalte, bewusst LIFO; `Position` ist `BIGINT` mit Lücken, die API gibt sie nie heraus ([ADR-0015](0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md), Punkt 5; Auftrag, Bewegen).
- Zuständige sind Personen (Kürzel, Name, Art); die Person eines Benutzers entsteht mit dem Benutzer (I0019); `Benutzer` trägt heute schon `Kuerzel` und `Name`, aber ohne Eindeutigkeit (`Source/KanbanE.BL/Migrationen/0002_benutzer_und_sitzung.sql`); `GET /api/wer` liefert heute nur den Anmeldenamen (`Source/KanbanE.Web/Anmeldung/Werantwort.cs`). Anmeldename und Kürzel sind getrennt (F07).
- Berichte rechnen aus `Spaltenwechsel`, auch Zugang je Tag und kumulativer Fluss (Auftrag, Berichte); jede schreibende Aktion hinterlässt in derselben Transaktion ihr Ereignis, nach dem Commit geht es an den Verteiler (ADR-0007, ADR-0014).
- Lastprofil: API p95 < 300 ms, Live < 1 s (Leitplanke 12); die Abnahme von I0098 verlangt 20 gleichzeitige Anlegeaufrufe mit lückenlosen Nummern.

Qualitätsszenarien, die den Schnitt treiben:

1. **Nebenläufigkeit** — 20 gleichzeitige Anlegeaufrufe auf einer Spalte ergeben 20 verschiedene Nummern ohne Lücke und 20 verschiedene Plätze, ohne Verklemmung und ohne Wiederholungsschleife im Code; die Kartensicht antwortet dabei weiter unter 300 ms.
2. **Integrität** — Scheitert eine Teilaktion (Zuständige unbekannt, Platz, Ereignis), existiert danach weder Aufgabe noch Platz noch Zuständigkeit noch Ereignis, und die Nummer wird nicht verbraucht.
3. **Reihenfolge** — Eine neu angelegte Karte steht in der Board-Reihenfolge vor jeder Karte, deren Anlegen vorher abgeschlossen war, ohne dass eine andere Karte umnummeriert wird.
4. **Bedienung** — `n` öffnet den Dialog nur, wo kein Text getippt wird; ein gehaltenes Strg+Enter legt genau eine Aufgabe an.

## Optionen

### Entscheidung 1: Platz „oben“ — wie entsteht die Position der neuen Karte?

**A: `MIN(Position) − 1024` unter `UPDLOCK, HOLDLOCK` auf der Spalte.** Stärke: kein zusätzlicher Zustand, die Position folgt dem Bestand, auch nach Neuordnung. Schwäche: der Bereichssperre-Weg serialisiert Schreiber an der Spitze der Spalte und verklemmt unter Last (Probe: 8 Verklemmungen in 600 Versuchen) — jeder Aufrufer bräuchte eine Wiederholungsschleife.
**B: Zähler `Spalte.Oben` mit `UPDATE … OUTPUT` (je Spalte).** Stärke: ein Zugriff, keine Verklemmung, Zustand pro Spalte nachvollziehbar. Schwäche: die Zeile `Spalte` ist die heiße Zeile jeder Karte der Spalte und wird von Boardsicht (Spaltenköpfe), Umbenennen, Entfernen und Umsortieren gelesen bzw. geschrieben; ein zweiter Zähler, der mit `Platz` übereinstimmen muss.
**C: Absteigende `SEQUENCE dbo.PlatzOben` (Start 0, Schritt −1024), ein Wert je Anlegen, Position = Wert.** Stärke: sperrfrei, ohne Zustand in einer Tabelle, nie zwei gleiche Werte, nie eine Verklemmung; ein Wert, der nach einem Rollback verfällt, schadet nicht (Positionen haben Lücken). Schwäche: der Wert ordnet nach Vergabe, nicht nach Commit; und der Satz „oben“ hängt an einer Invariante über alle Karten: Vergaben dieser Folge liegen bei ≤ 0, jede Neuordnung (Bewegen-Slices) vergibt nur Werte > 0.
**D: Gebrochene oder Textpositionen (Lexorank).** Stärke: Einfügen an jeder Stelle ohne Lückenprobleme. Schwäche: widerspricht ADR-0015 Punkt 5 (`BIGINT`, Keyset `Position > nach`); jede Reihenfolge müsste im Index als Text sortieren; die Lese-API ist gebaut.

### Entscheidung 2: Wo liegt die Zuständigkeit — und woran hängt sie?

**A: `AufgabeZustaendige (AufgabeId, Kuerzel NVARCHAR(8))`, geprüft gegen `Benutzer.Kuerzel`, mit dem Fremdschlüssel auf `Person` nachgereicht (I0019/I0133).** Stärke: I0094 braucht keine Personen-Tabelle; das Kürzel ist schmal (≤ 8), wird in Filtern (`@mi`) und Anzeige ohnehin gebraucht. Schwäche: eine Prüfung, die später durch die Personen-Auflösung ersetzt wird; setzt voraus, dass das Kürzel einer Person nie geändert wird.
**B: `PersonId INT` und eine schlanke Tabelle `Person` mit Nachfüllen aus `Benutzer` in I0094.** Stärke: Zielgestalt von Anfang an. Schwäche: zwei Karten entwerfen dieselbe Tabelle; die offene Frage des Superadmins als Person (A00021) wird hier nebenbei entschieden; Einrichtung und Anmelden müssten beim Anlegen einer Person mitschreiben.
**C: I0019 vor I0094 in die Reihenfolge ziehen.** Stärke: keine Zwischenform. Schwäche: I0094 wartet auf eine Karte der Benutzerverwaltung, die ihr Kriterium nicht braucht.

### Entscheidung 3: Weg und Form der API

**A: `POST /api/aufgaben` mit `{titel, board, zustaendige?, spalte?}`.** Stärke: die Aufgabe ist die Ressource (boardunabhängig, I0098 lässt `board` später weg, I0039/I0096 hängen `key` und Listen an denselben Weg); entspricht der Vorlage kanbanD (`POST /api/aufgaben`). Schwäche: das Board steht im Rumpf statt im Pfad; Rechteprüfung am Board, das erst nach dem Lesen des Rumpfes feststeht.
**B: `POST /api/boards/{slug}/aufgaben`.** Stärke: Board im Pfad, Sichtbarkeit vor dem Lesen des Rumpfes. Schwäche: ein Weg für „mit Board“, ein zweiter für „ohne Board“ (I0098); zwei Wege für dieselbe Aufgabe.
**C: beide Wege.** Stärke: bequem. Schwäche: zwei Pflichten (Dokumentation, Tests, Rechte) für dieselbe Handlung.

### Entscheidung 4: Was hinterlässt das Anlegen in der Historie?

**A: `AufgabeEreignis` `aufgabe.angelegt` und eine Zeile in `Spaltenwechsel` mit `VonSpalteId NULL` (Zugang).** Stärke: Berichte (Zugang, kumulativer Fluss, Durchlaufzeit ab der ersten Spalte) lesen nur `Spaltenwechsel`; das Ereignis hält die Aufgabe ohne Board fest. Schwäche: zwei Zeilen für ein Anlegen; der Verlauf einer Karte (I0043) muss den Zugang von `aufgabe.angelegt` unterscheiden, damit er nicht zweimal „angelegt“ zeigt.
**B: nur `aufgabe.angelegt` mit Board und Spalte.** Stärke: eine Zeile. Schwäche: jeder Bericht liest zwei Tabellen und muss den Zugang erraten; widerspricht „Grundlage der Berichte ist die Tabelle der Spaltenwechsel“ (Auftrag).
**C: nur `Spaltenwechsel`.** Stärke: eine Zeile. Schwäche: die Aufgabe ohne Board (I0098) hinterlässt nichts; „je Aufgabe genau ein `aufgabe.angelegt`“ (ADR-0014, Durchsetzung) wäre nicht prüfbar.

### Entscheidung 5: Tastenkürzel in der Oberfläche

**A: Jedes Modul hängt seinen eigenen `keydown`-Hörer an.** Stärke: nichts Neues zu entwerfen. Schwäche: jedes Modul baut die Schutzregeln neu (Eingabefeld, Wiederholung, offene Fenster); `?` kann die Kürzel eines Orts nicht auflisten; `n` und die späteren `g b`, `m`, `p` kollidieren unbemerkt.
**B: Ein kleines Tastenregister (`wwwroot/tasten.js`), ein Hörer, Einträge `{ort, kombination, text, aktion}`.** Stärke: die Schutzregeln stehen einmal (nichts auslösen, wenn in einem Eingabefeld getippt wird und die Kombination weder Strg noch Alt trägt; `repeat` ignorieren; bei offenem Fenster gelten nur die Kürzel des Fensters); die Liste für `?` (D0018) fällt ab. Schwäche: der erste Benutzer bezahlt den Entwurf einer geteilten Sache; D0018 muss Folgen (`g b`) ergänzen.
**C: Nur natives `<dialog>` und `accesskey`.** Stärke: keine eigene Logik. Schwäche: `accesskey` verlangt Alt-Kombinationen und fällt für `n` „überall“ aus.

### Entscheidung 6: Doppeltes Absenden

**A: Sperre im Dialog (in-flight, `repeat` ignorieren).** Stärke: billig, trifft das gehaltene Strg+Enter. Schwäche: schützt nicht vor einer verlorenen Antwort mit erneutem Absenden.
**B: Vom Dialog erzeugte GUID als `id` der Aufgabe, die Datenbank weist das zweite Anlegen ab.** Stärke: Idempotenz ohne Zustand. Schwäche: der Aufrufer wählt den Schlüssel einer Aufgabe — neue Eingabe, neue Prüfung, neue Abweisungsart; nicht verlangt.
**C: der `key` aus I0039 je Absendeversuch.** Stärke: vorhandener Mechanismus. Schwäche: er hängt an I0039 und trägt dessen Wiederöffnen-Verhalten (archivierte Karte wieder offen), das ein Mensch im Dialog nicht meint.

## Entscheidung

**Gewählt: 1 C, 2 A, 3 A, 4 A, 5 B, 6 A.**

1. **Platz oben (`Boards.Platzieren`).** `SEQUENCE dbo.PlatzOben AS BIGINT START WITH 0 INCREMENT BY -1024 CACHE 50`; `PlatzRepository.PlatziereObenAsync(tx, ort, aufgabeId)` (der Ort kommt aus `LiesAnlageortAsync(tx, board, spalte?)`, das Board und Spalte prüft) holt `NEXT VALUE FOR dbo.PlatzOben` und fügt die `Platz`-Zeile ein. **Invariante** (steht im Baustein und in der Neuordnung): Werte dieser Folge sind ≤ 0 und fallen; jede Neuordnung einer Spalte vergibt nur Werte > 0 aufsteigend; ein Einfügen „an Platz n“ nimmt die Mitte der Nachbarn und ordnet neu, wenn keine Mitte frei ist. So steht „oben“ immer vor allem, ohne dass eine andere Zeile geschrieben wird. Die Reihenfolge der Folge ist die der Vergabe, nicht des Commits; das ist für „oben“ gleichgültig. Eine verbrauchte Folgenzahl nach Rollback oder Neustart (Cache 50) ist eine Lücke, kein Fehler. Auf dieselbe Folge baut der Zug ohne Index (I0062, I0129) — eine Folge, ein Ort.
2. **Zuständige.** `dbo.AufgabeZustaendige (AufgabeId UNIQUEIDENTIFIER, Kuerzel NVARCHAR(8))`, Schlüssel `(AufgabeId, Kuerzel)`, Fremdschlüssel auf `Aufgabe` **und auf `Person.Kuerzel`** (`FK_AufgabeZustaendige_Person`); die Integration prüft jedes Kürzel über das Topic Personen (`PersonenRepository.UnbekannteKuerzelAsync`, [A00052](../Architektur/A00052-personen.md), nie die Benutzertabelle; unbekannt → `UnbekannteZustaendige`, 400 `zustaendige.unbekannt`, nichts wird geschrieben), höchstens 20 je Aufgabe, doppelte Kürzel im Aufruf werden zusammengelegt. *Stand der Umsetzung (Nachtrag 2026-11-29):* Die Eindeutigkeit des Kürzels und die Tabelle `Person` kamen mit I0019 vor dieser Karte (Migration `0004_person.sql`); der ursprünglich geplante Zwischenweg über `Benutzer.Kuerzel` mit der Zeile des kleinsten `Id` und der spätere Fremdschlüssel entfielen, der Fremdschlüssel steht schon in `0006_aufgabe.sql`. Voraussetzung: das Kürzel einer Person ändert sich nie (Offene Fragen). Die Vorbelegung im Dialog ist **Sache des Dialogs**: er sendet `zustaendige: ["mi"]` ausdrücklich; die API setzt bei fehlendem Feld keine Zuständigen (Agenten legen oft ohne an). Das Kürzel kennt der Dialog aus `GET /api/wer`, das um `kuerzel` wächst (nur neue Felder, Anmeldename bleibt).
3. **Tabelle `Aufgabe`.** `Id UNIQUEIDENTIFIER` (vom Programm erzeugt über einen Provider, `Guid.NewGuid()`; im Test fest) als geclusterter Primärschlüssel, `NummernkreisId INT NULL`, `Nummer BIGINT NULL`, `Titel NVARCHAR(400) NOT NULL` (die Regel zählt höchstens 200 Codepunkte; außerhalb der Grundebene sind das bis zu 400 UTF-16-Einheiten), Audit-Spalten wie ADR-0013 Punkt 5 (`AngelegtAm`, `AngelegtVonBenutzerId`, `GeaendertAm`, `GeaendertVonBenutzerId`). Eindeutigkeit als **gefilterter** Index `UX_Aufgabe_Nummer (NummernkreisId, Nummer) WHERE Nummer IS NOT NULL` — ein `UNIQUE`-Schlüssel ließe nur **eine** Aufgabe ohne Nummer zu (Probe), und Aufgaben ohne Board (I0098) und die Zeile zwischen Einfügen und Nummer sind Aufgaben ohne Nummer. Fremdschlüssel `NummernkreisId → Nummernkreis`, `Platz.AufgabeId → Aufgabe` (diese Migration ergänzt ihn, wie [ADR-0015](0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) ankündigt), `Platz.SpalteId`/`BoardId` wie dort. Der Titel ist getrimmt 1–200 Zeichen ohne Steuerzeichen (`titel.ungueltig`). Weitere Spalten (Klasse, Beschreibung, Fälligkeit …) bringt ihre Karte.
4. **Anlegen ist eine Integration `Aufgaben/AufgabeAnlegen`.** Eingabe: angemeldeter Benutzer (mit `Id` und `Kuerzel`), Board-Slug, Titel, Zuständige, Spalte (optional, Vorgabe: die erste aktive Spalte nach `Spalte.Position`). Ausgabe ein Ergebnis: `Angelegt | TitelUngueltig | BoardNichtGefunden | KeinRecht | ZustaendigeUnbekannt | SpalteUngueltig`, keine Ausnahme über die Grenze. Rechte: `Darf(benutzer, board, bearbeiten)` (Sichtbarkeit nach ADR-0015 Punkt 8: unsichtbar oder fehlend → 404 `board.nicht-gefunden`, sichtbar aber „eingeladen“ → 403 `recht.fehlt`). Innerhalb **einer** `InTransaktionAsync`, in dieser Reihenfolge:
   1. Board-Zeile lesen (Schlüssel aus Slug), Spalte lesen `WITH (HOLDLOCK)` — ein **Lesesperre-Halten**: Anlegende blockieren einander nicht, wohl aber das Entfernen der Spalte (I0063) bis zu ihrem Commit, und die Leerprüfung des Entfernens sieht die neue Karte;
   2. `Aufgabe` einfügen (ohne Nummer), `AufgabeZustaendige` einfügen;
   3. `Boards.Platzieren(tx, …, Oben)` (Punkt 1);
   4. `Ereignisse.Anhaengen(tx, aufgabe.angelegt)` und `Ereignisse.Anhaengen(tx, Zugang)` in `Spaltenwechsel` (Punkt 6);
   5. **zuletzt:** `Nummernkreise.Naechste(tx, board.StandardNummernkreisId, 1)` und danach das Eintragen von Kreis und Nummer in die eigene Zeile. Das ist eine Präzisierung von [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) Punkt 2 („letzte schreibende Anweisung“): die Zählersperre bleibt bis zum Commit, danach kommt nur noch eine Anweisung auf die eigene, unbestrittene Zeile; wer die Nummer **vor** den Einfügungen holte, hielte die Zählersperre über alle Einfügungen.
   Nach dem Commit ruft die Integration `IEreignisverteiler.Melden(aufgabe.angelegt)` (ADR-0014 Punkt 8). Die Sperrreihenfolge bleibt die der Hausregel: Board und Spalte vor Rechte-Lesezeilen, Zähler zuletzt; es gibt keine Wiederholungsschleife, weil kein Schritt verklemmen kann (Probe).
5. **REST-Form.** `POST /api/aufgaben` mit `{"titel": "Login reparieren", "board": "entwicklung", "zustaendige": ["mi"], "spalte": 17?}` → `201` mit `{id, nummer: {kreis: "entwicklung", nummer: 12, anzeige: "entwicklung#12"}, titel, board: "entwicklung", spalte: {id, name}, zustaendige: ["mi"]}`. Bis I0035 den Lesewert unter `/api/aufgaben/{id}` baut, steht **kein** `Location`-Kopf (eine tote Adresse ist schlechter als keine). `400 {fehler}` mit den Codes `titel.ungueltig`, `board.fehlt` (bis I0098 Pflicht), `spalte.ungueltig`, `zustaendige.unbekannt`, `zustaendige.ungueltig` (mehr als 20 Kürzel oder ein Eintrag kein Text); `401` ohne Sitzung; `403 recht.fehlt`; `404 board.nicht-gefunden`; `413 anfrage.zu-gross` (Punkt 9); `415`/`400` für falschen Inhaltstyp und unlesbaren Rumpf nach dem Muster des Bestands (`Jsonanfrage`). Eine `spalte` ohne `board` ist 400, ein Wert, der nicht zum Board gehört oder entfernt ist, `spalte.ungueltig`. Die Anzeige `#12` kürzt die Oberfläche selbst, wenn das Board der Kreis ist.
6. **Historie.** `AufgabeEreignis (Nr BIGINT, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId NULL, Art, AufgabeId, BoardId NULL, Alt NVARCHAR(MAX) NULL, Neu NVARCHAR(MAX) NULL)` und `Spaltenwechsel (Nr BIGINT, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId NULL, AufgabeId, BoardId, VonSpalteId INT NULL, NachSpalteId INT NOT NULL)`, jeweils mit den Kopfspalten, dem Trigger und den Indizes aus ADR-0014 (Punkte 3, 5, 9); `Nr` aus `SEQUENCE dbo.EreignisNr`. Das Anlegen schreibt `aufgabe.angelegt` (`Neu` = Titel, Zuständige, Board, Spalte; **ohne** Nummer — sie steht in der Zeile `Aufgabe`; das Ereignis des Löschens hält die lesbaren Daten fest) und einen **Zugang** (`Von NULL → erste Spalte`). Der Verlauf einer Karte (I0043) zeigt Zugang und Anlegen als **eine** Zeile (Zugang mit `VonSpalteId NULL` ist das Anlegen auf dem Board); das ist eine Anforderung an I0043 und steht im Modell von `Ereignisse`. **Nachtragen** (I0041) und `PersonId` (I0032) bleiben unverändert Aufgabe ihrer Karten; `PersonId` ist NULL, bis es Personen gibt. Das Ereignis für den Strom trägt **Board, Spalte und Aufgabe, keinen Titel**; die Sicht lädt die Spalte nach (ADR-0015 Punkt 12). Bis I0070 gibt es keinen Strom: die Sicht, die angelegt hat, liest die Spalte nach der Antwort `201` einmal neu; fremde Sichten sehen die Karte beim nächsten Laden.
7. **Datenhoheit.**

| Bestand | schreibt allein | Aufruf anderer |
|---|---|---|
| `Aufgabe`, `AufgabeZustaendige` | `Aufgaben` | — |
| `Platz`, `SEQUENCE PlatzOben` | `Boards` (`Platzieren`) | `Aufgaben` ruft |
| `Nummernkreis` | `Nummernkreise` | `Aufgaben` ruft `Naechste` |
| `AufgabeEreignis`, `Spaltenwechsel`, `SEQUENCE EreignisNr` | `Ereignisse` | `Aufgaben` ruft `Anhaengen` |
| `Person` | `Personen` | `Aufgaben` fragt über `UnbekannteKuerzelAsync`, nie die Tabelle (Nachtrag 2026-11-29; zuerst war `Benutzer` vorgesehen) |

   Das Lesen der Karten (A00028) verbindet lesend mit `Aufgabe`; geschrieben wird dort nie.
8. **Oberfläche.** Zwei Bausteine in `wwwroot/`: das **Tastenregister** (`tasten.js`; Punkt 5 der Optionen B) und der **Dialog „Neue Aufgabe“** (`aufgabe-neu.js`) auf einem nativen `<dialog>` mit `showModal()` (Fokusführung und Esc vom Browser). Kürzel: `n` im Ort „Board“ (kein Eingabefeld im Fokus, kein Fenster offen) öffnet den Dialog; Strg+Enter (auch Meta+Enter) legt an und schließt, Umschalt+Strg+Enter legt an, leert den Titel und lässt den Dialog offen, den Fokus im Titel. Während einer Anfrage ist der Absenden-Weg gesperrt, `event.repeat` wird ignoriert (Optionen 6 A); bei Fehler bleibt der Dialog mit dem Titel offen und zeigt die Meldung. Nach `201` liest die Sicht die Spalte neu (Punkt 6). „+“ im Spaltenkopf und „+ Neue Aufgabe“ rufen dieselbe Öffnen-Funktion; mit einem vorgegebenen Board ist die erste Spalte der Vorgabeort.
9. **Körpergrenze** (Gelerntes „Body-Grenze vor dem Bau“). Der Weg liest einen Anfragekörper. Wirksame Grenze: der **Bestand** `Jsonanfrage.HoechstgroesseInByte = 16 KiB` (`Source/KanbanE.Web/Jsonanfrage.cs`), gesetzt über `IHttpMaxRequestBodySizeFeature` **vor** dem Lesen und zusätzlich am `Content-Length`-Kopf geprüft; Titel (≤ 200 Zeichen) und bis zu 20 Kürzel liegen weit darunter. Erwartung: ein Rumpf über der Grenze wird mit `413 {fehler: "anfrage.zu-gross"}` abgewiesen, ohne ihn zu puffern. Grenzprobe fürs Gate: `Content-Length: 16385` und ein chunked-Körper von 1 MiB gegen `POST /api/aufgaben`, beide `413` mit diesem Code, der Prozessspeicher wächst nicht um die Körpergröße; ein Rumpf knapp unter der Grenze wird gelesen. Kein pauschales Limit für andere Wege: die Liste aus I0096 (bis 5000 Einträge) legt ihre eigene Grenze fest.
10. **Mengengerüst und Indizes.** `Aufgabe` (100 000 Zeilen im Lastprofil): geclusterter Primärschlüssel auf der GUID, gefilterter eindeutiger Index auf `(NummernkreisId, Nummer)`; der Primärschlüssel auf einer Zufalls-GUID fragmentiert, bei dieser Größe belanglos (Rückweg: andere Clusterung in einer Migration, ohne Fachänderung). `AufgabeZustaendige` Index `(Kuerzel, AufgabeId)` für „meine Aufgaben“ (später Filter), `Platz` wie ADR-0015.

Bewusst in Kauf genommen:
- **Eine Folge für alle Spalten.** Der Wert nach Vergabe ordnet über Boards hinweg; die Invariante („Folge ≤ 0, Neuordnung > 0“) ist eine stille Pflicht der Bewegen-Slices. Ein Test an der Neuordnung (siehe Durchsetzung) hält sie fest. Ein Fehlgriff wäre sichtbar als Karte, die „oben“ nicht oben steht — kein Datenverlust.
- **Die Kürzel-Prüfung läuft über `Person`** (Nachtrag 2026-11-29; sie war als Zwischenform über `Benutzer` geplant). Agenten und abgebildete Menschen kommen mit I0133 als weitere Personen.
- **Zwei Historienzeilen je Anlegen** und eine Pflicht für I0043, sie als eine Zeile zu zeigen.
- **Bei sehr vielen gleichzeitigen Schreibern liegen bis zum Zähler offene Einfügungen auf `Platz`**, und das Lesen der Spaltenzahl (`COUNT` über `Platz`) wartet auf sie (Probe: bei 30 Dauerschreibern wartete ein Leser 3 s, bei 20 gleichzeitigen 118 ms). Das Lastprofil und die Abnahme von I0098 liegen im zweiten Bereich; liegt die Boardsicht dort über 300 ms, ist `READ_COMMITTED_SNAPSHOT` (ADR-0002) der Rückweg, nicht eine andere Positionsvergabe.

## Erprobt

Probe gegen die lokale SQL-Server-Instanz, Wegwerf-Datenbank mit der Kollation aus ADR-0002 (`Latin1_General_100_CI_AS_SC_UTF8`), danach gelöscht; Bestand 20 000 Plätze in der ersten Spalte, jeder zehnte Versuch zurückgerollt, Nummer als letzte Anweisung, ein Leser (Spaltenzeilen, Zahl je Spalte, 51 Karten) in Dauerschleife; ein Lauf auf der Entwicklungsinstanz bei Rechnerlast 1,7 — Größenordnung, kein Gate (`gemeinsam/gelerntes.md`, „Grenzen, die Arbeit begrenzen“):

| Last | Variante | Schreiben/s | Schreiber p95 | Verklemmungen | Leser p95 | Ordnung, Doppel, Lücken |
|---|---|---|---|---|---|---|
| 30 Schreiber × 20 | A `MIN−1024` | 36 | 4555 ms | **8** | 28 ms | keine |
| | B Spaltenzähler | 136 | 344 ms | 0 | 344 ms (19 Lesungen) | keine |
| | C Folge | 194 | 215 ms | 0 | 3097 ms (1 Lesung) | keine |
| 20 gleichzeitig, einmal | A | 24 | 839 ms | 0 | 23 ms | keine |
| | B | 70 | 284 ms | 0 | 65 ms | keine |
| | C | 81 | 244 ms | 0 | 118 ms | keine |
| 6 Schreiber, ~50/s dauerhaft | A / B / C | 110 / 123 / 118 | 11 / 14 / 16 ms | 0 | 14 / 16 / 22 ms | keine |

- **Nummern** `1..n` ohne Lücke und ohne Doppel in allen Läufen, mit Rollbacks (35–69 je Lauf); **Positionen** ohne Doppel; **Ordnung**: kein Fall, in dem eine später begonnene Transaktion eine Position hinter einer früher abgeschlossenen bekam (0 Verletzungen in allen Läufen).
- **`UNIQUE (NummernkreisId, Nummer)` mit NULL:** die zweite Aufgabe ohne Nummer scheitert mit 2627 (`(NULL, NULL)`); der gefilterte Index ist nötig (gleiches Muster wie `UX_Benutzer_EinSuperadmin` der Migration 0002; er verlangt `QUOTED_IDENTIFIER ON` in jeder Sitzung, die schreibt — SqlClient setzt das, `sqlcmd` nicht).
- **Lesen:** unter Dauerlast mit 30 Schreibern wartete der Leser bei C am längsten, weil jede wartende Transaktion ihre `Platz`-Einfügung bis zum Zähler hält; im Dauerbetrieb mit sechs Schreibern liegen alle drei bei 14–22 ms; bei den 20 gleichzeitigen aus I0098 ist C bei den Schreibern vorn (244 ms gegen 284 und 839), beim Leser hinten (118 ms gegen 65 und 23) — beides unter 300 ms.
- **Grenze der Probe:** ein Lauf, eine Instanz; keine HTTP-Schicht. Die Abnahme ist der Zählertest unten, nicht die Wanduhr.

## Konsequenzen

**Positiv:**
- Anlegen ist eine Transaktion von oben nach unten; kein Schritt kann verklemmen, also keine Wiederholungsschleife.
- „Oben“ kostet eine Folgenzahl und eine Zeile — keine Neunummerierung, keine heiße Zeile.
- Die Historie ist von der ersten Aufgabe an für Berichte lesbar (Zugang in `Spaltenwechsel`).
- Das Tastenregister ist für D0018 (`g b`, `?`) vorbereitet, ohne dass dort die Schutzregeln erneut entstehen.

**Negativ / Inkauf zu nehmen:** siehe oben.

**Durchsetzung (Makro):**
- Integrationstest gegen SQL Server: 20 parallele `AufgabeAnlegen` auf eine Spalte mit jedem zehnten Rollback (Haken am Repository) → Nummern `1..n`, Plätze ohne Doppel, jede später begonnene vor jeder früher abgeschlossenen, **keine** Verklemmung (Zähler der Wiederholungen = 0); parallel ein Leser, dessen Antwort unter 300 ms bleibt. Der Test muss rot werden können (Positivkontrolle: dieselbe Last mit `UNIQUE (…)` statt gefiltertem Index scheitert an der zweiten Aufgabe ohne Nummer).
- Deterministisch am einzigen Ort: „Zähler-UPDATEs je Anlegen = 1“, „Folgenwerte je Anlegen = 1“.
- Integrationstest je Fehlerpfad (Haken am Repository an Zuständige, Platz, Ereignis, Zähler): in `Aufgabe`, `AufgabeZustaendige`, `Platz`, `AufgabeEreignis`, `Spaltenwechsel` steht nichts, der Zähler ist unverändert, der aufzeichnende Verteiler hat nichts gesehen; Positivkontrolle ohne Haken.
- Konsistenzabfrage (ADR-0014): je `Aufgabe` genau ein `aufgabe.angelegt`; je Aufgabe auf einem Board genau ein Zugang in `Spaltenwechsel`.
- Test der Neuordnung (mit I0062): jede Neuordnung vergibt nur Werte > 0; ein Anlegen danach steht vor allen.
- Einheitstests (Test zuerst): Titelregel (`""`, 200/201 Zeichen, Steuerzeichen, Leerraum an den Rändern), Zuständigenliste (Duplikate, 21 Einträge, Groß-/Kleinschreibung des Kürzels), erste aktive Spalte (entfernte überspringen), Kombination aus Tastenereignis → Kürzel (Strg, Meta, Umschalt, `repeat`, Eingabefeld).
- Browser-Test (Hot Path): `n` → Titel → Strg+Enter → Karte oben in der ersten Spalte, `mi` in der Zuständigenliste, `#n`; Umschalt+Strg+Enter lässt den Dialog offen; `n` in einem Eingabefeld öffnet nichts; ein gehaltenes Strg+Enter (wiederholte Ereignisse) legt eine Aufgabe an; verzögert antwortender Fake für die Antwort (Gelerntes „UI-Tests mit verzögert antwortendem Fake“).
- Grenzprobe der Körpergrenze (Punkt 9).
- Architekturtest R4: SQL nur in Repositories; `Aufgabe*` schreibt nur `Aufgaben`, `Platz` nur `Boards`.

**Festlegungen für den Bau (Richtung):**
- Migration `00NN_aufgabe.sql` (Nummer nach dem Stand): `Aufgabe`, `AufgabeZustaendige`, `SEQUENCE PlatzOben`, Fremdschlüssel von `Platz`, `AufgabeEreignis` und `Spaltenwechsel` samt Trigger (`EXEC(N'CREATE TRIGGER …')`, kein `GO`) und `SEQUENCE EreignisNr`, falls `board.angelegt` sie nicht schon legte (dann nur die Tabellen).
- `AngemeldeterBenutzer` braucht `Id` (aus I0049) und `Kuerzel`; `Werantwort` bekommt `kuerzel`.
- Das Testrepository für `Platzieren` vergibt fallende Werte wie die Folge; die Testumgebung bekommt einen Baustein „Aufgaben anlegen“ (oben, in Spalte n), den I0050-Tests ersetzen, die Plätze von Hand einfügten, soweit praktisch.

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| eine Neuordnung Werte ≤ 0 vergibt und neue Karten nicht mehr oben stehen | Test „Anlegen nach Neuordnung steht oben“ rot | Invariante im Baustein, Test mit I0062, Bewegen nutzt dieselbe Folge |
| Boardsicht und Anlegen sich unter Last blockieren | p95 der Boardsicht > 300 ms im 20er-Test | Rückweg `READ_COMMITTED_SNAPSHOT`; Gegenprobe im Durchsetzungstest |
| das Kürzel einer Person doch änderbar ist und `AufgabeZustaendige` auf Totes zeigt | Änderungswunsch an Kürzeln bei I0019/I0133 | Frage unten; Umbenennung bräuchte eine neue ADR und eine Migration der Zuständigkeiten |
| die zwei Historienzeilen im Verlauf doppelt erscheinen | Test von I0043 zeigt „angelegt“ zweimal | Anforderung an I0043 im Modell von `Ereignisse` |
| das gehaltene Strg+Enter 30 Aufgaben anlegt | Browser-Test mit `repeat` rot | `repeat` ignorieren und Sperre während der Anfrage |
| eine Aufgabe in eine Spalte gelegt wird, die gleichzeitig entfernt wird | Test „Entfernen und Anlegen gleichzeitig“ | Lesesperre auf der Spalte bis zum Commit (Punkt 4.1) |
| ein Fehlerpfad die Nummer verbraucht (Lücke) | Test „Rollback → Zähler unverändert“ rot | Zähler zuletzt, in derselben Transaktion |

## Offene Fragen (mit Empfehlung)

- **Ist das Kürzel einer Person unveränderlich?** Die Entscheidung 2 A trägt nur, wenn ja. Empfehlung ja (wie der Slug des Boards, F07: Regel übernommen); Frage an den product-owner mit I0019/I0133.
- **Ist der Superadmin zugleich eine Person (Kürzel `sa`)?** Bis zur Klärung ist er ein gültiges Kürzel für Zuständigkeit, weil die Prüfung gegen `Benutzer.Kuerzel` läuft (A00021, offene Frage). Empfehlung: ja, sobald I0019 baut.
- **Legt die API ohne `zustaendige` eine Aufgabe ohne Zuständige an?** Empfehlung ja (Vorbelegung ist Sache des Dialogs, F19); der API-Treiber der Akzeptanztests sendet das Kürzel ausdrücklich.
- **Titellänge 1–200?** Der Auftrag nennt keine Grenze; Empfehlung 200 (Board 100), `Titel NVARCHAR(400)` für höchstens 200 Codepunkte (Nachtrag 2026-11-29) — ändern kostet eine Migration.
- **Legt ein Wiederholen nach verlorener Antwort eine zweite Aufgabe an?** Ja (Optionen 6 A); sichtbar auf dem Board und mit Strg+Z/Löschen behebbar. Empfehlung: hinnehmen, bis I0039 den `key` liefert.

## Quellen / Bezuege

- Vision Leitplanken 3, 7, 10, 12; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Aufgabe → Grundlagen, Nummernkreise, Anlegen, Bewegen, Berichte, Oberfläche → Tastatur); Vorgänger F07, F19 (`Dokumentation/Vorgaenger/kanband/offene-fragen.md`); Vorlage `kanbanD` `src/web/endpunkte.rs` (`POST /api/aufgaben`, nur gelesen); WBS I0094, I0095, I0096, I0098, I0035, I0039, I0041, I0043, I0062, I0063, I0070, I0129, D0018; `AI-Team/architekt.md` (Body-Grenze vor dem Bau)
- Verwandt: [ADR-0002](0002-datenzugriff-und-migrationen.md), [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md), [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md), [ADR-0015](0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md); Modell [A00031](../Architektur/A00031-aufgaben.md), [A00032](../Architektur/A00032-platzierung.md), [A00033](../Architektur/A00033-neue-aufgabe-dialog.md), [A00034](../Architektur/A00034-tastenregister.md), [A00024](../Architektur/A00024-boards.md), [A00025](../Architektur/A00025-nummernkreise.md), [A00026](../Architektur/A00026-ereignisse.md), [A00028](../Architektur/A00028-board-ansehen.md), [A00003](../Architektur/A00003-host-und-api.md), [A00021](../Architektur/A00021-benutzer.md)
