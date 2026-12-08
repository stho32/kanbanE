---
id: R00105
status: Neu
datum: 2026-12-08
---

# R00105: Board duplizieren

## Beschreibung

Wer ein Board administriert (oder der Superadmin), legt daraus ein neues Board mit derselben Struktur an: dieselben aktiven Spalten in derselben Reihenfolge, derselbe Info-Text und dieselbe Einstellung „Transkripte erfassen“ — ohne Aufgaben, ohne die Rechte anderer, ohne Verlauf, mit eigenem Nummernkreis ab 1 und dem Aufrufer als einzigem Administrator. So wird eine Boardvorlage ein gewöhnliches Board, das man dupliziert; das Original bleibt unberührt.

Zahlt ein auf: [Vision](R00000-vision.md) — Ziel 2 (Rechte je Board) und Zielgruppe „Board-Administratoren richten ihre Boards selbst ein“; Auftrag „Duplizieren kopiert die Struktur ohne Aufgaben … eine Boardvorlage ist ein gewöhnliches Board, das man dupliziert. Wer dupliziert, ist Administrator der Kopie; Rechte anderer werden nicht kopiert.“

**Umfang heute**: Spalten, Info-Text und „Transkripte erfassen“ — das sind die Teile eines Boards, die gebaut sind. Spalteneinstellungen (I0076), Klassen (I0077), Bindung (I0078), Termine (I0079), „Rechnen ab“/„Erledigt heißt“ (I0080), Fever-Einstellungen (I0081) und Berichtsfilter (I0137, I0149) kommen mit ihrer eigenen Interaction in die Kopie; jede trägt dafür das Kriterium „Kopie trägt die Einstellung“, und ein Wächter macht den Bau rot, wenn ein neuer Board-Teil keinen Eintrag hat (ADR-0066, Definition of Done).

Nicht Umfang: Duplizieren mit API-Key; Übernahme der Zuordnung der Vorlage zu einem globalen Nummernkreis; ein automatisch erzeugter freier Titel („(Kopie 2)“) bei belegter Adresse.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

## User Stories

Ausgangslage aller Szenarien: Board `vorlage-projekt` „Vorlage Projekt“ mit den Spalten „Eingang“, „Arbeit“, „Fertig“, Info-Text „Regeln“, „Transkripte erfassen: aus“, den Aufgaben `vorlage-projekt#1` bis `#5`. Rechte: `mi` Mira Imhof (Administratorin), `tk` Tom Kraus (bearbeiten), `jb` Jonas Bauer (eingeladen); `ab` Anna Berg hat kein Recht auf „Vorlage Projekt“; dazu der Superadmin ohne eigenes Recht. Der Dialog heißt „Board duplizieren“ (Gestalt: Artboard, siehe Technische Überlegungen).

### US-1

**Neues Projekt aus der Vorlage**

Als `mi`, die für jedes neue Projekt dieselben Spalten und Arbeitsregeln braucht, möchte ich „Vorlage Projekt“ als „Projekt Alpha“ duplizieren, damit das neue Projekt sofort mit der vertrauten Struktur startet — ohne fremde Aufgaben und ohne die Rechte der Vorlage.

**Szenario: Duplizieren**
- **Gegeben** „Vorlage Projekt“ wie oben
- **Wenn** `mi` es als „Projekt Alpha“ dupliziert
- **Dann** gibt es das Board `projekt-alpha` „Projekt Alpha“ mit genau „Eingang“, „Arbeit“, „Fertig“ in dieser Reihenfolge, Info-Text „Regeln“ und „Transkripte erfassen: aus“
- **Und** es hat keine Aufgabe, `mi` ist dort einzige Administratorin, `tk` und `jb` haben kein Recht darauf
- **Und** die erste neue Aufgabe darauf heißt `projekt-alpha#1`

**Szenario: Original unberührt**
- **Gegeben** „Vorlage Projekt“ wie oben
- **Wenn** `mi` es als „Projekt Alpha“ dupliziert
- **Dann** hat „Vorlage Projekt“ weiter dieselben Spalten, Aufgaben, Rechte, denselben Info-Text und keinen neuen Eintrag in seiner Historie

### US-2

**Nur ein Administrator darf duplizieren**

Als `mi`, die ihre Vorlage pflegt, möchte ich, dass nur Administratoren eines Boards es duplizieren können, damit niemand ohne Recht eine Kopie meiner Einstellungen anlegt.

