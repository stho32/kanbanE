---
id: R00108
status: Neu
datum: 2026-12-09
---

# R00108: Board archivieren und zurückholen

## Beschreibung

Ein Administrator eines Boards legt ein Board, das nicht mehr gebraucht wird, ins Archiv: es verschwindet für alle aus Umschalter, Suche, Boardsicht, Aufgabenfenster und Strom, als gäbe es es nicht, aber nichts geht verloren. Auf der Seite „Archivierte Boards“ sieht er die archivierten Boards, die er verwaltet, und holt eines mit einem Schritt zurück: danach ist es mit allen Karten, Rechten, seinem Nummernkreis und seiner Adresse wieder da, als wäre nichts geschehen. Archivieren ist der billige, umkehrbare Schritt vor dem Löschen (I0086).

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 12 (Rechte und Sichtbarkeit an einer Stelle), Leitplanke 6 (nichts geht verloren, Historie vollständig), Leitplanke 3 (Oberfläche nach Artboard).

Nicht Umfang (ADR-0069): ein archiviertes Board lesen, ohne es zurückzuholen; ein archiviertes Board als Vorlage zum Duplizieren; Archivieren und Zurückholen mit API-Key; ein Grund im Schlussrahmen des Stroms; Suche in der Archivliste; Löschen (I0086).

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

Der Begriff „archiviert (Board)“ fehlt im Glossar; er ist abzugrenzen von der archivierten Aufgabe (I0111) und vom „vollständigen Archiv“ der Vision (Historie) — Eintrag durch den fachspezialisten.

## User Stories

Personen und Daten: Board `altsystem` „Altsystem“ mit den 3 Karten `altsystem#1` bis `altsystem#3`, von denen `altsystem#2` auch auf dem Board „Bau“ liegt; `mi` Mira Imhof (Administratorin von „Altsystem“), `tk` Tom Kraus (bearbeiten auf „Altsystem“ und auf „Bau“), `jb` Jonas Bauer (eingeladen auf „Altsystem“), `ab` Anna Berg (kein Recht auf „Altsystem“), dazu der Superadmin ohne eigenes Recht auf dem Board. Die Seite der archivierten Boards heißt „Archivierte Boards“ (Adresse `#/archiv`, Gestalt: Artboard).

### US-1

**Archivieren: das Board verschwindet für alle**

Als `mi`, Administratorin von „Altsystem“, dessen Projekt abgeschlossen ist, möchte ich das Board archivieren, damit es niemandem mehr im Umschalter, in der Suche oder bei Agenten begegnet — ohne dass eine Karte, ein Recht oder eine Nummer verloren geht.

**Szenario: Archivieren**
- **Gegeben** „Altsystem“ mit 3 Karten
- **Wenn** `mi` es archiviert
- **Dann** fehlt es im Umschalter und in der Suche für `mi`, `tk`, `jb` und den Superadmin
- **Und** die Boardsicht `#/board/altsystem`, die Karte `altsystem#1` und der Strom von „Altsystem“ antworten wie bei einem unbekannten Board
- **Und** `altsystem#2` bleibt über „Bau“ lesbar, ohne „Altsystem“ unter „weitere Boards“

**Szenario: zweites Archivieren**
- **Gegeben** „Altsystem“ ist archiviert
- **Wenn** `mi` es noch einmal archiviert
- **Dann** gelingt der Aufruf, und weder Zeitpunkt noch Historie ändern sich

### US-2

**Die Archivliste**

Als `mi` möchte ich die archivierten Boards, die ich verwalte, mit Wer, Wann und Kartenzahl sehen, damit ich das richtige wiederfinde.

**Szenario: Liste**
- **Gegeben** `mi` hat „Altsystem“ archiviert
- **Wenn** `mi` die archivierten Boards liest
- **Dann** steht dort „Altsystem“ mit Adresse `altsystem`, „archiviert von `mi`“, dem Zeitpunkt und 3 Karten
- **Und** `tk` und `jb` bekommen eine leere Liste, der Superadmin sieht „Altsystem“

### US-3

**Zurückholen: alles ist wieder da**

Als `mi` möchte ich „Altsystem“ zurückholen, damit das Team dort weiterarbeiten kann, wo es aufgehört hat.

**Szenario: Zurückholen**
- **Gegeben** „Altsystem“ ist archiviert
- **Wenn** `mi` es zurückholt
- **Dann** steht es wieder im Umschalter mit allen 3 Karten
- **Und** `tk` bearbeitet und `jb` ist eingeladen wie vorher, die Adresse ist `altsystem`, die nächste neue Karte heißt `altsystem#4`

