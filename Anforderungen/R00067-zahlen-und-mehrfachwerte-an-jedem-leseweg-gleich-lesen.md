---
id: R00067
status: Neu
datum: 2026-12-03
---

# R00067: Zahlen und Mehrfachwerte an jedem Leseweg gleich lesen

## Beschreibung

Wer Benutzer, Personen, Boards, Kartenseiten oder den Verlauf eines Benutzers liest, gibt Seite, Seitengröße oder Grenze als Abfrageparameter mit. Heute liest jeder dieser Lesewege die Zahlen auf seine eigene Weise: `seite=01` gilt als Seite 1, die Board-Auswahl verbindet `q=a&q=b` still zu einer Suche nach „a,b“, die Personenliste weist Seite 1001 ab, die Benutzerliste nicht, und welcher Fehler zuerst gemeldet wird, hängt vom Weg ab. Künftig hat eine Zahl genau eine Schreibweise, ein doppelt gesendeter Parameter ist überall 400, die Seitengrenze ist überall 2147483647, und jeder Weg meldet zuerst den Suchtext, dann seinen Filter, dann Seite und Seitengröße.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „Weboberfläche und REST-API gleichberechtigt“: ein Agent, der einen Leseweg verstanden hat, versteht alle; und Leitplanke 8 „Mengengerüst“: keine Liste weist eine echte Seite ab, weil sie eine feste Grenze 1000 kennt.

**Eine Regel an einer Stelle, Codes beim Weg.** Die Hülle eines Abfrageparameters und die Zahlregel stehen im neuen Topic Abfragen ([A00102](../Dokumentation/Architektur/A00102-abfragen.md), [ADR-0053](../Dokumentation/ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md) Schritt 1); jeder Weg behält Vorgaben, Spannen und Fehlercodes. Der Suchtext selbst folgt in R00068, das Adresslesen im Browser in R00069.

### Domänenbezug
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)

## User Stories

### US-1
**Eine Zahl hat genau eine Schreibweise**

Als Agent der Software Factory möchte ich, dass jeder Leseweg dieselben Zahlen annimmt und dieselben abweist, damit ein Aufruf, der an der Personenliste gilt, nicht an der Board-Auswahl anders gelesen wird.

**Szenario: führende Null**
- **Gegeben** der Agent `entw` mit Key von `mi` und 45 Personen
- **Wenn** er `GET /api/personen?seite=01` und `GET /api/boards?seite=01` ruft
- **Dann** antworten beide mit 400 `lesen.seite-ungueltig`
- **Und** mit `seite=1` antworten beide mit 200

**Szenario: doppelter Suchtext an der Board-Auswahl**
- **Gegeben** `mi` sieht die Boards „Entwicklung“ und „a,b-Test“
- **Wenn** sie `GET /api/boards?q=a&q=b` ruft
- **Dann** antwortet kanbanE mit 400 `lesen.suche-ungueltig`, statt „a,b-Test“ zu finden

### US-2
**Weit hinten blättern**

Als Agent möchte ich jede Seitennummer bis 2147483647 anfragen dürfen, damit eine feste Grenze keine echte Seite abweist, wenn ich mit kleiner Seitengröße durch eine große Liste gehe.

**Szenario: Seite hinter der letzten**
- **Gegeben** 45 Personen
- **Wenn** der Agent `GET /api/personen?seite=1001` ruft
- **Dann** antwortet kanbanE mit 200, 0 Einträgen und `gesamt` 45

**Szenario: über der Grenze**
- **Gegeben** 45 Personen
- **Wenn** der Agent `GET /api/personen?seite=2147483648` ruft
- **Dann** antwortet kanbanE mit 400 `lesen.seite-ungueltig`

### US-3
**Der erste Fehler ist überall derselbe**

Als Agent möchte ich, dass ein Leseweg bei mehreren falschen Parametern immer zuerst den Suchtext meldet, damit ich meine Anfrage in derselben Reihenfolge korrigiere, egal welche Liste ich lese.

