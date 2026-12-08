---
id: R00106
status: Erledigt
datum: 2026-12-08
---

# R00106: Fortschritt und Kurzstatus setzen — über die API, auf der Karte und im Aufgabenfenster

## Beschreibung

Eine Aufgabe trägt höchstens einen vorübergehenden Stand aus Fortschritt in Prozent (0–100, ganzzahlig) und einem Kurzstatus (ein Einzeiler aus 1–120 Zeichen), etwa „75 % · Teste Abschnitt 3“. Wer auf mindestens einem Board der Aufgabe `bearbeiten` hat (und der Superadmin), setzt, ersetzt und löscht ihn — ein Agent über einen Weg der API, auch mit API-Key, ein Mensch im Aufgabenfenster. Die Karte auf dem Board zeigt den Stand als Balken (nur bei gesetztem Prozent) und als Text mit seinem Alter, ohne Neuladen.

Der Stand ist flüchtig: er bleibt, bis er ersetzt oder gelöscht wird, hebt den Stand (`version`) der Aufgabe nicht, schreibt keine Zeile in die Historie und erscheint nie im Protokoll oder in einer Meldung (ADR-0067). Diese Anforderung deckt Karte #267 (I0239) ab.

Nicht Teil (Zielknoten bzw. Folgekarte): automatisches Verfallen nach einer Frist oder Löschen beim Abschluss (Frage 1 an den PO, Folgekarte nach Antwort), Verlauf der Meldungen (I0113 zeigt Fortschritt bewusst nicht), Grenze je Key und Sekunde (I0047), Filter (I0066, I0067), Kontextmenü der Karte (I0057), Aufgabenliste (I0128), Löschen der Aufgabe samt Stand (I0112).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 7 (jede Aktion eine Transaktion, Historie nie geändert), 11 (nie Inhalte von Aufgaben im Protokoll) und 12 (Live unter 1 s). Vision und Auftrag nennen Fortschritt und Kurzstatus nicht; Grundlage ist der Auftrag des Betreibers vom 2026-12-08 (Karte #267).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md) und [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md) und [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md) und [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

„Fortschritt“ und „Kurzstatus“ haben noch keinen Glossareintrag (Offene Fragen).

## User Stories

„Eingerichtete Instanz“ wie in R00050 und R00103: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen; `mi` hat mit ihrer Sitzung den Key „factory“ angelegt und ihrer Factory gegeben. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ und „Personal“ (zweite Platzierung über die Testumgebung wie in R00050), „Gehalt prüfen“ nur auf „Personal“; `mi` ist an `entwicklung#1` nicht zuständig. „Stand“ ist die Zahl `version` der Aufgabe (R00043).

### US-1

**Fortschritt als Agent melden**

Als Agent der Factory von `mi` möchte ich mit „factory“ an der Aufgabe, an der ich arbeite, „75 % · Teste Abschnitt 3“ melden, später ersetzen und am Ende löschen, damit Menschen auf dem Board sehen, wie weit ich bin, ohne die Aufgabe zu öffnen.

**Szenario: Setzen, wiederholen, ersetzen, löschen**
- **Gegeben** `entwicklung#1` in Stand 1 ohne Fortschritt
- **Wenn** der Agent `{prozent: 75, kurzstatus: "Teste Abschnitt 3"}` setzt
- **Dann** nennt die Aufgabe diesen Fortschritt mit `mi` als Setzende und dem Zeitpunkt, bleibt in Stand 1 und hat keine neue Historienzeile, und „Entwicklung“ und „Personal“ bekommen je eine Meldung ohne Prozent und Text
- **Und** derselbe Aufruf noch einmal ändert nichts und meldet nichts; `{prozent: 0}` ersetzt den Stand durch 0 % ohne Text; Löschen entfernt ihn, ein zweites Löschen ändert nichts

### US-2

**Nur gültige Meldungen**

Als `mi` möchte ich, dass ein fehlerhafter Agent nur gültige Stände melden kann, damit keine Karte „101 %“ oder einen Roman zeigt.

**Szenario: Ungültige Werte**
- **Gegeben** `entwicklung#1` mit dem Fortschritt „75 % · Teste Abschnitt 3“
- **Wenn** der Agent 101, -1, 75,5, `"75"`, einen Text aus 121 Zeichen, einen Text mit Zeilenumbruch oder `{}` sendet
- **Dann** wird jedes mit einem genauen Grund abgewiesen, und die Aufgabe trägt weiter „75 % · Teste Abschnitt 3“

**Szenario: Grenzen**
- **Gegeben** `entwicklung#1` ohne Fortschritt
- **Wenn** der Agent 0 %, 100 % oder einen Text aus genau 120 Zeichen (auch aus Zeichen außerhalb der Grundebene wie „𝄞“) sendet
- **Dann** wird jeder Stand angenommen; 0 % gilt als gesetzt

### US-3

**Wer melden darf**

Als `mi` möchte ich, dass mein Agent mit „factory“ dasselbe darf wie ich mit meiner Sitzung und nicht mehr, damit ein Key keine Hintertür ist.

**Szenario: Rechte**
- **Gegeben** `entwicklung#1` und „Gehalt prüfen“
- **Wenn** `jb` an `entwicklung#1`, `mi` an „Gehalt prüfen“ und jemand ohne Anmeldung einen Fortschritt setzen will
- **Dann** wird `jb` mangels Recht abgewiesen, „Gehalt prüfen“ bleibt für `mi` so unbekannt wie eine Aufgabe, die es nicht gibt, und ohne Anmeldung kommt die Aufforderung zur Anmeldung; nichts ist geschrieben

### US-4

**Fortschritt auf der Karte sehen**

Als `mi` möchte ich auf dem Board „Entwicklung“ an der Karte sehen, wie weit der Agent ist und seit wann der Stand gilt, damit ich ohne Öffnen der Aufgabe erkenne, wo es vorangeht und wo ein Stand veraltet ist.

**Szenario: Balken und Text live**
- **Gegeben** das Board „Entwicklung“ ist bei `mi` offen, die Karte `#1` ohne Fortschritt
- **Wenn** der Agent „75 % · Teste Abschnitt 3“ setzt, danach nur „Warte auf Review“ und danach löscht
- **Dann** zeigt die Karte ohne Neuladen erst einen Balken bei 75 % mit „75 %“ als Text, „Teste Abschnitt 3“ und das Alter, dann nur „Warte auf Review“ ohne Balken, dann weder Balken noch Text

### US-5

**Fortschritt im Aufgabenfenster setzen**

Als `mi` möchte ich im Aufgabenfenster von `entwicklung#1` einen Fortschritt setzen und entfernen, auch wenn ich nicht zuständig bin, damit ich als Mensch denselben Weg habe wie ein Agent.

**Szenario: Setzen und entfernen**
- **Gegeben** das Fenster von `entwicklung#1` bei `mi` ohne Fortschritt
- **Wenn** `mi` 40 und „Warte auf Review“ setzt
- **Dann** steht der Stand im Abschnitt „Fortschritt“ mit „Mira Imhof“ und Zeitpunkt und auf der Karte; nach „Entfernen“ steht beides nicht mehr

**Szenario: Eingabe über der Grenze**
- **Gegeben** das Fenster von `entwicklung#1` bei `mi`
- **Wenn** `mi` 101 oder einen Text aus 121 Zeichen eingibt und speichert
- **Dann** weist das Fenster die Eingabe am Feld ab, ohne an den Server zu senden; 120 Zeichen werden gesendet und angenommen

### US-6

**Fremde Meldung stört die Arbeit im Fenster nicht**

Als `mi` möchte ich, dass ein Agent, der alle paar Sekunden meldet, meine offene Bearbeitung im Fenster nicht unterbricht, damit ich nicht wegen jeder Meldung einen Konflikt auflösen muss.

**Szenario: Meldung während eines Entwurfs**
- **Gegeben** das Fenster von `entwicklung#1` bei `mi` mit einem offenen Beschreibungsentwurf
- **Wenn** der Agent 75 % setzt
- **Dann** zeigt das Fenster 75 % ohne Neuladen, der Entwurf bleibt Zeichen für Zeichen, und es steht keine Meldung über eine fremde Änderung
- **Und** speichert `mi` danach die Beschreibung, gelingt das ohne Konflikt

## Funktionale Anforderungen

- Ein Weg `PUT /api/aufgaben/{guid}/fortschritt` ersetzt den ganzen Stand (`{prozent?, kurzstatus?}`, mindestens eines gesetzt; ein nicht mitgesandtes Feld ist danach leer) und antwortet `200 {fortschritt: {prozent, kurzstatus, gesetztAm, von: {kuerzel, name}}}`; `DELETE` auf denselben Pfad löscht und antwortet `204`, auch ohne Stand. Beide sind wiederholbar, ohne `version`; der Letzte gewinnt.
- Codes: `400 fortschritt.prozent-ungueltig` (nicht ganzzahlig 0–100, auch Text und Wahrheitswert), `400 fortschritt.kurzstatus-ungueltig` (kein Einzeiler oder nicht 1–120 Zeichen in Codepunkten nach NFC und Trimmen), `400 fortschritt.leer` (weder noch; nur Leerraum zählt als nicht gesandt), `400 anfrage.ungueltig` (unbekanntes Feld, wie an den Teilaufgabenwegen), `413` bei einem Körper über 4 KiB vor dem Puffern.
- Rechte und Zugang: `bearbeiten` auf mindestens einem Board der Aufgabe oder Superadmin, keine Zuständigkeit verlangt; unsichtbar und unbekannt bekommen dieselbe 404; 401 ohne Anmeldung; mit API-Key dieselben Antworten wie mit der Sitzung (`.AuchMitKey()`, ADR-0064); Prüfung von `Origin` und `Sec-Fetch-Site` für Sitzungen wie die Nachbarwege.
- Ein gleicher Stand schreibt nichts, meldet nichts und lässt `gesetztAm` stehen. Kein Weg hebt den Stand der Aufgabe oder schreibt eine Historienzeile.
- Nach jeder Änderung genau eine Meldung `aufgabe.fortschritt` je Board der Aufgabe, nach dem Speichern; sie trägt nur die Kennung der Aufgabe.
- Lesen: die Leseantwort der Aufgabe nennt `fortschritt` (`null` oder mit `von`); Board-Antwort und Kartenseiten nennen je Karte `fortschritt` (`null` oder `{prozent, kurzstatus, gesetztAm}`); `von` ist die Person des Benutzers, dem Sitzung oder Key gehören.
- Karte: Balken nur bei gesetztem Prozent, mit `role="progressbar"`, Wert, Grenzen 0 und 100, Namen „Fortschritt“ und der Zahl als Text; Kurzstatus als Text höchstens zwei Zeilen, voll im Fenster; das Alter relativ aus `gesetztAm`; nur Text, nur Balken und nichts sind gültige Zustände. Gestalt und Wortlaute aus der freigegebenen Nachzeichnung in D0007.
- Fenster: Abschnitt „Fortschritt“ mit Anzeige wie die Karte plus Setzende und genauem Zeitpunkt; mit Recht Eingabe von Prozent und Kurzstatus, Speichern und „Entfernen“; ohne Recht nur die Anzeige. Gestalt, Fehlerzustände und Wortlaute aus dem freigegebenen Abschnitt in D0011.
- Live: Board und Fenster zeigen eine Änderung ohne Neuladen; das Board liest nur die Spalte der gezeigten Karte nach, das Fenster gibt den Stand an den Abschnitt, ohne andere Abschnitte, Entwürfe oder den Stand der Aufgabe zu berühren.
- Protokoll: `aufgabe.fortschritt` mit Aufgabe, Prozent, Länge des Kurzstatus und Ergebnis, nie der Text; Abweisungen nur mit Grund.

## Nicht-funktionale Anforderungen

- Sicherheit: keine neue Zugriffsgrenze, keine Angriffsmatrix (ADR-0067); der security-reviewer prüft im Code-Review: Anzeige nur als Text (`<img onerror>`, U+202E), Länge und Zeichen am Eingang, 404-Gleichheit, kein Text in Protokoll und Meldung.
- Datenmodell: `GesetztVonBenutzerId` und `AufgabeId` per Primärschlüssel (Betreiber-Regel 2026-12-02); einziger Schreiber der Tabelle ist `Aufgaben/Fortschritt` (Architekturtest).
- Arbeit begrenzt: Board-Antwort mit fester Zahl von Abfragen bei 1 und 50 Karten mit Fortschritt; bei 10 000 Fortschrittszeilen in einer Spalte liest die erste Seite höchstens k × Seitengröße Zeilen (k beim Bau aus dem Abfrageplan gemessen); je Spalte bzw. Fenster höchstens eine laufende und eine folgende Lesung, gleich wie viele Meldungen kommen. Antwortzeiten (Leitplanke 12) in der Lastmessung, nicht im Gate.
- Darstellung: per Tastatur bedienbar, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen, Fortschritt nie nur als Farbe, Balken 3:1 gegen die Kartenfläche, Text 4,5:1; Prüfliste Oberfläche aus `AI-Team/entwickler.md`.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für den Hot Path (K5 der Mensch sieht die Meldung des Agenten, K7 Setzen im Fenster) und Browser-Eigenes (Grenze im Browser, Sendesperre, Fremdtext, zweite Sitzung). Auf dem Planungsstand `f6ec8d65` von `karte/267` waren alle Kriterien rot: Es gab keinen Weg `…/fortschritt`, keine Tabelle `AufgabeFortschritt`, kein Feld `fortschritt` in Lese- und Board-Antwort, keine Meldungsart `aufgabe.fortschritt` und keinen Abschnitt „Fortschritt“ (geprüft: `grep -ri fortschritt Source/` traf nur `Einrichtungsfortschritt` und `Webanwendung.cs`).

### Über die API (F0052)

- [x] **K1** Gegeben `entwicklung#1` in Stand 1 ohne Fortschritt auf „Entwicklung“ und „Personal“, wenn der Agent mit „factory“ nacheinander `{prozent: 75, kurzstatus: "Teste Abschnitt 3"}` setzt, dasselbe noch einmal setzt, `{prozent: 0}` setzt, löscht und noch einmal löscht, dann antworten die Aufrufe 200 (`von` ist `mi`), 200 (gleiches `gesetztAm`), 200 (`prozent` 0, `kurzstatus` `null`), 204, 204; die Leseantwort und die Board-Antwort nennen nach jedem Schritt denselben Stand bzw. `null`; `entwicklung#1` bleibt in Stand 1 ohne neue Historienzeile; an „Entwicklung“ und „Personal“ gehen je drei Meldungen `aufgabe.fortschritt` mit nur der Kennung der Aufgabe. Rechenbeispiel: drei Änderungen (setzen, ersetzen, löschen) × zwei Boards = 6 Meldungen; die zwei Wiederholungen melden nichts. (Integrationstest gegen SQL Server mit aufzeichnendem Verteiler und Zählern an Stand und Historie; Akzeptanztest über den API-Treiber)
- [x] **K2** Gegeben `entwicklung#1` mit „75 % · Teste Abschnitt 3“, wenn der Agent einzeln `prozent` 101, -1, 75.5, `"75"`, `true`, einen Kurzstatus aus 121 Zeichen, aus 121 × „𝄞“, mit Zeilenumbruch, mit U+202E, `{}`, `{kurzstatus: "   "}` und `{prozent: 75, farbe: 1}` sendet, dann antwortet kanbanE 400 mit `fortschritt.prozent-ungueltig` (fünfmal), `fortschritt.kurzstatus-ungueltig` (viermal), `fortschritt.leer` (zweimal) und `anfrage.ungueltig`, und die Aufgabe trägt weiter „75 % · Teste Abschnitt 3“; Positivkontrolle an den Grenzen: 0, 100, 120 Zeichen und 120 × „𝄞“ werden je mit 200 angenommen. (Unit für die Prüfung; Akzeptanztest über den API-Treiber)
- [x] **K3** Gegeben `entwicklung#1`, „Gehalt prüfen“ und eine Kennung, die es nicht gibt, wenn `jb` an `entwicklung#1` setzt, `mi` an „Gehalt prüfen“ und an der unbekannten Kennung setzt und löscht, jemand ohne Anmeldung setzt, der Agent mit „factory“ einen Körper mit `Content-Length: 4097` und einen chunked Körper aus 1 MiB sendet, dann antwortet kanbanE 403 `recht.fehlt`, 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge für beide Aufgaben, 401 und je 413; nichts ist geschrieben und nichts gemeldet; Positivkontrolle: der Superadmin setzt an `entwicklung#1` mit 200, ein gültiger Körper aus genau 4096 Bytes (mit Leerraum aufgefüllt) wird mit 200 angenommen, und jeder Aufruf mit „factory“ antwortet wie derselbe mit der Sitzung von `mi`. (Akzeptanztest über den API-Treiber; Abtasttest der Key-Liste)
- [x] **K4** Gegeben `entwicklung#1` ohne Fortschritt, wenn der Agent „Zebrafink-4711“ als Kurzstatus setzt und zwei erste Schreiber über einen Haken zwischen Prüfung und Einfügen gleichzeitig setzen, dann steht „Zebrafink-4711“ in keiner Protokollzeile und keiner Meldung (die Protokollzeile nennt Aufgabe, Prozent, Länge 14 und Ergebnis), und beide Schreiber bekommen 200, es gibt genau eine Zeile mit dem Stand des Letzten und keine 500; Positivkontrolle ohne Haken. (Integrationstest gegen SQL Server mit Protokollsenke und Haken)

### Auf der Karte (F0053)

- [x] **K5** Gegeben das Board „Entwicklung“ bei `mi` mit `#1` ohne Fortschritt und 49 weiteren Karten der ersten Seite, von denen die Hälfte einen Fortschritt trägt, wenn der Agent an `#1` „75 % · Teste Abschnitt 3“ setzt, danach nur „Warte auf Review“, danach löscht, dann zeigt `#1` ohne Neuladen erst einen Balken mit Wert 75 und „75 %“ als Text samt Text und Alter, dann den Text ohne Balken, dann weder Balken noch Text; `{prozent: 0}` zeigt einen leeren Balken mit „0 %“; über alle 50 Karten trägt genau jede mit `prozent` einen Balken; ein Kurzstatus `<img src=x onerror="window.__x=1">` steht als Text und `window.__x` bleibt ungesetzt; ein Text aus 120 Zeichen bleibt bei 360 und 320 px ohne waagerechtes Scrollen in höchstens zwei Zeilen; bei einem Server, der 2 s je Lesung braucht, lösen 50 Meldungen binnen einer Sekunde höchstens eine laufende und eine folgende Lesung der Spalte aus, und die Karte zeigt am Ende den letzten Stand; die Board-Antwort braucht für 1 und für 50 Karten mit Fortschritt gleich viele Abfragen. (Browser, Hot Path, Abtastung; Integration mit Zählern an den Lesestellen und am Server)

Nachweis zur Textsenke: Der Browserfall verwendet inertes Bild-Markup, prüft den wörtlichen Kurzstatus und weist nach, dass daraus kein DOM-Unterelement entsteht. Die Lesefälle halten Antwort und Folgeantwort gezielt fest; sie sind nicht auf eine feste Wartezeit angewiesen.

### Im Aufgabenfenster (F0054)

- [x] **K6** Gegeben das Fenster von `entwicklung#1` bei `mi` mit offenem Beschreibungsentwurf „Neuer Ansatz“, wenn der Agent mit „factory“ 75 % setzt, dann zeigt der Abschnitt „Fortschritt“ 75 % ohne Neuladen, der Entwurf steht Zeichen für Zeichen, es steht keine Meldung über eine fremde Änderung, und `mi` speichert danach die Beschreibung ohne Konflikt; Positivkontrolle: ändert `sa` den Titel, steht die Meldung über eine fremde Änderung wie bisher; 50 Meldungen binnen einer Sekunde bei 2 s je Lesung lösen höchstens eine laufende und eine folgende Lesung aus. (Browser mit zwei Sitzungen und verzögertem Server)
- [x] **K7** Gegeben das Fenster von `entwicklung#1` ohne Fortschritt bei `mi` und ein Server, der 2 s je Antwort braucht, wenn `mi` 40 und „Warte auf Review“ zweimal schnell speichert, danach entfernt, 101, 75,5 oder einen Text aus 121 × „𝄞“ speichern will und einen Text aus 120 × „𝄞“ speichert, dann geht für das doppelte Speichern genau ein `PUT` und für das Entfernen genau ein `DELETE` an den Server, der Abschnitt zeigt „40 %“, „Warte auf Review“, „Mira Imhof“ und den Zeitpunkt und danach den Leerzustand, die drei ungültigen Eingaben werden am Feld abgewiesen, ohne zu senden, und die 120 Zeichen nimmt der echte Server mit 200 an; `jb` sieht den Abschnitt mit Stand ohne Bedienelemente; bei 5xx steht eine Meldung und das Fenster liest nach. (Browser, Hot Path; Grenze in beiden Sprachen)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0067 und A00114:

- Migration: `Source/KanbanE.BL/Migrationen/0034_aufgabe_fortschritt.sql` (nächste freie Nummer zum Bauzeitpunkt über alle Zweige; heute ist `0033` die höchste).
- Topic `Aufgaben`: neuer Themenordner `Source/KanbanE.BL/Aufgaben/Fortschritt/` (Prüfung, Repository, Interactoren); Lesen in `Source/KanbanE.BL/Aufgaben/Lesen/` und `Source/KanbanE.BL/Boards/Ansicht/`; Meldungsart in `Source/KanbanE.BL/Ereignisse/`.
- Host: `Source/KanbanE.Web/Aufgaben/` (Fortschrittsweg).
- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/aufgabe-fortschritt.js` (+ `.css`) am Rahmen, `board-sicht.js` (`baueKarte`, Zuhörer), `strom.js`, `aufgabe-fenster.js` (Zuhörer), Eintrag in `index.html`.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/`.
- Wireframe: [D0007](../Dokumentation/Wireframes/D0007.dc.html) Karte mit Fortschritt und [D0011](../Dokumentation/Wireframes/D0011.dc.html) Abschnitt „Fortschritt“ — fehlen noch (gestalter, Freigabe product-owner); F0052 ist ohne sie baubar.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0052: B1042–B1049, F0053: B1050–B1052, F0054: B1053–B1056); welche Bubbles es beim Bauen werden, entscheidet der entwickler.

