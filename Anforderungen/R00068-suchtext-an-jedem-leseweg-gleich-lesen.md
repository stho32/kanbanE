---
id: R00068
status: Neu
datum: 2026-12-03
---

# R00068: Suchtext an jedem Leseweg gleich lesen

## Beschreibung

Benutzerliste, Benutzersuche, Personenliste, Personensuche und die Board-Auswahl nehmen einen Suchtext `q` an. Heute liest jeder Weg ihn anders: die Personenliste weist einen Suchtext nur aus Zeilenwechsel ab, die Benutzerliste zeigt dann alle; die Board-Auswahl nimmt Tab und Steuerzeichen im Inneren an, zählt die Länge in Codepunkten statt UTF-16-Einheiten und weist `sortierung` schon bei leerem `q` ab. Künftig gilt eine Lesart: Leerraum am Rand wird gekürzt, ein leerer Suchtext heißt in einer Liste „alle“ und ist an einem Suchweg 400, ein Steuerzeichen im Inneren ist überall 400, und die Länge zählt in UTF-16-Einheiten (64 bei Benutzern und Personen, 100 bei Boards).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „Weboberfläche und REST-API gleichberechtigt“: derselbe Suchtext findet an jedem Weg dasselbe oder wird überall gleich abgewiesen, für Mensch und Agent.

**Eine Lesart an einer Stelle, mit der heutigen Zeichenprüfung.** Der Suchtext wird im Topic Abfragen gelesen ([A00102](../Dokumentation/Architektur/A00102-abfragen.md), [ADR-0053](../Dokumentation/ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md) Schritt 2); verboten sind wie heute bei Benutzern Steuerzeichen (`Cc`). NFC, unsichtbare Formatzeichen (`Cf`) und einzelne Ersatzzeichen kommen erst mit der Einzeilerregel (I0218, nach ADR-0052). Ein Suchtext wird nie gespeichert und nie angezeigt.

### Domänenbezug
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)

## User Stories

Steuerzeichen stehen in der Adressschreibweise (`%0A` Zeilenwechsel, `%09` Tab, `%07` Klingel); gemeint ist jeweils das eine Zeichen.

### US-1
**Ein leerer Suchtext ist keine Fehleingabe**

Als Agent möchte ich, dass ein Suchtext, der nach dem Kürzen des Rands leer ist, an jeder Liste „alle“ bedeutet, damit ich eine Liste nicht je Weg anders ungefiltert lesen muss.

**Szenario: nur Zeilenwechsel**
- **Gegeben** 45 Personen und der Agent `entw` mit Key
- **Wenn** er `GET /api/personen?q=%0A` ruft
- **Dann** antwortet kanbanE mit 200 und `gesamt` 45
- **Und** `GET /api/personen-suche?q=%0A` antwortet mit 400 `lesen.suche-ungueltig`, weil die Suche einen Suchtext braucht

### US-2
**Die Board-Auswahl liest wie die anderen Listen**

Als `mi` möchte ich, dass die Board-Suche dieselben Suchtexte annimmt und abweist wie die Personen- und Benutzersuche, damit ein Agent, der über die API Boards sucht, keine stille Sonderlesart bekommt.

**Szenario: Tab im Inneren**
- **Gegeben** `mi` sieht „Entwicklung“
- **Wenn** sie `GET /api/boards?q=Ent%09wicklung` ruft
- **Dann** antwortet kanbanE mit 400 `lesen.suche-ungueltig`
- **Und** `GET /api/boards?q=%09Entw%20` findet „Entwicklung“

**Szenario: Sortierung mit leerem Suchtext**
- **Gegeben** `mi` hat zuletzt „Entwicklung“ benutzt
- **Wenn** sie `GET /api/boards?sortierung=zuletzt&q=` ruft
- **Dann** antwortet kanbanE mit 200 und denselben Boards wie ohne `q`
- **Und** `?sortierung=zuletzt&q=Entw` bleibt 400 `lesen.sortierung-mit-suche`

## Funktionale Anforderungen

