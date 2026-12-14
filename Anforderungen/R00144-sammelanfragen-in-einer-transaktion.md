---
id: R00144
status: Neu
datum: 2026-12-14
---

# R00144: Sammelanfragen in einer Transaktion

## Beschreibung

Ein Agent oder ein Mensch ändert über `PATCH /api/aufgaben` Titel, Beschreibung, Klasse, Labels und Fälligkeit von bis zu 5000 Aufgaben in einem Aufruf — alles oder nichts. Je Eintrag gelten die Regeln, Rechte und Fehlercodes des Einzelwegs `PATCH /api/aufgaben/{guid}`; scheitert ein Eintrag, ist keine Aufgabe geändert, und die Antwort nennt mit `eintrag` den Index des Eintrags, an dem es scheiterte. Offene Boards erfahren die Änderung mit einer Meldung je Board und lesen neu.

Diese Anforderung klammert die Interaction I0036 (kein Feature nötig). Sie baut den **Sammelrahmen** (Grenzen, Sperrfolge, Fehlerfeld `eintrag`, eine Meldung je Board), auf dem später Bewegen und Archivieren (I0064) und Anlegen aus einer Liste (I0096) aufsetzen, und genau eine Art: „Felder ändern“.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Mensch und Agent gleichberechtigt, der Agent über die REST-API), Leitplanke 7 (eine Aktion, eine Transaktion), Leitplanke 8 (Mengengerüst: Sammelanfragen bis 5000 Einträge), Leitplanke 12 (Antwortzeiten).

