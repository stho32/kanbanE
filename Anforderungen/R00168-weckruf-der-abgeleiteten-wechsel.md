---
id: R00168
status: Neu
datum: 2026-12-16
---

# R00168: Weckruf der abgeleiteten Wechsel

## Beschreibung

„wartet auf“ wird beim Lesen abgeleitet (R00166); ändert sich der Zustand des Vorgängers, ändert sich an der wartenden Aufgabe nichts, und niemand meldet ihr Board. Diese Anforderung schließt die Lücke: wird ein Vorgänger erledigt oder wieder offen, bekommen alle Boards seiner Nachfolger eine Meldung `aufgabe.geaendert` zu jedem Nachfolger, und offene Fenster und Karten folgen ohne Neuladen.

Diese Anforderung klammert das Feature F0156 (Karte K3 von I0109). Archivieren (F0157, mit I0111) und endgültiges Löschen (I0112) melden ihre Nachfolger in ihren eigenen Slices.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 und Leitplanke 12 (Live: eine Änderung in unter 1 s in allen betroffenen Sichten).

### Domänenbezug
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Abschlussspalte](../Dokumentation/Domaenenwissen/D00004-abschlussspalte.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)

## User Stories

### US-1
**Fenster lügt nicht**

Als Entwicklerin `mi` mit offenem Fenster von `entwicklung#1`, die auf `#2` wartet, möchte ich sehen, sobald `#2` erledigt ist, damit ich `#1` sofort anfangen kann, ohne neu zu laden.

**Szenario: Vorgänger erledigt**
- **Gegeben** `#1` braucht `#2`, das Fenster von `#1` und das Board „Entwicklung“ sind bei `mi` offen, Kopf und Karte zeigen „wartet auf #2“
- **Wenn** ein Agent mit Key „factory“ `#2` in die Erledigt-Spalte von „Entwicklung“ bewegt
- **Dann** verschwindet „wartet auf #2“ im Kopf des Fensters und an der Karte `#1` ohne Neuladen

**Szenario: Vorgänger wieder offen**
- **Gegeben** dieselbe Lage nach dem Erledigen
- **Wenn** der Agent `#2` zurück nach „In Arbeit“ bewegt
- **Dann** erscheint „wartet auf #2“ wieder an Kopf und Karte

### US-2
**Agent am Ereignisstrom**

Als Agent mit Key „factory“, der am Ereignisstrom von „Personal“ hört, möchte ich eine Meldung zu `#1` bekommen, wenn sich ihre Wartelage durch einen Vorgänger auf einem anderen Board ändert, damit ich `#1` neu lesen und anfangen kann.

**Szenario: anderes Board**
- **Gegeben** `#1` liegt auf „Entwicklung“ und „Personal“ und braucht `#2`, das nur auf „Entwicklung“ liegt
- **Wenn** `#2` in die Erledigt-Spalte von „Entwicklung“ bewegt wird
- **Dann** kommt am Strom von „Personal“ genau eine Meldung `aufgabe.geaendert` zu `#1`, die weder `#2` noch „Entwicklung“ nennt

## Funktionale Anforderungen

- Nach jedem committeten Bewegen einer Aufgabe mit Nachfolgern meldet kanbanE je Board jedes Nachfolgers einmal `aufgabe.geaendert` zu diesem Nachfolger.
- Wählt ein Board eine andere Erledigt-Spalte („Erledigt heißt“), werden die Nachfolger der Karten beider Spalten ebenso gemeldet.
- Eine Meldung nennt nur die Aufgabe und das Board, nie den Vorgänger; sie hat genau die Feldliste jeder `aufgabe.geaendert` dieser Aufgabe.
- Ein Fehler oder Hängen beim Wecken stört weder die Bewegung noch die übrigen Meldungen; die Antwort des Bewegens wartet nicht auf das Wecken.

## Nicht-funktionale Anforderungen