**Szenario: kein Recht**
- **Gegeben** „Altsystem“ ist aktiv bzw. archiviert
- **Wenn** `tk` es archivieren bzw. zurückholen will
- **Dann** wird er abgewiesen — am aktiven Board mit „Recht fehlt“, am archivierten wie bei einem unbekannten Board — und am Zustand ändert sich nichts

**Szenario: gleichzeitig angelegt**
- **Gegeben** `tk` legt eine Karte auf „Altsystem“ an, während `mi` es archiviert
- **Wenn** beide fertig sind
- **Dann** ist die Karte entweder vor dem Archivieren angelegt (und mit archiviert) oder sie wurde abgewiesen — nie entsteht sie auf einem schon archivierten Board

### US-4

**Kein neuer Leser vergisst das Archiv**

Als Superadmin, der für die Daten der Instanz einsteht, möchte ich, dass jede Abfrage über Boards den Zustand „archiviert“ beachtet oder ausdrücklich begründet, warum nicht, damit ein archiviertes Board nie über eine später gebaute Liste oder einen Bericht wieder auftaucht.

**Szenario: Wächter**
- **Gegeben** alle Lesestellen über Boards beziehen den Aktivfilter aus einer Quelle
- **Wenn** jemand eine neue Abfrage über Boards ohne diesen Filter und ohne Begründung hinzufügt
- **Dann** wird die Prüfung des Baus rot und nennt Datei und Abfrage

### US-5

**Offene Sichten und Agenten bemerken es sofort**

Als `tk`, der „Altsystem“ gerade offen hat, möchte ich nicht weiter auf einem Board arbeiten, das inzwischen archiviert ist.

**Szenario: offener Strom**
- **Gegeben** `tk` hat „Altsystem“ offen, ein Agent hört mit dem Key von `mi` den Strom von „Altsystem“
- **Wenn** `mi` es archiviert
- **Dann** enden beide Ströme innerhalb von 1 s mit „Zugriff beendet“
- **Und** `tk` sieht nach dem Neuladen „Board nicht gefunden“

### US-6

**Archivieren in der Oberfläche, mit Rückfrage und „Rückgängig“**

Als `mi` möchte ich das Board aus „Einrichten · Allgemein“ archivieren und vorher erfahren, was geschieht, damit ich es nicht aus Versehen tue — und es mit einem Klick rückgängig machen können.

**Szenario: Archivieren mit Rückfrage**
- **Gegeben** `mi` hat „Einrichten · Allgemein“ von „Altsystem“ offen
- **Wenn** sie „Board archivieren …“ wählt und die Rückfrage bestätigt
- **Dann** landet sie auf der Startseite mit dem Hinweis „Board „Altsystem“ archiviert.“ und „Rückgängig“
- **Und** der Umschalter nennt „Altsystem“ nicht

**Szenario: Abbrechen**
- **Gegeben** die Rückfrage ist offen
- **Wenn** `mi` abbricht
- **Dann** wird nichts gesendet, und „Altsystem“ bleibt aktiv

**Szenario: Rückgängig**
- **Gegeben** der Hinweis „Board „Altsystem“ archiviert.“ steht
- **Wenn** `mi` „Rückgängig“ wählt
- **Dann** ist „Altsystem“ wieder im Umschalter

### US-7

**Archivierte Boards finden und zurückholen in der Oberfläche**

Als `mi` möchte ich vom Umschalter aus zu den archivierten Boards kommen und eines zurückholen.

**Szenario: Zurückholen auf der Seite**
- **Gegeben** „Altsystem“ ist archiviert
- **Wenn** `mi` im Umschalter „Archivierte Boards (1)“ wählt und bei „Altsystem“ „Zurückholen“
- **Dann** verschwindet die Zeile, ein Hinweis verweist auf `#/board/altsystem`, und dort stehen 3 Karten

**Szenario: nichts archiviert**
- **Gegeben** `tk` verwaltet kein archiviertes Board
- **Wenn** er den Umschalter öffnet
- **Dann** fehlt der Eintrag „Archivierte Boards“

