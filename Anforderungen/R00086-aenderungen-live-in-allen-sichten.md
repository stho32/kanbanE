---
id: R00086
status: Neu
datum: 2026-12-04
---

# R00086: Änderungen live in allen Sichten — Karten folgen fremden Änderungen, Zügen und Anlagen

## Beschreibung

Ändert, bewegt oder legt jemand anderes eine Karte an — ein Mensch in einer zweiten Sitzung oder ein Agent über die API —, zeigen alle offenen Sichten desselben Boards den neuen Stand, ohne dass jemand neu lädt: die Karte auf dem Board, die Zahlen in den Spaltenköpfen und das offene Fenster der Aufgabe. Ein API-Client am Ereignisstrom erfährt, welche Aufgabe in welche Spalte gegangen ist. Sichten auf andere Boards bekommen davon nichts.

Heute folgt nur das offene Fenster einer fremden Feldänderung (R00045, R00083 US-4) und der Info-Bereich seinem Text (R00022). Die Karte auf dem Board bleibt nach einer fremden Änderung veraltet, bis jemand die Seite neu lädt (Befund Entwicklertest #231, 5 von 5 Versuchen). Die Anforderung klammert vier Features der WBS unter **I0070**: **F0022** „Fremde Änderung der Aufgabe auf der Karte“ (US-1, Vorrang), **F0023** „Fremder Zug auf dem Board“ (US-2), **F0024** „Fremder Zug im offenen Fenster“ (US-3), **F0025** „Fremd angelegte Karte erscheint“ (US-4).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „jede Änderung sofort in allen offenen Sichten“, Zielbild 2 (jede Sicht nur, was sie sehen darf), Leitplanke 12 „Live: eine Änderung in unter 1 s in allen betroffenen Sichten“.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md), [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md)
- [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md), [Umsortieren](../Dokumentation/Domaenenwissen/D00046-umsortieren.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md): Die Meldungen im Ereignisstrom sind Weckrufe, keine Zeilen der Historie.
- Fehlen im Glossar: „Ereignisstrom“, „Sicht“ und „Klasse“ (Offene Fragen).

## User Stories

Eingerichtete Instanz wie in R00022 und R00083: `mi` („Mira Imhof“) ist Administratorin von „Entwicklung“, `jb` („Jonas Bauer“) ist dort eingeladen (nur lesen), `st` hat dort `bearbeiten`, `ka` sieht nur ihr eigenes Board „Personal“, der Superadmin heißt `sa`. Die Anwendung `kd` ist registriert, das Signal `fragen` („Ich habe Fragen“) eingerichtet. „Entwicklung“ hat die Spalten „Zu erledigen“, „In Arbeit“, „Erledigt“. `entwicklung#1` „Login reparieren“ trägt die Klasse `bug` („Fehler“, Rot) und liegt in „Zu erledigen“; `entwicklung#2` und `entwicklung#3` liegen in „In Arbeit“. Ein Agent ist hier ein Skript mit der Sitzung von `st`, bis I0031 den API-Key bringt. Alles wird über die Wege der Anwendung hergestellt.

### US-1
**Eine fremde Änderung auf der Karte sehen**

Als Mitarbeiterin `mi`, die das Board „Entwicklung“ offen hat, möchte ich auf der Karte sehen, was jemand anderes an der Aufgabe geändert hat, damit ich nicht nach einem veralteten Stand handle und keine Seite neu laden muss.

**Szenario: Der Superadmin wechselt die Klasse, das Fenster ist offen**
- **Gegeben** `mi` hat „Entwicklung“ offen und darüber das Fenster von `entwicklung#1` (`bug`)
- **Wenn** `sa` in einer zweiten Sitzung `entwicklung#1` auf `feature` („Funktion“, Grün) setzt
- **Dann** zeigen Kopf und Felder des Fensters „Funktion“, und die Karte darunter zeigt ebenfalls „Funktion“ in Grün, ohne Neuladen
- **Und** schließt `mi` das Fenster, zeigt die Karte weiter „Funktion“

**Szenario: Ein Agent ändert Titel und Labels, niemand hat ein Fenster offen**
- **Gegeben** `jb` sieht „Entwicklung“, `ka` sieht „Personal“
- **Wenn** `st` über die API den Titel von `entwicklung#1` auf „Login absichern“ und das Label `ui` setzt
- **Dann** zeigt die Karte bei `jb` „Login absichern“ und `ui`, ohne Neuladen
- **Und** die Sicht von `ka` liest nichts nach

### US-2
**Einen fremden Zug auf dem Board sehen**

Als Mitarbeiter `jb` möchte ich sehen, wenn ein Agent eine Karte in eine andere Spalte zieht, damit das Board, auf das ich schaue, den Stand zeigt, der gilt.

**Szenario: Ein Agent bewegt eine Karte**
- **Gegeben** `mi` und `jb` sehen „Entwicklung“, `ka` sieht „Personal“, und ein API-Client von `st` liest den Ereignisstrom von „Entwicklung“
- **Wenn** `st` über die API `entwicklung#1` ohne Index nach „In Arbeit“ bewegt
- **Dann** steht die Karte bei `mi` und `jb` oben in „In Arbeit“, „Zu erledigen“ zählt eins weniger, „In Arbeit“ eins mehr, ohne Neuladen
- **Und** der Client bekommt genau eine Meldung `aufgabe.bewegt`, die Aufgabe, Von- und Nach-Spalte nennt
- **Und** die Sicht von `ka` bekommt nichts

**Szenario: Ein Agent sortiert um**
- **Gegeben** dieselben Sichten, in „In Arbeit“ liegen `entwicklung#2` vor `entwicklung#3`
- **Wenn** `st` `entwicklung#3` an Platz 1 von „In Arbeit“ legt
- **Dann** zeigen beide Sichten `entwicklung#3` vor `entwicklung#2`, und der Client bekommt `aufgabe.umgeordnet`

**Szenario: Ich ziehe gerade selbst eine Karte**
- **Gegeben** `mi` hält beim Ziehen gerade `entwicklung#2` über „Erledigt“
- **Wenn** `st` in derselben Zeit `entwicklung#1` nach „Erledigt“ bewegt
- **Dann** springt unter dem Zeiger von `mi` nichts, und nach dem Loslassen zeigen alle Spalten den Stand des Servers mit beiden Karten

### US-3
**Einen fremden Zug im offenen Fenster sehen**

Als Mitarbeiterin `mi`, die eine Aufgabe offen hat, möchte ich sehen, wenn sie inzwischen in einer anderen Spalte liegt, damit Fenster und Board nicht Verschiedenes sagen.

**Szenario: Ein Agent bewegt die offene Aufgabe**
- **Gegeben** `mi` hat das Fenster von `entwicklung#1` (Spalte „Zu erledigen“) offen und tippt einen neuen Titel, ohne ihn zu speichern
- **Wenn** `st` `entwicklung#1` über die API nach „In Arbeit“ bewegt
- **Dann** nennt das Fenster „In Arbeit“, ohne Neuladen
- **Und** ihr Titel-Entwurf steht Zeichen für Zeichen weiter da

### US-4
**Eine fremd angelegte Karte sehen**

Als Mitarbeiter `jb` möchte ich eine neue Karte sehen, sobald ein Agent sie anlegt, damit mir neue Arbeit nicht erst beim nächsten Neuladen auffällt.

**Szenario: Ein Agent legt eine Aufgabe an**
- **Gegeben** `mi` und `jb` sehen „Entwicklung“, `ka` sieht „Personal“
- **Wenn** `st` über die API in „Zu erledigen“ die Aufgabe „Export prüfen“ anlegt
- **Dann** steht ihre Karte bei `mi` und `jb` oben in „Zu erledigen“, und der Kopf zählt eins mehr, ohne Neuladen
- **Und** die Sicht von `ka` bekommt nichts

## Funktionale Anforderungen
- Eine fremde Änderung einer Aufgabe (Titel, Klasse, Labels, Fälligkeit, Herkunft, Signale) erscheint auf ihrer Karte in jeder offenen Sicht eines Boards, auf dem sie liegt.
- Ein fremder Zug (Spaltenwechsel oder Umsortieren) und eine fremd angelegte Aufgabe erscheinen in jeder offenen Sicht des Boards, samt den Zahlen im Spaltenkopf.
- Das offene Fenster einer Aufgabe nennt nach einem fremden Zug die neue Spalte; ein offener Entwurf bleibt stehen.
- Die Meldungen `aufgabe.bewegt`, `aufgabe.umgeordnet` und `aufgabe.angelegt` nennen zusätzlich die Aufgabe und die betroffenen Spalten, nie Titel oder andere Inhalte.
- Die Sicht setzt keinen Inhalt aus einer Meldung ein, sondern liest die betroffene Spalte über die Lese-API nach; je Spalte läuft höchstens ein Lesen, und höchstens eines wartet dahinter.
- Eine eigene Aktion bleibt, wie sie ist (sofortige Anzeige nach der eigenen Antwort); ihre Meldung darf ein zweites Nachlesen auslösen, aber kein doppeltes oder falsches Bild.
- Meldungen gehen nur an Sichten des Boards, auf dem die Änderung geschah, und nur an Benutzer, die es sehen dürfen.

## Nicht-funktionale Anforderungen
- Performance: Ziel aus Leitplanke 12 ist „unter 1 s ab der Antwort 200 der fremden Aktion bis zur gezeichneten Karte in jeder offenen Sicht“. Das Gate prüft Mechanismus und Endzustand ereignisgenau (Meldung → Nachlesen der betroffenen Spalte → Karte gezeichnet), ohne festen Wanduhr-Wert. Das Leistungsziel wird einmal gemessen (K10).
- Last: Eine Änderung kostet je offene Sicht des Boards ein Lesen einer Spalte (Verstärkung 1 : N wie beim Info-Bereich, ADR-0030). Die Bündelung je Spalte begrenzt das bei einer Folge schneller Änderungen auf höchstens zwei Lesungen je Sicht und Spalte.
- Sicherheit: Neue Felder im Strom sind nur Kennungen (Aufgabe, Spalten), die die Board-Antwort derselben Person ohnehin nennt. Die Sichtbarkeit prüft weiter der Strom beim Verbinden, beim Herzschlag und bei jedem Rechteereignis (ADR-0030 Festlegung 6, ADR-0046), das Nachlesen frisch bei jeder Anfrage.
- Barrierefreiheit: Liegt der Fokus auf einer Karte, die sich ändert oder bewegt wird, bleibt er auf ihr und nie auf `body` (R00082). Fremde Änderungen werden nicht angesagt (Offene Fragen).

## Akzeptanzkriterien

Ausgangsstand (am Code gelesen, nicht gefahren; K1 im Entwicklertest #231 gefahren): Die Board-Sicht hört auf keine Meldung `aufgabe.*`, und die Rahmen `aufgabe.bewegt`, `aufgabe.umgeordnet`, `aufgabe.angelegt` nennen nur `id`, `art`, `board`, `zeit`. Damit sind K1–K8 heute rot. K9 ist zum Teil Bestand: der Strom endet bei einem Entzug, und `aufgabe.geaendert` trägt nur die Kennung. Ebene je Kriterium in Klammern; Browser ist hier Browser-Eigenes (Live-Zeichnen im DOM, Fokus).

### Fremde Änderung auf der Karte (F0022)
- [ ] **K1** Gegeben `mi` hat „Entwicklung“ und das Fenster von `entwicklung#1` offen, wenn `sa` in einer zweiten Sitzung die Klasse wechselt — Abnahme-Probe aus dem Entwicklertest #231 wörtlich: „Rot → Grün, Grün → Rot und Rot → keine Klasse, mit und ohne Titelentwurf. Nach dem Live-Nachlesen müssen Kopf, Felder und Karte ohne F5 übereinstimmen.“ —, dann zeigt die Karte auf dem Board nach jedem der drei Wechsel dieselbe Klasse wie Kopf und Felder des Fensters (Bezeichnung und berechnete Farbe gleich), auch nachdem `mi` das Fenster schließt. Positivkontrolle: nach Neuladen derselbe Stand. Heute rot (5 von 5). (Browser-E2E, Hot Path: zwei Kontexte)
- [ ] **K2** Gegeben `jb` sieht „Entwicklung“ ohne offenes Fenster und `ka` sieht „Personal“, wenn `st` über die API nacheinander Titel „Login absichern“, Label `ui`, Fälligkeit 24.12.2026, Herkunft `kd:I0007` und Signal `fragen` an `entwicklung#1` setzt, dann zeigt die Karte bei `jb` nach jeder Änderung den neuen Wert ohne Neuladen; die Sicht von `ka` liest keine Spalte nach (Zähler 0), obwohl ihr Strom offen ist (Positivkontrolle: ein Info-Text auf „Personal“ erreicht sie). (Browser gegen das echte Programm)
- [ ] **K3** Gegeben `jb` sieht „Entwicklung“ und die Lese-API antwortet 2 s verzögert, wenn `st` während eines laufenden Nachlesens den Titel von `entwicklung#1` zehnmal ändert (letzter Titel „Login 10“), dann liest die Sicht von `jb` die Spalte „Zu erledigen“ genau zweimal (das laufende Lesen und eines danach), und die Karte zeigt am Ende „Login 10“. (Browser mit verzögert antwortendem Server)

### Fremder Zug auf dem Board (F0023)
- [ ] **K4** Gegeben `mi` und `jb` sehen „Entwicklung“ (Zu erledigen 1, In Arbeit 2), `ka` sieht „Personal“, und ein API-Client von `st` liest `GET /api/ereignisse?board=entwicklung`, wenn `st` über die API `entwicklung#1` ohne Index nach „In Arbeit“ bewegt, dann steht die Karte bei `mi` und `jb` oben in „In Arbeit“, die Köpfe nennen 0 und 3, ohne Neuladen; der Client bekommt genau eine Meldung `aufgabe.bewegt` mit `aufgabe` (Kennung von `entwicklung#1`), `spalte` (Id von „In Arbeit“) und `vonSpalte` (Id von „Zu erledigen“), Ids wie in der Board-Antwort; die Sicht von `ka` bekommt nichts. (Browser-E2E, Hot Path: drei Kontexte und ein API-Client, ereignisgenau gewartet)
- [ ] **K5** Gegeben dieselben Sichten und in „In Arbeit“ `entwicklung#2` vor `entwicklung#3`, wenn `st` `entwicklung#3` mit Index 0 in „In Arbeit“ legt, dann zeigen beide Sichten `entwicklung#3` vor `entwicklung#2`, und der Client bekommt `aufgabe.umgeordnet` mit `spalte` gleich `vonSpalte`. (Browser gegen das echte Programm; Rahmen als Integrationstest)
- [ ] **K6** Gegeben `mi` hält beim Ziehen `entwicklung#2` über „Erledigt“, und der Fokus von `jb` liegt auf `entwicklung#1`, wenn `st` `entwicklung#1` nach „Erledigt“ bewegt, dann verändert sich unter dem Zeiger von `mi` nichts, bis sie loslässt, danach zeigen alle Spalten den Stand des Servers mit beiden Karten in „Erledigt“; bei `jb` liegt der Fokus danach auf `entwicklung#1` in „Erledigt“. (Browser mit gestelltem Strom)

### Fremder Zug im offenen Fenster (F0024)
- [ ] **K7** Gegeben `mi` hat das Fenster von `entwicklung#1` (Spalte „Zu erledigen“) offen und einen ungespeicherten Titel-Entwurf „Login absichern“, wenn `st` `entwicklung#1` über die API nach „In Arbeit“ bewegt, dann nennt das Fenster „In Arbeit“ ohne Neuladen, und der Entwurf steht Zeichen für Zeichen; ein Umsortieren innerhalb von „Zu erledigen“ löst im Fenster kein Lesen aus (Zähler 0). (Browser)

### Fremd angelegte Karte (F0025)
- [ ] **K8** Gegeben `mi` und `jb` sehen „Entwicklung“ (Zu erledigen 1), `ka` sieht „Personal“, und ein API-Client liest den Strom von „Entwicklung“, wenn `st` über die API in „Zu erledigen“ „Export prüfen“ anlegt, dann steht ihre Karte bei `mi` und `jb` oben in „Zu erledigen“ und der Kopf nennt 2, ohne Neuladen; der Client bekommt `aufgabe.angelegt` mit `aufgabe` und `spalte`, ohne Titel; die Sicht von `ka` bekommt nichts. Legt `mi` selbst eine Aufgabe im Dialog an, steht die Karte genau einmal da. (Browser gegen das echte Programm; Rahmen als Integrationstest)

### Sichtbarkeit und Leistung (alle Features)
- [ ] **K9** Gegeben `st` setzt den Titel von `entwicklung#1` auf „Zebrafink-Login“, bewegt die Karte und legt „Zebrafink-Export“ an, wenn die Rahmen am Strom von „Entwicklung“ gelesen werden, dann enthält kein Rahmen „Zebrafink“ oder einen anderen Feldwert; wird `jb` das Recht auf „Entwicklung“ entzogen und `st` bewegt danach eine Karte, bekommt der Strom von `jb` keinen Rahmen `aufgabe.bewegt` mehr (er endet mit `zugriff.beendet`, Bestand ADR-0046). (Integrationstest gegen das echte Programm)
- [ ] **K10** Gegeben zwei Sichten auf „Entwicklung“ am echten Programm, wenn `st` 20 Züge über die API ausführt, dann liegt jede Zeit von der Antwort 200 bis zur gezeichneten Karte in der zweiten Sicht unter 1 s; Median und Größtwert stehen im Bericht des entwicklers. Messung einmal bei ruhiger Last, kein Test im Gate (`zeitkriterien.md`). (Messung)

## Betroffene Verzeichnisstruktur

- **Host**: `Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs` (`BildeMeldung`, Beschreibung des Wegs für `/api` und `/api/openapi.json`).
- **Oberfläche**: `Source/KanbanE.Web/wwwroot/strom.js` (Verteilung der Meldungsarten), `board-sicht.js` (Spalte bestimmen, gebündeltes Nachlesen, Zeichnen nach dem Loslassen), `info-bereich.js` bzw. der neue Besitzer der einen `EventSource` je Sicht, `aufgabe-fenster.js` (Meldung „bewegt“ zur offenen Aufgabe).
- **Logik**: keine neue; `GeschriebenesEreignis` trägt Aufgabe, Spalte und Von-Spalte schon (`KanbanE.BL/Ereignisse/EreignisRepository.cs`).
- **Tests**: Integrationstests des Stroms neben denen aus R00022 (`KanbanE.AcceptanceTests`, Testsprache „Info live“ als Muster), Browser-Tests der Board-Sicht und des Fensters in `KanbanE.AcceptanceTests`.

## Technische Überlegungen

Grundlage: [ADR-0007](../Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md) (ein Strom, Sichtbarkeit), [ADR-0015](../Dokumentation/ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) Punkt 12 (eine Meldung zu einer Spalte → Kopf und erste Seite dieser Spalte neu lesen, kein Einsetzen), [ADR-0030](../Dokumentation/ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) Entscheidung 5 A und Festlegungen 5–6, [ADR-0048](../Dokumentation/ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) Festlegung 7 (Meldung je Board, andere Sichten mit I0070); Bausteine [A00081](../Dokumentation/Architektur/A00081-ereignisstrom-endpunkt.md), [A00084](../Dokumentation/Architektur/A00084-strom-anschluss-der-oberflaeche.md), Aspekt [X00012](../Dokumentation/Architektur/Aspekte/X00012-live-ereignisse-und-stroeme.md). Kein Artboard: es entsteht keine neue sichtbare Bedienung, die Karte sieht aus wie nach dem Neuladen (Artboard [D0007](../Dokumentation/Wireframes/D0007.dc.html), `#aufgabe-kartenmetadaten`).

### Ablauf
1. **Meldung** (Host, nach dem Commit, Bestand)
   - 1.1 `aufgabe.geaendert` je Board mit `aufgabe` (Bestand seit I0101)
   - 1.2 `aufgabe.bewegt`, `aufgabe.umgeordnet`: Rahmen um `aufgabe`, `spalte`, `vonSpalte` ergänzt (F0023)
   - 1.3 `aufgabe.angelegt`: Rahmen um `aufgabe`, `spalte` ergänzt (F0025)
2. **Verteilung** (Oberfläche, eine `EventSource` je Sicht)
   - 2.1 `aufgabe.geaendert` → Fenster (Bestand) und Board-Sicht (F0022)
   - 2.2 `aufgabe.bewegt` → Board-Sicht (F0023) und Fenster, wenn es die Aufgabe zeigt (F0024)
   - 2.3 `aufgabe.umgeordnet`, `aufgabe.angelegt` → Board-Sicht
3. **Board-Sicht**
   - 3.1 Spalten bestimmen: aus der Meldung (`spalte`, `vonSpalte`) oder aus der Kennung über die geladenen Karten (`aufgabe.geaendert`); unbekannt oder nicht geladen → nichts
   - 3.2 Nachlesen je Spalte gebündelt: läuft eines, wartet höchstens eines
   - 3.3 Zeichnen mit Projektion der eigenen offenen Züge; hält jemand eine Karte, erst nach dem Loslassen; Fokus folgt der Karte

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `EreignisstromEndpunkt.BildeMeldung` (einzige Stelle, die Rahmen baut); `kanbanE.strom.oeffne` (einzige `EventSource`); `kanbanE.boardsicht` bekommt einen Eingang für Meldungen; `kanbanE.aufgabenfenster.beiAenderung` bleibt der Eingang des Fensters.

Vorplanung aus den Bubbles B0833–B0840; welche es beim Bauen werden, entscheidet der entwickler.

- `EreignisstromEndpunkt.BildeMeldung(GeschriebenesEreignis, string slug)` (Operation, pur): baut den Rahmen; je Art die erlaubten Kennungsfelder, nie Inhalte
- Oberfläche `strom.js`: Verteilung je Meldungsart an benannte Empfänger (`beiAufgabe`, `beiZug`, `beiAnlage`), Kennungen geprüft wie heute bei `aufgabe.geaendert`
- Oberfläche `board-sicht.js`: `spaltenDerKarte(kennung)` (Operation, pur, über gezeigtes Board und offene Züge), `liesSpalteGebuendelt(spalteId)` (höchstens ein laufendes und ein wartendes Lesen je Spalte), Eingang `beiMeldung(art, daten)`

### Änderungen an bestehenden Klassen
- `EreignisstromEndpunkt`: Rahmen für `aufgabe.bewegt`, `aufgabe.umgeordnet`, `aufgabe.angelegt` um Kennungen ergänzt; Beschreibung des Wegs nennt die Felder.
- `strom.js`, `info-bereich.js`: der Strom reicht Meldungen auch an Board-Sicht und Fenster.
- `board-sicht.js`: `liesSpalteNeu` gebündelt; Zeichnen während eines gehaltenen Zugs zurückgestellt.
- `aufgabe-fenster.js`: keine Änderung, außer dass `aufgabe.bewegt` zur offenen Aufgabe `beiAenderung` auslöst.

## Tests

Nach der Test-Pyramide und der gemeinsamen Regel „Interactor je Interaction, E2E nur für den Hot Path“. Ein Server-Interactor kommt nicht dazu: der Host baut nur Rahmen aus vorhandenen Ereignissen, die Logik liegt in der Oberfläche.

**Unit**: `BildeMeldung` je Art (Felder, nie Titel); `spaltenDerKarte` (geladen, nicht geladen, offener Zug).

**Integration**: Strom gegen das echte Programm — Rahmen für Zug, Umsortieren, Anlage; kein Rahmen auf „Personal“; kein Feldwert (K9); Strom endet bei Entzug.

**E2E**: K1 (zwei Kontexte, der Befund aus #231) und K4 (drei Kontexte und ein API-Client) als Hot Path, ereignisgenau gewartet (auf die Meldung bzw. das Lesen, nicht im Standardraster gepollt). K2, K3, K5–K8 als Browser-Tests, K3 und K6 mit verzögert antwortendem Server bzw. gestelltem Strom.

## Abhängigkeiten
- Abhängig von: I0062 Karte bewegen (R00014, gruen), I0178 Info live in allen Sichten (R00022, gruen: Strom-Kern), I0101 Felder der Aufgabe bearbeiten (R00045, gruen: `aufgabe.geaendert` je Board), I0108 Herkunft (R00047), I0110 Signale (R00050), I0052 Karte zeigen (R00053).
- Innerhalb: F0023 und F0025 brauchen F0022 (gebündeltes Nachlesen), F0024 braucht F0023 (Aufgabe in `aufgabe.bewegt`).
- Blockiert: I0071 Verbindung mit Herzschlag, I0072 Eigene Änderungen gehen nicht verloren, I0159 Portfolio rechnet live mit, I0047 Flut begrenzen.
- Umfang (gezählt, `/planung zaehlen I0070`): Änderungen live in allen Sichten (I0070) = 8 Bubbles: 6 Standard (~2h), 2 unklar (2–4h). Rest: 12h klar + 4–8h unklar · Richtwerte (ungemessen). Je Feature: F0022 = 3 Bubbles (2 Standard, 1 unklar), F0023 = 2 (1 Standard, 1 unklar), F0024 = 1 Standard, F0025 = 2 Standard.

## Offene Fragen
- **Strom über alle Boards**: ADR-0030 lässt ihn bei I0070, das Fertig-Kriterium verlangt ihn nicht, sein einziger Verbraucher ist das Portfolio. Empfehlung: zu I0159 verschieben (in der WBS so vorgemerkt). Frage an den product-owner.
- **Ansage bei fremder Änderung**: Empfehlung: keine Ansage für Bildschirmleser, weil Agenten im Dauerbetrieb die Ansagezone fluten würden; die eigene Aktion wird angesagt (R00014), der Fokus folgt der Karte. Frage an den product-owner.
- **Begriffe**: „Ereignisstrom“, „Sicht“ und „Klasse“ fehlen im Glossar. Frage an den fachspezialist.
- **Eigenes Nachlesen und Meldung**: Nach einer eigenen Änderung liest die Sicht heute einmal nach (B0630); mit der eigenen Meldung kann ein zweites Lesen folgen. Empfehlung: hinnehmen (die Bündelung begrenzt es), kein Abgleich „eigene Meldung erkennen“, weil der Strom keine Person nennt. Bestätigung durch den architekt beim Review.

## Manuelle Vorbereitungstätigkeiten
- Keine.

## Manuelle Nachbereitungstätigkeiten
- Der Director legt im Board „Zum Test“ der Demo eine Testaufgabe an (sichtbare Änderung): zwei Browserfenster auf dasselbe Board, im einen die Klasse einer Karte wechseln oder eine Karte ziehen, im anderen erscheint es ohne Neuladen.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Befund aus dem Entwicklertest #231: Der Superadmin wechselt in einer zweiten Sitzung die Klasse, das Fenster von `mi` zeigt sie richtig, die Karte darunter aber bleibt bei der alten Klasse, bis jemand die Seite neu lädt — und genau die Klasse auf einen Blick zu erkennen, war der Auftrag des Betreibers. Die Ursache liegt nicht am Server: er meldet jede Änderung je Board schon, nur die Board-Sicht hört nicht zu. Wenn die Board-Sicht auf diese Meldungen die Spalte der Karte nachliest, zeigt die Karte denselben Stand wie das Fenster; wenn die Meldungen eines Zugs und einer Anlage zusätzlich die Spalten nennen, gilt dasselbe für Agenten, die Karten bewegen und anlegen. Damit wird Zielbild 1 („jede Änderung sofort in allen offenen Sichten“) für Karten wahr, ohne einen zweiten Weg: Das Nachlesen über die Lese-API prüft die Rechte frisch, also braucht der Strom keine Inhalte. Ein vorgelagerter Hebel (Inhalt im Ereignis) hätte Rechteprüfung je Meldung und Abonnent verlangt, ein nachgelagerter (Neuladen des ganzen Boards) hätte Blätterstand, Fokus und Last geopfert.

## Missing-Docs
- Verhalten von Playwright-Tests mit mehreren Kontexten an einem `text/event-stream` über HTTP/2 ist im Projekt nur für den Info-Bereich belegt (R00022); für das ereignisgenaue Warten auf ein Nachlesen gibt es noch kein Muster in der Testsprache.

## Notizen

**Optionen für den Weg der Änderung in die Sicht** (Entscheidung planer nach ADR-0015 Punkt 12 und ADR-0030 Entscheidung 5):

| Option | Vorteil | Schwäche |
|---|---|---|
| **A: Meldung mit Kennungen, Sicht liest die betroffene Spalte nach (gewählt)** | ein Weg für alle Arten; Rechte frisch beim Lesen; Zahlen im Kopf wieder gezählt; Server ändert nur Rahmen | ein Lesen je Sicht und Änderung (1 : N), durch Bündelung begrenzt |
| B: Meldung trägt den Karteninhalt, die Sicht setzt ihn ein | kein zweiter Aufruf | Rechteprüfung je Meldung und Abonnent, Inhalte im Strom und in Puffern; widerspricht ADR-0030 5 A |
| C: Jede Meldung lädt das ganze Board neu | keine neuen Felder im Strom | Blätterstand und Scrollen gehen verloren, Last ein Vielfaches, ein gehaltener Zug wird gestört |
| D: Abfragen im Takt (Polling) | kein Strom nötig | verfehlt „unter 1 s“ oder erzeugt Dauerlast (ADR-0030 5 C) |

**Schnitt (Entscheidung planer, Karte #70)**: vier Features nach Meldungsart und Sicht, eine Anforderung, weil die Karte als Ganzes gebaut und abgenommen wird und alle Features denselben Weg nutzen (zehn Kriterien). F0022 zuerst: es behebt den Befund aus #231 ohne Server-Bau.

**Verworfene Alternativen**: eine Interaction ohne Features (ein Kriterium mit vier „und“, der Vorrang-Teil wäre nicht für sich prüfbar); je Feature eine Anforderung (vierfach Pflichtabschnitte für eine Karte).

**Bewusst außerhalb**: Strom über alle sichtbaren Boards (I0159), Abriss und Nachladen nach dem Wiederverbinden mit „Wieder verbunden“ (I0071), eigene Änderungen nach Verbindungsfehler (I0072), Live-Pflege der Klassen-Vorgabe (PO #231: erst beim nächsten Stand der Aufgabe), Zuständige (I0106), Teilaufgaben (I0104), Archivieren (I0111) und Löschen (I0112) — sie folgen von selbst, wenn ihre Wege je Board `aufgabe.geaendert` bzw. eine Meldung mit Spalte schicken.