Nicht Umfang (PO #36 (2), (3)): gemischte Stapel verschiedener Arten; Zuständige und Commits über mehrere Aufgaben; ein Idempotenzschlüssel für Sammelaufrufe (ohne `version` ist der Aufruf nicht wiederholungssicher, Idempotenz kommt mit I0039); die Maske der Mehrfachauswahl (I0064).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)

„Sammelanfrage“ fehlt im Glossar; „Version“ ist dort die Release-Version (D00049), hier ist der Stand einer Aufgabe gemeint (Missing-Docs).

## User Stories

### US-1
**Viele Aufgaben in einem Aufruf ändern**

Als Agent der Software Factory mit dem Key von `mi` (Bearbeiterin auf „Entwicklung“) möchte ich die Felder vieler Aufgaben in einem Aufruf ändern, damit ich nach einem Lauf über 3000 Karten nicht 3000 Aufrufe brauche und nie einen halb geänderten Stand hinterlasse.

**Szenario: Alles gültig**
- **Gegeben** auf „Entwicklung“ die Aufgaben #1 „A“, #2 „B“, #3 „C“ mit Version 1
- **Wenn** der Agent `PATCH /api/aufgaben` mit drei Einträgen schickt: #1 Titel „A1“, #2 Label „ui“, #3 Titel „C“
- **Dann** antwortet kanbanE 200 mit `aufgaben` in derselben Reihenfolge: #1 Version 2 `geaendert: true`, #2 Version 2 `geaendert: true`, #3 Version 1 `geaendert: false`
- **Und** die Historie von #1 und #2 trägt dieselben Zeilen wie nach dem Einzelweg, #3 keine neue

**Szenario: Der dritte Eintrag ist ungültig**
- **Gegeben** dieselben drei Aufgaben
- **Wenn** der Agent drei Einträge schickt: Titel „A1“, „B1“ und ein Titel aus 201 Zeichen
- **Dann** antwortet kanbanE 400 `{fehler: "titel.ungueltig", eintrag: 2}`
- **Und** die Titel sind „A“, „B“, „C“, alle Versionen 1, keine neue Historienzeile, keine Meldung

**Szenario: Zu viele Einträge**
- **Gegeben** derselbe Bestand
- **Wenn** der Agent 5001 Einträge schickt
- **Dann** antwortet kanbanE 400 `{fehler: "sammel.zu-gross"}` ohne `eintrag`, und die Datenbank wurde weder gelesen noch geschrieben

### US-2
**Erfahren, welcher Eintrag scheiterte, ohne mehr zu erfahren als erlaubt**

Als Agent mit dem Key von `mi` möchte ich bei einem Fehler Status und Code des Einzelwegs und den Index des Eintrags bekommen, damit ich genau diesen Eintrag korrigiere und den Rest erneut sende.

**Szenario: Eine Aufgabe, die `mi` nicht sieht**
- **Gegeben** #1 und #2 auf „Entwicklung“ und #9 nur auf „Personal“, das `mi` nicht sieht
- **Wenn** der Agent Einträge für #1, #2 und #9 schickt
- **Dann** antwortet kanbanE 404 `{fehler: "aufgabe.nicht-gefunden", eintrag: 2}`, Byte für Byte wie für eine GUID, die es nicht gibt
- **Und** #1 und #2 sind unverändert

**Szenario: Veralteter Stand**
- **Gegeben** #1 mit Version 5
- **Wenn** der Agent einen Eintrag für #1 mit `version: 4` schickt
- **Dann** antwortet kanbanE 409 `{fehler: "aufgabe.veraltet", eintrag: 0}`, und #1 bleibt Version 5

### US-3
**Am offenen Board die Änderung sehen**

Als `jb`, der das Board „Entwicklung“ im Browser offen hat, möchte ich Änderungen eines Sammelaufrufs ohne Neuladen sehen, damit ich nicht an einem veralteten Board weiterarbeite.

**Szenario: Sammeländerung am offenen Board**
- **Gegeben** `jb` hat „Entwicklung“ offen, darauf #1 „A“
- **Wenn** ein Agent per Sammelaufruf #1 auf „A1“ und zwei weitere Aufgaben des Boards ändert
- **Dann** kommt am Board genau eine Meldung `aufgaben.geaendert` mit der Zahl 3 und ohne Kennungen an, und das Board zeigt danach „A1“

## Funktionale Anforderungen
- `PATCH /api/aufgaben` nimmt `{"aenderungen": [{"aufgabe": "<guid>", "version"?, "titel"?, "beschreibung"?, "klasse"?, "labels"?, "faellig"?}]}` mit den Feld- und `null`-Regeln des Einzelwegs und antwortet 200 `{"aufgaben": [{"aufgabe", "version", "geaendert"}]}` in Anfragereihenfolge.
- Alle Einträge laufen in einer Transaktion; der erste fehlerhafte Eintrag beendet den Aufruf, und nichts ist geschrieben, protokolliert als Historie oder gemeldet.
- Höchstens 5000 Einträge (`sammel.zu-gross`), mindestens einer (`sammel.leer`), jede Aufgabe höchstens einmal (`sammel.doppelt` mit dem Index des zweiten Vorkommens); gezählt wird vor jedem Datenbankzugriff.
- Der Körper ist höchstens 8 MiB (8 388 608 Byte) groß, sonst 413 `anfrage.zu-gross` vor dem Lesen.
- Reihenfolge der Prüfung: Form aller Einträge in Anfragereihenfolge, dann `sammel.doppelt`, dann je Eintrag in Anfragereihenfolge Sichtbarkeit (404), Recht (403), Stand (409), Inhalt (`klasse.unbekannt`).
- Fehler eines Eintrags tragen Status und Code des Einzelwegs und das Zusatzfeld `eintrag` (Ganzzahl, 0-basiert); Fehler des ganzen Aufrufs (`sammel.zu-gross`, `sammel.leer`, `anfrage.*`) tragen es nicht.
- Rechte je Eintrag wie der Einzelweg: Bearbeiter und Administrator schreiben, Eingeladene nie, Superadmin mit Durchgriff; der Weg geht mit Sitzung und API-Key.
- Nach dem Commit geht je betroffenem Board genau eine Meldung `aufgaben.geaendert` (Board, Zahl der geänderten Aufgaben, keine Kennungen); `strom.js` und offene Aufgabenfenster lesen daraufhin neu. Ohne Änderung keine Meldung.
- Der Weg steht mit Körper, Antwort und Fehlercodes in der API-Beschreibung.

## Nicht-funktionale Anforderungen
- Performance: 5000 Titeländerungen am Messbestand unter 10 s (Vision Leitplanke 12), Ziel dieser Karte unter 5 s — abgenommen in der Maß-Probe (B1470) und in der Messung am Programm, nicht als Wanduhr-Assert im Gate. Im Gate steht der Mechanismus: die Zahl der Datenbankanweisungen je Aufruf ist bei 1, 10 und 1000 Einträgen gleich (Zähler), bei 5000 höchstens um die Sperrscheiben größer.
- Nebenläufigkeit: Aufgabenzeilen werden aufsteigend in Scheiben zu höchstens 1000 gesperrt; ein Sammelaufruf hält keine Sperre auf die ganze Tabelle `dbo.Aufgabe` (Maß-Probe (a)), gegenläufige Aufrufe enden ohne Deadlock (Maß-Probe (b)).
- Sicherheit: unsichtbar und nicht vorhanden sind byte-gleich; das Protokoll nennt nie Werte aus dem Körper (nur Zahl der Einträge, Grund, Index, Benutzer-Id); `Cache-Control: no-store`. Angriffsmatrix des security-reviewers vor dem Bau; ihre Zeilen werden Kriterien dieser Anforderung.
- Größe der API-Beschreibung: Zusammenfassung des Wegs höchstens 170 Zeichen; Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B — gemessen und im Bericht genannt, Grenzen unverändert.

## Akzeptanzkriterien

Ebene je Kriterium in Klammern (Vorschlag des planers): **I** Integration gegen den Interactor mit echter Test-Datenbank, **A** Akzeptanz über HTTP (API-Treiber, Sitzung und Key), **J** JavaScript-Test mit Fake-Strom. Browser-E2E: keiner — keine Maske, kein Hot Path.

### Alles oder nichts
- [x] (I) Gegeben #1 „A“, #2 „B“, #3 „C“ auf „Entwicklung“ (Version 1) und `mi` als Bearbeiterin, wenn sie die Titel „A1“, „B1“ und einen Titel aus 201 Zeichen sammelt, dann 400 `titel.ungueltig` mit `eintrag: 2`, Titel „A“, „B“, „C“, Versionen 1, 0 neue Historienzeilen, 0 Meldungen. (Fertig-Kriterium I0036, wörtlich)
- [ ] (I) Gegeben dieselben drei Aufgaben, wenn der dritte Eintrag statt eines Formfehlers (a) eine Aufgabe nur auf „Personal“, (b) eine Aufgabe, auf der `mi` nur eingeladen ist, (c) #3 mit `version: 1` nennt, nachdem #3 einmal einzeln geändert wurde (Stand 2), dann (a) 404 `aufgabe.nicht-gefunden`, (b) 403 `recht.fehlt`, (c) 409 `aufgabe.veraltet`, je mit `eintrag: 2`, und #1, #2 unverändert; ebenso, wenn ein Haken nach dem ersten Schreibblock wirft: 0 geänderte Aufgaben, 0 Historienzeilen (Mutant „Commit je Scheibe“ → rot).

### Grenzen vor der Arbeit
- [x] (I, A) Gegeben `mi` mit Bearbeitungsrecht, wenn sie 5000 Einträge schickt, dann 200; bei 5001 dann 400 `sammel.zu-gross` ohne `eintrag` und der Zähler der Datenbankaufrufe steht bei 0; bei `aenderungen: []` 400 `sammel.leer`; nennen Eintrag 0 und 3 dieselbe Aufgabe, 400 `sammel.doppelt` mit `eintrag: 3`.
- [x] (A) Gegeben ein Aufruf mit `Content-Length: 8 388 609`, wenn er ankommt, dann 413 `anfrage.zu-gross`, bevor der Körper gelesen ist; derselbe als chunked mit 9 MiB ebenfalls 413; ein gültiger Körper mit genau 8 388 608 Byte (8 × 1024 × 1024) wird angenommen.
- [x] (I) Gegeben ein Formfehler an Eintrag 4 und eine für `mi` unsichtbare Aufgabe an Eintrag 1, wenn sie gesammelt werden, dann 400 mit `eintrag: 4` — die Form aller Einträge geht dem Zustand vor, ein 400 verrät nichts über Existenz oder Recht; bei Formfehlern an 1 und 4 gewinnt 1.

### Kein zweiter Weg
- [ ] (A) Gegeben die Abtastung der Felder von `Aenderungsanfrage` (jedes Feld einzeln und alle zusammen, `null` bei Klasse und Fälligkeit, leere Labels, unverändert, veraltete Version, unbekannte Klasse, Eingeladener, Superadmin ohne Boardrecht, unsichtbar), wenn jede Änderung einmal über `PATCH /api/aufgaben/{guid}` und einmal als Sammelaufruf mit einem Eintrag läuft, dann sind Status, Code, Zustand der Aufgabe und Historienzeilen gleich, beim Sammelaufruf zusätzlich `eintrag: 0` an Fehlern; ein neues Feld der `Aenderungsanfrage` ohne Zeile in der Abtastung macht den Test rot.
- [ ] (A) Gegeben der Key von `mi`, wenn er die Aufrufe aus „Alles oder nichts“ und „Grenzen vor der Arbeit“ wiederholt, dann dieselben Antworten wie mit ihrer Sitzung; der Key eines Eingeladenen bekommt 403 `recht.fehlt` mit `eintrag`, und nichts ist geschrieben.

### Nebenläufigkeit
- [x] (I) Gegeben 200 Aufgaben, die zwei Sammelaufrufe in gegenläufiger Reihenfolge nennen, wenn beide 100-mal gleichzeitig laufen, dann endet jeder Aufruf mit 200 oder 409 `aufgabe.veraltet`, nie mit 500 und nie mit einem Deadlock (0 × Fehler 1205).

### Meldung und Oberfläche
- [ ] (I, J) Gegeben drei geänderte Aufgaben, zwei nur auf „Entwicklung“, eine auf „Entwicklung“ und „Personal“, wenn der Aufruf gelingt, dann gehen genau 2 Meldungen `aufgaben.geaendert` (Entwicklung: 3, Personal: 1), ohne Kennungen, erst nach dem Commit (Mutant „Meldung vor dem Commit“ → rot); ein Aufruf ohne Änderung oder mit Fehler meldet nichts; am offenen Board liest `strom.js` bei dieser Meldung das Board einmal neu, ein offenes Aufgabenfenster seinen Stand (ein Entwurf bleibt wie bei `aufgabe.geaendert`).

### API-Beschreibung
- [x] (A) Gegeben `GET /api/endpunkte` und `GET /api/openapi.json`, wenn sie gelesen werden, dann nennen sie `PATCH /api/aufgaben` mit Körper, Antwort und den Codes `sammel.zu-gross`, `sammel.leer`, `sammel.doppelt` und dem Feld `eintrag`; Zusammenfassung ≤ 170 Zeichen, Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, gemessene Größen im Bericht.

## Betroffene Verzeichnisstruktur
Rahmen und Art in `Source/KanbanE.BL/Aufgaben/Sammeln/` (A00152, A00153), die reinen Regeln bleiben in `Source/KanbanE.BL/Aufgaben/Aendern/`; Sichtbarkeit über `Aufgabensichtbarkeit` neben `SichtbarePlaetze` in `Source/KanbanE.BL/Boards/Platzierung/`; dünner Adapter in `Source/KanbanE.Web/Aufgaben/`; Oberfläche `Source/KanbanE.Web/wwwroot/strom.js` und die Fensterabschnitte mit `beiAufgabe`; Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests` und `KanbanE.AcceptanceTests`.

## Technische Überlegungen

Grundlage: [ADR-0098](../Dokumentation/ADRs/0098-sammelanfragen-in-einer-transaktion-ein-rahmen-fuer-alle-sammelwege-gesammelt-aendern-ueber-patch-api-aufgaben-mengenform-mit-den-regeln-des-einzelwegs-sperren-aufsteigend-in-bloecken-fehlerfeld-eintrag-eine-meldung-je-board.md), [A00152 Sammelrahmen](../Dokumentation/Architektur/A00152-sammelrahmen.md), [A00153 Aufgaben gesammelt ändern](../Dokumentation/Architektur/A00153-aufgaben-gesammelt-aendern.md), Aspekte X00004 (Zusatzfeld `eintrag`) und X00007 (Sperrfolge, Scheiben). Die Bubbles sind **Vorplanung** — welche es am Ende werden, entscheidet der entwickler.

### Ablauf
1. **Maß-Probe zuerst** (B1470, je Probe ≤ ½ h, Wegwerf-Datenbank): (a) Scheiben ohne Eskalation, (b) gegenläufige Listen 0 × 1205, (c) Mengenform am Messbestand; bei (a) oder (b) rot Befund statt Weiterbau (Rückfall ADR-0098 Entscheidung 3 C).
2. **Tür** (`Aufgabensammelendpunkt`, B1478): 401 → 415 → 413 (8 MiB vor dem Puffern) → UTF-8 und JSON-Tür
3. **Interactor** `AufgabenGesammeltAendern` (B1477)
   - 3.1 Zählung ohne Objekte (B1471): `sammel.zu-gross`, `sammel.leer`, `anfrage.ungueltig`
   - 3.2 Form aller Einträge, dann `sammel.doppelt` (B1472)
   - 3.3 eine Transaktion
     - 3.3.1 Stände scheibenweise aufsteigend sperren und lesen, sichtbare Plätze je Aufgabe (B1471, B1473)
     - 3.3.2 je Eintrag in Anfragereihenfolge 404 → 403 → 409 → Inhalt mit den unveränderten Regeln des Einzelwegs (B1474)
     - 3.3.3 mengenweise schreiben, Historie je Aufgabe (B1475)
   - 3.4 Commit, dann Meldungen je Board (B1476)
4. **Oberfläche**: `strom.js` nimmt `aufgaben.geaendert` auf (B1479)
5. **Durchsetzung**: Äquivalenz Sammel ≡ Einzelweg über die Felder der `Aenderungsanfrage` (B1480)

### Grobentwurf

**Wichtige Einstiegsstellen:** `MapPatch("/api/aufgaben")` in `KanbanE.Web/Aufgaben/` mit `.Wirkung(Wirkungen.AufgabeBearbeiten)`, `.AuchMitKey()`, kein `.AuchBeiPasswortpflicht()`, `Beschreibe(...)`; der Verteiler (A00080) bekommt die Meldungsart `aufgaben.geaendert`; `strom.js`.

**Klassen-Entwurf** (nach `csharp-stil`, Namen aus A00152/A00153):
- `AufgabenGesammeltAendern` (Interactor, Integration) — führt einen Sammelaufruf aus.
  - `Task<Sammelaenderungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, byte[] koerper, CancellationToken ct)`
- `Sammelaenderungsergebnis` (Ergebnis mit Fällen) — `Geaendert(Eintraege)`, `Unveraendert`, `ZuViele`, `Leer`, `Doppelt(i)`, `EintragUngueltig(i, Code)`, `EintragNichtGefunden(i)`, `EintragOhneRecht(i)`, `EintragVeraltet(i)`, `KlasseUnbekannt(i)`.
- `Sammelgrenze` (Konstanten) — 5000 Einträge, 8 MiB; der einzige Ort beider Zahlen.
- `Sammelzaehlung` (Operation, pur) — `Sammelzaehlergebnis Zaehle(ReadOnlySpan<byte> koerper, string feld)`.
- `Sammelreihenfolge` (Operation, pur) — Ids → aufsteigende Scheiben ≤ 1000.
- `Mengensperre`, `Mengenplaetze` (Operation, Ressourcenzugriff, wirft) — Stände und sichtbare Plätze scheibenweise.
- `Sammelentscheidung` (Operation, pur) — je Eintrag die Regeln des Einzelwegs, erster Fehler mit Index.
- `Sammelschreiber` (Operation, Ressourcenzugriff, wirft) — mengenweise schreiben, zählt seine Anweisungen für den Test.
- `Sammelmeldungen` (Operation, pur) — geänderte Aufgaben und Plätze → eine Meldung je Board.

### Änderungen an bestehenden Klassen
- `Abweisung` bzw. die Fehlerform (ADR-0073, A00121): Zusatzfeld `eintrag`; der Allquantor-Test der Fehlerform kennt es.
- `strom.js`: Meldungsart `aufgaben.geaendert` → Board und offene Fenster lesen neu.
- Testsprache: Key-Liste (`FalscheMethode.Keys`) +1 Weg, Eingeladenen-Allquantor (ADR-0088) mit gültigem Sammelkörper, Sichtbarkeitstest (ADR-0089) mit der Differenz „mit und ohne eine unsichtbare Aufgabe im Aufruf“, Endpunktgrenzen.

## Tests
Nach `test-pyramide`; Ebene je Kriterium steht am Kriterium.
- **Unit:** Zählung (5000/5001/0, verschachtelt, abgeschnitten), Scheiben, Formprüfung je Eintrag, Entscheidung je Eintrag, Meldungen je Board.
- **Integration gegen den Interactor** (echte Test-Datenbank, Uhr und Verteiler ersetzt): Alles-oder-nichts samt Haken, Zähler der Anweisungen bei 1/10/1000/5000, 5001 ohne Datenbankaufruf, Gegenlauf.
- **Akzeptanz über HTTP:** Körpergrenzen, Key, Äquivalenz zum Einzelweg, API-Beschreibung.
- **JavaScript:** `strom.js` mit Fake-Strom.
- **Rot-Beleg:** jeder neue Test war einmal rot (vor dem Bau oder über die Mutanten aus ADR-0098 „Durchsetzung“: Grenze 4999/5000/5001, Zählung nach der Datenbank, Scheibe 5000, absteigende Sperrfolge, Commit je Scheibe, Meldung vor dem Commit, Meldung je Aufgabe).
- **Messung (kein Gate):** Maß-Probe B1470 und 5000 Titeländerungen am Messbestand, Werte im Bericht.

## Abhängigkeiten
- Abhängig von: I0031 Mit API-Key aufrufen (gruen); I0094 Aufgabe im Dialog anlegen (gruen); I0035 Aufgaben seitenweise lesen und filtern (rot, auf `karte/35`: Mengenprädikat `Aufgabensichtbarkeit`, ADR-0097).
- Blockiert: keine Interaction trägt I0036 heute in `Braucht`; I0064 (Mehrfachauswahl bewegen, archivieren) und I0096 (mehrere Aufgaben aus einer Liste anlegen) setzen fachlich auf den Rahmen auf.

## Umfang
I0036: 11 Bubbles, 7 Standard (2 h) und 4 unklar (2–4 h) — gezählt 22–30 h (Richtwerte, ungemessen). Unklar: B1470 Maß-Probe, B1473 Stände mengenweise sperren und lesen, B1475 Mengenweise schreiben, B1480 Äquivalenz.

## Offene Fragen
- Keine an den Auftraggeber. Die PO-Fragen aus ADR-0098 sind entschieden (`AI-Team/po-entscheidungen.md`, #36 (1)–(3)).
- Liegt `Aufgabensichtbarkeit` beim Bau nicht auf `main`, legt der Bau die Mengenform an, und wer später merged, gleicht an (ADR-0098 Nr. 8).

## Manuelle Vorbereitungstätigkeiten
- Keine.

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Ein Agent, der nach einem Lauf 3000 Karten umbenennt oder umklassifiziert, braucht heute 3000 Einzelaufrufe; bricht er mittendrin ab, ist das Board halb geändert, und jeder Aufruf weckt jedes offene Board einzeln. Wenn ein Sammelaufruf alle Einträge in einer Transaktion schreibt und beim ersten Fehler nichts hinterlässt, dann gibt es keinen halben Stand mehr, und der Index `eintrag` sagt dem Agenten genau, welchen Eintrag er korrigieren muss. Weil je Eintrag dieselben Regeln, Rechte und Codes wie beim Einzelweg gelten und ein Äquivalenztest das bindet, entsteht kein zweiter, lockererer Schreibweg — die Stelle, an der ein Rechteleck am wahrscheinlichsten wäre. Grenzen vor der Datenbank, Sperren in aufsteigenden Scheiben und eine Meldung je Board halten einen 5000er-Aufruf davon ab, die Instanz oder die Ereignisströme zu blockieren. Hebel ist gerade dieser Rahmen, weil Mehrfachauswahl (I0064) und Anlegen aus einer Liste (I0096) auf ihm aufsetzen, statt je eigene Grenzen und Sperrfolgen zu erfinden.

## Missing-Docs
- Glossar: „Sammelanfrage“ fehlt; „Version“ (D00049) meint die Release-Version, der Stand einer Aufgabe (`version`, ADR-0048) hat keinen Eintrag (fachspezialist).
- Eskalationsschwelle der Zeilensperren in SQL Server ist hier nicht gemessen (ADR-0098: Herstellerdokumentation „Lock Escalation“); die Maß-Probe B1470 liefert den Beleg.

## Notizen

Optionen (ADR-0098): Zuschnitt B (Rahmen plus ein Weg je Art) — **gewählt**; Schreibform V2 (Mengenform mit den reinen Regeln des Einzelwegs) — **gewählt**; Sperren B (aufsteigend in Scheiben zu 1000) — **gewählt**; Fehlerform A (Code des Einzelwegs plus `eintrag`) — **gewählt**; Meldung B (eine je Board) — **gewählt**.

**Verworfene Alternativen:**
- Gemischter Stapel aller Arten: eine Sperrfolge und ein Rechtemodell für alles, Fehlerindex über Arten gemischt.
- Schleife über den Einzelweg (V1): rund 35 000 Round-Trips bei 5000 Einträgen (Vermutung), Sperren entsprechend lange.
- Je Eintrag eine Transaktion mit Gegenänderungen: Teilzustand sichtbar, bricht Leitplanke 7.
- Immer 400 mit Grund oder eine Liste aller Fehler: zweites Fehlervokabular bzw. Orakel über viele Einträge.
- Meldung je Aufgabe: 5000 Meldungen überlaufen den Kanal mit 32 Plätzen und schließen jedes Abo des Boards.

Drei Amigos (still, Empfehlung gilt): Grenzwert 5000/5001 und Körper 8 388 608/8 388 609 Byte → aufgenommen; Leerfall (`aenderungen: []`, alle Einträge unverändert) → aufgenommen (`sammel.leer` bzw. 200 ohne Meldung); Fehlfall (unsichtbar unter sichtbaren, Formfehler hinter Zustandsfehler) → aufgenommen; Wiederholung ohne `version` → verworfen (PO #36 (2), I0039).
