---
id: R00110
status: Neu
datum: 2026-12-11
---

# R00110: Board löschen

## Beschreibung

Ein Administrator eines Boards löscht ein Board, das es nicht mehr geben soll: es verschwindet für alle aus Umschalter, Suche, Archivliste, Boardsicht und Strom, und es lässt sich in der Oberfläche nicht zurückholen. Die Aufgaben des Boards bleiben bestehen und behalten ihre Nummern; sie liegen danach auf einem Board weniger — eine Aufgabe, die auch auf einem anderen Board lag, bleibt dort, eine Aufgabe, die nur hier lag, liegt auf keinem Board mehr. Was geschah, bleibt nachvollziehbar: alle früheren Ereignisse des Boards bleiben, das Löschen selbst ist ein Ereignis am Board und an jeder betroffenen Aufgabe. Bevor er löscht, sieht der Administrator, wie viele Karten das Board trägt und wie viele Aufgaben danach auf keinem Board liegen, und bestätigt durch das Eintippen der Adresse.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 12 (Rechte und Sichtbarkeit an einer Stelle), Leitplanke 6 (nichts geht verloren, Historie vollständig), Leitplanke 4 (Berichte über frühere Zeiträume), Leitplanke 3 (Oberfläche nach Artboard).

Nicht Umfang (ADR-0071): ein gelöschtes Board in der Oberfläche zurückholen (Papierkorb für den Superadmin, Folgekandidat); beim Löschen ein Zielboard für die Aufgaben wählen (Folgekandidat); Inhalte des Boards leeren (Löschkonzept); Löschen mit API-Key; Löschen aus der Boardübersicht (#268); wer Aufgaben ohne Board sieht (I0128).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

Der Begriff „gelöscht (Board)“ fehlt im Glossar; abzugrenzen von „archiviert (Board)“ (R00108) und vom Löschen einer Aufgabe — Eintrag durch den fachspezialisten.

## User Stories

Personen und Daten: Board `altsystem` „Altsystem“ mit den 3 Karten `altsystem#1` bis `altsystem#3`, von denen `altsystem#2` auch auf dem Board „Bau“ liegt; `mi` Mira Imhof (Administratorin von „Altsystem“), `tk` Tom Kraus (bearbeiten auf „Altsystem“ und auf „Bau“), `jb` Jonas Bauer (eingeladen auf „Altsystem“), `ab` Anna Berg (kein Recht auf „Altsystem“), dazu der Superadmin ohne eigenes Recht auf dem Board.

### US-1

**Löschen: das Board ist weg, die Aufgaben bleiben**

Als `mi`, Administratorin von „Altsystem“, das versehentlich angelegt wurde bzw. endgültig nicht mehr gebraucht wird, möchte ich es löschen, damit es niemandem mehr begegnet — ohne dass eine Aufgabe oder ihre Nummer verloren geht.

**Szenario: Löschen**
- **Gegeben** „Altsystem“ mit 3 Aufgaben, von denen `altsystem#2` auch auf „Bau“ liegt
- **Wenn** `mi` es löscht
- **Dann** fehlt es in Umschalter, Suche und Archivliste für `mi`, `tk`, `jb` und den Superadmin, und jeder Weg zum Board antwortet wie bei einem unbekannten Board
- **Und** `altsystem#2` liegt nur noch auf „Bau“, `altsystem#1` und `altsystem#3` bestehen ohne Board mit ihren Nummern
- **Und** die Historie zeigt alle früheren Ereignisse des Boards unverändert, dazu das Löschen am Board und an jeder der 3 Aufgaben

**Szenario: zweites Löschen**
- **Gegeben** „Altsystem“ ist gelöscht
- **Wenn** `mi` es noch einmal löscht
- **Dann** antwortet der Weg wie bei einem unbekannten Board, und kein Ereignis entsteht

### US-2

**Die Adresse bleibt belegt, nichts wird verwaist**

Als `mi` möchte ich, dass die Bezeichnungen `altsystem#1` bis `altsystem#3` gültig bleiben, damit Verweise von Agenten und Branch-Namen nie auf eine fremde, neue Aufgabe zeigen.

**Szenario: Adresse belegt**
- **Gegeben** „Altsystem“ ist gelöscht
- **Wenn** `mi` ein neues Board „Altsystem“ anlegen will
- **Dann** wird sie abgewiesen, weil die Adresse vergeben ist

**Szenario: kein verwaistes gelöschtes Board**
- **Gegeben** „Altsystem“ ist gelöscht und `mi` war seine einzige Administratorin
- **Wenn** der Superadmin `mi` löscht und die Liste der Boards ohne Administrator und die Zuordnung der Nummernkreise liest
- **Dann** nennt keine der Listen „Altsystem“

### US-3

**Wissen, was geschieht, und nur wer darf**

Als `mi` möchte ich vor dem Löschen erfahren, wie viele Karten das Board trägt und wie viele Aufgaben danach auf keinem Board liegen, damit ich nicht unbemerkt Aufgaben aus dem Blick nehme.

**Szenario: Folgen vorher**
- **Gegeben** „Altsystem“ mit 3 Karten, von denen 2 nur dort liegen
- **Wenn** `mi` die Folgen des Löschens liest
- **Dann** nennt die Antwort 3 Karten und 2 Aufgaben, die danach auf keinem Board liegen, und am Board ändert sich nichts

**Szenario: kein Recht**
- **Gegeben** „Altsystem“ ist aktiv
- **Wenn** `tk` es löschen will
- **Dann** wird er mit „Recht fehlt“ abgewiesen, und am Board ändert sich nichts

**Szenario: gleichzeitig angelegt**
- **Gegeben** `tk` legt eine Karte auf „Altsystem“ an, während `mi` es löscht
- **Wenn** beide fertig sind
- **Dann** ist die Karte entweder vor dem Löschen angelegt (und zählt zu den Folgen) oder sie wurde abgewiesen — nie entsteht sie auf einem schon gelöschten Board

### US-4

**Kein Leser vergisst den Zustand des Boards**

Als Superadmin, der für die Daten der Instanz einsteht, möchte ich, dass jede Abfrage über Spalten, Plätze, Rechte, Info, Transkriptwerte und Nutzung eines Boards den Zustand ihres Boards beachtet oder begründet, warum nicht, damit ein gelöschtes Board nie über eine solche Tabelle wieder auftaucht.

**Szenario: Wächter**
- **Gegeben** alle Lesungen über die Kindtabellen eines Boards beachten seinen Zustand
- **Wenn** jemand eine neue Lesung von Plätzen ohne Bezug auf den Zustand des Boards oder eine neue Tabelle an einer Spalte ohne Eintrag hinzufügt
- **Dann** wird die Prüfung des Baus rot und nennt Datei und Abfrage bzw. Tabelle

### US-5

**Offene Sichten bemerken es sofort**

Als `tk`, der „Altsystem“ gerade offen hat, möchte ich nicht weiter auf einem gelöschten Board arbeiten; auf „Bau“ möchte ich sehen, dass `altsystem#2` nicht mehr auf „Altsystem“ liegt.

**Szenario: offener Strom**
- **Gegeben** `tk` hat „Altsystem“ offen, ein Agent hört mit dem Key von `mi` den Strom von „Altsystem“
- **Wenn** `mi` es löscht
- **Dann** enden beide Ströme innerhalb von 1 s mit „Zugriff beendet“
- **Und** `tk` sieht „Board nicht gefunden“

**Szenario: Rest-Board**
- **Gegeben** `tk` hat auf „Bau“ das Fenster von `altsystem#2` offen
- **Wenn** `mi` „Altsystem“ löscht
- **Dann** nennt das Fenster „Altsystem“ nicht mehr unter „weitere Boards“, ohne dass `tk` neu lädt

### US-6

**Löschen in der Oberfläche mit Bestätigung durch die Adresse**

Als `mi` möchte ich „Altsystem“ aus „Einrichten · Allgemein“ löschen und dabei die Adresse eintippen müssen, damit ich nicht aus Versehen das falsche Board lösche.

**Szenario: Löschen aus „Allgemein“**
- **Gegeben** `mi` hat „Einrichten · Allgemein“ von „Altsystem“ offen
- **Wenn** sie „Board löschen …“ wählt, die Folgen liest, `altsystem` eintippt und bestätigt
- **Dann** landet sie auf der Startseite mit dem Hinweis „Board „Altsystem“ gelöscht.“ ohne „Rückgängig“
- **Und** der Umschalter nennt „Altsystem“ nicht

**Szenario: falsche Adresse**
- **Gegeben** die Maske „Board löschen“ ist offen
- **Wenn** `mi` `Altsystem` oder `altsyste` eintippt
- **Dann** lässt sich das Löschen nicht bestätigen

**Szenario: Abbrechen**
- **Gegeben** die Maske ist offen
- **Wenn** `mi` abbricht
- **Dann** wird nichts gesendet, und „Altsystem“ bleibt

### US-7

**Ein archiviertes Board löschen**

Als `mi` möchte ich ein archiviertes Board direkt aus der Seite „Archivierte Boards“ löschen, ohne es vorher zurückzuholen.

**Szenario: Löschen aus dem Archiv**
- **Gegeben** „Altsystem“ ist archiviert
- **Wenn** `mi` auf „Archivierte Boards“ bei „Altsystem“ „Löschen …“ wählt, die Adresse eintippt und bestätigt
- **Dann** verschwindet die Zeile, und der Umschaltereintrag „Archivierte Boards (n)“ zählt eins weniger

## Funktionale Anforderungen
- Gelöscht heißt weg: für jeden Weg ist ein gelöschtes Board wie ein unbekanntes — jeder Weg antwortet byte-gleich (Status, Inhaltstyp, Rumpf) so, wie er für einen unbekannten Slug antwortet; für alle, auch Administratoren, den Superadmin und Keys; auch die Archivliste nennt es nicht.
- Löschen dürfen der Administrator des Boards und der Superadmin, nur mit Sitzung; ein aktives und ein archiviertes Board lassen sich löschen, ohne Voraussetzung.
- Wege: `DELETE /api/boards/{slug}` → `200 {slug, titel, karten, nurHier}`; `GET /api/boards/{slug}/loeschfolgen` → `200 {karten, nurHier}`. Beide lesen keinen Körper.
- Reihenfolge der Abweisungen: 401 `anmeldung.erforderlich` → 403 `anmeldung.sitzung-erforderlich` → 404 `board.nicht-gefunden` (unbekannt, gelöscht, nicht sichtbar, archiviert für Nicht-Administratoren) → 403 `recht.fehlt`.
- Ein zweites Löschen ist 404, nicht 200.
- `karten` = Plätze des Boards; `nurHier` = Aufgaben, die außer auf diesem Board auf keinem anderen nicht gelöschten Board liegen (ein archiviertes Board zählt als Platz, ein gelöschtes nicht).
- Löschen verändert und entfernt keine Aufgabe, keinen Platz, kein Recht, keine Spalte, keine Info, keine Nutzung, keinen Nummernkreis; die Adresse bleibt belegt.
- Jedes Löschen ist ein Ereignis am Board (`board.geloescht`, mit Handelndem und Zeit) und an jeder Aufgabe mit Platz auf dem Board (`aufgabe.board-entfernt`); `board.geloescht` beendet die offenen Ströme des Boards und weckt die Boards, auf denen betroffene Aufgaben noch liegen.
- Eine Karte entsteht nie auf einem Board, dessen Löschung vorher abgeschlossen war.
- Ein gelöschtes Board gilt nie als verwaist und erscheint in keiner Zuordnungsliste der Nummernkreise.
- Alle Lesungen über die Kindtabellen eines Boards beachten seinen Zustand über eine Quelle; ein Wächter prüft das, ein zweiter findet alle Boardtabellen aus dem Schema.

## Nicht-funktionale Anforderungen
- Sicherheit: die Existenz eines gelöschten Boards bleibt allen verborgen (jede Antwort byte-gleich zu der desselben Weges für einen unbekannten Slug und denselben Akteur — 404, wo die Zugangsgrenzen nicht vorher abweisen); der Titel erscheint nie im Strom und nie im Protokoll; Titel und Namen in der Oberfläche nur als Text; Bestätigung durch die Adresse in der Oberfläche (sie schützt gegen den Fehlgriff, nicht gegen einen Angreifer mit Sitzung — dafür gilt nur Sitzung und nur Administrator).
- Zustellung: ein offener Strom endet spätestens 1 s nach der Antwort des Löschens (Budget; im Gate geprüft wird der Mechanismus „Weckruf statt Herzschlag“).
- Leistung: die Ereignisse je Aufgabe entstehen in einer Anweisung (im Gate gezählt); Ziel „10 000 Plätze in unter 2 s“ wird in einer Messung abgenommen, nicht im Gate.
- Benutzerfreundlichkeit: Folgen vor dem Löschen, Bestätigung durch Eintippen, vollständig per Tastatur, 360 bis 1280 px, hell und dunkel, Meldungen angesagt.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor bzw. über den API-Treiber; Browser nur für den Kriteriumssatz im Browser und Browser-Eigenes (Maske, Fokus, Hinweis, Umschalter, Darstellung). Löschen ist kein Hot Path.

### Wächter über die Kindtabellen eines Boards (F0060)

- [ ] Gegeben der heutige Bestand mit Boards, Spalten, Plätzen, Rechten, Info, Transkriptwerten und Nutzung, wenn die Lesungen der Kindtabellen den Zustand ihres Boards über `Boardzustand` beachten, dann sind alle bestehenden Tests grün, ohne dass einer geändert wurde. (Gesamte Suite)
- [x] Gegeben das Schema, wenn `BoardteileTests` läuft, dann hat jede Tabelle mit Spalte `…BoardId`, mit Fremdschlüssel auf `dbo.Board` oder mit Fremdschlüssel auf `dbo.Spalte` bzw. eine andere Boardtabelle genau einen Eintrag in `Boardteile`, und jeder der heute 10 Einträge trägt „Beim Löschen: bleibt“ mit Grund; je eine Probe-Tabelle mit `BoardId`, mit Fremdschlüssel auf `dbo.Board` unter anderem Namen und nur mit Fremdschlüssel auf `dbo.Spalte` → je rot mit Tabellenname; ein Eintrag ohne Grund → rot. (Integrationstest gegen SQL Server mit Probe-Tabellen)
- [x] Gegeben die Quelltexte, wenn `BoardzustandFilterSqlTests` läuft, dann hat jede Lesung von `dbo.Platz`, `dbo.Spalte`, `dbo.BoardRecht`, `dbo.BoardInfo`, `dbo.BoardTranskriptwert` und `dbo.BoardNutzung` einen Join auf `dbo.Board` mit Filter aus `Boardzustand` oder einen Eintrag mit Grund in der Ausnahmeliste; Positivkontrolle: die Zahl der gefilterten Fundstellen ist mindestens die beim Bau gezählte und steht im Test; eine neue Lesung von `dbo.Platz` ohne Join und ohne Ausnahme, ein Filter nur im Kommentar, an fremdem Alias oder hinter `OR` auf oberster Ebene → je rot mit Datei und Text. (Architekturtest mit Mutanten)

### Board über die API löschen (F0061)

- [x] Gegeben ein Board mit 3 Aufgaben, von denen eine auch auf „Bau“ liegt, wenn ein Administrator es löscht, dann ist das Board weg, alle 3 Aufgaben bestehen weiter und liegen auf einem Board weniger, und die Ereignisse des Boards bleiben nachvollziehbar. (Akzeptanztest über den API-Treiber; Kriteriumssatz von I0086 wörtlich)
- [x] Gegeben `mi` hat „Altsystem“ gelöscht, wenn `mi`, `tk`, `jb`, `ab`, der Superadmin und ein Key von `mi` die Boardliste, die Suche „alt“, die Archivliste, `GET /api/boards/altsystem` samt Wegen darunter, `DELETE /api/boards/altsystem`, `GET …/loeschfolgen` und den Strom von „Altsystem“ aufrufen, dann fehlt „Altsystem“ in Liste, Suche und Archivliste, und jeder Einzelweg antwortet je Akteur mit demselben Status, Inhaltstyp und Rumpf wie derselbe Weg für denselben Akteur und den unbekannten Slug `gibt-es-nicht`; maßgeblich ist diese Byte-Gleichheit, nicht ein fester Status: 404 `board.nicht-gefunden` ist die Antwort genau dort, wo der unbekannte Slug für denselben Akteur 404 ergibt (Positivkontrolle: `tk` an `GET /api/boards/altsystem` → 404, ebenso `mi`, `jb`, `ab`, der Superadmin und der Key von `mi` an diesem Weg; `mi`, `tk` und der Superadmin an `DELETE` und `GET …/loeschfolgen` → 404), und wo die Zugangsgrenzen vor der Board-Auflösung abweisen, gilt für gelöscht und unbekannt dieselbe Abweisung (Key von `mi` an `DELETE` und `GET …/loeschfolgen` → 403 `anmeldung.sitzung-erforderlich`); keine Antwort ist 200 oder nennt den Titel; `POST /api/aufgaben` auf `altsystem` wird abgewiesen wie bei einem unbekannten Board. (Akzeptanztest über den API-Treiber; abgetastet über alle Wege unter `/api/boards/{slug}` der API-Beschreibung, nicht über Beispiele)
- [x] Gegeben `mi` hat „Altsystem“ gelöscht, wenn die Aufgaben gelesen werden, dann ist `altsystem#2` für `tk` lesbar und nennt nur „Bau“, `altsystem#1` und `altsystem#3` liest der Superadmin unter diesen Bezeichnungen mit `boards: []`, und die nächste neue Aufgabe im Kreis `altsystem` hieße `altsystem#4` (Kreis besteht, 3 vergeben). (Akzeptanztest über den API-Treiber)
- [x] Gegeben „Altsystem“ mit 3 Plätzen, von denen `altsystem#2` auch auf „Bau“ liegt, wenn `mi` `GET …/loeschfolgen` liest, dann `200 {karten: 3, nurHier: 2}` und keine Tabelle ändert sich; Grenzfälle: ein leeres Board → `{0, 0}`; eine Aufgabe zusätzlich auf dem archivierten „Archiv“ zählt **nicht** zu `nurHier`; eine Aufgabe zusätzlich auf dem früher gelöschten „Uralt“ zählt **zu** `nurHier` (Rechenbeispiel: `altsystem#1` auf `altsystem` und `uralt` (gelöscht) → 1 nicht gelöschtes Board → nur hier). Das `DELETE` antwortet mit denselben Zahlen. (Test des Interactors gegen SQL Server; Akzeptanztest für den Rumpf)
- [x] Gegeben `mi` hat „Altsystem“ gelöscht, wenn die Ereignisse gelesen werden, dann sind alle Zeilen von `BoardEreignis`, `AufgabeEreignis` und `Spaltenwechsel` von vorher unverändert da, und neu sind genau ein `board.geloescht` mit `mi`, der Zeit der Uhr, `AlterWert {slug: altsystem, titel: Altsystem, archiviert: false}`, `NeuerWert {karten: 3, nurHier: 2}` und genau drei `aufgabe.board-entfernt` für `altsystem#1`, `#2`, `#3` mit `verbleibend` 0, 1, 0; die Zeilen je Aufgabe entstehen in einer Anweisung (gezählt). (Integrationstest gegen SQL Server)
- [x] Gegeben `mi` hat „Altsystem“ gelöscht, wenn die Tabellen verglichen werden, dann sind `Platz`, `BoardRecht`, `Spalte`, `BoardInfo`, `BoardNutzung`, `Aufgabe` und `Nummernkreis` vorher und nachher gleich, und am Board sind nur `GeloeschtAm`, `GeaendertAm` und `GeaendertVonBenutzerId` neu gesetzt (bei einem archivierten Board bleiben `ArchiviertAm`/`ArchiviertVonBenutzerId`). (Test des Interactors gegen SQL Server)
- [x] Gegeben „Altsystem“ aktiv, wenn gelöscht werden soll, dann gilt für `DELETE /api/boards/altsystem` und `GET …/loeschfolgen` diese Matrix in dieser Reihenfolge: ohne Sitzung → 401 `anmeldung.erforderlich`; Key von `mi`, auch mit Cookie daneben → 403 `anmeldung.sitzung-erforderlich`; `ab` und unbekannter Slug → 404 `board.nicht-gefunden` byte-gleich; `tk`, `jb` → 403 `recht.fehlt`; `mi` und Superadmin ohne Recht → 200. Gegeben „Altsystem“ archiviert: `mi`, Superadmin → 200; `tk`, `jb`, `ab` → 404 byte-gleich (nie 403); 401 und Key wie oben. Gegeben „Altsystem“ gelöscht: zweites `DELETE` von `mi` → 404 byte-gleich, kein neues Ereignis. In jedem abgewiesenen Fall bleibt der Zustand. (Akzeptanztest über den API-Treiber, alle Zeilen)
- [x] Gegeben die Sitzung von `mi` bzw. `tk`, wenn `DELETE` mit 64 KiB `text/plain` und mit kaputtem JSON gesendet wird, einmal mit `Content-Length` und einmal chunked, dann antwortet `mi` 200 mit Wirkung (je auf einem eigenen Board) und `tk` 403 — nie 413, 415 oder 400. (Akzeptanztest über den API-Treiber)
- [x] Gegeben „Altsystem“ gelöscht, wenn `mi` `POST /api/boards {"titel":"Altsystem"}` sendet, dann 409 `board.adresse-vergeben`, und es entsteht kein Board. (Akzeptanztest über den API-Treiber)
- [x] Gegeben `tk` legt eine Karte auf „Altsystem“ an und `mi` löscht gleichzeitig, wenn das Anlegen die Boardzeile zuerst hält, dann wartet das Löschen, die Karte entsteht, und das Löschen meldet `karten: 4`; wenn das Löschen zuerst hält, dann wird das Anlegen danach abgewiesen wie bei einem unbekannten Board, es entsteht weder Karte noch Platz, und der Kreis bleibt bei 3. (Integrationstest gegen SQL Server, deterministisch über Haken in beiden Reihenfolgen)
- [x] Gegeben `mi` löscht und der Superadmin archiviert bzw. löscht gleichzeitig, wenn beide durch sind, dann gibt es genau ein `board.geloescht`, und der Zweite bekommt 404; ein zwischen Aufruf und Sperre entzogenes Administratorrecht führt zu 403 ohne Wirkung. (Integrationstest gegen SQL Server über Haken)
- [x] Gegeben offene Ströme von `mi`, `tk`, dem Superadmin und einem Key von `mi` auf „Altsystem“, von `tk` auf „Bau“ und auf einem Board „Leer“ ohne betroffene Aufgabe, der Takt des Herzschlags auf 10 min gestellt, wenn `mi` „Altsystem“ löscht, dann bekommen die Ströme auf „Altsystem“ je `zugriff.beendet` und enden spätestens 1 s nach der Antwort des `DELETE`; der Strom auf „Bau“ bleibt offen und bekommt genau einen Rahmen, der das Neuladen der betroffenen Aufgabe auslöst, ohne den Titel „Altsystem“; der Strom auf „Leer“ bekommt keinen Rahmen; die Meldung `board.geloescht` trägt genau `id`, `art`, `board`, `zeit`; Kontrollprobe: ohne Weckruf endet der Strom nicht vor dem Herzschlag. (Integrationstest gegen das echte Programm, ereignisgenau gewartet; Felderliste als Test ohne Datenbank)
- [x] Gegeben „Altsystem“ gelöscht und `mi` seine einzige Administratorin, wenn der Superadmin `mi` löscht und die Personenliste mit den Boards ohne Administrator sowie die Zuordnungslisten der Nummernkreise liest, dann nennt keine davon „Altsystem“, die Rechtezeilen an „Altsystem“ bleiben unverändert, und der Kreis `altsystem` besteht weiter; Kontrolle: ein aktives Board ohne Administrator erscheint weiter als verwaist. (Akzeptanztest über den API-Treiber; Rechtezeilen im Integrationstest)
- [x] Gegeben `mi` löscht ein Board mit dem Titel „Markenwort-7Q“ bzw. wird abgewiesen, wenn das Protokoll gelesen wird, dann stehen dort `board.geloescht` mit Board-Kennung, `karten`, `nurHier` bzw. `board.loeschen-abgewiesen` mit Grund, aber nirgends „Markenwort-7Q“. (Integrationstest mit Protokolldatei)
- [x] Gegeben die API-Beschreibung, wenn `/api/endpunkte` gelesen wird, dann nennt sie `DELETE /api/boards/{slug}` und `GET /api/boards/{slug}/loeschfolgen` mit Zugangsgrenze Sitzung und ihren Fehlercodes. (Akzeptanztest; Abtastung der Zugangsgrenzen nach ADR-0064)

### Board in der Oberfläche löschen (F0062)

- [x] Gegeben `mi` hat „Einrichten · Allgemein“ von „Altsystem“ mit 3 Karten offen, von denen 2 nur dort liegen, wenn sie „Board löschen …“ wählt, `altsystem` eintippt und bestätigt, dann nennt die Maske vorher „3 Karten“ und 2 Aufgaben ohne Board, danach steht sie auf der Startseite mit dem Hinweis „Board „Altsystem“ gelöscht.“ ohne „Rückgängig“, und der Umschalter nennt „Altsystem“ nicht. (Browser-Test — Kriteriumssatz im Browser)
- [x] Gegeben „Altsystem“ archiviert, wenn `mi` auf „Archivierte Boards“ „Löschen …“ wählt, die Adresse eintippt und bestätigt, dann verschwindet die Zeile, der Fokus steht auf der nächsten Zeile bzw. der Überschrift (nie `BODY`), und „Archivierte Boards (n)“ im Umschalter zählt eins weniger (1 → Eintrag fehlt). (Browser-Test)
- [x] Gegeben die Maske ist offen, wenn `mi` `Altsystem`, `altsystem ` oder `altsyste` eintippt, dann lässt sich nicht bestätigen; bei `altsystem` genau schon; Escape oder „Abbrechen“ senden keine Anfrage (gezählt), der Fokus steht wieder auf dem Auslöser; ein Doppelklick auf „Löschen“ sendet genau ein `DELETE`. (Browser-Test mit verzögertem Fake)
- [x] Gegeben die Folgen kommen verzögert bzw. mit `nurHier: 0`, wenn die Maske öffnet, dann zeigt sie „lädt“ (nie „0 Karten“) bzw. keinen Satz über Aufgaben ohne Board. (Browser-Test mit verzögertem Fake)
- [x] Gegeben `DELETE` bzw. `GET …/loeschfolgen` antworten 403, 404, 5xx oder mit Netzfehler, wenn `mi` löscht, dann zeigt die Maske die jeweilige Meldung und schließt nicht still; bei 5xx und Netzfehler mit „Erneut versuchen“. (Browser-Test mit verzögertem Fake; abgetastet über alle Fehlercodes der API-Beschreibung beider Wege)
- [x] Gegeben `tk` und `jb`, wenn sie „Einrichten · Allgemein“ bzw. die Archivseite öffnen, dann fehlen Gefahrenzone und „Löschen …“. (Browser-Test)
- [x] Gegeben `tk` hat „Altsystem“ offen und auf „Bau“ das Fenster von `altsystem#2`, wenn `mi` „Altsystem“ löscht, dann zeigt die Sicht von „Altsystem“ „Board nicht gefunden“ mit Weg zur Startseite, ohne Fehler in der Konsole, auch nach Neuladen, und das Fenster von `altsystem#2` nennt „Altsystem“ ohne Neuladen von Hand nicht mehr unter „weitere Boards“. (Browser-Test, zwei Kontexte)
- [x] Gegeben ein Board mit dem Titel `<img src=x onerror="window.__x=1">`, wenn Maske und Hinweis ihn zeigen, dann erscheint er als Text, und `window.__x` bleibt undefiniert. (Browser-Test)
- [x] Gegeben ein Fenster von 360 px, wenn `mi` nur per Tastatur aus „Allgemein“ löscht, dann gelingt das ohne waagerechtes Scrollen, der Hinweis wird angesagt, und der Fokus steht nie auf `BODY`. (Browser-Test)

## Betroffene Verzeichnisstruktur
Server: `Source/KanbanE.BL/Boardkopie/Boardteile.cs`; Topic `Source/KanbanE.BL/Boards/Loeschung/` (Interactors, neu); `BoardRepository`, `Platzierung/PlatzRepository.cs`, `EreignisRepository`, `Strommeldung`, Ereignisverteiler und Strom-Endpunkt; Lesestellen der Kindtabellen (Rechte-, Platz-, Spalten-, Info-, Transkriptwert-, Nutzungsrepositories); Adapter `Source/KanbanE.Web/Boards/Loeschendpunkt.cs`; Architekturtests `Source/KanbanE.BL.Tests/Architektur/BoardzustandFilterSqlTests.cs`, `Source/KanbanE.BL.IntegrationTests/Boardkopie/BoardteileTests.cs`. Browser: Maske „Board löschen“ (neu), `board-allgemein.js`, `archiv.js`, Umschalter, `strom.js`/`board-sicht.js`, Aufgabenfenster. Akzeptanztests in `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/`. Keine Migration.

## Technische Überlegungen

### Ablauf
1. **Löschfolgen lesen**: Benutzer prüfen; Boardzeile nach Slug lesen; 404/403 wie beim Löschen; `karten`, `nurHier` zählen; nichts schreiben.
2. **Löschen** (eine Transaktion)
   - 2.1 Benutzer prüfen (aktiv); Boardzeile nach Slug sperren (`UPDLOCK, ROWLOCK`, ohne Aktivfilter) und Zustand lesen.
   - 2.2 In der Sperre: unbekannt, gelöscht, nicht sichtbar oder archiviert ohne Administratorrecht → `BoardUnbekannt`; aktiv mit Stufe unter Administrator → `KeinRecht`.
   - 2.3 Folgen zählen; `GeloeschtAm` setzen; `board.geloescht`; je Platz `aufgabe.board-entfernt` in einer Anweisung; Commit.
   - 2.4 Nach dem Commit: Weckruf `board.geloescht` (Strom endet), ein Weckruf je Rest-Board mit betroffener Aufgabe.
3. **Oberfläche**: Gefahrenzone bzw. „Löschen …“ → Maske → `GET …/loeschfolgen` → Adresse eintippen → `DELETE` → `#/` mit Hinweis bzw. Zeile fort.

### Grobentwurf

**Vorplanung** (Bubbles B1089–B1105 der WBS; welche es am Ende werden, entscheidet der entwickler).

Reihenfolge:
- F0060: B1089 und B1090 (rot) parallel → B1091 (B1090 grün).
- F0061 (nach F0060 und Angriffsmatrix): B1092 (rot) → parallel B1093, B1094, B1095 → B1096, B1097 (nach B1095), B1098 (nach B1093) → B1099, B1100 (nach B1096) → B1092 (grün).
- F0062 (nach freigegebenem Artboard): B1101 (rot) → B1102 → B1103, B1104 → B1105 → B1101 (grün).

| Bubble | Eingabe → Ausgabe |
|---|---|
| B1089 `Boardteile` schemagetrieben | Schema → Boardtabellen; + `Boardteile` → Befundliste |
| B1090 Wächter über Kindtabellen | Quelltexte + Ausnahmeliste → Befundliste |
| B1091 Kindtabellen-Lesungen über `Boardzustand` | Lesestellen → gefilterte Texte |
| B1092 Testfall „Board löschen“ | Testsprache → Befund |
| B1093 Löschung unter Sperre setzen | Board + Benutzer + Zeit → Zeile |
| B1094 Löschfolgen zählen | Board → `{karten, nurHier}` |
| B1095 Ereignisse | Board + Handelnder + Zeit → `BoardEreignis`, `AufgabeEreignis`; Art → Felder |
| B1096 `BoardLoeschen`, `LoeschfolgenLesen` | Benutzer + Slug → Ergebnis |
| B1097 Strom endet, Rest-Boards geweckt | Weckruf → Schlussrahmen bzw. Neuladen |
| B1098 Anlegen gegen Löschen | Anlegen ∥ Löschen → eine gültige Reihenfolge |
| B1099 Rechte-, Personen- und Kreislisten | gelöschtes Board → Listen ohne Board |
| B1100 Endpunkte | HTTP → Interactor → JSON bzw. Fehlercode |
| B1101 Testfall im Browser | Schritte → Befund |
| B1102 Maske „Board löschen“ | Auslöser → Folgen → `DELETE` → Hinweis |
| B1103 Gefahrenzone in „Allgemein“ | Rolle → Zone; Wahl → Maske |
| B1104 „Löschen …“ in `#/archiv` | Zeile → Maske → Zeile fort |
| B1105 Offene Sichten | Schlussrahmen/Weckruf → Anzeige |

- `BoardLoeschen`, `LoeschfolgenLesen` (Interactors, Integration) — Ausgänge `Geloescht{karten, nurHier}`, `BoardUnbekannt`, `KeinRecht`.
- `Loeschendpunkt` (dünner Adapter) — Sitzung, kein Körper, Antwort.

Artboard: noch keines. Vor F0062 zeichnet der gestalter die Gefahrenzone in `Dokumentation/Wireframes/D0008.dc.html` („Allgemein“), die Maske „Board löschen“ und „Löschen …“ auf der Seite „Archivierte Boards“; Freigabe product-owner. Die Wortlaute in ADR-0071, A00119 und hier sind Vorschläge.

Quellen: [ADR-0071](../Dokumentation/ADRs/0071-board-loeschen-weich-ueber-geloeschtam-aufgaben-ohne-platz-bleiben-ohne-board-slug-und-kreis-bleiben-belegt-ereignisse-bleiben-nur-administrator-mit-sitzung-bestaetigung-in-der-oberflaeche.md), [A00119](../Dokumentation/Architektur/A00119-board-loeschen.md), [A00024](../Dokumentation/Architektur/A00024-boards.md), [A00113](../Dokumentation/Architektur/A00113-board-duplizieren.md), [A00116](../Dokumentation/Architektur/A00116-board-archivieren.md), [A00117](../Dokumentation/Architektur/A00117-archiv-seite-der-oberflaeche.md), [A00081](../Dokumentation/Architektur/A00081-ereignisstrom-endpunkt.md).

### Änderungen an bestehenden Klassen
- `Boardteile`: Angabe „Beim Löschen“ je Eintrag; Wächter findet Tabellen transitiv.
- Lesungen der Kindtabellen: Join auf `dbo.Board` mit `Boardzustand`, Ausnahmen mit Grund.
- `BoardRepository`: `LoeschungSetzenAsync` (einzige Schreibstelle von `GeloeschtAm`).
- `PlatzRepository`: `ZaehleLoeschfolgenAsync`.
- `EreignisRepository`, `Strommeldung`, Strom-Endpunkt, Ereignisverteiler: neue Arten, Weckruf an Rest-Boards.
- `board-allgemein.js`, `archiv.js`, Aufgabenfenster: Gefahrenzone, „Löschen …“, Neuladen „weitere Boards“.

## Tests
Nach Skill `test-pyramide`; jeder neue Test war einmal rot (vorher-Stand oder Mutant).

**Unit:** Felderliste der Strommeldung; Wächter mit Mutanten.

**Integration:** `Boardteile` mit Probe-Tabellen; Repository-Operationen; Interactors in-process gegen SQL Server (Uhr gestellt, aufzeichnender Verteiler, Haken für Sperre und Gleichzeitigkeit); Strom gegen das echte Programm mit gestelltem Herzschlag; Protokoll.

**E2E:** Kriteriumssatz im Browser; Maske, Eintippen, Gefahrenzone, Archivseite, offene Sichten, Darstellung als Text, Tastatur und 360 px — mit verzögert antwortendem Fake.

## Abhängigkeiten
- Abhängig von: I0049 (Boards anlegen, grün), I0085 (Board archivieren und zurückholen: `Boardzustand`, Wächter, Sperre, Archivseite, grün auf `main`), I0083/F0049 („Einrichten · Allgemein“, grün), I0070 (Ereignisstrom, grün), R00095 (verwaiste Boards), R00100 (Nummernkreise).
- Vor dem Bau von F0061: Angriffsmatrix (security-reviewer, schmal).
- Vor dem Bau von F0062: Artboard (gestalter, Freigabe product-owner).
- Blockiert: keine Interaction; Folgekandidaten (Zielboard beim Löschen, Papierkorb) bauen hierauf auf.

## Offene Fragen
- keine an den Betreiber; die fünf Fragen aus ADR-0071 liegen beim product-owner, bis zur Antwort gilt die Empfehlung (nur-hier-Aufgaben ohne Board; Sicht der Zuständigen gehört I0128; aktives Board direkt löschbar; nicht zurückholbar in der Oberfläche; Wortlaut „Board löschen …“).

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann ein Administrator ein Board, das es nicht geben soll (falsch angelegt, Test, endgültig erledigt), nur archivieren; es bleibt in der Archivliste und für ihn sichtbar. Wenn Löschen die schon vorbereitete Marke `GeloeschtAm` setzt, dann verschwindet das Board über die eine Quelle der Aktivität auf jedem Weg, auch aus der Archivliste — und weil sonst nichts verändert wird, bleiben Aufgaben, ihre Nummern und alle Ereignisse bestehen, die Bezeichnungen `altsystem#n` zeigen nie auf eine fremde Aufgabe. Weil der Wächter jede Lesung über Plätze, Rechte und Spalten auf den Zustand des Boards verpflichtet, taucht das gelöschte Board auch über eine Kindtabelle nicht wieder auf. Die Folgen vorher und das Eintippen der Adresse verhindern das Löschen des falschen Boards, die Ereignisse je Aufgabe erklären später, warum eine Karte von einem Board verschwand.

## Missing-Docs
- Glossareintrag „gelöscht (Board)“ (fachspezialist).
- Angriffsmatrix „Board löschen“ (security-reviewer).

## Notizen
- **Bestand geprüft** (Stand `karte/86` ab4c5a02): `GeloeschtAm` wird nirgends gesetzt; `Boardteile` hat 10 Einträge, gefunden nur über `BoardId` und Fremdschlüssel auf `dbo.Board`; Treffer der Kindtabellen in `KanbanE.BL`/`KanbanE.Web` (Zeilen inkl. Schreibstellen): `Platz` 16, `Spalte` 13, `BoardRecht` 18, `BoardInfo` 9, `BoardTranskriptwert` 4, `BoardNutzung` 4; `409 board.adresse-vergeben` besteht beim Anlegen.
- **`nurHier` und `verbleibend` über nicht gelöschte Boards** (Entscheidung des planers, Rechenbeispiel im Kriterium): Plätze auf früher gelöschten Boards bleiben als Zeilen stehen; „einziger Platz“ wörtlich genommen würde eine Aufgabe, die auf einem gelöschten und diesem Board lag, nicht als „nur hier“ zählen, obwohl sie danach auf keinem Board liegt.
- **Weckruf an die Rest-Boards** (ADR-0071: Sollte) ist hier Kriterium (Auftrag #86): ohne ihn nennt ein offenes Aufgabenfenster das gelöschte Board weiter unter „weitere Boards“.
- **Optionen** (Entscheidung in ADR-0071): hart löschen (verworfen: Slug würde frei, Historien ohne Anker, nicht umkehrbar), weich plus Inhalt leeren (verworfen: Frage des Löschkonzepts); Zielboard wählen (Folgekandidat), Verweigern bei nur-hier-Aufgaben (verworfen: widerspricht dem Kriterium), Ablageboard (verworfen).
- **Folgekandidaten, nicht eingeplant**: Zielboard für die nur-hier-Aufgaben beim Löschen (ADR-0071 Option 2B); Papierkorb für den Superadmin (gelöschte Boards zurückholen).
- **Byte-Gleichheit statt pauschal 404** (berichtigt 2026-12-11, Lauf 86-planer-2, Anlass Bericht 86-entwickler-2): das Kriterium „gelöscht ist wie unbekannt“ verlangte zusätzlich „jede dieser Antworten 404“. Das widerspricht der Reihenfolge der Abweisungen (ADR-0071; Angriffsmatrix-I0086, Abschnitt A, Zeilen A1/A2; PO #86): 401 → 403 `anmeldung.sitzung-erforderlich` → 404 → 403 `recht.fehlt`. Der Key von `mi` bekommt an den Sitzungswegen `DELETE` und `…/loeschfolgen` 403, für gelöschten und unbekannten Slug gleich — eine 404 dort hieße, die Sitzungsgrenze für gelöschte Boards hinter die Existenzprüfung zu ziehen. Maßgeblich ist daher die Referenz-404 der Matrix (derselbe Weg, derselbe Akteur, Slug `gibt-es-nicht`); 404 nur, wo diese 404 ist. Geprüft: Kriterium Zeile 190 (Matrix je Weg), „zweites `DELETE` von `mi` → 404“, gleichzeitiges Löschen (der Zweite hat Sitzung → 404) und B1092, B1095–B1100 tragen keinen Widerspruch; angeglichen: Sicherheitsziel der nicht-funktionalen Anforderungen und Fertig-Kriterium von F0061.
- **Benannte Schwäche** (ADR-0071 Entscheidung 5): Ändern, Kommentieren, Teilaufgaben, Zuständige, Signale und Fortschritt sind nicht gegen das Löschen serialisiert; Fenster eine Transaktion, kein Leck.