**Szenario: Eingeladen**
- **Gegeben** `jb` ist auf „Vorlage Projekt“ eingeladen
- **Wenn** er es als „Projekt Beta“ dupliziert
- **Dann** wird er abgewiesen (403 `recht.fehlt`), es entsteht kein Board, und `jb` ist auf „Vorlage Projekt“ weiter nur eingeladen

**Szenario: Fremdes Board**
- **Gegeben** `ab` hat kein Recht auf „Vorlage Projekt“
- **Wenn** sie es duplizieren will
- **Dann** erhält sie dieselbe Antwort wie für ein Board, das es nicht gibt (404), und es entsteht kein Board

**Szenario: Programm mit Key**
- **Gegeben** ein Programm arbeitet mit dem API-Key von `mi`
- **Wenn** es „Vorlage Projekt“ duplizieren will
- **Dann** wird es abgewiesen (403 `anmeldung.sitzung-erforderlich`), und es entsteht kein Board

### US-3

**Titel und Adresse wie beim Anlegen**

Als `mi` möchte ich für die Kopie dieselben Regeln für Titel und Adresse haben wie beim Anlegen eines Boards, damit ich nicht zwei Regelwerke lernen muss und keine Adresse doppelt vergeben wird.

**Szenario: Adresse belegt**
- **Gegeben** es gibt schon ein Board `projekt-alpha`
- **Wenn** `mi` „Vorlage Projekt“ als „Projekt Alpha“ dupliziert
- **Dann** wird sie abgewiesen (409 `board.adresse-vergeben`), und es entsteht kein Board und kein Nummernkreis

**Szenario: Ungültiger Titel**
- **Gegeben** „Vorlage Projekt“ wie oben
- **Wenn** `mi` es mit dem Titel „🚀“ dupliziert
- **Dann** wird sie mit demselben Grund wie beim Anlegen abgewiesen (400 `board.titel-ohne-adresse`)

### US-4

**Ganz oder gar nicht, auch wenn gleichzeitig geändert wird**

Als `mi` möchte ich, dass eine Kopie entweder vollständig entsteht oder gar nicht und nie Spalten von zwei verschiedenen Ständen der Vorlage trägt, damit ich mich auf eine Kopie verlassen kann.

**Szenario: Fehler mittendrin**
- **Gegeben** das Kopieren des Info-Texts scheitert
- **Wenn** `mi` „Vorlage Projekt“ als „Projekt Alpha“ dupliziert
- **Dann** gibt es kein Board `projekt-alpha`, keinen Kreis `projekt-alpha`, keine Spalte und kein Recht dazu, und ein zweiter Versuch mit demselben Titel gelingt

### US-5

**Im Dialog duplizieren**

Als `mi` möchte ich das geöffnete Board aus dem Umschalter heraus duplizieren und dabei sehen, was übernommen wird und was nicht, damit ich ohne Nachschlagen eine passende Kopie anlege.

**Szenario: Vorschlag bestätigen**
- **Gegeben** `mi` hat „Vorlage Projekt“ geöffnet
- **Wenn** sie im Umschalter „Duplizieren …“ wählt und den vorgeschlagenen Titel „Vorlage Projekt (Kopie)“ bestätigt
- **Dann** ist das neue Board `vorlage-projekt-kopie` geöffnet, mit „Eingang“, „Arbeit“, „Fertig“ und ohne Karten

**Szenario: Adresse belegt**
- **Gegeben** `vorlage-projekt-kopie` gibt es schon
- **Wenn** `mi` den Vorschlag „Vorlage Projekt (Kopie)“ bestätigt
- **Dann** bleibt der Dialog offen, ihre Eingabe und der Fokus stehen im Feld, und eine Meldung nennt die belegte Adresse `vorlage-projekt-kopie`

**Szenario: Aus der Einrichtung**
- **Gegeben** `mi` hat „Einrichten · Allgemein“ von „Vorlage Projekt“ geöffnet
- **Wenn** sie „Board duplizieren …“ wählt
- **Dann** öffnet sich derselbe Dialog

### US-6

**Dialog für jeden bedienbar**

Als `mi`, die mit der Tastatur an einem schmalen Bildschirm arbeitet, möchte ich den Dialog ohne Maus und ohne waagerechtes Scrollen bedienen, damit das Duplizieren überall gelingt.

**Szenario: Tastatur bei 320 px**
- **Gegeben** ein Fenster von 320 px Breite
- **Wenn** `mi` den Dialog nur per Tastatur öffnet, den Titel ändert und bestätigt
- **Dann** gelingt das ohne waagerechtes Scrollen, und der Fokus steht danach im neuen Board, nie auf `BODY`