1. **Über die API** (F0052, ohne Artboard)
   - 1.1 Migration (B1042); Prüfung der Anfrage (B1043) — parallel
   - 1.2 Schreiben und Löschen (B1044); Meldungsart (B1045)
   - 1.3 Interactoren Setzen und Löschen (B1046)
   - 1.4 Leseantwort und Board-Antwort (B1047); Weg mit Key (B1048); Testfälle K1–K4 (B1049)
2. **Auf der Karte** (F0053, nach D0007) und **im Fenster** (F0054, nach D0011) — parallel zueinander
   - 2.1 Karte zeigen (B1050), live (B1051), Testfälle K5 (B1052)
   - 2.2 Abschnitt lesend (B1053), setzen und entfernen (B1054), live ohne Versionssprung (B1055), Testfälle K6–K7 (B1056)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `PUT`/`DELETE /api/aufgaben/{guid}/fortschritt` (neu); `GET /api/aufgaben/{guid}` und `GET /api/boards/{slug}` samt Kartenseiten (je ein Feld); `Strommeldung` (eine Art); Rahmen `aufgabe-fenster.js` (Modul meldet sich an), `board-sicht.js` (`baueKarte`).

- `Fortschrittsanfrage` (DTO, immutable) — Prozent oder leer, Kurzstatus oder leer; entsteht nur über die Prüfung.
- `Fortschrittsbild` (DTO, immutable) — Prozent, Kurzstatus, gesetzt am, von.
- `FortschrittRepository` (Ressource, einziger Schreiber von `AufgabeFortschritt`) — ersetzen, löschen, gleicher Stand erkannt.
- `AufgabeFortschrittSetzen` / `AufgabeFortschrittLoeschen` (Integration) — Ausgänge `Gesetzt | Unveraendert | ProzentUngueltig | KurzstatusUngueltig | Leer | AnfrageUngueltig | NichtGefunden | OhneBearbeitungsrecht` bzw. `Geloescht | Unveraendert | NichtGefunden | OhneBearbeitungsrecht`.
- `Aufgabenfortschrittsendpunkt` (Adapter, ohne Logik, `.AuchMitKey()`).