## Funktionale Anforderungen
- Archiviert heißt verborgen: für jeden Weg außer der Archivliste und dem Zurückholen ist ein archiviertes Board wie ein unbekanntes — jeder Weg antwortet byte-gleich (Status, Inhaltstyp, Rumpf) so, wie er für einen unbekannten Slug antwortet, mit dem Code, den dieser Weg für ein unbekanntes Board schon hat (meist 404 `board.nicht-gefunden`; `PUT /api/boards/{slug}/nummernkreis` 404 `board.unbekannt` nach R00100 K3; die Karte `altsystem#1` wie `gibt-es-nicht#1`); auch für Administratoren, den Superadmin und Keys. Kein Weg bekommt für archivierte Boards einen eigenen Code.
- Archivieren und Zurückholen dürfen der Administrator des Boards und der Superadmin, nur mit Sitzung; mit Key 403 `anmeldung.sitzung-erforderlich`.
- Wege: `PUT /api/boards/{slug}/archivierung` (archivieren), `DELETE /api/boards/{slug}/archivierung` (zurückholen), `GET /api/archivierte-boards?seite&proSeite` (Liste, 20 je Seite, höchstens 100); die Boardliste `GET /api/boards?sortierung=zuletzt` trägt das Feld `archivierte` (Zahl).
- Die Wege lesen keinen Körper.
- Wiederholung ist 200 unverändert: kein Ereignis, Zeitpunkt bleibt.
- Archivieren und Zurückholen berühren keine Aufgabe, keinen Platz, kein Recht, keine Nutzung, keinen Timer, keine Reservierung, keinen Nummernkreis und keinen Slug.
- Jedes Archivieren und Zurückholen ist ein Ereignis (`board.archiviert`, `board.zurueckgeholt`) mit Handelndem und Zeit; `board.archiviert` beendet die offenen Ströme des Boards.
- Eine Karte entsteht nie auf einem Board, dessen Archivierung vorher abgeschlossen war.
- Alle Lesestellen über Boards beziehen den Aktivfilter aus einer Quelle; ein Wächter prüft das.

## Nicht-funktionale Anforderungen
- Sicherheit: die Existenz eines archivierten Boards bleibt Nicht-Administratoren verborgen (404 byte-gleich zu unbekannt); `archivierte` ist nur eine Zahl; der Titel erscheint nie im Strom und nie im Protokoll; Titel und Namen in der Oberfläche nur als Text.
- Zustellung: ein offener Strom endet spätestens 1 s nach der Antwort des Archivierens (Budget; im Gate geprüft wird der Mechanismus „Weckruf statt Herzschlag“).
- Benutzerfreundlichkeit: Rückfrage vor dem Archivieren, „Rückgängig“ im Hinweis, Seite vollständig per Tastatur, 360 bis 1280 px, hell und dunkel, Meldungen angesagt.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor bzw. über den API-Treiber; Browser nur für den Kriteriumssatz im Browser und Browser-Eigenes (Rückfrage, Fokus, Hinweis, Umschalter, Darstellung). Archivieren ist kein Hot Path.

### Eine Quelle der Aktivität für Boards, mit Wächter (F0057)

- [ ] Gegeben der Bestand mit Boards, Aufgaben, Rechten und Nutzung, wenn Migration `0035` eingespielt ist und die Lesestellen über `dbo.Board` den Aktivfilter aus `Boardzustand` beziehen, dann sind alle bestehenden Tests grün, ohne dass einer geändert wurde, und `ArchiviertAm`/`ArchiviertVonBenutzerId` sind bei jedem bestehenden Board leer. (Gesamte Suite; Integrationstest der Migration)
- [ ] Gegeben die Quelltexte, wenn `BoardzustandFilterSqlTests` läuft, dann hat jede Abfrage über `dbo.Board` den Filter aus `Boardzustand` oder einen Eintrag mit Grund in der Ausnahmeliste; Positivkontrolle: mindestens 17 gefilterte Fundstellen (gezählt am Stand 1de9d6da: `Sichtbarkeitsfilter` 2 + `RechteRepository` 3 + `BoardRepository` 2 + `PlatzRepository` 5 + `BoardnutzungRepository` 1 + `NummernkreiszuordnungRepository` 3 + `VerwaisteBoardsRepository` 1 = 17, davon bleiben die Ausnahmen mit Grund); eine neue Abfrage ohne Filter und ohne Ausnahme, ein Filter nur im Kommentar, nur im `CASE`, an fremdem Alias oder hinter `OR` auf oberster Ebene → je rot mit Datei und Text. (Architekturtest mit Mutanten)
- [x] Gegeben ein Board, wenn nur `ArchiviertAm` oder nur `ArchiviertVonBenutzerId` gesetzt werden soll, dann weist die Datenbank das ab; beide leer und beide gesetzt sind zulässig. (Integrationstest gegen SQL Server)

### Board über die API archivieren und zurückholen (F0058)