## Funktionale Anforderungen
- Die Kopie trägt die aktiven Spalten der Vorlage (Name, Reihenfolge), den Info-Text und einen gesetzten Wert „Transkripte erfassen“; nichts davon ist mit der Vorlage verknüpft.
- Die Kopie trägt nie Aufgaben, Plätze, Rechte anderer, Nutzungsdaten, Historie, entfernte Spalten oder die Zuordnung der Vorlage zu einem globalen Nummernkreis.
- Die Kopie bekommt einen eigenen Nummernkreis mit der Kennung ihres Slugs ab 1; der Aufrufer ist ihr einziger Administrator.
- Duplizieren darf, wer Administrator der Vorlage ist, und der Superadmin, nur mit Sitzung; wer sie sieht, aber nicht Administrator ist, bekommt 403 `recht.fehlt`; wer sie nicht sieht, bekommt dieselbe Antwort wie für ein unbekanntes Board (404).
- Titel und Adresse folgen der Regel des Anlegens; die Adresse wird aus dem Titel abgeleitet; eine belegte Adresse wird abgewiesen.
- Duplizieren ist eine Transaktion: entweder entsteht die ganze Kopie oder nichts; die Kopie trägt einen Stand der Vorlage aus einem Guss.
- In der Historie der Kopie steht genau ein Ereignis `board.dupliziert` mit Titel und Vorlage; die Vorlage bekommt kein Ereignis.
- Jede Tabelle eines Board-Teils ist in `Boardteile` als kopiert oder nicht kopiert (mit Grund) eingetragen; fehlt ein Eintrag, wird der Bau rot.

## Nicht-funktionale Anforderungen
- Performance: Duplizieren einer Vorlage mit 100 Spalten unter 1 s (Messung, nicht Gate; 100 ist Annahme, bis I0075 die Obergrenze festlegt); je Board-Teil eine Anweisung, unabhängig von der Zahl der Zeilen.
- Sicherheit: Körper höchstens 2 KiB (2048 Byte), größer → 413 vor dem Puffern, mit und ohne `Content-Length`; nur Sitzung; der Titel erscheint nirgends im Protokoll und im Strom; die Oberfläche setzt Titel nur als Text.
- Benutzerfreundlichkeit: Dialog vollständig per Tastatur, 320 bis 1280 px, Meldungen angesagt.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor bzw. über den API-Treiber; Browser nur für den Kriteriumssatz im Browser und Browser-Eigenes (Fokus, Tastatur, Darstellung als Text). Hot Path ist das Duplizieren nicht.

### Board über die API duplizieren (F0050)