- Wege mit Suchtext: Listen `GET /api/benutzer`, `/api/personen`, `/api/boards` (`q` frei); Suchwege `/api/benutzer-suche`, `/api/personen-suche` (`q` Pflicht).
- Lesart in dieser Reihenfolge: zweimal gesendet → 400; fehlt → kein Filter (Liste) bzw. 400 (Suchweg); Leerraum am Rand kürzen (Leerzeichen, Tab, Zeilenwechsel und jeder andere Leerraum); danach ein Steuerzeichen (`Cc`) → 400; danach leer → kein Filter (Liste) bzw. 400 (Suchweg); danach länger als die Grenze des Wegs in UTF-16-Einheiten → 400.
- Grenzen: 64 UTF-16-Einheiten bei Benutzern und Personen (wie bisher), 100 bei der Board-Auswahl (bisher 100 Codepunkte, jetzt dieselbe Einheit wie das Eingabefeld des Umschalters).
- Fehlercode jeder Abweisung des Suchtexts: `lesen.suche-ungueltig`.
- Board-Auswahl: `sortierung` zusammen mit einem Suchtext ist 400 `lesen.sortierung-mit-suche` nur, wenn der Suchtext nach dem Kürzen nicht leer ist; ein leerer Suchtext zählt als „kein Filter“.
- Die Zeichenprüfung des Suchtexts steht an genau einer Stelle; eine eigene Kürzung oder Zeichenprüfung eines Wegs macht das Gate rot.
- **Was sich für API-Clients ändert**: Personenliste `q=%0A` (nur Rand-Leerraum) 400 → 200 „alle“ (PO 2026-12-03, Frage 1); Board-Auswahl `q` mit Tab, Zeilenwechsel oder anderem Steuerzeichen im Inneren 200 → 400; Board-Auswahl `q` zwischen 101 und 200 UTF-16-Einheiten, aber höchstens 100 Codepunkten (Emoji) 200 → 400; `sortierung=zuletzt&q=` 400 → 200.

## Nicht-funktionale Anforderungen

- Sicherheit: Abweisungen protokollieren Code und Länge, nie den Suchtext im Wortlaut (Leitplanke 11).
- Benutzerfreundlichkeit: die Oberfläche sendet keine dieser Formen (einzeilige Suchfelder mit `maxlength` in UTF-16); das Verhalten im Browser ändert sich durch diese Anforderung nicht — das Adresslesen folgt in R00069.

## Akzeptanzkriterien

Je Kriterium steht in Klammern die vorgeschlagene Testebene; der entwickler nennt die gewählte im Bericht. P2, P3 (Suchtext-Zeilen) und P5 des architekt stehen hier wörtlich oder als Ausschnitt; die Angaben „heute …“ stammen aus dem Quelltext auf d6ed340 und der Bestandstabelle der ADR-0053, nicht am Programm nachgeprobt.

### Leerer Suchtext
- [ ] **K1** Gegeben 45 Personen und die Benutzer `sa` und `jb`, wenn `q=%0A`, `q=%09`, `q=%20%0A%20` oder `q=` an die Personenliste bzw. die Benutzerliste geht, dann je 200 mit allen (`gesamt` 45 bzw. 2; Personen heute 400); an Personensuche und Benutzersuche dieselben Werte → 400 `lesen.suche-ungueltig`. (Einheitstest der Lesart; API-Akzeptanz)

### Steuerzeichen und Mehrfachwerte
- [ ] **K2** Gegeben `mi` sieht „Entwicklung“, wenn `q=Ent%09wicklung`, `q=Ent%0Awicklung` oder `q=Ent%07wicklung` an die Board-Auswahl, die Personenliste, die Personensuche, die Benutzerliste oder die Benutzersuche geht, dann ist jede Antwort 400 `lesen.suche-ungueltig` (Board-Auswahl heute 200); `q=%09Entw%20` an der Board-Auswahl findet „Entwicklung“, `q=%09jonas` an der Benutzersuche findet `jb`. (API-Akzeptanz)

### Länge
- [ ] **K3** Gegeben `mi`, wenn sie an die Board-Auswahl einen Suchtext aus 50 × „😀“ (100 UTF-16-Einheiten) bzw. 51 × „😀“ (102 Einheiten, 51 Codepunkte) sendet, dann 200 bzw. 400 `lesen.suche-ungueltig` (heute beide 200); an Personen- und Benutzerwegen 32 × „😀“ (64 Einheiten) → 200, 33 × „😀“ → 400; der Rand zählt nicht mit (`%20` + 64 × „a“ + `%20` → 200). (Einheitstest; API-Akzeptanz)