- Performance: Zustellung an offene Sichten in unter 1 s nach dem Commit (Leitplanke 12) — abgenommen in der Messung, nicht als Wanduhr-Assert im Gate; das Gate prüft Mechanismus und Endzustand.
- Last: höchstens 200 Nachfolger je Aufgabe (R00166), ein Nachschlagen je Wechsel, höchstens 200 × Boards Weckmeldungen je Bewegung.
- Sicherheit: keine Meldung verrät ein Gegenstück; der Leser liest danach nur, was er sieht. Hingenommen ist genau Bit 4 der Liste ADR-0120 N4 (PO #109 (15)): ein Leser, der den Vorgänger nicht sieht, erfährt nur, dass sich an der Aufgabe etwas geändert hat; R00166 K8 („byte-gleich zu einer Welt ohne die Kante“) gilt für Leseantwort und Board-Antwort, nicht für diese Meldung.

## Akzeptanzkriterien

**Abnahme aus der Angriffsmatrix** (`Dokumentation/Sicherheit/Angriffsmatrix-I0109.md`, Gruppe G9): jede Muss-Zeile gehört mit ihrer Abnahme-Probe im Wortlaut der Matrix zur Abnahme; die Matrix bleibt der eine Ort der Probe. Zuordnung: K6 — Z100 · K5, K7 — Z101 · K7 — Z102, Z103 (Bit 4 vom PO bestätigt, damit Muss nur noch für alles über das Bit hinaus). Sollte: Z104 (Archivieren und Löschen gehören F0157 und I0112).

- [ ] **K1** Gegeben `#1` und `#4` brauchen `#2`, `#1` liegt auf „Entwicklung“ und „Personal“, `#4` nur auf „Entwicklung“, wenn `#2` in die Erledigt-Spalte von „Entwicklung“ bewegt wird, dann kommen nach dem Commit am Strom von „Entwicklung“ genau je eine Meldung `aufgabe.geaendert` zu `#1` und `#4` und am Strom von „Personal“ genau eine zu `#1` (Rechnung: 2 + 1 = 3 Weckmeldungen, zusätzlich zu den Meldungen des Bewegens selbst); keine nennt `#2` (Interactor, Akzeptanz)
- [ ] **K2** Gegeben `#2` ohne Nachfolger, wenn `#2` bewegt wird, dann kommen genau die Meldungen des Bewegens und keine weitere (Zähler mit Positivkontrolle aus K1) (Interactor)
- [ ] **K3** Gegeben `#1` braucht `#2`, Fenster und Board bei `mi` offen, wenn ein Agent `#2` in die Erledigt-Spalte bewegt, dann zeigen Kopf des Fensters und Karte `#1` kein „wartet auf #2“ mehr ohne Neuladen; zurück bewegt erscheint es wieder (Browser)
- [ ] **K4** Gegeben `#2` liegt in „Fertig“ auf einem Board, dessen Erledigt-Spalte „Abgenommen“ ist, und `#1` braucht `#2`, wenn der Administrator „Erledigt heißt“ auf „Fertig“ stellt, dann kommt eine Meldung `aufgabe.geaendert` zu `#1`, und das nächste Lesen von `#1` zeigt `wartet: false` (Akzeptanz)
- [ ] **K5** Gegeben `#2` mit 200 Nachfolgern auf einem Board, wenn `#2` erledigt wird, dann kommen genau 200 Weckmeldungen, jede Aufgabe einmal, aus einem Nachschlagen (Zähler) (Interactor)
- [ ] **K6** Gegeben ein Weckvorgang, der mit einem Fehler abbricht oder 5 s hängt, wenn `#2` bewegt wird, dann antwortet das Bewegen 200, ohne auf das Wecken zu warten, die Bewegung bleibt gespeichert, die Sichten und die übrigen Abonnenten bekommen die Meldung des Bewegens, und das Protokoll hat eine Zeile ohne Titel und Nummer (Interactor)
- [ ] **K7** Gegeben `#1` liegt auf „Entwicklung“ und „Personal“, braucht `#2`, das nur auf „Entwicklung“ liegt, wenn `#2` in die Erledigt-Spalte bewegt wird, dann hat die Weckmeldung zu `#1` am Strom von „Personal“ genau die Feldliste jeder `aufgabe.geaendert` von `#1` und nennt nie GUID, Nummer, Titel, Spalte oder Richtung von `#2`; und je Bewegung kommen höchstens 200 × Boards Weckmeldungen (Rechnung: 200 Nachfolger auf je 3 Boards ergeben höchstens 600, jede Aufgabe je Board einmal) (Interactor)

## Betroffene Verzeichnisstruktur

Abonnent im Baustein `Source/KanbanE.BL/Aufgaben/Abhaengigkeiten/` (A00179), Abonnentenschnittstelle am Ereignisverteiler (A00080); Tests spiegeln die Ordner.

## Technische Überlegungen

Vorplanung (WBS F0156, B1800–B1802): Abonnent am Verteiler → Nachfolger wecken → Testfälle. A00080 hat heute keine Abonnentenschnittstelle; Boards dürfen Abhängigkeiten nicht kennen (ADR-0120 Entscheidung 5 C verworfen), deshalb hört der Abhängigkeitsbaustein am Verteiler zu, statt dass `KarteBewegen` die Nachfolger liest.

### Ablauf
1. Meldung `aufgabe.bewegt` (bzw. Wahl von „Erledigt heißt“) nach dem Commit → Abonnent.
2. Nachfolger der betroffenen Aufgabe(n) über `IX_AufgabeBraucht_Vorgaenger` nachschlagen, ihre Boards dazu.
3. Je Board und Nachfolger einmal `aufgabe.geaendert` melden.

### Grobentwurf
Ein Abonnent im Baustein A00179, eine Operation „Nachfolger je Board“; die Sichten lesen bei `aufgabe.geaendert` ihrer Aufgabe nach (aus R00167).

### Änderungen an bestehenden Klassen
Ereignisverteiler (Abonnenten anmelden, nach dem Commit benachrichtigen, Fehler isolieren).

## Tests

Integration mit aufzeichnendem Verteiler (K1, K2, K5, K6, K7; werfender und hängender Abonnent als Haken), Akzeptanz über den Ereignisstrom (K1, K4), ein Browser-Test mit zwei Sitzungen (K3), ereignisgenau gewartet.

## Abhängigkeiten
- Abhängig von: R00166 (F0154), R00167 (F0155), I0070 Änderungen live in allen Sichten (gruen)
- Blockiert: F0157 (archiviert beendet das Warten)

## Umfang
F0156: 3 Bubbles, Aufwand 2-4, 2-4, 2 (gezählt aus der WBS).

## Offene Fragen
- Gibt es eine Meldung für die Wahl von „Erledigt heißt“ (ADR-0085)? Der entwickler prüft den Bestand; fehlt sie, entscheidet der architekt, ob K4 sie einführt.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Weil „wartet auf“ beim Lesen abgeleitet wird, bleibt ein offenes Fenster nach dem Erledigen des Vorgängers bei „wartet auf #2“ stehen, bis jemand neu lädt — eine falsche Anzeige gegen Leitplanke 12. Wenn der Abhängigkeitsbaustein Zustandswechsel des Vorgängers hört und die Nachfolger meldet, dann lesen alle Sichten und Agenten der Nachfolger neu, und die Anzeige stimmt in unter 1 s. Das führt dazu, dass Mensch und Agent eine freigewordene Aufgabe sofort anfangen. Der Hebel liegt am Verteiler, weil so weder Bewegen noch Spalten noch Berichtsbasis Abhängigkeiten kennen müssen.

## Missing-Docs
- keine

## Notizen

Verworfen: gespeichertes Flag „wartet“ (zweite Wahrheit, ADR-0120 Entscheidung 5 B); `KarteBewegen` liest Nachfolger (falsche Abhängigkeitsrichtung, 5 C). Nicht Umfang: archiviert (F0157), gelöscht (I0112 meldet die Gegenstücke aus `LoeseAlleAsync`).

Nachtrag 2026-12-16 (planer, Lauf 109-planer-2) nach der Angriffsmatrix I0109 (Muss-Zeilen Z100–Z103 als Abnahme, Zuordnung oben) und PO #109 (15): K7 neu (Feldliste der Weckmeldung wie `aufgabe.geaendert`, nie Angaben zum Vorgänger, Deckel 200 × Boards), K6 um den hängenden Abonnenten erweitert, Funktionale und Nicht-funktionale Anforderungen nachgezogen (hingenommenes Bit 4). Umfang unverändert (F0156: 3 Bubbles).