- [ ] Gegeben „Vorlage Projekt“ mit drei Spalten, Info-Text, „Transkripte erfassen: aus“, 5 Aufgaben und zwei weiteren Berechtigten, wenn `mi` es dupliziert, dann hat die Kopie dieselben drei Spalten in derselben Reihenfolge, denselben Info-Text und Transkriptwert, keine Aufgabe, `mi` als einzigen Administrator, keine anderen Rechte und einen eigenen Nummernkreis ab 1, und das Original bleibt unverändert. (Akzeptanztest über den API-Treiber; Kriteriumssatz von I0084)
- [ ] Gegeben „Vorlage Projekt“, wenn `mi` es als „Projekt Alpha“ dupliziert, dann antwortet der Weg mit 201, `Location: /api/boards/projekt-alpha` und denselben Feldern wie das Anlegen eines Boards plus `vorlage: "vorlage-projekt"`; die Rechteliste der Kopie enthält genau eine Zeile (`mi`, Administrator); die erste neue Aufgabe heißt `projekt-alpha#1` (Kreis `projekt-alpha`, 0 vergeben + 1). (Akzeptanztest über den API-Treiber)
- [ ] Gegeben „Vorlage Projekt“ und sein Lesen samt Spalten, Aufgaben, Rechten, Info und Historie vor dem Duplizieren, wenn `mi` es dupliziert, dann ist dasselbe Lesen danach byte-gleich, und die Historie der Vorlage hat keinen neuen Eintrag. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben die Vorlage hat zusätzlich die entfernte Spalte „Alt“ zwischen „Arbeit“ und „Fertig“ (heute nur in der Testwelt herstellbar, über die API ab I0075), wenn `mi` sie dupliziert, dann hat die Kopie genau „Eingang“, „Arbeit“, „Fertig“, und die Abbildung der Spalten kennt „Alt“ nicht. (Integrationstest gegen SQL Server)
- [ ] Gegeben die Vorlage hat keinen Info-Text und keinen gesetzten Wert „Transkripte erfassen“, wenn `mi` sie dupliziert, dann hat die Kopie keinen Info-Text, und „Transkripte erfassen“ folgt dort der Vorgabe der Instanz. (Integrationstest gegen SQL Server)
- [ ] Gegeben „Vorlage Projekt“, wenn dupliziert wird, dann gilt diese Rechte-Matrix: `mi` (Administratorin) und der Superadmin ohne Recht → 201, und der Aufrufer ist einziger Administrator der Kopie; `tk` (bearbeiten) und `jb` (eingeladen) → 403 `recht.fehlt`; `ab` (kein Recht) → 404 `board.nicht-gefunden` mit demselben Rumpf wie ein unbekannter Slug; ohne Sitzung → 401 `anmeldung.erforderlich`; API-Key von `mi`, auch mit Cookie daneben → 403 `anmeldung.sitzung-erforderlich`; in jedem abgewiesenen Fall entsteht kein Board. (Akzeptanztest über den API-Treiber, alle Zeilen)
- [ ] Gegeben die Sitzung von `mi`, wenn der Titel „ “ (nur Leerzeichen), 101 Codepunkte, „🚀“ oder „Projekt⏎Alpha“ (mit Zeilenumbruch) ist, dann 400 `board.titel-leer`, `board.titel-zu-lang`, `board.titel-ohne-adresse` bzw. `board.titel-ungueltig`, und es entsteht kein Board; 100 Codepunkte → 201; „ Projekt Alpha “ wird als „Projekt Alpha“ gespeichert. (Test des Interactors; Akzeptanztest für die Abbildung auf die Codes)
- [ ] Gegeben es gibt `projekt-alpha` schon, wenn `mi` „Vorlage Projekt“ als „Projekt Alpha“ dupliziert, dann 409 `board.adresse-vergeben`, und es entstehen weder Board noch Kreis noch Spalte; zweimal hintereinander mit demselben neuen Titel → erst 201, dann 409. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben die Sitzung von `mi`, wenn sie einen Körper von 2049 Byte (2 KiB + 1) mit `Content-Length` bzw. chunked sendet, dann je 413 `anfrage.zu-gross`; ein gültiger Körper von genau 2048 Byte (mit Leerraum aufgefüllt) → 201; ein Titel „a“ + 99 × „🚀“ (100 Codepunkte) als `\uXXXX`-Paare kodiert ist 12 + 1 + 99 × 12 = 1201 Byte lang und wird angenommen; anderer Inhaltstyp → 415 `anfrage.kein-json`; `{}` und `{"titel":5}` → 400 `anfrage.ungueltig`; in keinem dieser Fälle entsteht ein Board. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben das Kopieren des Info-Texts scheitert (Haken im Test), wenn `mi` „Vorlage Projekt“ als „Projekt Alpha“ dupliziert, dann gibt es in keiner Tabelle eine Zeile der Kopie (Board, Kreis, Spalte, Recht, Ereignis), und ein zweiter Versuch mit „Projekt Alpha“ gelingt. (Integrationstest gegen SQL Server)
- [ ] Gegeben `mi` dupliziert und hält die Sperre der Vorlage (Haken nach dem Spaltenschritt), wenn der Superadmin gleichzeitig „Vorlage Projekt“ einem globalen Nummernkreis zuordnet (ein Schreiber, der die Boardzeile sperrt), dann wartet die Zuordnung bis zum Ende des Duplizierens, danach ist sie gesetzt, die Kopie hat trotzdem ihren eigenen Kreis `projekt-alpha`, und ein Leser der Vorlage bekommt seine Antwort ohne zu warten; ein zwischen Aufruf und Sperre ganz entzogenes Recht des Aufrufers führt zu 404, eine gelöschte Vorlage ebenso; ein zwischen Aufruf und Sperre auf „eingeladen“ herabgestuftes Administratorrecht führt zu 403 `recht.fehlt`; in keinem dieser Fälle entsteht ein Board. (Integrationstest gegen SQL Server, deterministisch über den Haken, nicht über Threads mit Barrier)
- [ ] Gegeben `mi` dupliziert als „Projekt Alpha“, wenn die Historie der Kopie gelesen wird, dann steht dort genau ein Ereignis `board.dupliziert` mit Titel „Projekt Alpha“, der Vorlage (per Id), `mi` als Handelnde und der Zeit der Uhr; offene Ströme der Vorlage bekommen nichts. (Integrationstest gegen SQL Server)
- [ ] Gegeben die migrierte Datenbank, wenn der Schemawächter läuft, dann steht jede Tabelle mit `BoardId` oder Fremdschlüssel auf `dbo.Board` in `Boardteile` als kopiert oder nicht kopiert mit Grund; eine zusätzliche Tabelle `BoardProbe(BoardId)` ohne Eintrag → rot mit Tabellenname; eine zusätzliche Spalte an `dbo.Spalte`, die der Spaltenschritt nicht kopiert und nicht ausdrücklich ersetzt → rot. (Integrationstest gegen die Testdatenbank, Mutanten im Test)
- [ ] Gegeben eine Vorlage mit Zeilen in jeder kopierten Tabelle, wenn sie dupliziert wird, dann hat die Kopie je kopierter Tabelle gleich viele Zeilen mit gleichen Werten (ohne Schlüssel, Audit, abgebildete Verweise) und in jeder nicht kopierten Tabelle keine Zeile. (Integrationstest — Kopierprobe; Allquantor über `Boardteile`)
- [ ] Gegeben die Quelltexte, wenn die Architekturtests laufen, dann ruft kein Topic außer dem Host `Boardkopie`, die Topics bilden keinen Ring, und jede Boardtabelle hat genau ein schreibendes Repository; Mutanten „`Boards` ruft `BoardDuplizieren`“ und „`INSERT INTO dbo.Spalte` in `Boardkopie`“ → rot. (Architekturtest)
- [ ] Gegeben Vorlagen mit 1 und mit 100 aktiven Spalten, wenn sie dupliziert werden, dann ist die Zahl der Anweisungen je Board-Teil in beiden Fällen gleich. (Integrationstest — Mechanismus im Gate; die Dauer „100 Spalten unter 1 s“ misst der entwickler in 20 Läufen nach Aufwärmen mit Median und 95. Perzentil bei genannter Last und nennt sie im Bericht)
- [ ] Gegeben `mi` dupliziert mit dem Titel „Markenwort-7Q“ bzw. wird abgewiesen, wenn das Protokoll gelesen wird, dann steht dort `board.dupliziert` bzw. die Abweisung mit Board-Kennung und Grund, aber nirgends „Markenwort-7Q“. (Integrationstest mit Protokolldatei)

