---
id: R00045
status: Neu
datum: 2026-12-02
---

# R00045: Felder der Aufgabe bearbeiten — Titel, Klasse, Labels, Fälligkeit und Spalte im Fenster und über die API

## Beschreibung

Im Aufgabenfenster ändert, wer auf mindestens einem Board der Aufgabe `bearbeiten` hat (und der Superadmin), Titel, Klasse, Labels und Fälligkeit einer Aufgabe sowie ihre Spalte auf dem Board, über dem das Fenster liegt. Jedes Feld wird einzeln gespeichert; Esc verwirft einen Entwurf, eine abgewiesene Eingabe bleibt mit Meldung stehen, und Titel und Spalte stehen ohne Neuladen auf der Karte. Dieselben Felder ändert ein Skript über `PATCH /api/aufgaben/{guid}` mit Stand (`version`), Historie je Feld und einer Meldung je Board der Aufgabe; die Spalte bleibt beim bestehenden Weg `bewegen`.

Die Klasse wird als Verweis auf eine instanzweite Identität der Klasse gespeichert, nicht als Schlüssel: eine Aufgabe behält ihre Klasse, auch wenn die Vorgabe sie nicht mehr führt, und steht dann als Text ohne Farbe da (Auftrag „Klassen“). Diese Anforderung deckt Karte #101 (I0101) ab und erweitert den `PATCH`-Weg aus R00043.

Nicht Teil (Zielknoten in der WBS): Klasse, Labels und Fälligkeit auf der Karte (I0052), Zuständige (I0106), Herkunft (I0108), Signale (I0110), Abhängigkeiten (I0109), Archivieren (I0111), geschätzte Zeit (I0118), Preisetikett (I0119), Zählen in Berichten (I0151), Nummer setzen (I0042), Fremdschlüssel `key` (I0039), Titel per Doppelklick und Fälligkeitsknopf an der Karte (I0056), Klasse für mehrere Karten (I0064), Kürzel beim Anlegen (I0095), eigene Klassen eines Boards (I0077), Änderungen live in anderen offenen Sichten (I0070), Verlauf zeigen (I0113), API-Key an diesem Weg (I0031).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 3 (Aufgaben unabhängig von Boards), Zielbild 4 (vollständiges Archiv, unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 5 (Datum im deutschen Format), 6 (Mensch und Agent gleichberechtigt), 7 (jede Aktion eine Transaktion) und 11 (nie Inhalte von Aufgaben im Protokoll).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md), [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md) und [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md) und [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md) und [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)

Klasse, Label und Fälligkeit haben noch keinen Glossareintrag (Offene Fragen).

## User Stories

„Eingerichtete Instanz“ wie in R00042 und R00043: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ (Spalten „Zu erledigen“ und „In Arbeit“) und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. Die Vorgabe der Instanz führt die Klassen `bug` („Fehler“) und `feature` („Funktion“) mit Farbe (I0023, über die Anwendung). `entwicklung#1` „Login reparieren“ liegt in „In Arbeit“ auf „Entwicklung“, ohne Klasse, Labels und Fälligkeit; die zweite Platzierung auf „Personal“ und „Gehalt prüfen“ nur auf „Personal“ stellt die Testumgebung her, bis I0129 den Weg über die Anwendung bietet. „Stand“ ist die Zahl `version` der Aufgabe (R00043).

### US-1

**Felder über die API ändern, nachvollziehbar und in einem Zug**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich Titel, Klasse, Labels und Fälligkeit einer Aufgabe in einem Aufruf mit dem gelesenen Stand setzen, damit eine Karte nach meinem Lauf richtig eingeordnet ist und jede Änderung mit Person und Zeitpunkt in der Historie steht.

**Szenario: Vier Felder in einem Aufruf**
- **Gegeben** `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“
- **Wenn** `mi` Titel „Login absichern“, Klasse `bug`, Labels „ui“ und „Team Web“ und Fälligkeit 24.12.2026 mit Stand 1 setzt
- **Dann** steht die Aufgabe mit diesen Werten in Stand 2 da, die Historie nennt je Feld den alten und den neuen Wert mit `mi`
- **Und** „Entwicklung“ und „Personal“ bekommen je eine Meldung

**Szenario: Nichts geändert**
- **Gegeben** `entwicklung#1` trägt diese vier Werte in Stand 2
- **Wenn** `mi` dieselben Werte mit Stand 2 noch einmal sendet
- **Dann** bleibt Stand 2, und es entsteht weder eine Zeile in der Historie noch eine Meldung