- [x] Gegeben „Altsystem“ mit 3 Karten, wenn ein Administrator es archiviert, dann fehlt es im Umschalter und steht unter den archivierten Boards; zurückgeholt steht es wieder im Umschalter mit allen 3 Karten. (Akzeptanztest über den API-Treiber; Kriteriumssatz von I0085 wörtlich)
- [ ] Gegeben `mi` hat „Altsystem“ archiviert, wenn `mi`, `tk`, `jb`, `ab`, der Superadmin und ein Key von `mi` die Boardliste, die Suche „alt“, `GET /api/boards/altsystem` samt Wegen darunter (Aufgaben, Rechte, Info, Kopien, Nummernkreis), die Karte `altsystem#1` und den Strom von „Altsystem“ aufrufen, dann fehlt „Altsystem“ in Liste und Suche, und jeder Einzelweg antwortet mit demselben Status, Inhaltstyp und Rumpf wie derselbe Weg für den unbekannten Slug `gibt-es-nicht` (die Karte wie `gibt-es-nicht#1`) — der Vergleich je Weg ist das Kriterium, nicht ein fester Code: heute 404 `board.nicht-gefunden`, am Nummernkreis 404 `board.unbekannt` (R00100 K3), an der Karte 404 `aufgabe.nicht-gefunden`; zusätzlich ist jede dieser Antworten 404; `POST /api/aufgaben` auf `altsystem` wird abgewiesen wie bei einem unbekannten Board; `altsystem#2` ist für `tk` über „Bau“ lesbar, ohne „Altsystem“ unter „weitere Boards“. (Akzeptanztest über den API-Treiber; abgetastet über alle Wege unter `/api/boards/{slug}` der API-Beschreibung, nicht über Beispiele)
- [ ] Gegeben „Altsystem“ archiviert, wenn `mi` `GET /api/archivierte-boards` liest, dann nennt die Antwort `slug: altsystem`, `titel: Altsystem`, `archiviertAm` = Zeit der Uhr, `archiviertVon: {kuerzel: mi, name: Mira Imhof}` und `karten: 3` (3 Plätze auf „Altsystem“; `altsystem#2` zählt mit, obwohl es auch auf „Bau“ liegt); der Superadmin sieht dieselbe Zeile; `tk`, `jb` und `ab` bekommen 200 mit leerer Liste; die Boardliste trägt `archivierte: 1` für `mi` und den Superadmin, `archivierte: 0` für `tk`, und nie einen Namen oder Slug eines Archivierten. (Akzeptanztest über den API-Treiber)
- [x] Gegeben 21 archivierte Boards des Superadmin, wenn er Seite 1 und Seite 2 liest, dann 20 Zeilen mit `weiter` und 1 Zeile ohne `weiter`; `proSeite=101` liefert höchstens 100; `proSeite=0`, `-1` und `x` → 400 `anfrage.ungueltig`. (Test des Interactors; Akzeptanztest für die Codes)
- [ ] Gegeben `mi` hat „Altsystem“ archiviert und wieder zurückgeholt, wenn danach gelesen wird, dann stehen alle 3 Karten auf „Altsystem“ in denselben Spalten, `tk` hat weiter „bearbeiten“ und `jb` „eingeladen“ mit unverändertem „Seit“, der Slug ist `altsystem`, die Kennung des eigenen Kreises `altsystem`, die nächste neue Aufgabe heißt `altsystem#4` (3 vergebene + 1), „Altsystem“ steht bei `mi` wieder unter „zuletzt benutzt“, und die Archivliste ist leer. (Akzeptanztest über den API-Treiber; Tabellenvergleich vorher/nachher im Test des Interactors)
- [x] Gegeben „Altsystem“ archiviert bzw. aktiv, wenn `mi` noch einmal archiviert bzw. zurückholt, dann 200 mit demselben Rumpf wie zuvor, kein neues Ereignis, kein Weckruf, `archiviertAm` unverändert. (Test des Interactors mit aufzeichnendem Verteiler; Akzeptanztest für den Rumpf)
- [ ] Gegeben „Altsystem“ aktiv, wenn archiviert wird, dann gilt diese Rechte-Matrix für `PUT …/archivierung`: `mi` → 200; Superadmin ohne Recht → 200; `tk`, `jb` → 403 `recht.fehlt`; `ab` und unbekannter Slug → 404 byte-gleich; ohne Sitzung → 401 `anmeldung.erforderlich`; Key von `mi`, auch mit Cookie daneben → 403 `anmeldung.sitzung-erforderlich`. Gegeben „Altsystem“ archiviert, gilt für `DELETE …/archivierung`: `mi`, Superadmin → 200; `tk`, `jb`, `ab` und unbekannter Slug → 404 byte-gleich (nie 403); 401 und Key wie oben. Für `GET /api/archivierte-boards`: 401 ohne Sitzung, 403 `anmeldung.sitzung-erforderlich` mit Key. In jedem abgewiesenen Fall bleibt der Zustand. (Akzeptanztest über den API-Treiber, alle Zeilen)
- [x] Gegeben die Sitzung von `mi` bzw. `tk`, wenn `PUT` und `DELETE` mit 64 KiB `text/plain` und kaputtem JSON gesendet werden, einmal mit `Content-Length` und einmal chunked, dann antwortet `mi` je 200 mit Wirkung und `tk` 403 — nie 413, 415 oder 400. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben `tk` legt eine Karte auf „Altsystem“ an und `mi` archiviert gleichzeitig, wenn das Anlegen die Boardzeile zuerst liest und hält, dann wartet das Archivieren, die Karte entsteht und die Archivliste nennt `karten: 4`; wenn das Archivieren zuerst hält, dann wartet das Anlegen und wird danach abgewiesen wie bei einem unbekannten Board, es entsteht weder Karte noch Platz, und der Nummernkreis bleibt bei 3. (Integrationstest gegen SQL Server, deterministisch über Haken in beiden Reihenfolgen, nicht über Threads mit Barrier)
- [x] Gegeben `mi` archiviert und der Superadmin holt gleichzeitig zurück, wenn beide durch sind, dann gilt der Zustand des zuletzt ausgeführten, und die Historie nennt beide Ereignisse in Reihenfolge; ein zwischen Aufruf und Sperre entzogenes Administratorrecht führt zu 403 bzw. 404. (Integrationstest gegen SQL Server über Haken)
- [ ] Gegeben `mi` archiviert und holt zurück, wenn die Historie des Boards gelesen wird, dann steht dort genau ein `board.archiviert` und ein `board.zurueckgeholt` mit `mi` als Handelnder und der Zeit der Uhr, ohne alten oder neuen Wert. (Integrationstest gegen SQL Server)
- [ ] Gegeben offene Ströme von `mi`, `tk`, dem Superadmin und einem Key von `mi` auf „Altsystem“ und von `tk` auf „Bau“, der Takt des Herzschlags auf 10 min gestellt, wenn `mi` „Altsystem“ archiviert, dann bekommen die Ströme auf „Altsystem“ je den Schlussrahmen `zugriff.beendet` und enden spätestens 1 s nach der Antwort des `PUT`; der Strom auf „Bau“ bleibt offen ohne Rahmen; die Meldung `board.archiviert` trägt genau `id`, `art`, `board`, `zeit`; Kontrollprobe: ohne Weckruf endet der Strom nicht vor dem Herzschlag. (Integrationstest gegen das echte Programm, ereignisgenau gewartet; Felderliste als Test ohne Datenbank)
- [x] Gegeben `mi` archiviert ein Board mit dem Titel „Markenwort-7Q“ bzw. wird abgewiesen, wenn das Protokoll gelesen wird, dann stehen dort `board.archiviert`, `board.zurueckgeholt` bzw. `board.archivieren-abgewiesen` mit Board-Kennung und Grund, aber nirgends „Markenwort-7Q“. (Integrationstest mit Protokolldatei)