### Dialog „Board duplizieren“ (F0051)

- [ ] Gegeben `mi` hat „Vorlage Projekt“ geöffnet, wenn sie im Umschalter „Duplizieren …“ wählt und den vorgeschlagenen Titel „Vorlage Projekt (Kopie)“ bestätigt, dann ist `#/board/vorlage-projekt-kopie` mit „Eingang“, „Arbeit“, „Fertig“ und ohne Karten geöffnet, und der Umschalter nennt die Kopie. (Browser-Test — Kriteriumssatz im Browser)
- [ ] Gegeben der Dialog ist offen, wenn er erscheint, dann ist der Vorschlag „<Titel der Vorlage> (Kopie)“ markiert und auf 100 Codepunkte gekürzt (Vorlage mit 100 Codepunkten → Vorschlag mit 100 Codepunkten), und der Dialog nennt, was übernommen wird (Spalten, Info-Text, Einstellungen) und was nicht (Aufgaben, Rechte, Verlauf). (Browser-Test, Wortlaut nach Artboard)
- [ ] Gegeben `vorlage-projekt-kopie` gibt es schon, wenn `mi` den Vorschlag bestätigt, dann bleibt der Dialog offen, Eingabe und Fokus bleiben im Feld, und die Meldung nennt `vorlage-projekt-kopie`; leerer Titel, 101 Zeichen, „🚀“ → je derselbe Text wie beim Anlegen am Feld; 404, 413, 415, 5xx und Netzfehler → je ihre Meldung, 5xx und Netz mit „Erneut versuchen“; bei verzögerter Antwort zeigt der Dialog „lädt“, und ein zweites Bestätigen sendet nicht noch einmal. (Test des Moduls mit verzögertem Fake; abgetastet über alle Fehlercodes des Wegs in der API-Beschreibung)
- [ ] Gegeben ein geöffnetes Board, wenn `mi` (Administratorin) oder der Superadmin den Umschalter öffnen, dann steht dort „Duplizieren …“ und öffnet den Dialog für dieses Board; für `tk` (bearbeiten) und `jb` (eingeladen) fehlt der Eintrag, ebenso ohne geöffnetes Board; Abbrechen und Escape schließen ohne Anfrage, und der Fokus kehrt zum Auslöser zurück. (Browser-Test)
- [ ] Gegeben `mi` hat „Einrichten · Allgemein“ von „Vorlage Projekt“ geöffnet, wenn sie „Board duplizieren …“ wählt, dann öffnet sich derselbe Dialog für „Vorlage Projekt“. (Browser-Test; braucht I0083 F0049 auf `main`)
- [ ] Gegeben eine Vorlage mit dem Titel `<img src=x onerror="window.__x=1">`, wenn Dialog, Vorschlag und das neue Board ihn zeigen, dann erscheint er überall als Text, und `window.__x` bleibt undefiniert. (Browser-Test)
- [ ] Gegeben ein Fenster von 320 px, wenn `mi` den Dialog nur per Tastatur öffnet, den Titel ändert und bestätigt, dann gelingt das ohne waagerechtes Scrollen, Meldungen werden angesagt, und der Fokus steht danach im neuen Board, nie auf `BODY`. (Browser-Test)

