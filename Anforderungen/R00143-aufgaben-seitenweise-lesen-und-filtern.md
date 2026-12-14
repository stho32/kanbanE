---
id: R00143
status: Neu
datum: 2026-12-14
---

# R00143: Aufgaben seitenweise lesen und filtern

## Beschreibung

Ein Agent oder ein Mensch liest über `GET /api/aufgaben` alle Aufgaben, die er sehen darf, quer über alle Boards in Seiten: neueste Anlage zuerst, mit einem Verweis auf die nächste Seite, eingegrenzt durch die Filter Board, Spalte, Klasse, Signal, Zuständige und Label. Eine einzelne Aufgabe holt er direkt über Nummernkreis und Nummer (`GET /api/aufgaben/entwicklung/12`), so wie bisher über ihre GUID. Was er nicht sehen darf, kommt in keiner Antwort vor und verrät seine Existenz nicht: weder in der Liste noch über einen Filterwert, einen Cursor oder eine Nummer.

Diese Anforderung klammert das Feature F0112 „Seite, Direktweg und sechs Filter“ der Interaction I0035. Die Filter Schlüssel, Reservierung und Archiv sind eigene Features (F0113, F0114, F0115) und kommen mit den Interactions, die ihre Daten schreiben (I0039, I0037, I0111); deren Anforderungen nehmen das Kriterium „über `GET /api/aufgaben` auffindbar“ auf (PO #35 (1)). I0035 ist erst grün, wenn alle vier Features grün sind.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Mensch und Agent gleichberechtigt, der Agent über die REST-API), Zielbild 2 (Rechte je Board, API-Keys erben die Rechte ihres Benutzers), Leitplanke 12 (API einzelne Objekte p95 < 300 ms bei 100 000 Aufgaben, Listen seitenweise) und dem Auftrag „Ein Objekt kommt direkt, eine Liste verpackt und seitenweise“.

Nicht Umfang: `signal=due` und ein Filter nach Herkunft (PO #35 (2): die Regel „fällig“ steht einmal, mit I0066/I0067); eine Sortierwahl und eine Gesamtzahl (PO #35 (3a), (3d)); Oder-Verknüpfung und Textsuche (Boardsicht, I0066); die Oberfläche (I0128 liest diesen Weg); Sichtbarkeit boardloser Aufgaben für Anleger und Zuständige (Erweiterung durch I0128).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)

„Label“, „Signal“, „Klasse (einer Aufgabe)“ und „Seite (einer Liste)“ fehlen im Glossar (Missing-Docs).

## User Stories

### US-1
**Alle sichtbaren Aufgaben seitenweise lesen**

Als Agent der Software Factory mit dem Key von `mi` möchte ich alle Aufgaben, die `mi` sieht, Seite für Seite lesen, damit ich ohne Vorwissen über Boards und Spalten jede Aufgabe genau einmal finde.

**Szenario: Lauf über alle Seiten**
- **Gegeben** 250 Aufgaben auf „Entwicklung“ und „Personal“, `mi` sieht nur „Entwicklung“ mit 120 davon
- **Wenn** der Agent `GET /api/aufgaben?limit=50` ruft und jedem Verweis `weiter` folgt
- **Dann** kommen drei Seiten mit 50, 50 und 20 Aufgaben, neueste Anlage zuerst
- **Und** `weiter` ist auf den ersten beiden Seiten gesetzt und auf der dritten leer; jede der 120 Aufgaben kam genau einmal, keine von „Personal“

**Szenario: Ohne Angabe von `limit`**
- **Gegeben** dieselben 120 sichtbaren Aufgaben
- **Wenn** der Agent `GET /api/aufgaben` ohne Parameter ruft
- **Dann** enthält die Seite 50 Aufgaben und einen Verweis `weiter`

**Szenario: Während des Lesens ändert jemand das Board**
- **Gegeben** ein Lauf mit `limit=7` hat die erste Seite gelesen
- **Wenn** zwischen den Seiten eine Aufgabe angelegt, eine bewegt und an einer ein Label geändert wird
- **Dann** kommt jede Aufgabe, die beim Start vorhanden war und sichtbar blieb, genau einmal; die neu angelegte erscheint im nächsten Lauf

### US-2
**Die Liste eingrenzen**

Als Agent mit dem Key von `mi` möchte ich die Liste nach Board, Spalte, Klasse, Signal, Zuständiger und Label eingrenzen, damit ich nur die Aufgaben lese, die meine Arbeit betreffen.

**Szenario: Ein Filter**
- **Gegeben** auf „Entwicklung“ 12 Aufgaben mit Label „ui“ und 108 ohne
- **Wenn** der Agent `GET /api/aufgaben?label=ui` ruft
- **Dann** kommen genau die 12 Aufgaben mit Label „ui“, `weiter` leer

**Szenario: Mehrere Filter**
- **Gegeben** auf „Entwicklung“ in Spalte „In Arbeit“ 5 Aufgaben mit Klasse `bug`, davon 2 mit `mi` als Zuständiger
- **Wenn** der Agent `GET /api/aufgaben?board=entwicklung&spalte=<Id von „In Arbeit“>&klasse=bug&zustaendige=mi` ruft
- **Dann** kommen genau diese 2 Aufgaben

**Szenario: Kein Treffer**
- **Gegeben** kein sichtbares Board trägt eine Aufgabe mit Label „gibt-es-nicht“
- **Wenn** der Agent `GET /api/aufgaben?label=gibt-es-nicht` ruft
- **Dann** antwortet kanbanE 200 mit leerer Seite und leerem `weiter`

**Szenario: Tippfehler im Filternamen**
- **Gegeben** derselbe Bestand
- **Wenn** der Agent `GET /api/aufgaben?lable=ui` ruft
- **Dann** antwortet kanbanE 400 `lesen.filter-ungueltig` mit den Namen, die gelten — nie die ungefilterte Liste

### US-3
**Eine Aufgabe über ihre Nummer holen**

Als Agent mit dem Key von `mi` möchte ich eine Aufgabe über die Nummer holen, die auf der Karte steht (`entwicklung#12`), damit ich nicht erst ihre GUID suchen muss.

**Szenario: Nummer auf einem sichtbaren Board**
- **Gegeben** die Aufgabe `entwicklung#12` auf „Entwicklung“
- **Wenn** der Agent `GET /api/aufgaben/entwicklung/12` ruft
- **Dann** kommt Byte für Byte dasselbe Aufgabenbild wie über `GET /api/aufgaben/{guid}` dieser Aufgabe

**Szenario: Falsche Form der Nummer**
- **Gegeben** derselbe Bestand
- **Wenn** der Agent `GET /api/aufgaben/entwicklung/012` ruft
- **Dann** antwortet kanbanE 400 `aufgabe.ungueltig`

### US-4
**Nichts Unsichtbares verraten**

Als `mi`, die „Personal“ nicht sieht, möchte ich, dass jede Antwort der Liste und des Direktwegs genau so aussieht, als gäbe es „Personal“ nicht, damit ein Board ohne Recht für mich und meine Agenten nicht vorhanden ist.

**Szenario: Unsichtbares Board als Filter**
- **Gegeben** das Board „Personal“, das `mi` nicht sieht
- **Wenn** `mi` `GET /api/aufgaben?board=personal` und `GET /api/aufgaben?board=gibt-es-nicht` ruft
- **Dann** antworten beide mit derselben 404 `board.nicht-gefunden`, Körper und Kopfzeilen ohne `date` byte-gleich

**Szenario: Filterwert nur auf unsichtbarem Board**
- **Gegeben** das Label „gehalt“ kommt nur an Aufgaben auf „Personal“ vor
- **Wenn** `mi` `GET /api/aufgaben?label=gehalt` ruft
- **Dann** kommt dieselbe leere Seite wie für ein Label, das es nirgends gibt

**Szenario: Nummer einer unsichtbaren Aufgabe**
- **Gegeben** die Aufgabe `personal#3` auf „Personal“
- **Wenn** `mi` `GET /api/aufgaben/personal/3` ruft
- **Dann** antwortet kanbanE mit derselben 404 `aufgabe.nicht-gefunden` wie für `GET /api/aufgaben/entwicklung/99999`, die es nicht gibt

**Szenario: Recht entzogen mitten im Lauf**
- **Gegeben** `mi` hat die erste Seite gelesen, die Aufgaben von „Entwicklung“ enthält
- **Wenn** ein Administrator ihr das Recht auf „Entwicklung“ entzieht und sie `weiter` folgt
- **Dann** enthält die nächste Seite keine Aufgabe von „Entwicklung“

### US-5
**Superadmin sieht auch verwaiste Aufgaben**

Als Superadmin `sa` möchte ich in der Liste jede Aufgabe auf einem aktiven Board und jede Aufgabe ohne Board sehen, damit ich verwaiste Aufgaben finde (ADR-0091).

**Szenario: Verwaiste Aufgabe**
- **Gegeben** 250 Aufgaben auf aktiven Boards, 5 Aufgaben ohne Board und eine Aufgabe nur auf einem archivierten Board
- **Wenn** `sa` alle Seiten von `GET /api/aufgaben` liest
- **Dann** kommen 255 Aufgaben, die 5 verwaisten mit `boards: []`, die Aufgabe auf dem archivierten Board nicht
- **Und** für `mi` fehlen die 5 verwaisten

## Funktionale Anforderungen
- `GET /api/aufgaben` liefert `{aufgaben, weiter}`; jedes Element ist die Karte der Boardsicht mit `boards` (Slug, Titel, Spalte) nur der Boards, die der Aufrufer sieht.
- Reihenfolge fest: neueste Anlage zuerst; `limit` 1–200, Vorgabe 50; `nach` ist der Cursor aus `weiter`.
- `weiter` ist genau dann gesetzt, wenn nach der Seite noch mindestens eine sichtbare, passende Aufgabe folgt.
- Filter `board`, `spalte` (nur mit `board`), `klasse` (Schlüssel oder `none`), `signal` (Schlüssel oder `any`), `zustaendige` (Kürzel), `label` (höchstens 100 Zeichen), je höchstens einmal, und-verknüpft.
- Unbekannter Filtername, doppelter Name und nicht existierender Filterwert (Signal, Kürzel) sind 400; ein Klassenschlüssel, der weder Vorgabe der Instanz ist noch auf einem für den Aufrufer sichtbaren Board vorkommt, bekommt byte-gleich dieselbe 400 wie einer, den es nirgends gibt (`none` bleibt Sonderwert; PO #35, `AI-Team/po-entscheidungen.md` Zeile 545); Board oder Spalte unbekannt oder unsichtbar ist byte-gleich 404.
- `GET /api/aufgaben/{kreis}/{nummer}` liefert das Aufgabenbild wie der GUID-Weg; unbekannt, falsche Schreibweise des Kreises und nicht sichtbar sind dieselbe 404.
- Beide Wege gehen mit Sitzung und mit API-Key und stehen mit Parametern und Fehlern in der API-Beschreibung.
- Jede Aufgabe trägt eine unveränderliche Anlagefolge, die beim Einfügen über jeden Schreibweg vergeben wird; bestehende Aufgaben bekommen sie in der Reihenfolge ihrer Anlage.

## Nicht-funktionale Anforderungen
- Performance: am Messbestand (100 000 Aufgaben, 1 000 Boards) antwortet jede Seite — erste und tiefe, ohne Filter, mit jedem Filter und mit drei zusammen, `limit` 50 — in p95 < 300 ms einschließlich der Zusatzabfragen; abgenommen in der Messreihe am Programm mit drei Benutzern (40 Boards sichtbar; nur Board 7 mit 10 000 Karten; Superadmin), vorher/nachher bei vergleichbarer Last. Im Gate steht nur der Mechanismus: dieselbe Zahl Zusatzabfragen bei `limit` 1, 50 und 200.
- Sicherheit: eine Sichtbarkeitsregel für Liste und Einzelwege (Äquivalenztest); Filterwerte nur als Datenbankparameter; das Protokoll nennt nie Filterwerte, Titel oder Slugs im Wortlaut, den Direktweg nur als Vorlage `/api/aufgaben/{kreis}/{nummer}`; `Cache-Control: no-store`.
- Größe der Beschreibung: Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, Scheibe ≤ 16 384 B — gemessen, Grenzen unverändert.

## Akzeptanzkriterien

### Kriterium des Features (F0112)
- [ ] Gegeben 250 Aufgaben, von denen `mi` 120 auf „Entwicklung“ sieht, wenn sie mit Sitzung oder Key `GET /api/aufgaben` ruft und dem Verweis `weiter` folgt, dann kommt jede der 120 genau einmal, neueste Anlage zuerst, je Seite höchstens `limit` (Vorgabe 50, höchstens 200), und auf der letzten Seite ist `weiter` leer — Rechenbeispiel: `limit=50` ergibt 50 + 50 + 20 = 120 Aufgaben in drei Seiten, `weiter` gesetzt, gesetzt, leer; `limit=120` ergibt eine Seite mit leerem `weiter`, `limit=119` zwei Seiten (119 + 1).
- [ ] Gegeben derselbe Bestand, wenn `mi` je einen der Filter `board`, `spalte`, `klasse`, `signal`, `zustaendige`, `label` setzt, dann enthalten die Seiten genau die sichtbaren Aufgaben mit dieser Eigenschaft.
- [ ] Gegeben die Aufgabe `entwicklung#12`, wenn `mi` `GET /api/aufgaben/entwicklung/12` ruft, dann kommt Byte für Byte dasselbe Aufgabenbild wie über ihre GUID.

### Seite und Cursor
- [ ] Gegeben ein Lauf mit `limit=7`, wenn zwischen den Seiten Aufgaben angelegt, bewegt und mit Labels versehen werden, dann kommt jede Aufgabe, die beim Start vorhanden war und durchgehend passt, genau einmal (0 Doppel, 0 Fehlende).
- [ ] Gegeben `limit=0`, `201`, `01` oder `+5`, wenn die Liste gerufen wird, dann 400 `lesen.limit-ungueltig`; ohne `limit` gilt 50.
- [ ] Gegeben ein unlesbarer Cursor, einer mit 65 Zeichen oder einer mit falscher Version in `nach`, wenn die Liste gerufen wird, dann 400 `lesen.cursor-ungueltig`.
- [ ] Gegeben eine Seite, deren nächste Aufgabe für den Aufrufer unsichtbar ist, wenn die Seite geliefert wird, dann nennt `weiter` nur die letzte gelieferte Aufgabe; die Antwort ist mit und ohne die unsichtbare Aufgabe byte-gleich bis auf die Zahl `Eingang` im Cursor (`weiter`, beim Folgeaufruf `nach`; Zeile 8 der festen Ausnahmeliste, A00144, PO #35 Zeile 546): `weiter` ist in beiden Welten gesetzt oder in beiden leer, und der Vergleich nimmt genau `weiter` und `nach` aus — dieselbe Abweichung in einem anderen Feld (Element, `boards`, Direktweg) macht ihn rot.

### Filter
- [ ] Gegeben jeder Name der Positivliste (`board`, `spalte`, `klasse`, `signal`, `zustaendige`, `label`, `nach`, `limit`) und jeder andere Name (darunter `Board`, `lable`, `schluessel`, `reserviert`, `archiv`), wenn er gesendet wird, dann wirkt jeder Name der Liste, und jeder andere ist 400 `lesen.filter-ungueltig` (Abtastung über die ganze Liste, nicht Beispiele).
- [ ] Gegeben ein Name zweimal (`label=a&label=b`) oder `spalte` ohne `board`, wenn die Liste gerufen wird, dann 400 `lesen.filter-ungueltig`.
- [ ] Gegeben `klasse=gibt-es-nicht`, `signal=due` oder `zustaendige=xx` ohne solche Person, wenn die Liste gerufen wird, dann 400 `lesen.filter-ungueltig`; `klasse=none` liefert die Aufgaben ohne Klasse, `signal=any` die mit mindestens einem Signal.
- [ ] Gegeben `label` mit 101 Zeichen oder einem Steuerzeichen, wenn die Liste gerufen wird, dann 400; ein Label mit 100 Zeichen ohne Treffer ist 200 mit leerer Seite.
- [ ] Gegeben `label=' OR 1=1 --`, wenn die Liste gerufen wird, dann 200 mit leerer Seite.

### Nur Sichtbares
- [ ] Gegeben eine Welt mit Aufgaben auf sichtbarem, unsichtbarem, archiviertem und gelöschtem Board, auf zwei Boards teils sichtbar und ohne Board, wenn jeder der Benutzer eingeladen, Bearbeiter, Administrator, ohne Recht und Superadmin alle Seiten bei `limit` 1, 50 und 200 liest, dann ist die Menge genau die der Aufgaben, die er über die Einzelwege sieht.
- [ ] Gegeben `board=personal` (unsichtbar) und `board=gibt-es-nicht`, wenn `mi` die Liste ruft, dann dieselbe 404 `board.nicht-gefunden`, byte-gleich; eine Spalte eines anderen Boards ist 404 `spalte.nicht-gefunden`; ein sichtbares Board ohne Treffer ist 200 mit leerer Seite.
- [ ] Gegeben eine Aufgabe auf „Entwicklung“ und „Personal“, wenn `mi` sie in der Liste liest, dann nennt `boards` nur „Entwicklung“, und kein Text von „Personal“ steht in der Antwort.
- [ ] Gegeben die Klasse `kl-p`, die nur das für `mi` unsichtbare Board „Personal“ eingeführt hat, und `klasse=gibt-es-nicht`, wenn `mi` die Liste mit je einem der beiden ruft, dann zweimal dieselbe 400 `lesen.filter-ungueltig`, byte-gleich; ein Schlüssel der Instanzvorgabe ohne Treffer ist 200 mit leerer Seite, und `kl-p` ist für die Administratorin von „Personal“ 200 (Matrix D6, Mutant M6).
- [ ] Gegeben ein Label, eine Zuständige oder ein Signal, das nur an Aufgaben auf unsichtbaren Boards vorkommt, wenn `mi` danach filtert, dann dieselbe leere Seite wie für einen Wert, den es nirgends gibt.
- [ ] Gegeben `mi` liest Seite 1 mit Aufgaben von „Entwicklung“, wenn ihr das Recht entzogen wird und sie `weiter` folgt, dann enthält Seite 2 keine Aufgabe von „Entwicklung“.
- [ ] Gegeben 5 Aufgaben ohne Board, wenn `sa` und `mi` alle Seiten lesen, dann sieht `sa` sie mit `boards: []`, `mi` nicht.

### Direktweg
- [ ] Gegeben unbekannter Kreis, `Entwicklung/12` (falsche Schreibweise), eine Nummer ohne Aufgabe und `personal/3` (unsichtbar), wenn `mi` den Direktweg ruft, dann viermal dieselbe 404 `aufgabe.nicht-gefunden`, byte-gleich.
- [ ] Gegeben Nummer `0`, `012`, `+1` oder `9223372036854775808`, wenn der Direktweg gerufen wird, dann 400 `aufgabe.ungueltig`.
- [ ] Gegeben eine Aufgabe in einem globalen Nummernkreis `NUM`, wenn `GET /api/aufgaben/NUM/7` gerufen wird, dann kommt ihr Aufgabenbild; `num/7` ist 404.
- [ ] Gegeben `GET /api/aufgaben/{guid}/kommentare`, wenn er nach dem Bau gerufen wird, dann antwortet er unverändert.

### Zugang, Beschreibung, Arbeit je Seite
- [ ] Gegeben der Key von `mi`, wenn er beide Wege ruft, dann dieselben Antworten wie mit ihrer Sitzung; beide Wege stehen in der festen Liste des Key-Zugangs.
- [ ] Gegeben `GET /api/endpunkte`, `?weg=/api/aufgaben` und `GET /api/openapi.json`, wenn sie gelesen werden, dann nennen sie beide Wege mit jedem Parameter und jedem Fehlercode; Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, Scheibe ≤ 16 384 B.
- [ ] Gegeben eine Seite mit `limit` 1, 50 und 200, wenn sie gelesen wird, dann zählt der Lese-Ort jedes Mal dieselbe Zahl Zusatzabfragen, höchstens vier.
- [ ] Gegeben eine Aufgabe, die über `POST /api/aufgaben` angelegt wird, und eine, die ausgegliedert wird, wenn die Liste danach gelesen wird, dann stehen beide vor allen älteren; kein Schreibweg ändert die Anlagefolge einer bestehenden Aufgabe.
- [ ] Gegeben ein Datenbankfehler beim Lesen mit `label=<Markenwort>`, wenn die Liste gerufen wird, dann 500, und das Protokoll enthält das Markenwort nicht.
- [ ] Gegeben der Direktweg mit einem Markenwort als Kreis und der Nummer `987654321` — auch als `/API/AUFGABEN/…`, mit leeren Abschnitten (`//api/aufgaben//…`) und mit Endschrägstrich, mit den Antworten 200, 400, 401 und 404 —, wenn das Protokoll danach gelesen wird, dann steht als Pfad in jeder Zeile nur die Vorlage `/api/aufgaben/{kreis}/{nummer}`, und weder das Markenwort noch `987654321` kommen im Protokoll vor (ADR-0097 Nr. 5, Matrix G4, Mutant M13).

## Betroffene Verzeichnisstruktur
Logik der Liste in `Source/KanbanE.BL/Aufgaben/Liste/` (Interactor, Abfrageform, Cursor, Lese-Repository, A00151); Prädikat neben `SichtbarePlaetze` in `Source/KanbanE.BL/Boards/Platzierung/`; Kreis und Nummer als zweite Eingabe in `Source/KanbanE.BL/Aufgaben/Lesen/`; Migration in `Source/KanbanE.BL/Migrationen/`; dünne Adapter in `Source/KanbanE.Web/Aufgaben/`; Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests` und `KanbanE.AcceptanceTests` (Testsprache `Aufgaben/`, `Sichtbarkeit/`, `Api/`).

## Technische Überlegungen

Grundlage: [ADR-0097](../Dokumentation/ADRs/0097-aufgaben-seitenweise-lesen-und-filtern-schluessel-cursor-ueber-eine-unveraenderliche-anlagefolge-eingang-eine-sichtbarkeitsregel-an-einer-stelle-gleichheitsfilter-mit-positivliste-direktweg-ueber-kreis-und-nummer.md) (Entscheidungen 1–6, 8, 9), [A00151](../Dokumentation/Architektur/A00151-aufgabenliste-lesen.md), Ergänzungen A00031, A00098, A00144, X00015, X00002. Die Bubbles sind **Vorplanung** — welche es am Ende werden, entscheidet der entwickler.

### Ablauf
1. **Liste** (`Aufgabenlisteendpunkt` → `AufgabenSeiteLesen`)
   - 1.1 Abfrage lesen: Positivliste, je Name einmal, Form aller Parameter, dann `nach`, dann `limit` → `Aufgabenabfrage` oder 400 (B1458, B1459)
   - 1.2 Filterwerte auflösen: Board über die Sichtbarkeit, Spalte des Boards, Klasse, Signal, Kürzel → Ids oder 404/400 (B1461)
   - 1.3 Schlüssel der Seite: `TOP (limit + 1)` mit `Eingang < @nach`, `Aufgabensichtbarkeit`, Filterfragmenten, `ORDER BY Eingang DESC` (B1460, B1462)
   - 1.4 Seite ausstatten: höchstens vier Zusatzabfragen für die ganze Seite, `boards` nur sichtbar (B1463)
   - 1.5 `weiter` aus dem `Eingang` der letzten gelieferten Zeile, wenn Zeile `limit + 1` existiert (B1464)
2. **Direktweg** (`Aufgabennummerendpunkt` → `AufgabeLesen` mit Kreis und Nummer)
   - 2.1 Form prüfen, über `UX_Aufgabe_Nummer` zur GUID auflösen (B1466)
   - 2.2 weiter wie der GUID-Weg; nicht gefunden und nicht sichtbar dieselbe 404 (B1467)
3. **Migration** `0047` (Nummer beim Bau über `main` und alle `karte/*` erneut prüfen; `0046` ist auf `karte/298` geplant): Folge `dbo.AufgabeEingang`, Spalte `Aufgabe.Eingang` mit Rückfüllung nach `(AngelegtAm, Id)`, `UX_Aufgabe_Eingang`, `IX_Platz_Aufgabe` (B1457)

### Grobentwurf

**Wichtige Einstiegsstellen:** die beiden `MapGet` in `KanbanE.Web/Aufgaben/` (Wirkung `sichtbare` bzw. `aufgabe`, `.AuchMitKey()`, `Beschreibe(...)`); die Migration beim Start; `AufgabeLesen` für die zweite Eingabe.

**Klassen-Entwurf** (nach `csharp-stil`):
- `AufgabenSeiteLesen` (Interactor, Integration) — liest eine Seite für einen Benutzer.
  - `Task<Aufgabenseitenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenabfrage abfrage, CancellationToken ct)`
- `Aufgabenabfrage` (DTO, immutable) — geprüfte Form aller Parameter.
- `Aufgabenabfrageform` (Operation, pur) — Parameter → `Aufgabenabfrage` oder `FormFalsch`.
- `Aufgabencursor` (Einzelwert) — `Eingang` ↔ Text.
- `Aufgabenseitenergebnis` (Ergebnis mit Fällen) — `Seite{Aufgaben, Weiter}`, `FormFalsch(Grund)`, `BoardUnbekannt`, `SpalteUnbekannt`, `WertUnbekannt`.
- `AufgabenlisteRepository` (Operation, Ressourcenzugriff, wirft) — Filterwerte auflösen, Schlüssel der Seite, Seite ausstatten; zählt seine Abfragen für den Test.
- `Aufgabensichtbarkeit` (SQL-Baustein neben `SichtbarePlaetze`) — dieselbe Regel wie `SiehtDieAufgabe` als Prädikat für Mengen.
- `Aufgabennummer` (Einzelwert) — Kreis und Nummer in geprüfter Form.

### Änderungen an bestehenden Klassen
- `AufgabeLesen` / `AufgabenleseRepository`: zweite Eingabe Kreis und Nummer, Auflösung zur GUID, Ausgabe unverändert.
- `SichtbarePlaetze` bzw. Topic `Boards/Platzierung`: Nachbar `Aufgabensichtbarkeit`.
- Testsprache: `FalscheMethode.Keys` (feste Liste +2), Sichtbarkeitstest S1–S6 und Inventar A00144 (+2 Wege), `BoardzustandFilterSqlTests` (Abtastung der neuen Abfrage), `Endpunktgrenzen`.

## Tests
Nach `test-pyramide`; Ebene je Kriterium:
- **Unit:** Abfrageform mit Abtastung der Positivliste, Cursor-Rundlauf und -Grenzen, Form von Kreis und Nummer.
- **Integration gegen den Interactor** (echte Test-Datenbank): Äquivalenztest Liste gegen `SiehtDieAufgabe` (Welt mit allen Fällen, fünf Benutzerarten, `limit` 1/50/200, Superadmin-Durchgriff und verwaiste Aufgabe), Lauftest auf Doppel und Fehlende (feste Eingriffspunkte, zufällige Reihenfolge mit Seed, nicht an Wartezeit gebunden), Zähler der Zusatzabfragen, Filter einzeln und kombiniert, Einschleusung, Migration samt Rückfüllung und Architekturtest „kein Weg schreibt `Eingang`“.
- **Akzeptanz über den echten Einstieg** (API-Treiber, Sitzung und Key): Kriterium des Features, 400/404 byte-gleich, Sichtbarkeitstest S1–S6 um beide Wege, Beschreibung und Größe, Protokoll ohne Filterwert und mit dem Direktweg nur als Vorlage.
- **E2E (Browser):** keiner — keine Oberfläche, nicht Hot Path.
- **Rot-Beleg:** jeder neue Test war einmal rot (vor dem Bau oder über die Mutanten in B1457, B1460, B1462, B1468).
- **Messung (kein Gate):** Messreihe p95 < 300 ms am Messbestand, Werte im Bericht.

## Abhängigkeiten
- Abhängig von: I0031 Mit API-Key aufrufen (gruen); I0094 Aufgabe im Dialog anlegen (gruen).
- Blockiert: F0113 Filter Schlüssel, F0114 Filter Reservierung, F0115 Filter Archiv (brauchen F0112); I0128 Aufgabenliste seitenweise (Oberfläche liest diesen Weg).

## Umfang
F0112: 13 Bubbles, 6 Standard (2 h) und 7 unklar (2–4 h) — gezählt 26–40 h (Richtwerte, ungemessen). Nicht enthalten: F0113, F0114, F0115 (bis Feature geplant, Bubbles erst, wenn I0039, I0037, I0111 nahen).

## Offene Fragen
- Keine an den Auftraggeber. Die Nummer der Migration (`0047`) ist Stand 2026-12-14 und wird beim Bau erneut geprüft.

## Manuelle Vorbereitungstätigkeiten
- Keine.

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Ein Agent kann heute Aufgaben nur je Spalte eines Boards lesen, das er schon kennt, und eine Aufgabe nur über ihre GUID holen — die Nummer `entwicklung#12`, die Menschen nennen, führt ihn nirgends hin. Wenn `GET /api/aufgaben` alle sichtbaren Aufgaben in einer festen, unveränderlichen Anlagefolge seitenweise liefert, dann findet ein Agent ohne Vorwissen jede Aufgabe genau einmal, auch während andere das Board ändern, und grenzt mit sechs Filtern ein, ohne dass ein Tippfehler ihm still eine ungefilterte Liste unterschiebt. Weil Liste und Einzelwege dieselbe Sichtbarkeitsregel benutzen und ein Äquivalenztest sie bindet, entsteht mit dem neuen Weg kein zweiter, abweichender Begriff von „sichtbar“ — die Stelle, an der ein Leck am wahrscheinlichsten wäre. Der Direktweg über Kreis und Nummer schließt die Lücke zwischen dem, was Menschen sagen, und dem, was die API annimmt. Hebel ist gerade dieser Weg, weil I0128 (Aufgabenliste in der Oberfläche) und die drei späteren Filter auf ihm aufsetzen, statt je eigene Lesewege zu bauen.

## Missing-Docs
- Glossar: „Label“, „Signal“, „Klasse (einer Aufgabe)“ und „Seite (einer Liste)“ fehlen (fachspezialist).

## Notizen

Optionen (ADR-0097): Seitenform C (Schlüssel-Cursor über neue Anlagefolge) — **gewählt**; Sichtbarkeit B (ein Prädikat mit Äquivalenztest) — **gewählt**; Filter A (Gleichheit mit Positivliste) — **gewählt**; Direktweg A (`/{kreis}/{nummer}`) — **gewählt**; fehlende Daten B (sechs Filter jetzt) — **gewählt**, PO #35 (1).

**Verworfene Alternativen:**
- Offset-Seiten: Doppel und Lücken bei Änderungen zwischen zwei Aufrufen, Kosten wachsen mit der Tiefe.
- Cursor über `(AngelegtAm, Id)`: nachgetragene Aufgaben rutschen hinter den Cursor eines laufenden Laufs.
- Sichtbarkeit im Listen-SQL neu geschrieben: zweite Kopie der Regel, die I0128 vergessen würde.
- Filtersprache in einem Parameter und unbekannte Namen ignorieren: Freitext-Parser in der Tür bzw. stille ungefilterte Liste.
- Alle neun Filter jetzt mit leeren Tabellen: Schema ohne Schreiber, geratene Form von Reservierung und Archiv.

Drei Amigos (still, Empfehlung gilt): Grenzwert `limit` 200/201 und Label 100/101 → aufgenommen; Leerfall (sichtbares Board ohne Treffer, Wert ohne Treffer) → aufgenommen als 200 leer; Fehlfall (Wert nur auf unsichtbarem Board) → aufgenommen als byte-gleich leer; Seite genau `limit` lang am Ende → aufgenommen (`limit=120` bei 120 sichtbaren).

**Nachtrag 2026-12-14** (Karte #35, Lauf 35-planer-2; PO `AI-Team/po-entscheidungen.md` Zeilen 545–546, Berichte 35-product-owner-2 und 35-architekt-2; ADR-0097 Nr. 2, 5, 6; A00144 Zeile 8; Angriffsmatrix-I0035 D6, F5, G4): (1) Filter `klasse` gilt gegen die sichtbare Menge — Funktionale Anforderung „nicht existierender Filterwert“ präzisiert, Kriterium `kl-p` gegen `gibt-es-nicht` neu unter „Nur Sichtbares“; (2) Kriterium „nächste Aufgabe unsichtbar“: `weiter`/`nach` tragen die Zahl `Eingang` als achte Zeile der festen Ausnahmeliste, der Rest der Antwort bleibt byte-gleich; (3) Kriterium „Direktweg im Protokoll nur als Vorlage“ neu, dazu Nicht-funktionale Anforderung Sicherheit und Tests. User Stories keine betroffen.