### Archivieren, Archivliste und Zurückholen in der Oberfläche (F0059)

- [x] Gegeben `mi` hat „Einrichten · Allgemein“ von „Altsystem“ mit 3 Karten offen, wenn sie archiviert, die Archivseite öffnet und zurückholt, dann fehlt „Altsystem“ nach dem Archivieren im Umschalter, steht auf „Archivierte Boards“ mit „3 Karten“, und nach dem Zurückholen zeigt `#/board/altsystem` alle 3 Karten. (Browser-Test — Kriteriumssatz im Browser)
- [x] Gegeben die Rückfrage zum Archivieren ist offen, wenn `mi` abbricht oder Escape drückt, dann wird keine Anfrage gesendet (gezählt) und der Fokus steht wieder auf „Board archivieren …“; bestätigt sie, wird genau eine Anfrage gesendet, auch bei Doppelklick. (Browser-Test mit verzögertem Fake)
- [x] Gegeben der Hinweis „Board „Altsystem“ archiviert.“ steht, wenn `mi` „Rückgängig“ wählt, dann ist „Altsystem“ wieder im Umschalter, und der Hinweis meldet „wieder da“. (Browser-Test)
- [x] Gegeben die Seite „Archivierte Boards“, wenn `mi` bei „Altsystem“ zweimal schnell „Zurückholen“ klickt, dann wird genau eine Anfrage gesendet, die Zeile zeigt bis zur Antwort „wird zurückgeholt“ und verschwindet danach; antwortet der Weg 404, verschwindet sie mit „nicht mehr im Archiv“; 5xx und Netzfehler lassen sie mit Meldung und „Erneut versuchen“ stehen. (Browser-Test mit verzögertem Fake; abgetastet über alle Fehlercodes der API-Beschreibung der Wege)
- [x] Gegeben die Seite „Archivierte Boards“, wenn die Antwort verzögert kommt, leer ist oder 21 Einträge hat, dann zeigt sie „lädt“ (nie „leer“), „Kein archiviertes Board.“ bzw. 20 Zeilen und „Mehr laden“, das die 21. nachlädt; Neuladen an jeder Position führt zur selben Seite. (Browser-Test mit verzögertem Fake)
- [ ] Gegeben `archivierte: 1` für `mi` und `0` für `tk`, wenn beide den Umschalter öffnen, dann steht bei `mi` als letzte Zeile „Archivierte Boards (1)“, per Pfeiltasten erreichbar, und führt zu `#/archiv`; bei `tk` fehlt sie; „Board archivieren …“ auf „Allgemein“ fehlt für `tk` und `jb`. (Browser-Test)
- [x] Gegeben `tk` hat „Altsystem“ offen, wenn `mi` es archiviert, dann zeigt `tk`s Sicht „Board nicht gefunden“ mit Weg zur Startseite, ohne Fehler in der Konsole, auch nach Neuladen. (Browser-Test, zwei Kontexte)
- [x] Gegeben ein Board mit dem Titel `<img src=x onerror="window.__x=1">`, wenn Rückfrage, Hinweis und Archivseite ihn zeigen, dann erscheint er überall als Text, und `window.__x` bleibt undefiniert. (Browser-Test)
- [x] Gegeben ein Fenster von 360 px, wenn `mi` nur per Tastatur archiviert, die Archivseite öffnet und zurückholt, dann gelingt das ohne waagerechtes Scrollen, Hinweise werden angesagt, und der Fokus steht nie auf `BODY`. (Browser-Test)