## Betroffene Verzeichnisstruktur
Server: neues Topic `Source/KanbanE.BL/Boardkopie/` (Interactor `BoardDuplizieren`, `Boardteile`, `Spaltenabbildung`, `Kopierergebnis`); Kopierschritte in `Source/KanbanE.BL/Boards/BoardRepository.cs`, `Boards/Info/BoardInfoRepository.cs`, `Transkripterfassung/TranskripterfassungRepository.cs`, `Ereignisse/EreignisRepository.cs`, `Strommeldung`; Adapter `Source/KanbanE.Web/Boards/Boardkopieendpunkt.cs`; Tests in `Source/KanbanE.BL.Tests/Boardkopie/` und `…/Architektur/`. Browser: `Source/KanbanE.Web/wwwroot/board-duplizieren.js`/`.css` (neu), Umschalter in `index.html`, `board-allgemein.js` (von I0083). Akzeptanztests in `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/`.

## Technische Überlegungen

### Ablauf
1. **Duplizieren** (eine Transaktion)
   - 1.1 Titel prüfen (`Boardtitelpruefung.Pruefe`) — vor jedem Lesen der Vorlage.
   - 1.2 Kopierer sperren und auf aktiv prüfen.
   - 1.3 Boardzeile der Vorlage mit `UPDLOCK, ROWLOCK` lesen; nicht sichtbar, unbekannt oder gelöscht → `VorlageUnbekannt`; sichtbar, aber Aufrufer weder Administrator noch Superadmin → `KeinAdministrator`.
   - 1.4 Eigener Kreis, Board (`UQ_Board_Slug` → `SlugVergeben`), Spalten samt Abbildung, Info, Transkriptwert, Administratorrecht, Ereignis `board.dupliziert` — in der Reihenfolge von `Boardteile`.
   - 1.5 Commit, danach Verteiler.
2. **Weg**: Sitzung (Vorgabe, kein Key) → Typ, Größe, Form → Interactor → `201` mit `Location`.
3. **Oberfläche**: Dialog aus Umschalter oder „Einrichten · Allgemein“, `POST`, nach `201` das neue Board öffnen.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Route `POST /api/boards/{slug}/kopien` neben `…/info` und `…/rechte`; Umschalter-Popover (`index.html`, I0051); Seite „Einrichten · Allgemein“ (I0083). Keine Migration.

**Vorplanung** (Bubbles B1028–B1041 der WBS; welche es am Ende werden, entscheidet der entwickler). Reihenfolge: F0050 B1028 (rot) → B1029 → B1030 → B1031 → B1032 → B1033 → B1034 → B1035 → B1028 (grün) → B1036 (Mechanismus im Gate, danach Messung); F0051 erst nach dem Artboard „Board duplizieren“ und mit F0050 grün: B1041 (rot) → B1037 → B1038 → B1039 → B1040 (nach karte/83 auf `main`) → B1041 (grün).

| Bubble | Eingabe → Ausgabe |
|---|---|
| B1028 Testfall „Board duplizieren“ | Testsprache → Befund |
| B1029 Spalten kopieren mit Abbildung | Transaktion + Vorlage + neues Board + Kopierer + Zeit → `Spaltenabbildung` |
| B1030 Info und Transkriptwert kopieren | Transaktion + Vorlage + neues Board + Kopierer + Zeit → Zeilen der Kopie |
| B1031 Ereignis `board.dupliziert` und Weckruf | Kopie + Titel + Vorlage-Id + Handelnder + Zeit → Zeile `BoardEreignis`; Art → Felder |
| B1032 `Boardteile` und Wächter | Schema + `Boardteile` → Befundliste |
| B1033 `BoardDuplizieren` | Benutzer + Vorlage-Slug + Rohtitel → `Kopierergebnis` |
| B1034 Endpunkt | HTTP → Interactor → JSON bzw. Fehlercode |
| B1035 Architekturtests R5, R6 | Quelltexte → Befundliste |
| B1036 Messung „100 Spalten“ | Vorlage mit n Spalten → Anweisungen je Schritt; Laufzeiten → Perzentile |
| B1037 Dialog | Vorlage → Dialog; Bestätigen → neues Board offen |
| B1038 Fehlerpfade des Dialogs | Antwort des Wegs → Zustand des Dialogs |
| B1039 Einstieg im Umschalter | geöffnetes Board → Eintrag |
| B1040 Einstieg „Einrichten · Allgemein“ | Seite → Dialog |
| B1041 Testfall „Duplizieren im Browser“ | Browserkontext → Befund |