### Sortierung mit leerem Suchtext
- [ ] **K4** Gegeben `mi` hat zuletzt „Entwicklung“ benutzt, wenn sie `GET /api/boards?sortierung=zuletzt&q=` bzw. `&q=%20` ruft, dann 200 mit denselben Boards wie ohne `q` (heute 400 `lesen.sortierung-mit-suche`); `?sortierung=zuletzt&q=Entw` → 400 `lesen.sortierung-mit-suche` wie bisher. (API-Akzeptanz)

### Jeder Weg, eine Stelle
- [ ] **K5** Gegeben die Lesewege mit `q` aus der API-Beschreibung, wenn der Vertragstest aus R00067 K5 je Weg die Suchtext-Zeilen der Tabelle „Einheitliches Verhalten“ der ADR-0053 (ohne die Zeilen der Einzeilerregel: zerlegtes „Ä“, U+200B, U+202E) sendet, dann hat jede Zeile die Antwort ihrer Spalte (Liste bzw. Suchweg); ein Mutant „`Personensuche` kürzt den Suchtext selbst“ bzw. eine Zeichenprüfung des Suchtexts außerhalb des Topics Abfragen macht den Architekturtest R12 rot. (Akzeptanztest, Abtastung; Architekturtest)

## Betroffene Verzeichnisstruktur

- Topic `Source/KanbanE.BL/Abfragen/` bekommt `Suchtext.cs`; es entfallen `Benutzerverwaltung/Suchtextregel.cs` und `Personen/Verzeichnis/Personensuchtext.cs`.
- Prüfungen: `Benutzerverwaltung/Benutzerlistenpruefung.cs`, `Benutzersuchpruefung.cs`, `Personen/Verzeichnis/Personenlistenpruefung.cs`, `Personensuche.cs`, `Boards/Ansicht/Leseformpruefung.cs` (Suchtext, Sortierung mit Suche).
- Tests: `KanbanE.BL.Tests/Abfragen/`, R12 in `KanbanE.BL.Tests/Architektur/`, Vertragstest in `KanbanE.AcceptanceTests/Testfaelle/Api/`, Bestandstests der Wege.
- Keine Migration, keine Oberfläche.

## Technische Überlegungen

### Ablauf

Vorplanung nach ADR-0053 Schritt 2 — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Suchtext** `Suchtext.Lies(Abfragewert q, int hoechsteLaenge)` → `Fehlt | Leer | Text(wert, laenge) | Ungueltig`
   - 1.1 mehrfach → `Ungueltig`; fehlt → `Fehlt`
   - 1.2 `Trim()` (Rand-Leerraum)
   - 1.3 `char.IsControl` → `Ungueltig`
   - 1.4 leer → `Leer`; Länge in UTF-16 über der Grenze → `Ungueltig`
2. **Weg**: Liste behandelt `Fehlt` und `Leer` als „kein Filter“, Suchweg als `lesen.suche-ungueltig`; Board-Auswahl prüft „Sortierung mit Suche“ erst nach dem Lesen des Suchtexts.
3. **Durchsetzung**: Suchtext-Zeilen im Vertragstest; R12 um die Zeichenprüfung des Suchtexts.

Datenfluss der WBS (I0215, Vorplanung):

- B0742 Suchtext im Topic Abfragen mit der heutigen Zeichenprüfung (2)
- B0743 Benutzerliste und Benutzersuche über den Suchtext (2)
- B0744 Personenliste und Personensuche über den Suchtext (2)
- B0745 Board-Auswahl über den Suchtext (2)
- B0746 Vertragstest um die Suchtext-Zeilen, R12 um die Zeichenprüfung des Suchtexts (2)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Prüfungen der fünf Wege; `Leseformpruefung.PruefeSortierung` und `BildeBoardauswahlform`.

- `Suchtext` (statische Klasse, Operation, pur) — liest einen Suchtext in seine Leseform.
  - `Suchtextergebnis Lies(Abfragewert q, int hoechsteLaenge)`
- `Suchtextergebnis` (DTO, immutable, geschlossene Fälle) — `Fehlt`, `Leer`, `Text(Wert, Laenge)`, `Ungueltig`.

### Änderungen an bestehenden Klassen

- `Benutzerlistenpruefung`, `Benutzersuchpruefung`, `Personenlistenpruefung`, `Personensuche`: delegieren an `Suchtext`.
- `Leseformpruefung`: Suchtext über `Suchtext` (Grenze 100), „Sortierung mit Suche“ nur bei Text; `Suchform.Laenge` in UTF-16 — Verwender im `BoardsuchRepository` prüfen.