### Änderungen an bestehenden Klassen

- `Aufgabenbild`, `Karte`: je ein Feld `Fortschritt`; `AufgabenleseRepository`, `BoardleseRepository`: je ein `LEFT JOIN`.
- `Strommeldung`: Art `aufgabe.fortschritt`; Beschreibung des Stroms.
- Abtasttest der Key-Liste: ein Weg mehr.
- `aufgabe-fenster.js`: Zuhörer ohne Versionsprüfung für den Abschnitt (ADR-0067 Pre-Mortem 1); `board-sicht.js`: Zuhörer, Zeile der Karte.

## Tests

Nach Skill `test-pyramide`: Unit für die Prüfung der Anfrage (Grenzen 0/100/101, 120/121 auch außerhalb der Grundebene, Einzeiler); Integration gegen SQL Server für Migration, Repository (gleicher Stand, Ersetzen, Haken zwischen Prüfung und Einfügen, Zähler an Stand und Historie), Interactor mit aufzeichnendem Verteiler und Protokollsenke, Lese- und Board-Antwort mit Zählern; Akzeptanz über den API-Treiber für K1–K4 (Sitzung und Key); Browser für K5 (Hot Path, Abtastung der Seite, Zähler am Server), K6 (zwei Sitzungen) und K7 (Hot Path, Grenze im Browser gegen den echten Server).