- `BoardDuplizieren` (Interactor, Integration) — `AusfuehrenAsync(benutzer, vorlageSlug, rohtitel, ct)` → `Kopierergebnis`.
- `Kopierergebnis` (geschlossene Wertfamilie) — `Dupliziert(slug, …)`, `TitelAbgewiesen(grund)`, `SlugVergeben`, `VorlageUnbekannt`, `KeinAdministrator`, `OhneZugang`.
- `Boardteile` (benannte, geordnete Liste) — je Boardtabelle ein Eintrag „kopiert“ (Schritt, Spaltenliste) oder „nicht kopiert“ (Grund).
- `Spaltenabbildung` (benannte Collection, immutable) — alte → neue Spalten-Id.
- `BoardRepository.SpaltenKopierenAsync`, `BoardInfoRepository.KopierenAsync`, `TranskripterfassungRepository.WertKopierenAsync`, `EreignisRepository.BoardDupliziertAnhaengenAsync` (Operation/Ressourcenzugriff, je eine Anweisung).
- `Boardkopieendpunkt` (dünner Adapter) — Sitzung, Körper begrenzt lesen (`Jsonanfrage.LiesBegrenztAsync`), Antwort.

**Artboard**: „Board duplizieren“ fehlt noch — der gestalter zeichnet es nach dem Merge von karte/83 auf `Dokumentation/Wireframes/D0008.dc.html` (Zeile in „Einrichten · Allgemein“) und ergänzt den Dialog samt Eintrag im Umschalter in `Dokumentation/Wireframes/D0007.dc.html`; Freigabe durch den product-owner. Es gilt für F0051 (Dialog, Fehlerzeile, Übernahmeliste, Einstiege), nicht für F0050.

Quellen: [ADR-0066](../Dokumentation/ADRs/0066-board-duplizieren-struktur-ohne-aufgaben-und-rechte-eigener-kreis-eine-transaktion-unter-sperre-topic-boardkopie-schemawaechter-sehen-genuegt-nur-sitzung.md), [A00113](../Dokumentation/Architektur/A00113-board-duplizieren.md), [A00024](../Dokumentation/Architektur/A00024-boards.md).

### Änderungen an bestehenden Klassen
- `BoardRepository`, `BoardInfoRepository`, `TranskripterfassungRepository`: je ein Kopierschritt (einzige Schreibstellen ihrer Tabellen bleiben sie).
- `EreignisRepository`: Art `board.dupliziert`; R4-Liste der Ereignis-Schreibstellen um `Boardkopie/BoardDuplizieren.cs`.
- `Strommeldung`: Art `board.dupliziert` ohne Zusatzfelder.
- Architekturtests: R4 (`BoardTranskriptwert` hat genau ein schreibendes Repository), R5, R6.
- `board-anlegen.js`: Texte der Titel-Abweisungen gemeinsam nutzbar; Umschalter in `index.html`; `board-allgemein.js`: Zeile „Board duplizieren …“.

## Tests
Nach Skill `test-pyramide`; jeder neue Test war einmal rot (vorher-Stand oder Mutant).

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Felderliste der Strommeldung; Kürzung des Titelvorschlags; Architekturtests.

**Integration:** Interactor in-process gegen SQL Server (Uhr gestellt, aufzeichnender Verteiler, Haken für Atomarität und Sperre); Kopierschritte; Schema-, Spaltenwächter und Kopierprobe gegen die migrierte Testdatenbank; Anweisungszähler; Protokoll mit Protokolldatei; Modultests des Dialogs mit verzögertem Fake.

**E2E:** Kriteriumssatz im Browser (Umschalter → Dialog → neues Board), Einstieg „Allgemein“, Tastatur und 320 px, Titel als Text.

