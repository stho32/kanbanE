---
id: R00157
status: In Arbeit
datum: 2026-12-15
---

# R00157: Spaltenwechsel lesen

## Beschreibung

Ein Agent oder ein Mensch liest über `GET /api/boards/{slug}/spaltenwechsel` die Spaltenwechsel eines Boards, das er sehen darf. Er bekommt sie seitenweise in zeitlicher Folge: je Wechsel die Aufgabe, die Herkunfts- und die Zielspalte, den Zeitpunkt und die Person. Ein nachgetragener Wechsel steht an seinem fachlichen Platz und ist als nachgetragen erkennbar. Eingrenzen lässt sich die Liste nach Aufgabe, Zeitraum und Zielspalte. Was der Aufrufer nicht sieht, verrät der Weg nicht: Ein unsichtbares Board ist 404 wie ein unbekanntes, und eine Aufgabe, die er heute nicht sieht, steht nur mit ihrer Kennung da.

Diese Anforderung klammert die Interaction I0043 „Spaltenwechsel lesen“ (D0006). Die Board- und Aufgabenereignisse samt `recht.*` sind die eigene Interaction I0258 „Board-Ereignisse lesen“, die Anzeige ist I0259 „Verlauf-Reiter des Boards“ (PO #43 (2) 2026-12-15).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Mensch und Agent gleichberechtigt, der Agent über die REST-API), Zielbild 2 (API-Keys erben die Rechte ihres Benutzers), Zielbild 4 (vollständiges Archiv, Nachtragen mit früherem Zeitpunkt, Verlauf wird daraus gerechnet).

Nicht Umfang: Board- und Aufgabenereignisse (I0258), die Oberfläche (I0259), der Verlauf einer Karte (I0113), ein Weg über alle Boards, eine Folge nach Schreibnummer („alles seit Nummer n“, erst mit einem Verbraucher), die Filter `vonSpalte` und `person` (kein Verbraucher).

### Domänenbezug
- [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Nachtragen](../Dokumentation/Domaenenwissen/D00017-nachtragen.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

## User Stories

### US-1
**Wechsel eines Boards in zeitlicher Folge lesen**

Als Agent `entw`, der mit dem Key von `st` die Arbeit auf „Entwicklung“ auswertet, möchte ich die Spaltenwechsel des Boards in zeitlicher Folge lesen, damit ich Durchlauf und Wartezeiten jeder Karte ohne Oberfläche nachvollziehen kann.

**Szenario: drei Bewegungen**
- **Gegeben** #1 wurde auf „Entwicklung“ angelegt (Zugang in „Offen“) und dann nach „In Arbeit“, „Prüfung“ und „Erledigt“ bewegt, die mittlere Bewegung durch `entw` über den Key von `st`
- **Wenn** `entw` `GET /api/boards/entwicklung/spaltenwechsel` ruft
- **Dann** kommen vier Wechsel in der Folge der Zeitpunkte, der erste mit `von: null`
- **Und** jeder nennt Aufgabe (Kennung, Nummer, Titel), `von`, `nach`, `zeitpunkt` und `person`; der mittlere trägt `person` `entw` und `ueber` `st`, die anderen `ueber: null`

**Szenario: Nachtrag am fachlichen Platz**
- **Gegeben** derselbe Verlauf, und `mi` (Administratorin) trägt danach einen Wechsel von #2 mit Zeitpunkt vor der ersten Bewegung von #1 nach
- **Wenn** die Wechsel gelesen werden
- **Dann** steht der Nachtrag vor der ersten Bewegung von #1, mit `nachgetragen: true` und einem `geschriebenAm` nach allen anderen

### US-2
**Seitenweise ohne Doppel und Lücke**

Als Agent, der den ganzen Verlauf eines Boards liest, möchte ich über `weiter` Seite für Seite lesen, damit ich jeden Wechsel genau einmal bekomme, auch wenn viele denselben Zeitpunkt tragen.

**Szenario: 120 Wechsel bei `limit=50`**
- **Gegeben** 120 Wechsel auf „Entwicklung“
- **Wenn** `entw` mit `limit=50` liest und `weiter` folgt
- **Dann** kommen drei Seiten mit 50, 50 und 20 Wechseln; `weiter` ist auf der dritten `null`; jede Nummer kommt genau einmal

**Szenario: falsche Eingaben**
- **Gegeben** ein Aufruf mit `lmit=10`, mit `limit=201`, mit einem Cursor aus 65 Zeichen oder mit `ab=2026-12-01T08:00` (ohne Versatz)
- **Wenn** der Weg gerufen wird
- **Dann** antwortet er 400 mit `lesen.filter-ungueltig`, `lesen.limit-ungueltig`, `lesen.cursor-ungueltig` bzw. `lesen.filter-ungueltig` und liefert nie still die ungefilterte Liste

### US-3
**Nur Sichtbares**

Als Mitglied des Teams `jb`, das „Personal“ nicht sehen darf, möchte ich über diesen Weg nichts von „Personal“ erfahren, damit die Rechte je Board auch für den Verlauf gelten.

**Szenario: unsichtbares Board**
- **Gegeben** `jb` hat kein Recht auf „Personal“
- **Wenn** er `GET /api/boards/personal/spaltenwechsel` und `GET /api/boards/gibt-es-nicht/spaltenwechsel` ruft
- **Dann** bekommt er zweimal dieselbe 404 `board.nicht-gefunden`, byte-gleich

**Szenario: Aufgabe hat das Board verlassen**
- **Gegeben** #3 wurde auf „Entwicklung“ bewegt und liegt heute nur noch auf „Personal“
- **Wenn** `jb` die Wechsel von „Entwicklung“ liest
- **Dann** stehen die Wechsel von #3 mit `aufgabe` nur als Kennung, ohne Nummer und Titel

### US-4
**Filter**

Als Agent, der nur einen Ausschnitt braucht, möchte ich nach Aufgabe, Zeitraum und Zielspalte eingrenzen, damit ich nicht den ganzen Verlauf lesen muss.

**Szenario: Zeitraum und Zielspalte**
- **Gegeben** Wechsel am 1., 2. und 3. Dezember, zwei davon nach „Prüfung“
- **Wenn** `entw` `ab=2026-12-02T00:00:00+01:00&bis=2026-12-03T00:00:00+01:00` bzw. `nachSpalte=<Id von Prüfung>` setzt
- **Dann** kommt genau der Wechsel vom 2. Dezember bzw. genau die zwei nach „Prüfung“

## Funktionale Anforderungen
- `GET /api/boards/{slug}/spaltenwechsel` liefert `{wechsel: [...], weiter: <Text> | null}` mit Sitzung oder Key.
- Folge nach `(Zeitpunkt, Nr)` aufsteigend; `limit` 1–200, Vorgabe 50; `nach` ist der Cursor, `weiter` steht genau dann, wenn noch ein passender Wechsel folgt.
- Element: `nr`, `aufgabe {id, nummer?, titel?}`, `von` (`null` = Zugang), `nach` je `{id, name, entfernt}`, `zeitpunkt`, `geschriebenAm`, `nachgetragen`, `person`, `ueber`.
- Filter `aufgabe`, `ab` (einschließlich), `bis` (ausschließlich), `nachSpalte`; Positivliste, jeder Name höchstens einmal.
- Der Weg steht in der Beschreibung (`GET /api/endpunkte`, `?weg=`, `openapi.json`) mit Parametern und Fehlercodes.

## Nicht-funktionale Anforderungen
- Performance: Zahl der Abfragen je Seite unabhängig von `limit` (Zähler im Gate); Ziel p95 < 300 ms je Seite bei 300 000 Wechseln auf einem Board wird in der Messung abgenommen, nicht im Gate (ADR-0111, Factory `zeitkriterien.md`).
- Sicherheit: neue Lesegrenze (Verlauf, Personen, Zeitpunkte); nie Anmeldename oder Benutzer-Id; Filterwerte nie im Protokoll; Ausnahme 9 der Sichtbarkeitsliste A00144 (`nr`, `weiter`, `nach` tragen die globale Ereignisnummer, nur an diesem Weg, PO #43 (1)).
- Größe der Beschreibung: Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, Scheibe ≤ 16 384 B, gemessen; die Grenzen werden nicht angehoben.

## Akzeptanzkriterien

Ebene je Kriterium in Klammern: Integration = gegen den Interactor in-process mit SQL Server; Akzeptanz = über den echten Einstieg (B1635), bzw. die Allquantor-Abtastungen, die den Weg aus der Beschreibung nehmen. Kein Browser.

### Inhalt und Folge
- [x] Gegeben drei Bewegungen von #1 auf „Entwicklung“, wenn ein Agent die Spaltenwechsel des Boards seitenweise liest, dann bekommt er je Wechsel Aufgabe, von, nach, Zeitpunkt und Person in zeitlicher Folge. (Integration)
- [x] Gegeben #1 wurde auf „Entwicklung“ angelegt, wenn die Wechsel gelesen werden, dann steht der Zugang als erster Wechsel mit `von: null`; eine inzwischen entfernte Spalte steht mit ihrem Namen und `entfernt: true`. (Integration)
- [x] Gegeben ein nachgetragener Wechsel mit Zeitpunkt vor allen anderen, wenn die Wechsel gelesen werden, dann trägt er `zeitpunkt` (fachlich), `geschriebenAm`, `nachgetragen: true` und Person und steht in der zeitlichen Folge an seinem fachlichen Platz. (Integration)
- [x] Gegeben `entw` bewegt #1 über den Key von `st`, wenn die Wechsel gelesen werden, dann ist `person` `entw` und `ueber` `st`; kein Element nennt einen Anmeldenamen oder eine Benutzer-Id. (Integration)

### Seiten
- [x] Gegeben 120 Wechsel und eine Gruppe von 20 000 Wechseln mit demselben Zeitpunkt, wenn alle Seiten mit `limit` 1, 50 und 200 gelesen werden, dann kommt jeder Wechsel genau einmal in der Folge (bei 120 und `limit=50`: 50 + 50 + 20, `weiter` auf der dritten Seite `null`), und der Lese-Ort zählt je Seite dieselbe Zahl Abfragen. (Integration)
- [x] Gegeben ein unbekannter Name (`lmit`, `Aufgabe`, `vonSpalte`), ein doppelter Name, `limit` 0, 201 oder `01`, ein unlesbarer Cursor oder einer mit 65 Zeichen, eine Zeit ohne Versatz oder `bis` ≤ `ab`, wenn der Weg gerufen wird, dann 400 mit `lesen.filter-ungueltig`, `lesen.limit-ungueltig` bzw. `lesen.cursor-ungueltig`, in der Rangfolge Form → `nach` → `limit` → Board. (Integration)

### Filter
- [x] Gegeben Wechsel am 1., 2. und 3. Dezember, zwei davon nach „Prüfung“, wenn `ab=2026-12-02T00:00:00+01:00&bis=2026-12-03T00:00:00+01:00`, `nachSpalte` oder `aufgabe` gesetzt wird, dann kommen genau die passenden Wechsel; eine Aufgabe oder Spalte, die es nur auf einem unsichtbaren Board gibt, ergibt dieselbe leere Seite wie ein Wert, den es nirgends gibt. (Integration)

### Nur Sichtbares
- [x] Gegeben `jb` sieht „Personal“ nicht, wenn er die Wechsel von „Personal“, eines unbekannten, eines archivierten und eines gelöschten Boards liest, dann viermal dieselbe 404 `board.nicht-gefunden`, byte-gleich; und die Antwort für „Entwicklung“ ist mit und ohne Wechsel auf „Personal“ byte-gleich bis auf genau `nr`, `weiter` und `nach` (Ausnahme 9). (Akzeptanz)
- [x] Gegeben #3 hat „Entwicklung“ verlassen und liegt nur auf „Personal“, wenn `jb` die Wechsel von „Entwicklung“ liest, dann nennt `aufgabe` für #3 nur die Kennung, ohne Nummer und Titel. (Integration)

### Zugang und Beschreibung
- [x] Gegeben der Key von `mi`, wenn er den Weg ruft, dann dieselbe Antwort wie mit ihrer Sitzung, mit `Cache-Control: no-store`; der Weg steht in der festen Liste des Key-Zugangs und in `GET /api/endpunkte`, `?weg=` und `openapi.json` mit jedem Parameter und Fehlercode; Kurzform ≤ 24 576 B und Vollform ≤ 49 152 B, gemessen. (Akzeptanz)

## Betroffene Verzeichnisstruktur
Logik in `Source/KanbanE.BL/Ereignisse/Wechsel/` (Interactor `SpaltenwechselLesen`, `Wechselabfrage`, `Wechselcursor`, Lese-Repository, A00167); Cursor-Hülle `Cursortext` im Topic Abfragen (A00102); je ein Lesezugang in den Topics Boards (Spaltennamen), Aufgaben (Köpfe und Sichtbarkeit) und Personen (Namen); dünner Adapter `Source/KanbanE.Web/Boards/Spaltenwechselendpunkt.cs`; Tests spiegeln die Themenordner (`KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests`).

## Technische Überlegungen

Grundlage: ADR-0111 (Weg, Folge, Cursor, Filter, Element, Aufbau, Zuschnitt), A00167, A00144 Ausnahme 9.

### Ablauf
1. **Form prüfen** — Positivliste, Werte, `nach`, `limit` (Rangfolge X00015); Fehler → 400.
2. **Board auflösen** — sichtbar für den Aufrufer (Superadmin nach ADR-0091), sonst 404 byte-gleich.
3. **Seite lesen** — `dbo.Spaltenwechsel` über `IX_Spaltenwechsel_Board_Zeitpunkt`, Form `Zeitpunkt >= @z AND (Zeitpunkt > @z OR Nr > @nr)`, höchstens `limit + 1`.
4. **Ausstatten** — je Besitzer eine Mengenabfrage für die Seite:
   - 4.1 Spaltennamen des Boards (auch entfernte)
   - 4.2 Köpfe und Sichtbarkeit der Aufgaben (`Aufgabensichtbarkeit`)
   - 4.3 Personen (`person`, `ueber`)
5. **Antworten** — `weiter` aus der letzten gelieferten Zeile, wenn Zeile `limit + 1` existiert.

### Grobentwurf

**Vorplanung** aus der WBS (Bubbles B1627–B1636; welche es am Ende werden, entscheidet der entwickler):

- B1627 Version + Ganzzahlfelder ↔ `Cursortext` (Hülle aus `Aufgabencursor` gezogen)
- B1628 `(Zeitpunkt, Nr)` ↔ Cursortext (`Wechselcursor`)
- B1629 Abfrageparameter → `Wechselabfrage` oder `FormFalsch`
- B1630 BoardId + `Wechselabfrage` → bis `limit + 1` Zeilen
- B1631 BoardId → Spaltennamen `{id, name, entfernt}`
- B1632 GUID-Menge + Benutzer → Nummer und Titel nur sichtbarer Aufgaben
- B1633 PersonIds + BenutzerIds → `{kuerzel, name}`
- B1634 Benutzer + Slug + `Wechselabfrage` → `Seite{Wechsel, Weiter}` / `FormFalsch` / `BoardUnbekannt` (Interactor)
- B1635 HTTP → `{wechsel, weiter}` bzw. `{fehler}` (Adapter, Beschreibung)
- B1636 Sichtbarkeitstest, Ausnahme 9, Testauswahl

**Einstiegsstellen:** `Webanwendung.cs` registriert den Endpunkt; `Wegliste` und Beschreibung; `FalscheMethode.Keys.cs` (Key-Liste); `Pfadfeld.Standard` (Filterwerte nie im Protokoll).

- `SpaltenwechselLesen` (Interactor, Integration) — setzt Seite und Auflösungen zusammen.
  - `Task<Wechselergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Boardslug slug, Wechselabfrage abfrage, CancellationToken ct)`
- `Wechselabfrage` (DTO, immutable) — Aufgabe?, Ab?, Bis?, NachSpalte?, Nach?, Limit.
- `Wechselcursor` (Operation, pur) — `(Zeitpunkt, Nr)` ↔ Text über `Cursortext`.
- `Spaltenwechselendpunkt` (Adapter) — keine Logik.

### Änderungen an bestehenden Klassen
- `Aufgabencursor`: nutzt die gezogene Hülle `Cursortext`, Verhalten unverändert.
- `Werkzeuge/Testauswahl/zuordnung.toml`: Wächter für den neuen Endpunkt (B1636).

## Tests
- **Unit:** `Cursortext`, `Wechselcursor`, Positivliste der `Wechselabfrage` (pur).
- **Integration:** Lese-Repository, die drei Besitzer-Ports, Interactor (Kriterien mit „Integration“), Zähler der Abfragen.
- **Akzeptanz:** ein Testfall über den echten Einstieg (Sitzung und Key, 404, Beschreibung, Größe); die Allquantor-Klassen `NurSichtbaresTests`, `LesewegeDesSuperadminTests`, `FalscheMethodeTests`, `ApiKeyAnlegenTests` nehmen den Weg aus der Beschreibung bzw. der Key-Liste.
- **Testauswahl:** `ApiKeyAnlegenTests` fängt eine Änderung allein am neuen Endpunkt schon auf Rang 0 (`**/*ndpunkt.cs`); `FalscheMethodeTests`, `Lesewege-`/`SchreibwegeDesSuperadminTests` nur über `Webanwendung.cs`/`ApiWege.cs`, `NurSichtbaresTests` gar nicht als Wächter — B1636 ergänzt das Muster `Source/KanbanE.Web/Boards/Spaltenwechsel*.cs`.

## Abhängigkeiten
- Abhängig von: I0031 Mit API-Key aufrufen (gruen), I0062 Karte bewegen (R00014, gruen)
- Blockiert: I0258 Board-Ereignisse lesen (nutzt die Hülle), damit I0259 Verlauf-Reiter des Boards

## Umfang
Spaltenwechsel lesen (I0043) = 10 Bubbles: 7 Standard (~14h), 3 unklar (6–12h).
Rest: 14h klar + 6–12h unklar · Richtwerte (ungemessen).
Fortschritt: 0 von 10 Bubbles gruen (0 %) · 0 läuft · 10 offen

## Offene Fragen
- **Angriffsmatrix** (security-reviewer, vor dem Bau): steht aus; ihre Zeilen werden Kriterien dieser Anforderung. Kandidaten: unsichtbares Board (404 byte-gleich, auch archiviert und gelöscht), Titel und Nummer einer weggezogenen Aufgabe, Filterwert nur auf unsichtbarem Bestand (leere Seite, kein 404), Cursor-Manipulation (Cursor schaltet nichts frei, Sichtbarkeit je Seite neu), Rechteentzug zwischen zwei Seiten, nie Anmeldename oder Benutzer-Id, Zeit ohne Versatz, Filterwerte nie im Protokoll, Ausnahme 9 genau an drei Feldern.
- Die Grenze von zehn Kriterien ist erreicht; kommen Matrixzeilen hinzu, werden sie als Zeilen der Gruppe „Nur Sichtbares“ geführt.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Seit I0062 schreibt jede Bewegung einen Spaltenwechsel, aber es gibt keinen Leser; ein Agent kann den Weg einer Karte über das Board nicht nachvollziehen, und Nachträge aus Übernahmen (I0041) sind für ihn unsichtbar. Wenn der Weg die Wechsel eines Boards in fachlicher Zeitfolge mit Seiten liefert, dann kann ein Agent den Verlauf vollständig und ohne Doppel lesen, was Zielbild 4 („Verlauf wird aus dem Archiv gerechnet“) für die API einlöst. Weil der Weg die Sichtbarkeit einmal je Board entscheidet und Aufgaben nur bei heutiger Sicht benennt, bleibt Zielbild 2 auch für den Verlauf gewahrt. Der Hebel ist dieser eine Weg mit fester Hülle, nicht die Oberfläche: I0258 und I0259 bauen auf derselben Hülle auf, statt eine zweite Folge und eine zweite Sichtbarkeitsregel zu erfinden.

## Missing-Docs
- keine

## Notizen

Verworfene Alternativen (ADR-0111): ein Weg über alle Boards (Prädikat je Zeile, kein Verbraucher); ein gemeinsamer Ereignisweg über drei Tabellen (drei Folgen, ein Cursor); Folge nur nach `Nr` (verletzt „fachlicher Platz“); neueste zuerst; Offset; Namen in die Zeile kopieren (widerspricht ADR-0049). Akzeptierte Schwäche: ein Nachtrag mit Zeitpunkt vor dem Cursor, der während eines Laufs geschrieben wird, fehlt in diesem Lauf; die Vollform der Beschreibung sagt es in einem Satz.