**Szenario: Suchtext und Seite falsch**
- **Gegeben** `mi` mit Sitzung
- **Wenn** sie `GET /api/boards?q=<101 Zeichen>&seite=0` ruft
- **Dann** antwortet kanbanE mit 400 `lesen.suche-ungueltig`
- **Und** `GET /api/boards?q=Entw&seite=0` antwortet mit 400 `lesen.seite-ungueltig`

## Funktionale Anforderungen

- Lesewege mit Zahlparametern: `GET /api/benutzer` (`seite`, `proSeite`), `/api/benutzer/{kuerzel}/verlauf` (`limit`), `/api/personen` (`seite`, `proSeite`), `/api/boards` (`seite`, `proSeite`), `/api/boards/{slug}` (`kartenProSpalte`), `/api/boards/{slug}/spalten/{id}/karten` (`limit`); dazu die Suchwege `/api/benutzer-suche` und `/api/personen-suche` (nur `q`).
- Eine Zahl ist gültig, wenn sie nur aus den ASCII-Ziffern `0`–`9` besteht, ohne führende Null (die Zahl `0` selbst nur, wo die Spanne bei 0 beginnt: `kartenProSpalte`), ohne Vorzeichen, Leerraum, Dezimal- oder Exponentenschreibweise und ohne andere Ziffern (`١`), und in der Spanne des Wegs liegt. Fehlt der Parameter, gilt die Vorgabe des Wegs.
- Spannen und Vorgaben: `seite` 1–2147483647 (Vorgabe 1) an allen Listen — für die Personenliste neu, bisher 1–1000 (PO 2026-12-03, Frage 2); `proSeite` 1–100 (Vorgabe 40); Verlauf `limit` 1–100 (20); `kartenProSpalte` 0–200 (50); Kartenseite `limit` 1–200 (50) — alle übrigen wie bisher.
- Jeder Parameter, der zweimal oder öfter kommt, ist 400 mit dem Code dieses Parameters (`q` → `lesen.suche-ungueltig`, `art` → `lesen.art-ungueltig`, `sortierung` → `lesen.sortierung-ungueltig`, `nach` → `lesen.cursor-ungueltig`, Zahlen mit ihrem Code); kein Weg verbindet Mehrfachwerte.
- Reihenfolge der 400er an jeder Liste: Suchtext, dann der Filter der Liste (`art`; `sortierung` und „Sortierung mit Suche“), dann `seite`, dann `proSeite`; Anmeldung (401) und Recht (403) bleiben davor.
- Fehlercodes und Antwortformen bleiben, wie sie sind; die API-Beschreibung nennt sie unverändert.
- **Was sich für API-Clients ändert**: `seite=01`, `proSeite=040`, `limit=01`, `kartenProSpalte=050` werden 400 (bisher 200); `/api/boards` mit `q`, `seite` oder `sortierung` zweimal wird 400 (bisher Komma-Verbindung bzw. erster Wert); die Board-Auswahl und die Benutzerliste melden ein ungültiges `q` vor `seite`; Personenliste `seite` 1001 bis 2147483647 wird 200 (bisher 400).

## Nicht-funktionale Anforderungen

- Sicherheit: kein stiller Ersatzwert an der API (X00004) — ein mehrdeutiger Parameter wird abgewiesen, nicht gedeutet; Abweisungen protokollieren den Code, nie den Wert.
- Performance: keine messbare Wirkung (eine Prüfung je Parameter); die Rechnung des Versatzes läuft in `long`, Seite 2147483647 läuft nicht über.

## Akzeptanzkriterien

Je Kriterium steht in Klammern die vorgeschlagene Testebene; der entwickler nennt die gewählte im Bericht. Die Proben P1, P3, P4, P6 und P7 des architekt (`gemeinsam/scratchpad/arch-196/uebergabe-planer.md` der Factory) stehen hier wörtlich oder als Ausschnitt; die Angaben „heute …“ stammen aus dem Quelltext auf d6ed340 und der Bestandstabelle der ADR-0053, in der Detailplanung nicht am Programm nachgeprobt — der Test zuerst zeigt sie rot.