## Tests

Einheitstests der Lesart und der Prüfungen ohne Provider (K1, K3), API-Akzeptanz über den Treiber (K1–K5), Architekturtest R12 (K5). Kein Browser.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Suchtext` — Hülle rein, Fall raus.
- Prüfungen je Weg — Liste gegen Suchweg, Sortierung mit leerem Suchtext.

**Integration:** keine neue.
**E2E:** keine.

## Abhängigkeiten

- Abhängig von: I0214 Zahlen und Mehrfachwerte an jedem Leseweg gleich lesen (rot, R00067) — Hülle `Abfragewert`, Rangfolge und Vertragstest.
- Blockiert: I0216 Adresse im Browser liest Seite und Suchtext wie der Server (R00069), I0218 Suchtext nach der Einzeilerregel lesen (Zielknoten, nach #208).

## Offene Fragen

- Keine, die den Bau aufhält. Rand-Leerraum mit Zeilenwechsel hat der product-owner am 2026-12-03 entschieden (`AI-Team/po-entscheidungen.md` Zeile 147).
- Die Länge der Board-Auswahl wechselt von 100 Codepunkten auf 100 UTF-16-Einheiten (ADR-0053, Option 2A, Folge „Board-Auswahl verliert drei stille Lesarten“); die Oberfläche begrenzt das Feld schon auf 100 UTF-16-Einheiten, betroffen sind nur API-Aufrufe mit vielen Zeichen außerhalb der Basisebene. R00013 ist dazu ergänzt.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser sind die Drift aus Review #189 (S1) — `q=%0A` ist an der Benutzerliste „alle“, an der Personenliste 400 — und die Befunde des architekt an der Board-Auswahl: Tab und Steuerzeichen im Inneren gehen dort durch, die Länge zählt in einer anderen Einheit als das Eingabefeld, und ein leeres `q` sperrt die Sortierung. Ursache ist, dass jeder Weg den Suchtext selbst kürzt und prüft, in jeweils anderer Reihenfolge. Wenn alle Wege an eine Lesart delegieren, die erst den Rand kürzt und dann die Zeichen prüft, dann gibt derselbe Suchtext überall dieselbe Antwort, und der Vertragstest zeigt jede neue Abweichung. Die heutige Zeichenprüfung bleibt bewusst, damit dieser Schritt nicht auf die Einzeilerregel (#208) warten muss; mit I0218 wird nur noch die eine Stelle umgestellt.

## Missing-Docs

- Welche Zeichen `string.Trim()` in .NET 10 als Leerraum kürzt (U+0085, U+00A0, U+2028 …), ist aus der Kenntnis von `char.IsWhiteSpace` übernommen, nicht gegen die Laufzeit belegt; der Einheitstest aus B0742 legt es fest.

## Notizen

- Umfang: Suchtext an jedem Leseweg gleich lesen (I0215) = 5 Bubbles: 5 Standard (~2h), 0 unklar. Rest: 10h klar · Richtwerte (ungemessen).
- Verworfene Alternativen (ADR-0053): Suchtext als Einzeiler (leer und ungültig nicht unterscheidbar); eigene schmale Regel auf Dauer (zwei Wahrheiten über Zeichen) — hier nur als Zwischenstand bis I0218.
- Bewusst außerhalb: NFC, `Cf`, Surrogate und ZWJ/ZWNJ-Ausnahme (I0218, PO-Frage 4); Akzente (R00070); Adresse im Browser (R00069).
- Bau: auf `karte/196` nach R00067. **Zusammenspiel mit `karte/208`**: dort verbietet R11 `char.IsControl` in `KanbanE.BL` außerhalb von `Fremdtext/` mit der Ausnahme „Suchtextregeln für `GET`-Parameter“ (`Suchtextregel.cs`, `Personensuchtext.cs`). Wer als Zweiter auf main kommt, stellt die Ausnahme auf `Abfragen/Suchtext.cs` um; die beiden alten Dateien gibt es dann nicht mehr.
- Herkunft: Karte #196; Labels `architektur` (Suchtext im Topic Abfragen, R12), `fehlerpfad` (neue Abweisungen an der Board-Auswahl, Personenliste 400 → 200).