## Betroffene Verzeichnisstruktur
Server: Migration `Source/KanbanE.BL/Migrationen/0035_board_archiviert.sql`; `Source/KanbanE.BL/Boards/Boardzustand.cs` (neu); Topic `Source/KanbanE.BL/Boards/Archivierung/` (Interactors); `BoardRepository`, `Rechte/Sichtbarkeitsfilter.cs`, `Rechte/RechteRepository.cs`, `Platzierung/PlatzRepository.cs`, `Nutzung/BoardnutzungRepository.cs`, `Nummernkreiszuordnung/NummernkreiszuordnungRepository.cs`, `Benutzerverwaltung/VerwaisteBoardsRepository.cs`, `EreignisRepository`, `Strommeldung`; Adapter `Source/KanbanE.Web/Boards/Archivierungsendpunkt.cs`; Architekturtests `Source/KanbanE.BL.Tests/Architektur/`. Browser: `Source/KanbanE.Web/wwwroot/archiv.js`/`.css` (neu), `board-allgemein.js`, Umschalter, Router, `strom.js`/`board-sicht.js`. Akzeptanztests in `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/`.

## Technische Überlegungen

### Ablauf
1. **Archivieren / Zurückholen** (eine Transaktion)
   - 1.1 Benutzer prüfen (aktiv); Boardzeile nach Slug sperren (`UPDLOCK, ROWLOCK`, ohne Aktivfilter) und Zustand lesen.
   - 1.2 In der Sperre: unbekannt, gelöscht, nicht sichtbar oder archiviert ohne Administratorrecht → `BoardUnbekannt`; aktiv mit Stufe unter Administrator → `KeinRecht`.
   - 1.3 Gleicher Zustand → `Unveraendert` ohne Schreiben.
   - 1.4 Spalten setzen bzw. leeren, Ereignis anhängen, Commit; nach dem Commit Weckruf (nur `board.archiviert`).
2. **Strom**: Weckruf `board.archiviert` löst die Sichtprüfung sofort aus → `zugriff.beendet`.
3. **Aufgabe anlegen**: Boardzeile mit `HOLDLOCK` lesen (gemeinsame Sperre).
4. **Oberfläche**: „Allgemein“ → Rückfrage → `PUT` → `#/` mit Hinweis und „Rückgängig“; Umschalter → `#/archiv` → Liste → `DELETE` je Zeile.

### Grobentwurf

**Vorplanung** (Bubbles B1065–B1081 der WBS; welche es am Ende werden, entscheidet der entwickler).