## Abhängigkeiten

- Abhängig von: R00042 (I0099, Fenster und Leseweg; grün), R00043 (I0103: Stand, Meldung je Board, `darfBearbeiten`, Fokusfalle und Esc-Rangfolge; grün), R00103 (I0031, Key und `.AuchMitKey()`; grün), R00053 (I0052, Karte zeigen; grün), I0070 (Live in allen Sichten; grün).
- Blockiert: Folgekarte „Frist oder Löschen beim Abschluss“, falls der PO Frage 1 anders beantwortet; I0112 Endgültig löschen muss die Zeile mitnehmen.

## Offene Fragen

Bis zur Antwort gilt jeweils die Empfehlung (WBS „Offene Fragen“, „Fortschritt und Kurzstatus“).

- **product-owner** (1): „Vorübergehend“ heißt nur manuell ersetzen oder löschen, mit sichtbarem Alter? Empfehlung: ja.
- **product-owner** (2): Setzen darf jeder mit `bearbeiten` an einem Board der Aufgabe, auch ohne Zuständigkeit? Empfehlung: ja.
- **product-owner** (3): Keine Historie für Fortschritt und Kurzstatus? Empfehlung: ja.
- **product-owner** (4): Kurzstatus höchstens 120 Zeichen, 0 % zählt als gesetzt? Empfehlung: ja.
- **fachspezialist**: Glossareinträge „Fortschritt“ und „Kurzstatus“ (vorübergehend, ohne Historie, an der Aufgabe).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute arbeitet ein Agent minutenlang an einer Karte, und auf dem Board sieht niemand, ob er bei 10 % hängt oder kurz vor dem Ende ist; Kommentare wären dauerhaft und unlesbar viele, Signale kennen keine Zahl und keinen Text. Wenn ein Agent über einen Weg mit seinem Key einen Stand „75 % · Teste Abschnitt 3“ ersetzen kann, dann zeigt die Karte ihn als Balken und Text ohne Neuladen, und ein Mensch erkennt über das Board hinweg, wo es vorangeht und wo ein Stand veraltet ist (das Alter steht daneben). Weil der Stand die Aufgabe nicht versioniert, nicht in die Historie schreibt und eine eigene Meldung ohne Inhalt hat, stören häufige Meldungen weder Menschen beim Bearbeiten im Fenster noch füllen sie die unlöschbare Historie. Der Hebel liegt an einer eigenen, flüchtigen Angabe und nicht an Kommentaren oder Feldern der Aufgabe, weil genau deren Dauerhaftigkeit und Versionierung das Problem bei häufigen Meldungen wäre.

