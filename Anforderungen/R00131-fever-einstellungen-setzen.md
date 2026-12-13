---
id: R00131
status: Neu
datum: 2026-12-12
---

# R00131: Fever-Einstellungen setzen — Puffer, Perzentil, Woche, Zonen, Auflösung und Zieltermin über die API und im Reiter „Berichte“

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) legt für sein Board fest, womit das Projekt-Fever-Chart später rechnet: **Puffer** (Tage), **Perzentil**, **Woche** (5 Arbeitstage oder 7 Kalendertage), die **Zonen** Gelb und Rot, die **Auflösung** (Tag, Woche, Monat) und den **Zieltermin**. Er ändert nur die Felder, die er nennt; die übrigen bleiben, und jedes Feld lässt sich auf die Vorgabe zurücksetzen. Zwei Änderungen verschiedener Felder kurz hintereinander, auch aus zwei Sitzungen, gehen nie verloren. Jeder, der das Board sieht, Agenten eingeschlossen, liest dieselben Werte über die API zurück. Eine Kopie des Boards trägt dieselben Werte. Im Abschnitt „Fever-Chart“ des Reiters „Berichte“ unter „Einrichten“ pflegt der Administrator alles ohne API.

Wie das Fever-Chart mit diesen Werten rechnet, ist nicht Teil dieser Anforderung (I0146; PO #81 (2)); hier werden die Einstellungen gesetzt, gelesen und kopiert.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 5 („Berichte bis zum Portfolio“: Projekt-Fever-Chart und Portfolio-Fever-Chart brauchen Puffer, Zieltermin und Zonen je Board) und Zielbild 2 (Board-Einstellungen ändert ein Agent nie). Kein Widerspruch zur Vision.

Nicht Umfang (ADR-0086, PO #81): die Rechnung des Charts und „Puffer vorschlagen“ (I0146); eine eigene Zielspalte (das Chart liest „Erledigt heißt“, PO #80 (2), R00130); ein Projektstart („Rechnen ab“ ist er, R00130); der Zieltermin als Verweis auf einen Termin oder „aus Termin wählen“ (PO #81 (1), Sollte, nur auf Wunsch eigene Interaction); Fever-Einstellungen mit API-Key ändern; Fever-Einstellungen im Boardlesen (`GET /api/boards/{slug}`).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

„Fever-Chart“, „Puffer“, „Perzentil“, „Zone“ und „Zieltermin“ haben keinen Glossareintrag — Eintrag durch den fachspezialist (WBS, Offene Fragen „Fever-Einstellungen“ (a)). In dieser Anforderung heißt **Zone** eine Linie aus zwei Grenzen in Prozent Pufferverbrauch: „von“ bei 0 % Fortschritt, „bis“ bei 100 % Fortschritt (wie kanbanD).

## User Stories

Personen und Daten: Boards „Entwicklung“ (aktiv, ohne Fever-Einstellung, „Rechnen ab“ leer), „Altprojekt“ (archiviert) und „Geheim“ (nur `mi` sieht es). `mi` Mira Imhof (Administratorin von „Entwicklung“, „Altprojekt“ und „Geheim“; hat einen API-Key), `ra` Rafael Adler (zweiter Administrator von „Entwicklung“), `tk` Tom Kraus (bearbeiten auf „Entwicklung“), `jb` Jonas Bauer (eingeladen auf „Entwicklung“), dazu der Superadmin. Heute ist der 12.12.2026. Vorgaben: Puffer leer (kein Puffer), Perzentil 95, Woche 5 Arbeitstage, Gelb 10→70, Rot 30→100, Auflösung Tag, Zieltermin leer (nicht gesetzt).

### US-1

**Fever-Einstellungen über die API setzen und lesen** (F0097)

Als Administratorin eines Boards möchte ich Puffer, Perzentil, Woche, Zonen, Auflösung und Zieltermin meines Boards einzeln setzen und zurücksetzen, damit das Fever-Chart mit meinem Ziel und meinem Puffer rechnet — für jeden, der das Board sieht, und für jeden Agenten gleich, ohne dass eine schnelle zweite Änderung die erste verschluckt.

**Szenario: Ohne Einstellung**
- **Gegeben** „Entwicklung“ ohne Fever-Einstellung
- **Wenn** `jb` die Fever-Einstellungen von „Entwicklung“ liest
- **Dann** stehen Puffer und Zieltermin leer, Perzentil 95, Woche 5, Gelb 10→70, Rot 30→100, Auflösung Tag
- **Und** Perzentil, Woche, Gelb, Rot und Auflösung sind als Vorgabe gekennzeichnet

**Szenario: Setzen und zurücklesen**
- **Gegeben** „Entwicklung“ ohne Fever-Einstellung
- **Wenn** `mi` mit Sitzung Puffer 14, Perzentil 85, Gelb 10→60 und Zieltermin 2026-12-31 setzt
- **Dann** antwortet die API 200 mit dem ganzen Stand
- **Und** `mi`, `tk`, `jb` und der API-Key von `mi` lesen Puffer 14, Perzentil 85, Gelb 10→60, Zieltermin 2026-12-31 und für Woche, Rot und Auflösung die Vorgabe, als Vorgabe gekennzeichnet

**Szenario: Nur Genanntes ändert sich**
- **Gegeben** „Entwicklung“ mit Puffer 14 und Perzentil 85
- **Wenn** `mi` nur das Perzentil auf 70 setzt
- **Dann** liest jeder Puffer 14 und Perzentil 70

**Szenario: Zurücksetzen**
- **Gegeben** „Entwicklung“ mit Puffer 14, Gelb 10→60 und Zieltermin 2026-12-31
- **Wenn** `mi` Puffer und Gelb zurücksetzt
- **Dann** liest jeder Puffer leer und Gelb 10→70 als Vorgabe, Zieltermin weiter 2026-12-31

**Szenario: Rasch zweimal hintereinander**
- **Gegeben** „Entwicklung“ ohne Fever-Einstellung
- **Wenn** `mi` Puffer 7 setzt und `ra` gleichzeitig Perzentil 70
- **Dann** liest jeder danach Puffer 7 und Perzentil 70
- **Und** setzen `mi` Puffer 7 und `ra` gleichzeitig Puffer 9, liest jeder den Wert der Änderung, die als zweite bestätigt wurde

**Szenario: Gelb über Rot**
- **Gegeben** „Entwicklung“ mit Rot als Vorgabe 30→100
- **Wenn** `mi` Gelb 40→90 setzt
- **Dann** antwortet die API 400 `fever.zonen-ungueltig`, und die Fever-Einstellungen bleiben unverändert

**Szenario: Zieltermin vor „Rechnen ab“**
- **Gegeben** „Entwicklung“ mit „Rechnen ab“ 2026-11-01
- **Wenn** `mi` den Zieltermin 2026-10-31 setzt
- **Dann** antwortet die API 200, und jeder liest Zieltermin 2026-10-31

**Szenario: Kein Recht, kein Key**
- **Gegeben** „Entwicklung“ ohne Fever-Einstellung
- **Wenn** `tk` den Puffer setzt, `mi` mit ihrem API-Key das Perzentil setzt oder `tk` die Fever-Einstellungen von „Geheim“ liest
- **Dann** antwortet die API 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 404 `board.nicht-gefunden`
- **Und** die Fever-Einstellungen sind unverändert

### US-2

**Kopie trägt die Fever-Einstellungen** (F0097)

Als Administratorin möchte ich, dass ein dupliziertes Board die Fever-Einstellungen seiner Vorlage mitbringt, damit eine Projektvorlage auch Puffer, Zonen und Zieltermin vererbt.

**Szenario: Kopie trägt die Einstellung**
- **Gegeben** „Entwicklung“ mit Puffer 14, Perzentil 70, Woche 7, Gelb 20→60, Rot 40→90, Auflösung Woche und Zieltermin 2027-03-31
- **Wenn** `mi` „Entwicklung“ dupliziert
- **Dann** liest die Kopie dieselben sieben Werte, keiner als Vorgabe gekennzeichnet
- **Und** setzt `mi` an der Kopie den Puffer zurück, bleibt der Puffer von „Entwicklung“ 14

**Szenario: Vorlage ohne Einstellung**
- **Gegeben** ein Board „Neu“ ohne Fever-Einstellung
- **Wenn** `mi` „Neu“ dupliziert
- **Dann** liest die Kopie alle Vorgaben, Puffer und Zieltermin leer

### US-3

**Fever-Einstellungen im Reiter „Berichte“ pflegen** (F0098)

Als Administratorin möchte ich die Fever-Einstellungen in „Einrichten · Berichte“ sehen, ändern und je Feld zurücksetzen, damit ich sie ohne API pflege und sehe, welche Werte der Vorgabe folgen.

**Szenario: Stand ohne Einstellung**
- **Gegeben** „Entwicklung“ ohne Fever-Einstellung
- **Wenn** `mi` „Einrichten · Berichte“ öffnet
- **Dann** sieht sie unter „Rechnen ab“ und „Erledigt heißt“ den Abschnitt „Fever-Chart“ mit Puffer „kein Puffer“, Perzentil 95, Woche 5 Arbeitstage, Gelb 10→70, Rot 30→100, Auflösung Tag und Zieltermin „nicht gesetzt“, je als Vorgabe kenntlich

**Szenario: Nur Geändertes wird gesendet**
- **Gegeben** dieselbe Lage
- **Wenn** `mi` Puffer 14 und Zieltermin 31.12.2026 eingibt und speichert
- **Dann** sendet die Seite eine einzige Änderung, die nur Puffer und Zieltermin nennt
- **Und** zeigt nach der Antwort den Stand des Servers

**Szenario: Zurücksetzen**
- **Gegeben** Puffer 14 ist gesetzt
- **Wenn** `mi` beim Puffer „Zurücksetzen“ wählt
- **Dann** zeigt die Seite „kein Puffer“, und die übrigen Werte bleiben

**Szenario: Gelb über Rot**
- **Gegeben** Rot steht auf der Vorgabe 30→100
- **Wenn** `mi` Gelb 40→90 eingibt und speichert
- **Dann** steht eine Meldung in Worten bei den Zonen, und ihre Eingabe bleibt

**Szenario: Zieltermin vor Beginn**
- **Gegeben** „Rechnen ab“ 01.11.2026
- **Wenn** `mi` den Zieltermin 31.10.2026 eingibt
- **Dann** zeigt die Seite einen Hinweis, dass der Zieltermin vor dem Beginn der Berichte liegt, und speichert ihn trotzdem

**Szenario: Live**
- **Gegeben** `ra` hat „Einrichten · Berichte“ von „Entwicklung“ offen
- **Wenn** `mi` Perzentil 70 setzt
- **Dann** zeigt die Seite von `ra` Perzentil 70 ohne Neuladen

**Szenario: Kein Zugang ohne Administratorrecht**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** `tk` „Einrichten“ öffnet oder die Adresse von „Einrichten · Berichte“ direkt aufruft
- **Dann** sieht er keinen Abschnitt „Fever-Chart“ bzw. die Meldung „kein Recht“ mit einem Weg zurück zum Board

## Funktionale Anforderungen
- Ein Board hat höchstens eine Fever-Einstellung aus sieben Werten: Puffer, Perzentil, Woche, Zone Gelb, Zone Rot, Auflösung, Zieltermin.
- Puffer ist eine ganze Zahl von 1 bis 3650 in Tagen der gewählten Woche; leer heißt „kein Puffer“.
- Perzentil ist 50, 70, 85 oder 95 (Vorgabe 95); Woche ist 5 (Arbeitstage, Vorgabe) oder 7 (Kalendertage); Auflösung ist Tag (Vorgabe), Woche (7 Tage) oder Monat (30 Tage).
- Jede Zone hat zwei ganze Grenzen von 0 bis 1000 Prozent (Vorgabe Gelb 10→70, Rot 30→100); Gelb liegt an keinem der beiden Enden über Rot, geprüft am Stand nach der Änderung einschließlich der Vorgaben.
- Der Zieltermin ist ein Kalendertag vom 01.01.2000 bis zum 31.12.2100 oder leer („nicht gesetzt“); ein Tag vor „Rechnen ab“ oder in der Vergangenheit wird nicht abgewiesen.
- Eine Änderung nennt mindestens ein Feld; nicht genannte Felder bleiben, ein ausdrücklich leeres Feld folgt wieder der Vorgabe bzw. ist nicht gesetzt.
- Nur ein Administrator des Boards oder der Superadmin ändert, nur mit Sitzung, nie mit API-Key; jeder, der das Board sieht, liest die Werte und welche davon der Vorgabe folgen — auch Eingeladene und Agenten mit API-Key.
- Eine Kopie des Boards trägt alle sieben Werte; eine Vorlage ohne Einstellung ergibt eine Kopie ohne Einstellung; Fever-Punkte je Tag werden nicht kopiert.
- Jede wirksame Änderung ist genau ein Ereignis im Verlauf des Boards mit altem und neuem Wert der geänderten Felder und weckt offene Sichten; eine Änderung ohne neuen Wert ist keines.

## Nicht-funktionale Anforderungen
- Sicherheit: Abweisungsfolge Sitzung → Pfad → Sichtbarkeit (404) → Recht (403) → Format (415) → Größe 1 KiB (413) → Körper (400) → Werte (400) → Zonen am gemischten Stand (400); keine Abweisung schreibt oder weckt; der Weckruf und das Protokoll tragen keine Werte.
- Nebenläufigkeit: zwei gleichzeitige Änderungen verschiedener Felder verlieren keines; am selben Feld gilt die später bestätigte; nichts verklemmt.
- Performance: das Lesen der Fever-Einstellungen ist eine Abfrage; das Boardlesen bleibt unverändert.
- Benutzerfreundlichkeit: Abschnitt bei 360 px ohne waagrechtes Scrollen, hell und dunkel mit Kontrast 4,5:1, per Tastatur bedienbar (auch der Zieltermin).

## Akzeptanzkriterien

### Fever-Einstellungen über die API setzen und lesen (F0097)
- [x] Gegeben „Entwicklung“ ohne Fever-Einstellung, wenn `jb` die Fever-Einstellungen liest, dann sind Puffer und Zieltermin leer, Perzentil 95, Woche 5, Gelb 10→70, Rot 30→100, Auflösung Tag, und genau Perzentil, Woche, Gelb, Rot und Auflösung sind als Vorgabe gekennzeichnet.
- [x] Gegeben „Entwicklung“ ohne Fever-Einstellung, wenn `mi` mit Sitzung Puffer 14, Perzentil 85, Gelb 10→60 und Zieltermin 2026-12-31 in einer Änderung setzt, dann antwortet die API 200 mit dem ganzen Stand, und `mi`, `tk`, `jb` und der API-Key von `mi` lesen diese vier Werte und für Woche, Rot und Auflösung die Vorgabe, nur diese drei als Vorgabe gekennzeichnet.
- [x] Gegeben Puffer 14 und Perzentil 85, wenn `mi` nur das Perzentil auf 70 setzt, dann liest jeder Puffer 14 und Perzentil 70; setzt sie danach nur den Puffer zurück, liest jeder Puffer leer und Perzentil 70.
- [x] Gegeben Gelb 10→60, wenn `mi` Gelb zurücksetzt, dann liest jeder Gelb 10→70 als Vorgabe.
- [x] Gegeben Puffer 14, wenn `mi` erneut Puffer 14 setzt, dann antwortet die API 200, und es entsteht kein Ereignis und kein Weckruf.
- [x] Gegeben „Entwicklung“ ohne Fever-Einstellung, wenn `mi` Puffer 7 und `ra` gleichzeitig Perzentil 70 setzt, dann liest jeder Puffer 7 und Perzentil 70 — in beiden Reihenfolgen, kein Feld geht verloren.
- [x] Gegeben „Entwicklung“ ohne Fever-Einstellung, wenn `mi` Puffer 7 und `ra` gleichzeitig Puffer 9 setzt, dann liest jeder danach den Puffer der Änderung, deren Antwort als zweite kam, und diese Antwort zeigt genau diesen Stand.
- [x] Gegeben Rot als Vorgabe 30→100, wenn `mi` Gelb 40→90 setzt (40 > 30), dann 400 `fever.zonen-ungueltig`; ebenso Gelb als Vorgabe 10→70 und Rot 5→100 (10 > 5) sowie Rot 30→60 bei Gelb 10→70 (70 > 60); Gelb 30→100 bei Rot 30→100 gilt (Gleichheit ist nicht „über“); in keinem abgewiesenen Fall ändert sich etwas.
- [x] Gegeben „Entwicklung“, wenn `mi` den Puffer auf 1 oder 3650 setzt, dann 200; 0, 3651, -1, `1.0`, `"14"` und `true` → 400 `fever.puffer-ungueltig`.
- [x] Gegeben „Entwicklung“, wenn `mi` Perzentil 90, Woche 6, eine Zonengrenze 1001 oder -1 bzw. eine Zone ohne „bis“, Auflösung `"Tag"` oder einen Zieltermin 1999-12-31, 2101-01-01, 2026-02-30, `2026-12-31T10:00` oder `31.12.2026` setzt, dann 400 mit dem Code des Feldes (`fever.perzentil-ungueltig`, `fever.wochentage-ungueltig`, `fever.zonen-ungueltig`, `fever.aufloesung-ungueltig`, `fever.zieltermin-ungueltig`); Zonengrenzen 0 und 1000 sowie Zieltermine 2000-01-01 und 2100-12-31 gelten.
- [x] Gegeben heute der 12.12.2026 und „Rechnen ab“ 2026-11-01, wenn `mi` den Zieltermin 2026-10-31 oder 2026-12-01 setzt, dann 200, und jeder liest diesen Zieltermin.
- [x] Gegeben „Entwicklung“, wenn `mi` eine leere Änderung, ein unbekanntes Feld oder ein Feld doppelt sendet, dann 400 `anfrage.ungueltig`; mit einem Körper über 1 KiB 413 `anfrage.zu-gross` (1024 Byte gelten); in keinem Fall ändert sich etwas.
- [x] Gegeben „Entwicklung“ ohne Fever-Einstellung, wenn `tk` oder `jb` ein Feld setzt, dann 403 `recht.fehlt`; mit dem API-Key von `mi` 403 `anmeldung.sitzung-erforderlich`, auch bei einem unbekannten Board; in keinem Fall ändert sich etwas.
- [x] Gegeben „Geheim“, wenn `tk` dessen Fever-Einstellungen liest oder setzt, dann 404 `board.nicht-gefunden` — dieselbe Antwort wie für ein Board, das es nicht gibt; ebenso für „Altprojekt“ beim Setzen durch `mi` oder den Superadmin.
- [x] Gegeben der Superadmin ohne Recht auf „Entwicklung“, wenn er Puffer 14 setzt, dann 200, und `jb` liest Puffer 14.
- [x] Gegeben eine offene Sicht von „Entwicklung“ am Strom, wenn `mi` Puffer 1234 und Zieltermin 2031-07-19 setzt, dann kommt genau ein Weckruf, der keinen der beiden Werte nennt, und der Verlauf hat genau einen Eintrag mit altem und neuem Wert nur dieser zwei Felder.

### Kopie trägt die Fever-Einstellungen (F0097)
- [x] Gegeben „Entwicklung“ mit Puffer 14, Perzentil 70, Woche 7, Gelb 20→60, Rot 40→90, Auflösung Woche und Zieltermin 2027-03-31, wenn `mi` es dupliziert, dann liest die Kopie dieselben sieben Werte, keiner als Vorgabe gekennzeichnet (Kopie trägt die Einstellung).
- [x] Gegeben die Kopie von „Entwicklung“, wenn `mi` dort den Puffer zurücksetzt, dann bleibt der Puffer von „Entwicklung“ 14.
- [x] Gegeben „Neu“ ohne Fever-Einstellung, wenn `mi` es dupliziert, dann liest die Kopie alle Vorgaben, Puffer und Zieltermin leer.

### Abschnitt „Fever-Chart“ im Reiter „Berichte“ (F0098)
- [x] Gegeben „Entwicklung“ ohne Fever-Einstellung, wenn `mi` „Einrichten · Berichte“ öffnet, dann sieht sie unter „Rechnen ab“ und „Erledigt heißt“ den Abschnitt „Fever-Chart“ mit Puffer, Perzentil, Woche, Zonen, Auflösung und Zieltermin in dieser Reihenfolge, Puffer „kein Puffer“, Zieltermin „nicht gesetzt“ und die übrigen als Vorgabe kenntlich, dazu den Satz, dass der Zieltermin unabhängig von den Terminen gilt.
- [x] Gegeben dieselbe Lage, wenn `mi` Puffer 14 und Zieltermin 31.12.2026 eingibt und speichert, dann sendet die Seite genau eine Änderung, die nur diese zwei Felder nennt, und zeigt nach der Antwort den Stand des Servers; während die Antwort aussteht, ändert sich die Anzeige nicht, und ein zweites Speichern sendet nichts; ohne Eingabe sendet „Speichern“ nichts.
- [x] Gegeben Woche 7 Kalendertage im Formular, wenn `mi` den Puffer ansieht, dann steht er in Kalendertagen; bei Woche 5 in Arbeitstagen.
- [x] Gegeben `mi` gibt Puffer 0, 3651 oder 1,5, eine Zonengrenze 1001 oder -1 oder einen Zieltermin 31.12.1999, 01.01.2101 oder 30.02.2026 ein, wenn sie speichert, dann steht eine Meldung in Worten beim Feld, nichts wird gesendet, und ihre Eingabe bleibt; Puffer 1 und 3650, Zonengrenzen 0 und 1000 und die Zieltermine 01.01.2000 und 31.12.2100 werden gespeichert.
- [x] Gegeben Rot 30→100, wenn `mi` Gelb 40→90 eingibt und speichert, dann steht eine Meldung in Worten bei den Zonen, und ihre Eingabe bleibt.
- [x] Gegeben Puffer 14 und Gelb 10→60 sind gesetzt, wenn `mi` je Feld „Zurücksetzen“ wählt, dann sendet die Seite je eine Änderung nur für dieses Feld und zeigt danach „kein Puffer“ bzw. Gelb 10→70 als Vorgabe.
- [x] Gegeben „Rechnen ab“ 01.11.2026, wenn `mi` den Zieltermin 31.10.2026 eingibt, dann zeigt die Seite den Hinweis, dass der Zieltermin vor dem Beginn der Berichte liegt, und speichert ihn; bei 01.11.2026 oder ohne „Rechnen ab“ zeigt sie keinen Hinweis.
- [x] Gegeben eine Änderung, auf die keine Antwort kommt, wenn `mi` wartet, dann sagt die Seite, dass keine Bestätigung kam und die Einstellung trotzdem gespeichert sein kann, und bietet „Neuen Stand laden“ an.
- [x] Gegeben `ra` hat die Seite offen, wenn `mi` einen Wert setzt oder zurücksetzt oder „Rechnen ab“ ändert, dann zeigt die Seite von `ra` den neuen Stand ohne Neuladen; eine offene Eingabe von `ra` bleibt erhalten.
- [x] Gegeben `tk` (bearbeiten) und `jb` (eingeladen), wenn sie „Einrichten“ öffnen bzw. die Adresse von „Einrichten · Berichte“ direkt aufrufen, dann gibt es keinen Abschnitt „Fever-Chart“ bzw. „kein Recht“ mit Weg zurück zum Board.
- [x] Gegeben 360 px Breite, hell und dunkel, wenn `mi` den Abschnitt per Tastatur bedient, dann ist alles — auch der Zieltermin — ohne waagrechtes Scrollen erreichbar und mit Kontrast 4,5:1 lesbar.

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Boards/Fever/` (A00141: Interactor `FeverSetzen`, Repository als einziger Schreiber von `dbo.BoardFever`, Lesestelle `Boardfever`, Wertregeln, `Feverstandard`); Migration in `Source/KanbanE.BL/Migrationen/` (nächste freie Nummer über alle Zweige zum Bauzeitpunkt); Kopierschritt über `Source/KanbanE.BL/Boardkopie/Boardteile.cs`; Web-Adapter in `Source/KanbanE.Web/Boards/`; Oberfläche in `Source/KanbanE.Web/wwwroot/` (Abschnitt im Reiter „Berichte“ neben `board-berichte.js` aus F0096); Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests`.

## Technische Überlegungen

### Ablauf
1. **Setzen** (ADR-0086 Entscheidungen 3, 5)
   - 1.1 Sitzung (Key → 403 `anmeldung.sitzung-erforderlich` in der Middleware, vor Pfad und Board) → Pfad `slug`
   - 1.2 Sicht und Recht über den `Boardeinstellungszugang` (karte/77; solange nicht auf `main`: `Spaltenzugang`) → 404 / 403
   - 1.3 `application/json` (415), höchstens 1024 Byte vor dem Puffern (413), Teilkörper mit mindestens einem bekannten Feld (400 `anfrage.ungueltig`), Werte in fester Reihenfolge (400 `fever.*-ungueltig`)
   - 1.4 Transaktion: Boardzeile `UPDLOCK, ROWLOCK` (im Zugang), Recht und Boardzustand unter der Sperre erneut lesen; Zeile `BoardFever` mit `UPDLOCK` lesen, mischen (fehlend bleibt, `null` setzt zurück), Gelb ≤ Rot an beiden Enden am wirksamen Stand prüfen (400 `fever.zonen-ungueltig`), einfügen oder ändern; die Boardzeile wird nie geschrieben
   - 1.5 nur bei Änderung ein Ereignis `board.fever-gesetzt` mit `{alt, neu}` der geänderten Felder, Commit, Weckruf `board.fever-geaendert` ohne Inhalt, Protokollzeile mit Feldnamen ohne Werte
2. **Lesen** (Entscheidung 4): `GET /api/boards/{slug}/fever` → `Boardfever.LiesAsync(boardId)`, eine Anweisung mit `LEFT JOIN` und aufgelösten Vorgaben; für jeden Sehenden, auch mit Key
3. **Duplizieren** (Entscheidung 6): `Boardteile`-Eintrag, `FeverKopierenAsync` als eine `INSERT … SELECT` ohne Abbildung
4. **Abschnitt** (Entscheidung 8): Stand aus dem Lese-Weg, „Rechnen ab“ aus `GET …/berichtsbasis` für den Hinweis, ein „Speichern“ sendet nur die geänderten Felder, „Zurücksetzen“ je Feld sendet `null`, Zustand nach jeder Antwort, Nachladen bei `board.fever-geaendert` und `board.berichtsbasis-geaendert`

### Grobentwurf

**Wichtige Einstiegsstellen:** `GET /api/boards/{slug}/fever`, `PATCH /api/boards/{slug}/fever` mit Teilkörper `{puffer, perzentil, wochentage, gelb: {von, bis}, rot: {von, bis}, aufloesung: "tag"|"woche"|"monat", zieltermin: "yyyy-MM-dd"}` (jedes Feld auch `null`); Antwort `{puffer, perzentil, wochentage, gelb, rot, aufloesung, zieltermin, vorgabe: [...]}`; Abschnitt „Fever-Chart“ im Reiter „Berichte“ (D0008); Strom-Weckruf `board.fever-geaendert`; `Boardteile` (Duplizieren).

**Vorplanung** (Bubbles der WBS, B1333–B1345 — welche es am Ende werden, entscheidet der entwickler):
- F0097: Migration (B1333) · Wertregeln (B1334) · Teilkörper lesen (B1335) · Lesestelle mit `Feverstandard` (B1336) · Mischen mit Zonenprüfung (B1337) · `FeverSetzen` mit Wettlaufprobe (B1338) · Ereignis, Weckruf, Protokoll (B1339) · Endpunkte samt Beschreibung und Abweisungsfolge (B1340) · Duplizieren (B1341)
- F0098: Abschnitt mit Stand (B1342) · Felder ändern und speichern (B1343) · Zurücksetzen und Hinweis Zieltermin vor Beginn (B1344) · Nachladen bei Weckruf (B1345)

Klassen nach A00141:
- `FeverSetzen` (Interactor) — Ergebnis als geschlossene Menge `Gesetzt | Unveraendert | KeinRecht | BoardUnbekannt | WertUngueltig`.
- `Boardfever` (Lesestelle) — `LiesAsync(boardId)` → `Fevereinstellung` (sieben Werte, `Vorgabe`); die eine Stelle, die I0146 und das Portfolio aufrufen.
- `BoardFeverRepository` (Ressourcenzugriff) — einziger Schreiber von `dbo.BoardFever`; `FeverKopierenAsync`.
- `Feveraenderung` (DTO, immutable) — genannte Felder mit Wert oder „zurücksetzen“; `Fevermischung` (Operation) — Stand und Änderung → neuer Stand, Änderungsliste oder Zonenfehler.
- `Feverpuffer`, `Feverperzentil`, `Feverwochentage`, `Feverzone`, `Feveraufloesung`, `Fevertermin` (Wertregeln); `Feverstandard` (Vorgaben an einer Stelle); der strenge Datumsparser ist einer im Haus.

Artboard (Quelle der Darstellung, keine Kriterien): `Dokumentation/Wireframes/D0008.dc.html` — Reiter „Einrichten · Berichte“ (freigegeben #80); der Abschnitt „Fever-Chart“ fehlt, der gestalter zeichnet ihn vor dem Bau von F0098 nach dem Rahmen PO #81 (4), Freigabe product-owner. Vorlage `Dokumentation/Auftrag/Wireframes/BoardEinrichten.html` (Eintrag „Fever“ ohne Inhalt).

### Änderungen an bestehenden Klassen
- `Boardteile` (Eintrag `dbo.BoardFever`); `Strommeldung.ZusatzfelderJeArt` (`board.fever-geaendert` ohne Zusatzfelder); `EreignisRepository` (Art `board.fever-gesetzt`); Reiter „Berichte“ aus F0096 (Abschnitt unter „Erledigt heißt“).

## Tests
Nach Skill `test-pyramide`: Modultests für Wertregeln, Teilkörper und Mischen (Grenzwerte beider Seiten, Zonen an beiden Enden mit Vorgaben); Integration gegen SQL Server für Migration, Lesestelle (Abfragezähler, Vorgaben), Interactor, Duplizieren mit Wächter-Fixture (alle sieben Werte abweichend von der Vorgabe) und den Wettlauf zweier Änderungen mit Haken (verschiedene und gleiche Felder, beide Reihenfolgen, 50 Läufe, Mutant ohne Boardsperre); Akzeptanz über den API-Treiber für Wege, Abweisungsfolge, Zugangsgrenze, 413-Grenze (Content-Length und chunked) und Fehlerform; Modultests mit verzögert antwortendem Fake für Speichern, Zurücksetzen und Hinweis; Browser-E2E nur für Darstellung, Recht, Breite, Theme und Live-Nachladen (F0098) — kein Hot Path.

Ebene je Kriterium (Vorschlag planer): F0097 Akzeptanz (API-Treiber) bis auf den Wettlauf (Integration mit Haken), die Zonen- und Mischfälle (Modultest plus je eine Akzeptanzzeile) und den Weckruf (Integration am Verteiler); Kopie Integration plus eine Akzeptanzzeile über den Duplizieren-Weg; F0098 Modultest (Treiber in-process) für „nur Geändertes senden“, Sperre, Grenzwerte, Einheit des Puffers, Zonenmeldung, Zurücksetzen, Hinweis, unbestätigt; Browser für Stand, Recht, Live, 360 px, hell/dunkel.

## Abhängigkeiten
- Abhängig von: I0050 Board ansehen (grün), I0084 Board duplizieren (grün); `Boardeinstellungszugang` aus I0077 (karte/77, noch nicht auf `main`); für F0098 zusätzlich F0096 Reiter „Berichte“ und F0095 Lese-Weg der Berichtsbasis (R00130, karte/80, rot); innerhalb: F0098 braucht F0097.
- Vor dem Bau von F0097: Angriffsmatrix (security-reviewer, Label `sicherheit`) — Eckpunkte unter „Offene Fragen“; ihre Entscheidungen werden Kriterien dieser Anforderung.
- Vor dem Bau von F0098: Artboard D0008 Abschnitt „Fever-Chart“ (gestalter, Freigabe product-owner).
- Blockiert: I0146 Projekt-Fever-Chart (rechnet mit den Fever-Einstellungen, PO #81 (2)) und die Portfolio-Interactions, die `Boardfever.LiesAsync` lesen.

## Offene Fragen
- PO #81 (1)–(4) entschieden (Zieltermin eigenes Datum, Kriterium geteilt, Vorgaben wie kanbanD, Rahmen des Abschnitts); die Kriterien folgen ihnen.
- Glossar: „Fever-Chart“, „Puffer“, „Perzentil“, „Zone“, „Zieltermin“ — fachspezialist (WBS, Offene Fragen „Fever-Einstellungen“ (a)).
- Hinweis bei einem Zieltermin in der Vergangenheit: Rahmen PO #81 (4) nennt nur den Hinweis „vor dem Beginn der Berichte“; diese Anforderung verlangt keinen weiteren (Empfehlung, WBS Offene Fragen (b)) — schlägt ihn der gestalter vor und gibt der product-owner ihn frei, gilt er nach dem Artboard.
- Eckpunkte für die Angriffsmatrix (security-reviewer, vor dem Bau von F0097), aus ADR-0086 und A00141: Key schreibt (403 vor Pfad und Board), Key liest; Eingeladener, Bearbeiter, Superadmin auf fremdem Board; nicht sichtbares, archiviertes, gelöschtes Board (404 ohne Orakel); Randformen `0`, `-1`, `2147483648`, `1.0`, Text, `true`, `null` in jedem Feld, doppelte Schlüssel, unbekannte Felder, leeres Objekt, verschachtelte Zone mit fehlendem oder zusätzlichem Feld; Datum mit Zeitanteil; Körper über 1 KiB (Content-Length, chunked); Wettlauf zweier Teilsetzungen; Weckruf und Protokoll ohne Werte.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Ohne Fever-Einstellungen kann kein Board ein Fever-Chart haben: das Chart braucht einen Zieltermin und einen Puffer, um Fortschritt gegen Pufferverbrauch zu zeichnen, und Zonen, um ihn grün, gelb oder rot zu nennen. Im Vorgänger kanbanD ersetzte jede Einstellung das ganze Objekt, und drei schnelle Änderungen aus einem alten Stand ließen zwei Felder still verschwinden (kanbanD R00170). Weil hier jede Änderung nur die genannten Felder trifft und unter der Sperre des Boards mit dem gespeicherten Stand gemischt wird, gehen zwei Änderungen verschiedener Felder nie verloren — gleich, ob sie aus der Seite, aus zwei Sitzungen oder von einem Skript kommen. Weil alle Leser dieselbe Lesestelle mit denselben Vorgaben nutzen und die Kopie alle Werte übernimmt, rechnen Chart, Portfolio und Einrichtung mit einer Wahrheit, und eine Projektvorlage vererbt ihr Ziel. So ist diese Anforderung der Hebel, ohne den I0146 nicht rechnen kann — und sie ist ohne das Chart abnehmbar.

## Missing-Docs
- Welcher Kalendertag „heute“ für Vergangenheit ist, braucht diese Anforderung nicht (kein Hinweis darauf); der Hinweis „vor dem Beginn“ vergleicht zwei Kalendertage ohne Uhr.
- Bedeutung von „von“ und „bis“ einer Zone (Pufferverbrauch bei 0 % und 100 % Fortschritt) ist nur im Quelltext von kanbanD (`src/modell/board.rs`, `Fieber`) belegt.

## Notizen

**Verworfene Alternativen** (ADR-0086 Entscheidungen 1–3): Spalten in `dbo.BoardBerichtsbasis` (koppelt an eine ungebaute Tabelle und mischt „was gezählt wird“ mit Darstellung); Schlüssel-Wert-Tabelle und JSON-Text (Wertregeln nur im Code, Überschreiben des ganzen Texts); zwei Tabellen (zwei Kopierschritte für einen Zweck); Zieltermin als Verweis auf einen Termin oder Kennzeichen am Termin (bindet I0081 an I0079, braucht Löschregel und Terminabbildung); ein `PUT` mit allen Feldern (der Fehler aus kanbanD R00170); ein `PUT` je Einstellung (Zonenregel zwischen zwei Wegen).

**Schnitt** (planer #81): zwei Slices nach „Schnittstellen“ — F0097 Kern über die API samt Kopie (erfüllt das Fertig-Kriterium von I0081 ohne Oberfläche, für Agenten und Skripte für sich nützlich), F0098 Abschnitt im Reiter „Berichte“ (Administrator, D0008). Alle sechs Einstellungen bleiben in einem Slice: sie teilen Tabelle, Weg, Lesestelle, Kopierschritt und Weckruf, und die Zonenregel prüft am gemeinsamen Stand. Verworfen: eigener Slice „Kopie“ (der `Boardteile`-Wächter wird rot, sobald die Tabelle ohne Eintrag entsteht).

Umfang (Zählung aus der WBS): F0097 9 Bubbles (6 mit Aufwand `2`, 3 mit `2-4`), F0098 4 Bubbles (2 mit `2`, 2 mit `2-4`) — 13 Bubbles, gezählt; Bandbreite 26–36 Stunden aus den Bubble-Aufwänden (Richtwert, ungemessen). Nicht enthalten: Artboard-Erweiterung D0008, Angriffsmatrix, Reviews.