### Schreibweise
- [ ] **K1** Gegeben `mi` mit Sitzung, der Superadmin und 45 Personen, wenn `seite` als `01`, `+1`, `%201`, `1.0`, `1e3`, `%D9%A1` (arabische Eins) oder `0` an die Benutzerliste, die Personenliste und die Board-Auswahl geht, dann ist jede Antwort 400 `lesen.seite-ungueltig` (heute bei `01` überall 200); ebenso `proSeite=040` → `lesen.pro-seite-ungueltig`, Verlauf `limit=01` und Kartenseite `limit=01` → `lesen.limit-ungueltig`, `kartenProSpalte=00` → `lesen.karten-pro-spalte-ungueltig`; `kartenProSpalte=0` und `seite=1` ergeben 200. (Einheitstest der Zahlregel; API-Akzeptanz)

### Mehrfachwerte
- [ ] **K2** Gegeben `mi` sieht „Entwicklung“ und „a,b-Test“, wenn sie `GET /api/boards?q=a&q=b`, `?seite=1&seite=2` und `?sortierung=zuletzt&sortierung=zuletzt` ruft, dann antwortet kanbanE mit 400 `lesen.suche-ungueltig`, `lesen.seite-ungueltig` bzw. `lesen.sortierung-ungueltig` (heute 200, „a,b-Test“ wird gefunden); an der Kartenseite ergibt `nach` zweimal 400 `lesen.cursor-ungueltig`, an der Personenliste `art=human&art=agent` 400 `lesen.art-ungueltig`. (API-Akzeptanz)

### Spanne der Seite
- [ ] **K3** Gegeben 45 Personen, wenn ein Agent mit Key `GET /api/personen?seite=1001` bzw. `?seite=2147483647` ruft, dann 200 mit 0 Einträgen und `gesamt` 45 (heute 400); `?seite=2147483648` → 400 `lesen.seite-ungueltig`; an Benutzerliste und Board-Auswahl gilt dieselbe Spanne (2147483647 → 200, 2147483648 → 400). (API-Akzeptanz; Einheitstest der Grenzen)

### Reihenfolge
- [ ] **K4** Gegeben `mi` bzw. der Superadmin, wenn `GET /api/boards?q=<101 Zeichen>&seite=0` bzw. `GET /api/benutzer?q=a%07b&seite=0` gesendet wird, dann 400 `lesen.suche-ungueltig` (heute je `lesen.seite-ungueltig`); mit gültigem Suchtext (`q=Entw`, `q=jonas`) und `seite=0` → 400 `lesen.seite-ungueltig`; `GET /api/boards?sortierung=x&seite=0` → `lesen.sortierung-ungueltig`. (Einheitstest der Prüfungen; API-Akzeptanz)

### Jeder Leseweg
- [ ] **K5** Gegeben die Lesewege aus der API-Beschreibung, die einen Abfrageparameter haben (auf d6ed340 acht), wenn der Vertragstest je Weg und Zahlparameter die Zeilen aus K1 bis K3 und je Weg eine gültige Positivkontrolle sendet, dann hat jede Zeile die erwartete Antwort (400 mit dem Code des Parameters bzw. 200); ein Leseweg mit Abfrageparameter ohne Zeile in der Tabelle macht den Test rot (Mutant: Zeile `/api/personen` entfernt → rot). (Akzeptanztest, Abtastung über alle Lesewege)

### Eine Stelle, keine Ringe
- [ ] **K6** Gegeben der Quelltext, wenn die Architekturtests laufen, dann sind sie grün und werden rot bei: einem Ring über drei Topics (Testbaum `A → B → C → A`; ohne `C → A` grün), einem Verweis aus `Abfragen` auf ein anderes Topic (Mutant „`Ziffernspanne` nennt `Personenart`“), einer eigenen Zahlprüfung außerhalb von `Abfragen` (Mutant „`Verlaufsgrenze` behält `int.TryParse`“) — je mit Datei bzw. Ring in der Meldung. (Architekturtest R6 transitiv, Blattregel, R12)

## Betroffene Verzeichnisstruktur