### US-2

**Ungültiges abgewiesen, gesetzte Klasse behalten**

Als Mitarbeiterin `mi` möchte ich, dass ein falscher Wert mit einem genauen Grund abgewiesen wird und dass eine Aufgabe ihre Klasse behält, wenn der Superadmin sie aus der Vorgabe nimmt, damit nichts halb gespeichert wird und keine Einordnung still verloren geht.

**Szenario: Ein ungültiger Wert unter gültigen**
- **Gegeben** `entwicklung#1` in Stand 1
- **Wenn** `mi` Titel „Neu“, Labels „ui“ und die Fälligkeit „24.12.2026“ (deutsches Format statt `2026-12-24`) in einem Aufruf sendet
- **Dann** wird der Aufruf mit „Fälligkeit ungültig“ abgewiesen, und weder Titel noch Labels sind geändert

**Szenario: Klasse aus der Vorgabe entfernt**
- **Gegeben** `entwicklung#1` hat die Klasse `bug`, und der Superadmin entfernt `bug` aus der Vorgabe
- **Wenn** `mi` das Fenster öffnet und danach den Titel ändert
- **Dann** steht `bug` als Text ohne Farbe da, und der Titel wird gespeichert, ohne dass `bug` abgewiesen wird
- **Und** setzt `mi` `bug` an `entwicklung#2`, wird das als unbekannte Klasse abgewiesen

### US-3

**Felder im Fenster ändern, ohne das Board zu verlassen**

Als Mitarbeiterin `mi` möchte ich im Fenster einer Aufgabe Titel, Klasse, Labels, Fälligkeit und Spalte ändern, damit ich eine Karte pflege, während ich sie lese, und das Board darunter sofort stimmt.

**Szenario: Felder setzen**
- **Gegeben** das Fenster von `entwicklung#1` „Login reparieren“ in „In Arbeit“
- **Wenn** `mi` den Titel in „Login absichern“ ändert und Enter drückt, `bug` wählt, das Label „ui“ hinzufügt, die Fälligkeit 24.12.2026 setzt und „Zu erledigen“ wählt
- **Dann** zeigt das Fenster alle Werte, die Fälligkeit als „Do 24.12.2026“, `bug` als „Fehler“ in seiner Farbe
- **Und** die Karte auf dem Board heißt „Login absichern“ und liegt oben in „Zu erledigen“, ohne Neuladen

**Szenario: Verwerfen und abgewiesen**
- **Gegeben** `mi` hat den Titel im Fenster geändert
- **Wenn** `mi` Esc drückt
- **Dann** steht der gespeicherte Titel da, nichts wurde gesendet, das Fenster ist offen
- **Und** leert `mi` den Titel und drückt Enter, bleibt das leere Feld mit einer Meldung stehen, der Fokus im Feld

**Szenario: Nur lesen**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` das Fenster von `entwicklung#1` öffnet
- **Dann** sieht `jb` Titel, Spalte, Klasse, Labels und Fälligkeit, aber kein Bedienelement, sie zu ändern

### US-4

**Gleichzeitig ändern, ohne den Entwurf zu verlieren**

Als Mitarbeiterin `mi` möchte ich, dass eine Änderung eines anderen an einem anderen Feld meinen Titel-Entwurf weder überschreibt noch blockiert, damit ich nur dann entscheiden muss, wenn wir wirklich dasselbe Feld ändern.

**Szenario: Anderes Feld geändert**
- **Gegeben** `mi` hat einen Titel-Entwurf für `entwicklung#1`
- **Wenn** der Superadmin in einer zweiten Sitzung die Labels ändert und `mi` danach Enter drückt
- **Dann** bleibt der Entwurf bis zum Speichern Zeichen für Zeichen, die Labels zeigen den neuen Stand, und der Titel von `mi` wird ohne Rückfrage gespeichert

**Szenario: Dasselbe Feld geändert**
- **Gegeben** `mi` hat einen Titel-Entwurf für `entwicklung#1`
- **Wenn** der Superadmin den Titel in „Von sa“ ändert und `mi` danach Enter drückt
- **Dann** bleibt der Entwurf mit „Meine Fassung speichern“ und „Neu laden“ stehen; „Neu laden“ zeigt „Von sa“