Reihenfolge:
- F0057: B1065 → B1066 (rot) → B1067 (B1066 grün).
- F0058: B1068 (rot) → parallel B1069, B1070, B1071 → B1072, B1073, B1074 (nach B1070), B1075 (nach B1069) → B1076 → B1068 (grün).
- F0059 (nach freigegebenem Artboard): B1077 (rot) → B1078 → B1079 → B1080 → B1081 → B1077 (grün); B1081 hängt nur am Wortlaut und kann mit F0058 beginnen.

| Bubble | Eingabe → Ausgabe |
|---|---|
| B1065 Migration `0035` | Migrationsdatei → zwei Spalten, Fremdschlüssel, Prüfregel |
| B1066 Wächtertest | Quelltexte + Ausnahmeliste → Befundliste |
| B1067 `Boardzustand` an 17 Lesestellen | Alias → SQL-Prädikat |
| B1068 Testfall „archivieren und zurückholen“ | Testsprache → Befund |
| B1069 Sperren, setzen, aufheben | Slug ↔ Zustand unter Sperre; Board + Benutzer + Zeit → Zeile |
| B1070 Ereignisse und Strommeldung | Board + Handelnder + Zeit → `BoardEreignis`; Art → Felder |
| B1071 Archivierte lesen | Benutzer + Seite → `ArchivierteSeite`; Benutzer → Anzahl |
| B1072 `BoardArchivieren`, `BoardZurueckholen` | Benutzer + Slug → Ergebnis |
| B1073 `ArchivierteBoardsLesen`, Feld `archivierte` | Benutzer + Seite → Seite; Benutzer → Liste + Anzahl |
| B1074 Strom endet | Weckruf → Sichtprüfung → Schlussrahmen |
| B1075 Gemeinsame Sperre beim Anlegen | Anlegen ∥ Archivieren → eine gültige Reihenfolge |
| B1076 Endpunkte | HTTP → Interactor → JSON bzw. Fehlercode |
| B1077 Testfall im Browser | drei Schritte → Befund |
| B1078 „Board archivieren …“ | Wahl → Rückfrage → `PUT` → Hinweis |
| B1079 Seite `#/archiv` | Route → Liste; „Zurückholen“ → `DELETE` |
| B1080 Eintrag im Umschalter | `archivierte` → Eintrag ja/nein |
| B1081 Offene Boardsicht | Schlussrahmen → Neuladen → Meldung |

- `BoardArchivieren`, `BoardZurueckholen`, `ArchivierteBoardsLesen` (Interactors, Integration) — Ausgänge `Archiviert`, `Unveraendert`, `BoardUnbekannt`, `KeinRecht` bzw. `Zurueckgeholt`, ….
- `Boardzustand` (Operation) — `Aktiv(alias)`, `Archiviert(alias)`.
- `Archivierungsendpunkt` (dünner Adapter) — Sitzung, kein Körper, Antwort.

Artboard: noch keines. Vor F0059 zeichnet der gestalter die Seite „Archivierte Boards“, die Zeile in `Dokumentation/Wireframes/D0008.dc.html` („Allgemein“) und den Eintrag in `D0007.dc.html` (Umschalter); Freigabe product-owner. Die Wortlaute in A00117 und hier sind Vorschläge.

Quellen: [ADR-0069](../Dokumentation/ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md), [A00116](../Dokumentation/Architektur/A00116-board-archivieren.md), [A00117](../Dokumentation/Architektur/A00117-archiv-seite-der-oberflaeche.md), [A00024](../Dokumentation/Architektur/A00024-boards.md), [A00015](../Dokumentation/Architektur/A00015-rechte.md), [A00081](../Dokumentation/Architektur/A00081-ereignisstrom-endpunkt.md).

### Änderungen an bestehenden Klassen
- 17 Lesestellen: `GeloeschtAm IS NULL` → `Boardzustand.Aktiv(alias)`, Ausnahmen mit Grund.
- `PlatzRepository.LiesErsteSpalte`/`LiesGewaehlteSpalte`: `WITH (HOLDLOCK)` auf `dbo.Board`.
- `Sichtbarkeitsfilter`: `QuelleArchivierteVerwaltbar`, `ArchiviertBIstVerwaltbar`.
- `EreignisRepository`, `Strommeldung`, Strom-Endpunkt: neue Arten, Weckruf löst Sichtprüfung aus.
- Boardliste: Feld `archivierte`.
- `board-allgemein.js`, Umschalter, Router: Zeile, Eintrag, Route `#/archiv`.