## Missing-Docs

- Glossar: Fortschritt, Kurzstatus.
- Relative Altersangabe ohne laufende Uhr auf der Karte: kein Vorbild im Projekt (Fälligkeit ist ein Datum, kein Alter).

## Notizen

**Verworfene Alternativen** (ADR-0067, je Frage drei bis vier Varianten; hier die Planungsseite):

- *Vier Features wie vorgeschlagen (API, Lesen, Anzeige, Live)*: verworfen — Lesen ohne Setzen ist nicht herstellbar (zwei Slices, die nur nacheinander gehen, sind einer), und Live ist nur mit seiner Anzeige prüfbar; die Meldung am Server gehört zum Schreibweg.
- *Karte und Fenster als ein Feature*: verworfen — zwei Artboards (D0007, D0011), zwei Stellen im Code, getrennt fertig; so sind beide nach F0052 parallel baubar.
- *Karte als eigene Interaction unter D0007*: verworfen nach Auftrag — eine Fähigkeit, ein Knoten; die Karte ist hier nur Anzeige.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** 0 % aufgenommen als gesetzt (K2, K5); 100 % löscht nichts — aufgenommen als Positivkontrolle (K2); nur Leerraum als Kurzstatus aufgenommen als `fortschritt.leer` (K2); unbekanntes Feld aufgenommen als `anfrage.ungueltig` nach der Regel der Teilaufgabenwege (K2); 4096 Bytes genau aufgenommen als Positivkontrolle (K3); derselbe Stand von einem anderen Benutzer erneut gesendet — verworfen als eigenes Kriterium, gilt als unverändert (`von` bleibt der erste Setzende; ADR-0067 Pre-Mortem 5).