- Neues Topic `Source/KanbanE.BL/Abfragen/` (`Abfragewert`, `Ziffernspanne`); es entfallen `Benutzerverwaltung/Abfragewert.cs` und `Personen/Verzeichnis/Lesewert.cs`.
- Prüfungen: `KanbanE.BL/Benutzerverwaltung/Benutzerlistenpruefung.cs`, `Benutzerverwaltung/Verlauf/Verlaufsgrenze.cs`, `Personen/Verzeichnis/Personenlistenpruefung.cs`, `Personen/Verzeichnis/Personensuche.cs`, `Boards/Ansicht/Leseformpruefung.cs`.
- Adapter: `KanbanE.Web/Benutzerverwaltung/Benutzerverwaltungsendpunkt.cs`, `Benutzerverlaufendpunkt.cs`, `KanbanE.Web/Personen/Personenendpunkt.cs`, `KanbanE.Web/Boards/Boardleseendpunkt.cs` (`Wert` entfällt).
- Tests: Einheit `KanbanE.BL.Tests/Abfragen/` (spiegelt das Topic, R5), Architektur `KanbanE.BL.Tests/Architektur/ArchitekturTests.cs` und `Quelltext.cs`, Akzeptanz `KanbanE.AcceptanceTests/Testfaelle/Api/` (Vertragstest) und die Testfälle der Wege.

## Technische Überlegungen

### Ablauf

Vorplanung nach ADR-0053 Schritt 1 — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Hülle** `Abfragewert.Aus(IReadOnlyList<string?>)` → `Abfragewert(Text, KommtMehrfach)`; jeder Endpunkt reicht Abfrageparameter nur so weiter.
2. **Zahl** `Ziffernspanne.Lies(Abfragewert, long vorgabe, long kleinste, long groesste)`
   - 2.1 mehrfach → ungültig; fehlt → Vorgabe
   - 2.2 nur `0`–`9`, keine führende Null (außer `0`), Länge ≤ 19, in `long`, dann in der Spanne
3. **Prüfung je Weg** in der Rangfolge Suchtext → Filter → Seite → Seitengröße; Codes und Vorgaben beim Weg.
4. **Durchsetzung**: R6 transitiv und Blattregel, R12, Vertragstest über die Wegliste.

Datenfluss der WBS (I0214, Vorplanung):

- B0735 Abfragewert und Ziffernspanne im Topic Abfragen (2)
- B0736 Benutzerliste und Verlauf über die Ziffernspanne (2)
- B0737 Personenliste über die Ziffernspanne, Seite bis 2147483647 (2)
- B0738 Board-Lesewege über Abfragewert und Ziffernspanne, ohne Komma-Verbindung (2-4)
- B0739 Vertragstest „Zahlen, Mehrfachwerte, Rangfolge“ über die Wegliste (2-4)
- B0740 R6 transitiv und Blattregel für Abfragen (2)
- B0741 Architekturtest R12 „Leseform nur in Abfragen“ (2)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Endpunkte der Liste oben (`Request.Query[...]` → `Abfragewert.Aus`); die Prüfungen je Weg.

- `Abfragewert` (Record, immutable, Einzeldaten) — ein Abfrageparameter: Text oder fehlt, und ob er mehrfach kam.
  - `static Abfragewert Aus(IReadOnlyList<string?> werte)`
- `Ziffernspanne` (statische Klasse, Operation, pur) — liest eine Zahl in einer Spanne oder meldet „ungültig“.
  - `Zahlergebnis Lies(Abfragewert wert, long vorgabe, long kleinste, long groesste)`
- `Zahlergebnis` (DTO, immutable) — gültige Zahl oder ungültig (Name nach dem Stil des entwickler).
- Architekturtests: R6 über stark zusammenhängende Komponenten, Blattregel `Abfragen`, R12 als Quelltextregel mit benannten Ausnahmen (Ereignisstrom `board`; bis I0219 `Kommentarabfrageleser` auf `karte/105`).

### Änderungen an bestehenden Klassen