## Tests
Nach Skill `test-pyramide`; jeder neue Test war einmal rot (vorher-Stand oder Mutant).

**Unit:** `Boardzustand`-Texte; Felderliste der Strommeldung; Wächter mit Mutanten.

**Integration:** Migration; Repository-Operationen; Interactors in-process gegen SQL Server (Uhr gestellt, aufzeichnender Verteiler, Haken für Sperre und Gleichzeitigkeit); Strom gegen das echte Programm mit gestelltem Herzschlag; Protokoll.

**E2E:** Kriteriumssatz im Browser; Rückfrage, „Rückgängig“, Archivseite, Umschalter, offene Sicht, Darstellung als Text, Tastatur und 360 px — mit verzögert antwortendem Fake.

## Abhängigkeiten
- Abhängig von: I0049 (Boards anlegen, grün), I0050/I0051 (Liste, Umschalter, grün), I0087 (Rechte, grün), I0070 (Ereignisstrom, grün), I0083/F0049 („Einrichten · Allgemein“, grün, auf `main`).
- Vor dem Bau von F0059: Artboards (gestalter, Freigabe product-owner).
- Blockiert: I0086 (Board löschen) erbt `Boardzustand` und den Wächter.

## Offene Fragen
- keine an den Betreiber; die sechs Fragen aus ADR-0069 liegen beim product-owner, bis zur Antwort gilt die Empfehlung (nur Administratoren und Superadmin sehen und holen zurück; kein Nachlesen ohne Zurückholen; keine Vorlage; kein Key; kein Grund im Schlussrahmen; Wortlaut „archiviert“, Seite „Archivierte Boards“).

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute bleibt ein abgeschlossenes Board für immer im Umschalter, in der Suche und bei den Agenten; wer aufräumen will, kann es nur stehen lassen oder (später, I0086) löschen und damit Karten und Historie aus der Sicht nehmen. Wenn Archivieren das Board über eine einzige Quelle der Aktivität für jeden Weg verbirgt, dann verschwindet es aus Umschalter, Suche, Strom und Key-Wegen in einem Zug, und ein Wächter verhindert, dass eine spätere Liste es wieder zeigt. Weil Archivieren nichts an Karten, Rechten, Nummern und Adresse ändert und das Zurückholen nur die Marke entfernt, steht das Board danach genau so wieder da — der Schritt ist billig und umkehrbar, und die Historie zeigt, wer es wann archiviert hat.

## Missing-Docs
- Glossareintrag „archiviert (Board)“ (fachspezialist).

## Notizen
- **Bestand geprüft** (Stand `karte/85` 1de9d6da): 17 Lesestellen `GeloeschtAm IS NULL` über `dbo.Board` (die übrigen Treffer betreffen `dbo.Benutzer`, z. B. `TeilaufgabenRepository`, `KommentarRepository`); kein Feld `archivierte`, keine Route `#/archiv`, keine Spalte `ArchiviertAm`; höchste Migration 0034; `board-allgemein.js` liegt auf `main`; kein Artboard zur Archivierung in `D0007`/`D0008`.
- **Optionen** (Entscheidung in ADR-0069): nur lesbar statt verborgen (verworfen: jeder Schreibweg bräuchte eine Prüfung, Umschalter zeigte es doch), `GeloeschtAm` wiederverwenden (verworfen: vermengt Löschen und Archivieren), eigene Tabelle (verworfen: 17 Anti-Joins); Oberfläche als Abschnitt im Umschalter oder Reiter unter „Einrichten“ (verworfen: sprengt den Combobox-Vertrag bzw. gehört einem Board).
- **Präzisiert 2026-12-09 (Bau Karte #85)**: Funktionale Anforderung „Archiviert heißt verborgen“ und das Kriterium zur Verbergung nannten 404 `board.nicht-gefunden` für alle Wege; `PUT /api/boards/{slug}/nummernkreis` antwortet für unbekannte Boards aber 404 `board.unbekannt` (R00100 K3), die Karte 404 `aufgabe.nicht-gefunden`. Absicht von ADR-0069 ist „wie unbekannt“; ein fester Code hätte das Archiv am Nummernkreis von einem unbekannten Board unterscheidbar gemacht. Jetzt gilt der byte-gleiche Vergleich je Weg mit dem unbekannten Slug, zusätzlich Status 404 — strenger als vorher, nicht weicher.
- **Benannte Schwäche** (ADR-0069 Entscheidung 5): Ändern, Kommentieren, Teilaufgaben, Zuständige, Signale und Fortschritt sind nicht gegen das Archivieren serialisiert; Fenster eine Transaktion, kein Leck.