## Funktionale Anforderungen

- `PATCH /api/aufgaben/{guid}` nimmt zusätzlich `titel`, `klasse` (Schlüssel), `labels` (Liste) und `faellig` (`JJJJ-MM-TT`); fehlend heißt „bleibt“, `null` entfernt Klasse, Labels und Fälligkeit, ein Titel ist Pflicht; mehrere Felder in einem Aufruf sind eine Transaktion.
- Formregeln (ADR-0048 Festlegung 3): Titel wie beim Anlegen (1–200 Codepunkte nach dem Trimmen, ohne Steuer- und Richtungszeichen); höchstens 20 Labels, je 1–50 Codepunkte nach dem Trimmen, ohne Steuerzeichen und Zeilenumbruch, Dubletten ohne Groß-/Kleinschreibung zusammengefasst, Reihenfolge der Eingabe; Fälligkeit ein Kalenderdatum ohne Uhrzeit, auch in der Vergangenheit. Ab R00061 prüfen Titel und Labels die gemeinsame Zeichenregel (auch LRM/RLM/ALM und unsichtbare Formatzeichen verboten, ZWJ/ZWNJ nur zwischen zwei sichtbaren Zeichen; PO 2026-12-03).
- Codes: `titel.ungueltig`, `labels.ungueltig`, `faellig.ungueltig`, `klasse.unbekannt`; ein Wert falschen Typs bekommt den Code seines Felds, nie „bleibt“; unbekannte, doppelte oder anders geschriebene Feldnamen sind 400 `anfrage.ungueltig`. Ein einzelnes Ersatzzeichen in irgendeinem Wert oder Feldnamen ist 400 `anfrage.ungueltig`, kein Feldcode (R00060, PO 2026-12-03; ersetzt die Erwartung von Matrix I0101 C4).
- `klasse.unbekannt`, wenn kein Board der Aufgabe den Schlüssel führt (heute: die Vorgabe führt ihn nicht); ein unverändert mitgeschickter Wert wird nicht geprüft.
- Die Klasse der Aufgabe verweist auf eine instanzweite Identität der Klasse; Entfernen aus der Vorgabe lässt die Identität bestehen, erneutes Anlegen desselben Schlüssels findet sie wieder.
- Stand, Rechte, Herkunft, 401/403/404/409/413/415 wie R00043; jede Änderung erhöht den Stand einmal, gleich viele Felder hin oder her; nichts geändert heißt kein Stand, keine Historie, keine Meldung.
- Je geändertem Feld genau eine Zeile in der Historie (`aufgabe.titel`, `aufgabe.klasse`, `aufgabe.labels`, `aufgabe.faellig`) mit altem und neuem Wert, die Klasse per Primärschlüssel, Benutzer und Person per Primärschlüssel; nach dem Speichern genau eine Meldung `aufgabe.geaendert` je Board der Aufgabe.
- `GET /api/aufgaben/{guid}` nennt zusätzlich `klasse`, `labels`, `faellig` und die wählbaren Klassen.
- Die Spalte wechselt im Fenster über `POST /api/boards/{slug}/bewegen` des Boards der Adresse, nur mit `bearbeiten` auf diesem Board; die Spalte anderer Boards steht als Text; der Stand der Aufgabe ändert sich dabei nicht.
- Im Fenster: Titel und Labels haben einen Entwurf (Enter oder „Speichern“ sendet nur dieses Feld, Esc verwirft ohne das Fenster zu schließen); ein getippter, noch nicht bestätigter Datumstext zählt beim Schließen wie ein Entwurf; Klasse, Fälligkeit und Spalte senden mit der bestätigten Wahl (Klick oder Enter auf einen Eintrag, beim Datum Enter oder Auswahl im Kalender; Pfeile, Fokus, Esc und Verlassen des Felds senden nie); eine Abweisung lässt die Eingabe mit Meldung am Feld stehen; ohne Recht keine Bedienelemente.
- Nachlesen (PO #101, wie bei der Spalte, PO #63): nach unbestätigtem Speichern von Klasse oder Fälligkeit (5xx, Netz, Frist) liest das Fenster die Aufgabe nach; stimmt der gelesene Wert mit der Wahl überein, gilt sie als gespeichert (Erfolgsansage statt Meldung), sonst zeigt das Fenster den gelesenen Wert, „Gewählt: <Wert>“ und die Meldung. Titel und Labels lesen nicht nach: der Entwurf bleibt, Enter sendet erneut.
- Wortlaute, Gestalt und Zustände des Abschnitts „Felder“ stehen im Artboard D0011 und sind mit der Protokollzeile „Artboard D0011 Abschnitt Felder“ (`AI-Team/po-entscheidungen.md`, PO #101) bindend; der Knopf unter der Fälligkeit heißt „Datum wählen“, solange keine Fälligkeit gesetzt ist, und „Datum ändern“, sobald eine gesetzt ist (so auch gebaut, auch wenn die Zeichnung „Datum wählen“ bei gesetztem Datum zeigt).
- Eine Meldung zur eigenen Aufgabe überschreibt nie einen offenen Entwurf; bei 409 sendet das Fenster ohne Rückfrage erneut, wenn sein Feld seit Beginn des Entwurfs unverändert ist, sonst bleibt der Entwurf mit „Meine Fassung speichern“ und „Neu laden“; das gilt ebenso für den Beschreibungs-Entwurf aus R00043.

## Nicht-funktionale Anforderungen

- Sicherheit: neue Fremdtexte (Titel im Feld, Labels) erscheinen nur als Text; der schreibende Weg wird um vier Felder erweitert. Die Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0102.md` wird vor dem Bau je Feld erweitert (Zeilen B8, C8, C9 und E2, „Vorgemerkt“ Nr. 8); dazu G12 aus ADR-0048 (Klasse).
- Datenmodell: jeder neue Verweis zeigt auf einen Primärschlüssel (Betreiber-Regel 2026-12-02, ADR-0049); nach I0101 trägt `Klassenvorgabe` keinen Primärschlüssel auf dem Schlüssel mehr.
- Arbeit begrenzt: das Lesen kostet weiter eine feste Zahl von Abfragen bei 1, 10 und 30 Labels und Boards; Meldungen werden am Meldeort gezählt. Antwortzeiten (p95 unter 300 ms, Leitplanke 12) in der Lastmessung, nicht im Gate.
- Protokoll: je Änderung Aufgabe, Namen der geänderten Felder, Stand und Längen, nie Titel oder Labels (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar, Fokus bleibt im Fenster (nie auf `BODY`; beim Senden am gedrückten Knopf; per Tastatur sichtbar markiert, nach Mausklick oder Tippen ohne erzwungenen Ring, PO #101 und #198), hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; Meldungen je Feld zugeordnet und als Ansage; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Senden, Fokus, Fehlermeldungen, veraltete Antworten); Wortlaute und Gestalt aus dem freigegebenen Artboard-Abschnitt „Felder“ in D0011 (PO #101, Protokollzeile „Artboard D0011 Abschnitt Felder“ bindend; Material 3 nur als Lesart).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für den Hot Path (K5) und Browser-Eigenes (Tastatur, Fokus, Sendesperre, Konflikt, Fremdtext). Alle Kriterien sind heute rot: auf `karte/101` (nach dem Merge von `karte/102`) gibt es noch keinen `PATCH`-Weg, keine Spalten für Klasse, Labels und Fälligkeit und keinen Abschnitt „Felder“ (geprüft: `Source/KanbanE.Web/Aufgaben/` hat nur Anlegen und Lesen, kein `PATCH`; die Migrationen enden bei `0015`).

### Über die API (F0005)

- [ ] **K1** Gegeben `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“, wenn `mi` `{titel: "Login absichern", klasse: "bug", labels: [" ui ", "UI", "Team Web"], faellig: "2026-12-24", version: 1}` sendet, dann ist die Antwort 200 mit diesen Werten, `labels` `["ui", "Team Web"]` und `version` 2, die Historie hat genau vier Zeilen (`aufgabe.titel` „Login reparieren“ → „Login absichern“, `aufgabe.klasse` leer → `{"klasseId": <Id von bug>}`, `aufgabe.labels` `[]` → `["ui", "Team Web"]`, `aufgabe.faellig` leer → `2026-12-24`) je mit Benutzer und Person von `mi` per Primärschlüssel, und genau zwei Meldungen `aufgabe.geaendert` gehen nach dem Speichern an „Entwicklung“ und „Personal“; derselbe Körper mit Stand 2 → 200, Stand bleibt 2, keine Zeile, keine Meldung; `{klasse: null, labels: null, faellig: null, version: 2}` → Stand 3, drei Zeilen, zwei Meldungen. Rechenbeispiel: `" ui "` wird zu „ui“, „UI“ ist ohne Groß-/Kleinschreibung dasselbe und fällt weg, also 2 Labels; vier Felder ergeben vier Zeilen, aber einen Stand mehr (1 → 2) und eine Meldung je Board (2, nicht 8). (Integrationstest gegen SQL Server mit aufzeichnendem Verteiler; Akzeptanztest über den API-Treiber)
- [ ] **K2** Gegeben `entwicklung#1` in Stand 1, wenn `mi` einzeln `titel: ""`, `titel: "   "`, einen Titel mit 201 Codepunkten, `titel: null`, `titel: 5`, 21 Labels, ein Label mit 51 Codepunkten, ein Label `"a\nb"`, `labels: "ui"`, `faellig: "24.12.2026"`, `faellig: "2026-02-30"`, `faellig: "2026-12-24T10:00"`, `faellig: 20261224`, ein unbekanntes Feld `nummer`, ein doppeltes Feld `titel` und `{titel: "Neu", labels: ["ui"], faellig: "24.12.2026"}` sendet, dann ist jede Antwort 400 mit dem Code ihres Felds (`titel.ungueltig`, `labels.ungueltig`, `faellig.ungueltig`) bzw. `anfrage.ungueltig`, nie 200; in jedem Fall bleibt Stand 1, Titel „Login reparieren“, keine Zeile, keine Meldung; Grenzen gelten auf beiden Seiten: 200 × „😀“ als Titel, 20 Labels und ein Label aus 50 × „😀“ → 200 (Positivkontrolle). (Akzeptanztest über den API-Treiber mit rohem Körper; Unit für die Prüfregeln)
- [ ] **K3** Gegeben die Vorgabe `bug`, `feature` und `entwicklung#1` mit Klasse `bug`, wenn der Superadmin `bug` aus der Vorgabe entfernt, dann nennt `GET /api/aufgaben/<guid>` weiter `klasse` `bug` (ohne Bezeichnung und Farbe), `{titel: "Neu", klasse: "bug"}` an `#1` ergibt 200 ohne Zeile für die Klasse, `{klasse: "bug"}` an `entwicklung#2` ergibt 400 `klasse.unbekannt` ohne Änderung, ebenso `{klasse: "xyz"}` und `{klasse: "BUG"}`; legt der Superadmin `bug` wieder an, nennt `#1` wieder Bezeichnung und Farbe, ohne dass `#1` geändert wurde; die vorhandene Vorgabe steht nach der Migration unverändert da (Schlüssel, Bezeichnung, Farbe, Reihenfolge). (Integrationstest gegen SQL Server; Akzeptanztest über den API-Treiber)
- [ ] **K4** Gegeben `jb` (eingeladen auf „Entwicklung“), „Gehalt prüfen“ nur auf „Personal“ und eine Kennung, die es nicht gibt, wenn sie den Titel ändern sollen, dann bekommt `jb` 403 `recht.fehlt`, `mi` an „Gehalt prüfen“ und an der unbekannten Kennung je 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge, der Superadmin 200; zwei Aufrufe mit Stand 1 nacheinander → 200 und 409 `aufgabe.veraltet` ohne Inhalt; ohne Stand gewinnt der Letzte; das Protokoll nennt Aufgabe, Feldnamen, Stand und Längen, aber weder Titel noch Label (Markenwort in beiden; Positivkontrolle: die Marke steht im gesendeten Wert). (Akzeptanztest über den API-Treiber; Integration für das Protokoll und den Wettlauf über einen Haken)

### Im Fenster (F0006)

- [ ] **K5** Gegeben das Fenster von `entwicklung#1` „Login reparieren“ in „In Arbeit“ bei `mi`, wenn `mi` den Titel in „Login absichern“ ändert und Enter drückt, `bug` wählt, „ui“ als Label hinzufügt, die Fälligkeit 24.12.2026 setzt und die Spalte „Zu erledigen“ wählt, dann geht je Feld genau eine Änderung an den Server, das Fenster zeigt „Login absichern“, „Fehler“ in der Farbe von `bug`, „ui“ und „Do 24.12.2026“, die Karte auf dem Board heißt „Login absichern“ und liegt oben in „Zu erledigen“ ohne Neuladen, die Historie hat genau einen Spaltenwechsel, und nach Neuladen stehen dieselben Werte; `jb` sieht im Fenster derselben Aufgabe alle Werte ohne Bedienelement; ein Label `<img src=x onerror="window.__x=1">` steht als Text und `window.__x` bleibt ungesetzt. (Browser, Hot Path; DOM-Sicherheit)
- [ ] **K6** Gegeben `mi` hat im Fenster von `entwicklung#1` den Titel geändert, wenn `mi` Esc drückt, dann wird nichts gesendet, der gespeicherte Titel steht da, das Fenster ist offen, ein zweites Esc schließt es; mit leerem Titel und Enter bleibt das leere Feld mit Meldung (zugeordnet und als Ansage) und Fokus im Feld; bei einem Server, der 2 s braucht, senden zweimal Enter genau eine Änderung, und schließt `mi` währenddessen das Fenster, zeigt die späte Antwort nichts; ändert der Superadmin in einer zweiten Sitzung die Labels, bleibt der Entwurf Zeichen für Zeichen, und Enter speichert ihn nach dem 409 ohne Rückfrage (danach Stand 3, Titel von `mi`); ändert er stattdessen den Titel, bleibt der Entwurf mit „Meine Fassung speichern“ und „Neu laden“; ✕ mit geändertem Titel-Entwurf fragt „Entwurf verwerfen?“ wie bei der Beschreibung (R00043 K11). Rechenbeispiel Stand: 1 → Labels durch `sa` → 2 → Enter von `mi` mit 1 → 409 → still mit 2 → 3. (Browser mit verzögertem Server, zwei Sitzungen)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0048, A00098, A00099, A00100 und A00088:

- Migration: `Source/KanbanE.BL/Migrationen/<nächste freie Nummer>_klasse_faellig_labels.sql` (zum Bauzeitpunkt über alle Zweige prüfen; `0017` ist für I0102 und #201 doppelt genannt, also frühestens `0018`).
- Topic `Klassenvorgabe`: `Source/KanbanE.BL/Klassenvorgabe/` (Identität `dbo.Klasse`, Frage „welche `KlasseId` hat dieser Schlüssel für diese Boards“).
- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/Aendern/` (Prüfregeln, Schreiben, Interactor `AufgabeAendern`), `Source/KanbanE.BL/Aufgaben/Lesen/` (Klasse, Labels, Fälligkeit, wählbare Klassen); Titelregel aus `Aufgabeneingabepruefung` geteilt; Historienzeilen über `Ereignisse` (A00026).
- Host: `Source/KanbanE.Web/Aufgaben/` (Anfrage um vier Felder, Leseantwort).
- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/aufgabe-felder.js` (+ `.css`) am Rahmen, Board-Sicht liest die Karte nach eigenem 200, Eintrag in `index.html`.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/` und `…/Klassenvorgabe/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Felder“ — gezeichnet (Commit 917c293, 20 Zustände) und frei mit Änderung (Knopf „Datum wählen“/„Datum ändern“) durch den product-owner (PO #101); bindend ist die Protokollzeile „Artboard D0011 Abschnitt Felder“ in `AI-Team/po-entscheidungen.md`; die Fläche „Felder · Herkunft · Signale“ ist für die Felder dieses Slice ersetzt.
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0102.md` je Feld erweitert (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0005: B0511–B0519, F0006: B0520–B0525); welche Bubbles es beim Bauen werden, entscheidet der entwickler. F0005 ist ohne Artboard baubar; die Freigabe des Abschnitts „Felder“ für F0006 liegt vor (PO #101).

1. **Felder über die API ändern** (F0005)
   - 1.1 Migration Klassen-Identität, Klasse, Fälligkeit, Labels (B0511); Klassen-Vorgabe auf die Identität umstellen (B0512)
   - 1.2 Prüfregeln Titel, Labels, Fälligkeit (B0513); Änderungsanfrage um die Felder lesen, drei Zustände je Feld (B0514)
   - 1.3 Felder schreiben mit einem Stand je Aufruf (B0515); Historienzeilen je Feld (B0516)
   - 1.4 Interactor `AufgabeAendern` um Felder, Klassenfrage, Meldung je Board (B0517)
   - 1.5 Leseantwort um Klasse, Labels, Fälligkeit, wählbare Klassen (B0518); Testfälle K1–K4 (B0519)
2. **Felder im Fenster bearbeiten** (F0006)
   - 2.1 Abschnitt „Felder“ lesend (B0520)
   - 2.2 Titel bearbeiten (B0521); Klasse, Labels, Fälligkeit setzen (B0522); Spalte wählen über `bewegen` (B0523)
   - 2.3 Konflikt, fremde Änderung, Rückfrage bei Feld-Entwürfen (B0524); Testfälle K5–K6 (B0525)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `PATCH /api/aufgaben/{guid}` aus R00043 (Anfrage und Interactor werden erweitert, kein zweiter Weg); `GET /api/aufgaben/{guid}` (Leseantwort); Topic `Klassenvorgabe` (Identität); der Rahmen `aufgabe-fenster.js` (neues Modul meldet sich an); `board-sicht.js` (Karte nach eigenem 200 nachlesen); `POST /api/boards/{slug}/bewegen` unverändert.

- `Aufgabentitel`, `Labelliste`, `Faelligkeit` (DTOs, immutable) — geprüfte Werte; `Labelliste` fasst Dubletten zusammen und behält die Reihenfolge.
- `Feldpruefung` (Operation, pur) — Titel, Labels, Fälligkeit prüfen.
  - `Feldpruefergebnis PruefeTitel(string? roh)`, `PruefeLabels(…)`, `PruefeFaelligkeit(string? roh)`
- `Aenderungsanfrage` (DTO) — erweitert um `Titel`, `Klasse`, `Labels`, `Faellig` je mit Zustand „fehlt / entfernen / Wert“.
- `KlassenAuskunft.KlasseFuerBoardsAsync(Klassenschluessel, BoardIds)` (Ressource, Topic Klassenvorgabe) → `KlasseId` oder unbekannt.
- `AufgabenRepository` (Ressource) — schreibt nur geänderte Felder und den Stand.
- `AufgabeAendern` (Integration) — Ausgänge wie A00099 (`Geaendert | Unveraendert | Ungueltig | KlasseUnbekannt | NichtGefunden | OhneBearbeitungsrecht | Veraltet`).

### Änderungen an bestehenden Klassen

- `Aufgabeneingabepruefung`: Titelregel als geteilte Operation herauslösen (Anlegen und Ändern nutzen dieselbe).
- Klassen-Pflege (`KlasseAnlegen`, `KlasseAendern`, `KlasseEntfernen`, `KlassenAuskunft`): über die Identität statt über den Schlüssel als Primärschlüssel; Verhalten von I0023 unverändert.
- `EreignisRepository`: neue Arten `aufgabe.titel`, `aufgabe.klasse`, `aufgabe.labels`, `aufgabe.faellig`.
- `aufgabe-fenster.js`: nichts außer der Anmeldung des Moduls; Rückfrage und Esc-Rangfolge kommen aus F0004.

## Tests

Nach Skill `test-pyramide`: Unit für die Prüfregeln (Titel, Labels, Fälligkeit; Grenzen 200/201, 20/21, 50/51 auch außerhalb der Grundebene) und die Zusammenfassung der Labels; Integration gegen SQL Server für Migration (vorher/nachher, Abbruch), Klassen-Identität, Schreiben mit Stand (Haken), Historienzeilen (Abtastung aller Arten ohne Kürzel), Interactor mit aufzeichnendem Verteiler und Protokoll; Akzeptanz über den API-Treiber für K1–K4; Browser für K5 (Hot Path) und K6 (Tastatur, Sendesperre, Konflikt, Rückfrage), Schließwege × Ausgangsklassen aus den Enums erzeugt.

## Abhängigkeiten

- Abhängig von: R00042 (I0099, Fenster und Leseweg; gebaut auf `karte/99`), R00043 (I0102/I0103, `PATCH`-Weg mit Stand, Strom `aufgabe.geaendert`, Fokusfalle mit Feldern, Rückfrage „Entwurf verwerfen?“; geplant auf `karte/102`, noch nicht gebaut), R00031/I0023 (Klassen-Vorgabe, grün), R00014/I0062 (Karte bewegen, grün).
- Blockiert: I0052 Karte zeigen (Klasse, Labels, Fälligkeit auf der Karte), I0064 Mehrfachauswahl (Klasse für mehrere Karten), I0066/I0067 Filter nach Label und Klasse, I0077 Klassen des Boards (setzt auf die Identität), I0095 Schnelleingabe.

## Offene Fragen

- **architekt**: Prüfung `klasse.unbekannt` und wählbare Klassen über die für den Aufrufer sichtbaren Boards der Aufgabe oder über alle? Empfehlung: sichtbare (Superadmin: alle), Feld `klassen` in der Leseantwort; bis I0077 sind beide gleich. Bis zur Antwort gilt die Empfehlung.
- **gestalter, product-owner**: Speichern Klasse, Fälligkeit und Spalte mit der Wahl (Empfehlung) oder über einen Entwurf mit Enter wie Titel und Labels? — entschieden (PO #101, `AI-Team/po-entscheidungen.md`, „Speichern von Klasse, Fälligkeit und Spalte“ und „Artboard D0011 Abschnitt Felder“): Option A, Speichern mit der bestätigten Wahl.
- **gestalter, product-owner**: Wortlaute des Abschnitts „Felder“ (Meldungen je Code, Leerzustände, Konflikt) — entschieden (PO #101, `AI-Team/po-entscheidungen.md`, „Speichern von Klasse, Fälligkeit und Spalte“ und „Artboard D0011 Abschnitt Felder“): die Protokollzeile ist bindend.
- **fachspezialist**: Glossareinträge Klasse (Vorgabe, Board, Identität), Label, Fälligkeit.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann niemand eine Aufgabe nach dem Anlegen umbenennen, einordnen oder terminieren — das Fenster liest nur, und Agenten der Factory haben keinen Weg, eine Karte nach ihrem Lauf zu klassifizieren. Wenn derselbe `PATCH`-Weg, der seit R00043 die Beschreibung trägt, Titel, Klasse, Labels und Fälligkeit mit Stand und Historie je Feld annimmt, dann pflegen Mensch und Agent eine Karte mit denselben Regeln, und jede Änderung ist mit Person und Zeitpunkt nachvollziehbar. Weil die Klasse als Verweis auf ihre Identität gespeichert wird, behält eine Aufgabe ihre Einordnung, wenn der Superadmin die Vorgabe umbaut, und der Verlauf bleibt gültig — genau die Auftragsregel „die Aufgabe behält ihren einen Schlüssel“ unter der Betreiber-Regel „nie per Kürzel verweisen“. Der Hebel liegt hier und nicht bei der Karte (I0052): ohne gespeicherte Felder hat die Karte nichts zu zeigen, und Filter, Mehrfachauswahl und Schnelleingabe bauen auf denselben Feldern auf.

## Missing-Docs

- Glossar: Klasse, Label, Fälligkeit fehlen.
- Umbau einer Tabelle mit Identitätsspalte (`Klassenvorgabe.Position`) in einer Migration ohne eigene Transaktionssteuerung: kein Vorbild im Projekt.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`):

- *Je Feld eine eigene Interaction* (Titel, Klasse, Labels, Fälligkeit, Spalte als fünf Karten): verworfen — alle teilen Weg, Stand, Historie und Meldung; fünf Karten bauen fünfmal dieselbe Erweiterung von Anfrage und Interactor.
- *Klasse in eine eigene Karte abspalten* (Identität, Vorgabe-Umbau): möglich, wenn die Karte zu groß wird; verworfen, weil ADR-0048 und ADR-0049 die Identität an I0101 binden und die Ausnahme der Schemaregel sonst eine Karte länger stehen bliebe.
- *Spalte über den `PATCH`-Weg*: verworfen — der Platz gehört dem Topic Boards (A00055), die Version der Aufgabe zählt ihn nicht (ADR-0048 Festlegung 4).

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** Titel mit 200 × „😀“ aufgenommen (K2); Fälligkeit in der Vergangenheit aufgenommen als erlaubt (Funktionale Anforderungen), kein eigenes Kriterium; `labels: []` gleich `null` aufgenommen (K1); unverändert mitgeschickte, nicht mehr geführte Klasse aufgenommen (K3); Label mit Komma verworfen (nicht verboten, ADR-0048 nennt keine Regel; eine Eingabe trennt nicht an Kommas); Spalte eines anderen Boards verworfen (steht als Text, Bewegen dort über dessen Board).