- `Benutzerlistenpruefung`, `Verlaufsgrenze`, `Personenlistenpruefung`, `Personensuche`, `Leseformpruefung`: delegieren an `Ziffernspanne`; Parameter als `Abfragewert`; Reihenfolge wie oben.
- `Boardleseendpunkt`: `Wert` (Komma-Verbindung) entfällt.

## Tests

Nach der Test-Pyramide und „Interactor je Interaction, E2E nur für den Hot Path“: Einheitstests der Zahlregel und der Prüfungen ohne Provider (K1, K3, K4), API-Akzeptanz über den Treiber (K1–K5), Architekturtests (K6). Kein Browser — diese Anforderung ändert keine Oberfläche.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Abfragewert`, `Ziffernspanne` — Liste rein, Urteil raus.
- Jede Prüfung je Weg — Reihenfolge und Grenzen ohne Datenbank.

**Integration:** keine neue; die Lesefragen bleiben unverändert.
**E2E:** keine.

## Abhängigkeiten

- Abhängig von: —
- Blockiert: I0215 Suchtext an jedem Leseweg gleich lesen (R00068, Hülle und Vertragstest), I0216 Adresse im Browser liest Seite und Suchtext wie der Server (R00069, Seitengrenze des Servers), I0219 Kommentarseiten über das Topic Abfragen lesen (Zielknoten, nach #105).

## Offene Fragen

- Keine, die den Bau aufhält. Die Seitengrenze hat der product-owner am 2026-12-03 entschieden (`AI-Team/po-entscheidungen.md` Zeile 148).

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Nach dem Merge das Protokoll eine Woche auf Abweisungen `lesen.*` mit `seite`, `proSeite` oder `limit` beobachten (Pre-Mortem der ADR-0053: ein Agent mit führender Null); Treffer gehen als Hinweis an den Betreiber des Agenten.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist das Code-Review #189 (S1): die Zahlregel liegt fünfmal im Code und driftet schon — die Personenliste weist Seite 1001 ab, die Benutzerliste nicht, die Board-Auswahl verbindet doppelte Werte still, und `seite=01` gilt, obwohl das Adresslesen im Browser es verwirft. Ein Agent, der eine Liste korrekt liest, kann deshalb an der nächsten scheitern oder still etwas anderes bekommen. Wenn alle Wege dieselbe Hülle und dieselbe Zahlregel aus einem Topic nehmen, dann ändert sich das Verhalten an genau einer Stelle, der Vertragstest hält jede Abweichung je Weg fest, und R12 verhindert die sechste Kopie. Der Hebel ist die Regel selbst und nicht der einzelne Weg: ein Fix nur an der Board-Auswahl ließe die nächste Liste wieder kopieren.

## Missing-Docs

- Wie `StringValues` bei `?q=` (leerer Wert) gegenüber fehlendem Parameter zählt (ein Eintrag `""` gegen null Einträge), ist aus dem Code der Endpunkte abgeleitet, nicht aus der ASP.NET-Core-Dokumentation belegt.

## Notizen

- Umfang: Zahlen und Mehrfachwerte an jedem Leseweg gleich lesen (I0214) = 7 Bubbles: 5 Standard (~2h), 2 unklar (2–4h). Rest: 10h klar + 4–8h unklar · Richtwerte (ungemessen).
- Verworfene Alternativen (ADR-0053): eine gemeinsame Listenabfrage für alle Wege (Sammelbecken, Cursor und Zusatzparameter passen nicht hinein); Kopien behalten mit nur einem Vertragstest (jede neue Liste kopiert wieder); Leseform im Web-Adapter (verletzt „dünne Adapter“).
- Bewusst außerhalb: Suchtext (R00068), Adresse im Browser (R00069), Akzente (R00070), Kommentare (I0219, nach #105), der Ring in `Aufgaben` (eigene Karte, ADR-0053 Folgeaufgabe).
- Bau: auf `karte/196`, zusammen mit R00068–R00070.
- Herkunft: Karte #196; Labels `architektur` (neues Topic Abfragen A00102, R6 transitiv, R12), `fehlerpfad` (neue Abweisungen für führende Null und Mehrfachwerte, geänderte Reihenfolge der 400er).