## Abhängigkeiten
- Abhängig von: I0049 (Boards anlegen, grün), I0087 (Rechte, grün), I0176 (Info, grün), I0026 (Transkripterfassung, grün), I0051 (Umschalter, grün) — alles auf `main`.
- F0051 braucht F0050 (grün), das Artboard „Board duplizieren“ (gestalter, Freigabe product-owner) und für B1040 I0083 F0049 (karte/83) auf `main`.
- Blockiert: nichts; I0076–I0081, I0137, I0149 tragen ab hier die Zeile „Kopie trägt die Einstellung“ und brauchen `Boardteile` (F0050) auf `main`, sobald sie gebaut werden.

## Offene Fragen
- ~~Widerspruch zum Auftrag (Frage 1)~~ — **erledigt** (product-owner 2026-12-08, `AI-Team/po-entscheidungen.md`): nur ein Administrator des Boards und der Superadmin duplizieren, wie der Auftrag sagt; Eingeladene und Bearbeiter → 403 `recht.fehlt`, nicht sichtbar → 404. Eingearbeitet in Beschreibung, US-2, Funktionale Anforderungen, Rechte-Matrix und Umschalter-Kriterium.
- Info-Text mitkopieren (Frage 2): **entschieden** ja (product-owner 2026-12-08).
- Duplizieren mit API-Key (Frage 3): **entschieden** nein, 403 `anmeldung.sitzung-erforderlich` (product-owner 2026-12-08).
- Globalen Nummernkreis der Vorlage übernehmen (Frage 4): **entschieden** nein, eigener Kreis ab 1; die Zuordnung nimmt nur der Superadmin nachträglich vor (product-owner 2026-12-08).
- Größe: 100 Spalten ist Annahme, bis I0075 die Obergrenze festlegt.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

In kanbanD legte man ein neues Projekt an, indem man die Board-Datei einer Vorlage kopierte; in kanbanE liegt ein Board in mehreren Tabellen, und von Hand nachgebaute Spalten und Regeln weichen von der Vorlage ab. Wenn ein Aufruf die Struktur einer Vorlage, die der Aufrufer administriert, in einer Transaktion in ein neues Board kopiert, das nur dem Aufrufer gehört, dann startet jedes neue Projekt mit denselben Spalten und Arbeitsregeln, ohne fremde Aufgaben oder Rechte zu erben und ohne halbe Kopien. Weil jeder künftige Board-Teil über `Boardteile` und den Wächter erzwungen seinen Kopierschritt mitbringt, bleibt das Duplizieren vollständig, wenn Spalteneinstellungen, Klassen, Termine oder Fever-Einstellungen dazukommen — der Fehler „die Kopie hat die Zielspalte nicht“ fällt im Bau auf, nicht drei Wochen später beim Nutzer.

## Missing-Docs
- keine

## Notizen
- **Bestand geprüft** (Stand `karte/84` 2596e566): `Boardtitelpruefung` leitet „Vorlage Projekt (Kopie)“ zu `vorlage-projekt-kopie` und „Projekt Alpha“ zu `projekt-alpha` ab (Trennerfolgen → „-“); `Strommeldung.ZusatzfelderJeArt` kennt `board.angelegt`, aber nicht `board.dupliziert`; `POST /api/boards` ist `.AuchMitKey()`, der neue Weg nicht; „Einrichten · Allgemein“ und `D0008.dc.html` gibt es erst auf `karte/83`. **Herstellbarkeit des Gegeben**: „Transkripte erfassen“ je Board ist heute nur lesbar (`GET`, Boardtranskriptendpunkt) und in der Testwelt setzbar (`Transkriptbestand`), über API und Oberfläche erst mit I0082; eine entfernte Spalte gibt es nur in der Testwelt (`Boardwelt`), über die API erst mit I0075 — die Abnahme durch einen Menschen prüft diese beiden Teile am Testbestand bzw. über das Lesen der Kopie. **Sperren im Bestand**: auch Kartenbewegungen (`PlatzRepository`) und Rechte (`RechteRepository`) sperren die Boardzeile; sie warten während des Duplizierens Millisekunden (ADR-0066 nennt sie als nicht sperrend).
- **Schnitt**: zwei Features nach „Schnittstellen“ (erst der Weg, dann der Dialog); das Restkriterium nach „Akzeptanzkriterium als Slice“ an die Interactions der Teile verteilt statt als Ausbaustufe hier — ein Teil ohne seine Interaction ist nicht kopierbar.
- **Optionen** (Entscheidung im ADR-0066): zentraler Kopierer mit eigenem SQL (verworfen: zweiter Schreiber je Tabelle), Interactors nacheinander (verworfen: nicht atomar), schemagetriebenes Kopieren (verworfen: kopiert Verlauf und Rechte mit).
