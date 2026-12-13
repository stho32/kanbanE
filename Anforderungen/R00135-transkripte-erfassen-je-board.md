---
id: R00135
status: Neu
datum: 2026-12-12
---

# R00135: „Transkripte erfassen“ je Board — eigenen Wert setzen und zurück auf die Vorgabe, über die API und im Reiter „Transkripte“

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) legt für sein Board fest, ob Transkripte erfasst werden: **an**, **aus** oder **Vorgabe**. Mit „an“ oder „aus“ bekommt das Board einen eigenen Wert, der bei jeder Vorgabe der Instanz gilt. Mit „Vorgabe“ verliert es den eigenen Wert und folgt wieder der Vorgabe der Instanz, auch wenn der Superadmin diese später ändert. Jeder, der das Board sieht, Agenten eingeschlossen, liest den geltenden Wert, seine Quelle und die derzeitige Vorgabe. Eine Kopie des Boards trägt den eigenen Wert mit; ein Board ohne eigenen Wert ergibt eine Kopie, die der Vorgabe folgt. Im Reiter „Transkripte“ unter „Einrichten“ wählt der Administrator ohne API.

Dass ein Transkript an einer Karte eines Boards mit „aus“ abgewiesen wird, ist nicht Teil dieser Anforderung. Das Abweisen ist die Wirkung beim Ablegen und gehört zu I0125 (PO #82 (3)). Hier wird der Wert gesetzt, zurückgesetzt, gelesen und kopiert.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 6 „Die Arbeit hinter der Karte als Verweis“ (Transkripte an der Karte; der Auftrag nennt den Wert je Board, den ein Administrator setzt) und Zielbild 2 (Board-Einstellungen ändert ein Agent nie). Kein Widerspruch zur Vision.

Nicht Umfang (ADR-0087, PO #82): das Abweisen beim Ablegen (I0125); eine Zahl oder Liste der Boards mit eigenem Wert; Setzer und Zeitpunkt im Reiter (WBS, Offene Fragen „‚Transkripte erfassen‘ je Board“ (a)); den Wert mit API-Key ändern; ein Bestätigungsdialog.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

„Vorgabe“, „Board-Wert“ und „Quelle“ heißen wie in R00098: der **Board-Wert** ist der eigene Wert eines Boards (an, aus oder ungesetzt), die **Quelle** sagt, ob der geltende Wert vom Board oder aus der Vorgabe kommt. „Transkript“ hat keinen Glossareintrag. Für diese Anforderung reicht der Begriff aus R00098, denn hier wird kein Transkript abgelegt.

## User Stories

Personen und Daten: Boards „Entwicklung“ (aktiv, ohne eigenen Wert), „Altprojekt“ (archiviert) und „Geheim“ (nur `mi` sieht es). `mi` Mira Imhof ist Administratorin von „Entwicklung“, „Altprojekt“ und „Geheim“ und hat einen API-Key. `ra` Rafael Adler ist zweiter Administrator von „Entwicklung“, `tk` Tom Kraus darf „Entwicklung“ bearbeiten, `jb` Jonas Bauer ist auf „Entwicklung“ eingeladen, `sa` ist der Superadmin. Die Vorgabe der Instanz steht auf „an“, wo nichts anderes gesagt ist. Ein Stand wird als `erfassen/quelle, vorgabe` geschrieben: `aus/board, vorgabe an` heißt „das Board erfasst nicht, weil es selbst ‚aus‘ hat; die Vorgabe der Instanz ist an“.

### US-1

**„Transkripte erfassen“ je Board über die API setzen und zurücksetzen** (F0099)

Als Administratorin eines Boards möchte ich für mein Board „Transkripte erfassen“ auf an oder aus stellen und wieder auf die Vorgabe zurücksetzen. Damit gilt für mein Board, was mein Team will, und jeder, der das Board sieht, sowie jeder Agent liest denselben Wert samt seiner Herkunft.

**Szenario: Ohne eigenen Wert**
- **Gegeben** „Entwicklung“ ohne eigenen Wert
- **Wenn** `jb` „Transkripte erfassen“ von „Entwicklung“ liest
- **Dann** liest er `an/vorgabe, vorgabe an`

**Szenario: Auf aus stellen**
- **Gegeben** „Entwicklung“ ohne eigenen Wert
- **Wenn** `mi` mit Sitzung „Transkripte erfassen“ von „Entwicklung“ auf aus stellt
- **Dann** antwortet die API 200 mit `aus/board, vorgabe an`
- **Und** `mi`, `tk`, `jb` und der API-Key von `mi` lesen `aus/board, vorgabe an`

**Szenario: Zurück auf die Vorgabe**
- **Gegeben** „Entwicklung“ mit eigenem Wert aus
- **Wenn** `mi` „Entwicklung“ zurück auf die Vorgabe stellt
- **Dann** antwortet die API 200 mit `an/vorgabe, vorgabe an`, und jeder liest diesen Stand

**Szenario: Die Vorgabe wechselt danach**
- **Gegeben** „Entwicklung“ wurde zurück auf die Vorgabe gestellt
- **Wenn** `sa` die Vorgabe der Instanz auf aus stellt
- **Dann** liest jeder für „Entwicklung“ `aus/vorgabe, vorgabe aus`, ohne dass am Board noch einmal etwas gesetzt wurde

**Szenario: Eigener Wert bleibt beim Vorgabewechsel**
- **Gegeben** „Entwicklung“ mit eigenem Wert an
- **Wenn** `sa` die Vorgabe auf aus stellt
- **Dann** liest jeder für „Entwicklung“ `an/board, vorgabe aus`

**Szenario: Zweimal dasselbe**
- **Gegeben** „Entwicklung“ mit eigenem Wert aus
- **Wenn** `mi` erneut aus wählt
- **Dann** antwortet die API 200 mit `aus/board, vorgabe an`, und es entsteht kein Ereignis und kein Weckruf

**Szenario: Kein Recht, kein Key, kein gültiger Wert**
- **Gegeben** „Entwicklung“ ohne eigenen Wert
- **Wenn** `tk` aus wählt, `mi` mit ihrem API-Key aus wählt oder `mi` den Wert als Text `"false"` schickt
- **Dann** antwortet die API 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 400 `anfrage.ungueltig`
- **Und** jeder liest weiter `an/vorgabe, vorgabe an`

### US-2

**Kopie trägt den Wert** (F0099)

Als Administratorin möchte ich, dass ein dupliziertes Board „Transkripte erfassen“ wie seine Vorlage hält. Dann erfasst ein Board, das aus einer Vorlage mit „aus“ entsteht, ebenfalls nicht, und eine Vorlage ohne eigenen Wert vererbt die Vorgabe.

**Szenario: Kopie mit eigenem Wert**
- **Gegeben** „Entwicklung“ mit eigenem Wert aus, Vorgabe an
- **Wenn** `mi` „Entwicklung“ dupliziert
- **Dann** liest die Kopie `aus/board, vorgabe an`
- **Und** stellt `mi` die Kopie zurück auf die Vorgabe, liest „Entwicklung“ weiter `aus/board`

**Szenario: Kopie ohne eigenen Wert**
- **Gegeben** ein Board „Neu“ ohne eigenen Wert
- **Wenn** `mi` „Neu“ dupliziert und `sa` danach die Vorgabe auf aus stellt
- **Dann** liest die Kopie `aus/vorgabe, vorgabe aus`

### US-3

**Im Reiter „Transkripte“ wählen** (F0100)

Als Administratorin möchte ich in „Einrichten · Transkripte“ sehen, was für mein Board gilt und woher es kommt, und es mit einer Wahl ändern. So pflege ich es ohne API und weiß, was „Vorgabe“ gerade bedeutet.

**Szenario: Stand ohne eigenen Wert**
- **Gegeben** „Entwicklung“ ohne eigenen Wert, Vorgabe an
- **Wenn** `mi` „Einrichten · Transkripte“ öffnet
- **Dann** sieht sie den Hinweis, dass die Wahl nur für künftig abgelegte Transkripte gilt und abgelegte bleiben, die Wahl „an · aus · Vorgabe (derzeit an)“ mit „Vorgabe“ gewählt und den Satz, dass das Board der Vorgabe der Instanz folgt

**Szenario: Aus wählen**
- **Gegeben** dieselbe Lage
- **Wenn** `mi` „aus“ wählt
- **Dann** sendet die Seite genau eine Änderung, die Wahl ist bis zur Antwort gesperrt
- **Und** danach ist „aus“ gewählt mit dem Satz, dass das Board einen eigenen Wert hat, auch nach Neuladen

**Szenario: Zurück auf die Vorgabe**
- **Gegeben** „Entwicklung“ mit eigenem Wert aus
- **Wenn** `mi` „Vorgabe“ wählt
- **Dann** sendet die Seite genau ein Zurücksetzen und zeigt danach „Vorgabe (derzeit an)“ gewählt

**Szenario: Live**
- **Gegeben** `ra` hat „Einrichten · Transkripte“ von „Entwicklung“ offen
- **Wenn** `mi` „aus“ wählt
- **Dann** zeigt die Seite von `ra` „aus“ ohne Neuladen

**Szenario: Die Vorgabe wurde geändert**
- **Gegeben** `mi` hat den Reiter offen, „Entwicklung“ hat den eigenen Wert an, die Vorgabe ist an
- **Wenn** `sa` die Vorgabe auf aus stellt und `mi` zum Fenster zurückkehrt
- **Dann** zeigt der Reiter „Vorgabe (derzeit aus)“ und den Hinweis „Die Vorgabe wurde geändert: derzeit aus.“
- **Und** „an“ bleibt gewählt

**Szenario: Keine Antwort**
- **Gegeben** dieselbe Lage wie „Aus wählen“
- **Wenn** auf die Änderung keine Antwort kommt
- **Dann** sagt der Reiter, dass keine Bestätigung kam und die Einstellung trotzdem gespeichert sein kann, und bietet „Neuen Stand laden“ an

**Szenario: Kein Zugang ohne Administratorrecht**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** `tk` „Einrichten“ öffnet oder die Adresse von „Einrichten · Transkripte“ direkt aufruft
- **Dann** sieht er keinen Reiter „Transkripte“ bzw. die Meldung „kein Recht“ mit einem Weg zurück zum Board

## Funktionale Anforderungen
- Ein Board hat höchstens einen eigenen Wert „Transkripte erfassen“ (an oder aus); ohne eigenen Wert gilt die Vorgabe der Instanz.
- „an“ und „aus“ setzen den eigenen Wert absolut, „Vorgabe“ entfernt ihn; danach folgt das Board jedem späteren Wechsel der Vorgabe.
- Lesen, Setzen und Zurücksetzen antworten mit demselben Stand: geltender Wert, Quelle (Board oder Vorgabe) und derzeitige Vorgabe der Instanz.
- Nur ein Administrator des Boards oder der Superadmin setzt und setzt zurück, nur mit Sitzung, nie mit API-Key; jeder, der das Board sieht, liest, auch mit API-Key.
- Eine Kopie des Boards trägt den eigenen Wert; eine Vorlage ohne eigenen Wert ergibt eine Kopie ohne eigenen Wert.
- Jede wirksame Wahl ist genau ein Ereignis im Verlauf des Boards mit altem und neuem Wert (`an`, `aus`, `vorgabe`) und weckt offene Sichten; eine Wahl ohne neuen Wert ist keines.
- Die Wahl wirkt nur auf künftig abgelegte Transkripte; abgelegte bleiben.

## Nicht-funktionale Anforderungen
- Sicherheit: Abweisungsfolge Sitzung (401, Key 403) → Pfad → Sichtbarkeit (404) → Recht (403) → beim Setzen Format (415) → Größe 1 KiB (413) → Körper (400); keine Abweisung schreibt oder weckt; Weckruf und Protokoll tragen keinen Text aus der Anfrage.
- Nebenläufigkeit: zwei gleichzeitige Wahlen am selben Board ergeben den Stand der später bestätigten, ohne doppelte Zeile, ohne Fehler, ohne Verklemmung; das Ereignis jeder Wahl nennt Alt und Neu dieser Wahl.
- Größe der API-Beschreibung: `PUT` und `DELETE` sind zwei neue Wege. Es gelten die Grenzen aus PO #287 (2): Kurzform von `GET /api/endpunkte` höchstens 24 576 Byte (Schwelle 22 118 Byte, 90 %), Vollform (`?format=voll`) höchstens 49 152 Byte ohne Schwelle; nie still anheben. Ist #287 beim Bau noch nicht auf `main`, gilt für `endpunkte` die Grenze aus PO #80 (Zeile 478): 40 960 Byte, Schwelle 36 864 Byte. Der Bericht des entwicklers nennt die Messung vor und nach dem Bau; ab der Schwelle kommt die Karte „Kurzform kompakter“ (vor #287: „Endpunkte-Beschreibung als Kurzform“) vor die nächste Karte mit einem neuen Weg, beim Erreichen der Grenze geht eine Frage an den PO.
- Benutzerfreundlichkeit: Reiter bei 360 px ohne waagrechtes Scrollen, hell und dunkel mit Kontrast 4,5:1, per Tastatur bedienbar; der gewählte Zustand ist nicht nur an der Farbe erkennbar.

## Akzeptanzkriterien

### „Transkripte erfassen“ je Board über die API setzen und zurücksetzen (F0099)
- [x] Gegeben „Entwicklung“ ohne eigenen Wert und Vorgabe an, wenn `jb` liest, dann `an/vorgabe, vorgabe an`.
- [x] Gegeben „Entwicklung“ ohne eigenen Wert und Vorgabe an, wenn `mi` mit Sitzung aus wählt, dann antwortet die API 200 mit `aus/board, vorgabe an`, und `mi`, `tk`, `jb` und der API-Key von `mi` lesen denselben Stand; wählt sie danach an, lesen alle `an/board, vorgabe an`.
- [x] Gegeben „Entwicklung“ mit eigenem Wert aus und Vorgabe an, wenn `mi` zurück auf die Vorgabe stellt, dann antwortet die API 200 mit `an/vorgabe, vorgabe an`; stellt `sa` danach die Vorgabe auf aus, liest jeder `aus/vorgabe, vorgabe aus`, ohne dass am Board noch einmal etwas gesetzt wurde.
- [x] Gegeben „Entwicklung“ mit eigenem Wert an, wenn `sa` die Vorgabe auf aus stellt, dann liest jeder `an/board, vorgabe aus` (R00098 K2, jetzt über diesen Weg hergestellt).
- [x] Gegeben „Entwicklung“ mit eigenem Wert aus, wenn `mi` erneut aus wählt, dann 200 mit `aus/board, vorgabe an`, kein Ereignis, kein Weckruf, und der Zeitpunkt des Setzens bleibt; ebenso ohne eigenen Wert, wenn `mi` zurück auf die Vorgabe stellt (200, `an/vorgabe`, nichts geschrieben).
- [x] Gegeben „Entwicklung“ ohne eigenen Wert, wenn `mi` aus und `ra` gleichzeitig an wählt, dann liest jeder danach den Wert der Wahl, deren Antwort als zweite kam, diese Antwort zeigt genau diesen Stand, und es gibt eine Zeile, keinen Fehler und je Wahl ein Ereignis mit Alt und Neu dieser Wahl — in beiden Reihenfolgen. Rechenbeispiel: zuerst bestätigt `mi` (`vorgabe → aus`), dann `ra` (`aus → an`) ergibt `an/board`.
- [x] Gegeben „Entwicklung“ mit eigenem Wert an, wenn `mi` aus wählt und `ra` gleichzeitig zurück auf die Vorgabe stellt, dann gilt der Stand der später bestätigten Wahl (`aus/board` oder `an/vorgabe`), in beiden Reihenfolgen.
- [x] Gegeben „Entwicklung“, wenn `mi` den Wert als `"true"`, `1`, `null`, ohne Wert, mit einem zweiten Feld, doppelt oder als Liste schickt, dann 400 `anfrage.ungueltig`; ohne JSON-Inhaltstyp 415 `anfrage.kein-json`; mit einem Körper über 1 KiB (1025 Byte, auch ohne angegebene Länge) 413 `anfrage.zu-gross`, mit genau 1024 Byte wird gelesen; in keinem abgewiesenen Fall ändert sich etwas.
- [x] Gegeben „Entwicklung“ ohne eigenen Wert, wenn `tk` oder `jb` aus wählt oder zurück auf die Vorgabe stellt, dann 403 `recht.fehlt`; mit dem API-Key von `mi` 403 `anmeldung.sitzung-erforderlich`, auch bei einem unbekannten Board; ohne Anmeldung 401; in keinem Fall ändert sich etwas.
- [x] Gegeben „Geheim“, wenn `tk` dessen Wert liest, setzt oder zurücksetzt, dann 404 `board.nicht-gefunden` — dieselbe Antwort wie für ein Board, das es nicht gibt; ebenso für „Altprojekt“ beim Setzen durch `mi` oder `sa`.
- [x] Gegeben `sa` ohne Recht auf „Entwicklung“, wenn er aus wählt, dann 200, und `jb` liest `aus/board`.
- [x] Gegeben die laufende Instanz nach dem Bau, wenn ein Agent die API-Beschreibung liest, dann stehen `PUT` und `DELETE /api/boards/{slug}/transkripte` darin als nicht anonym und nicht mit API-Key nutzbar, `GET` an derselben Adresse weiter mit API-Key; die Kurzform misst höchstens 24 576 Byte und die Vollform höchstens 49 152 Byte (vor #287: `endpunkte` höchstens 40 960 Byte). Rechenbeispiel: misst die Kurzform vorher 21 900 Byte und kommen 260 Byte dazu, sind es 22 160 Byte — unter der Grenze, aber über der Schwelle 22 118 Byte, also folgt die Karte „Kurzform kompakter“.
- [x] Gegeben eine offene Sicht von „Entwicklung“ am Strom, wenn `mi` aus wählt und danach zurück auf die Vorgabe stellt, dann kommt je Wahl genau ein Weckruf ohne Inhalt, und der Verlauf hat genau zwei Einträge: `vorgabe → aus` und `aus → vorgabe`; stellt `sa` die Vorgabe der Instanz um, kommt für „Entwicklung“ kein Weckruf.

### Kopie trägt den Wert (F0099)
- [x] Gegeben „Entwicklung“ mit eigenem Wert aus (über diesen Weg gesetzt) und Vorgabe an, wenn `mi` es dupliziert, dann liest die Kopie `aus/board, vorgabe an` (Kopie trägt den Transkriptwert); stellt `mi` die Kopie zurück auf die Vorgabe, bleibt „Entwicklung“ `aus/board`.
- [x] Gegeben „Neu“ ohne eigenen Wert, wenn `mi` es dupliziert und `sa` danach die Vorgabe auf aus stellt, dann liest die Kopie `aus/vorgabe, vorgabe aus`.

### Reiter „Transkripte“ (F0100)
- [x] Gegeben „Entwicklung“ ohne eigenen Wert und Vorgabe an, wenn `mi` „Einrichten“ öffnet, dann steht der Reiter „Transkripte“ genau einmal in der Leiste, nach „Berichte“ und vor „Rechte“ (der heutige ausgegraute Platzhalter „Transkripte“ wird zum Reiter, kein zweiter Eintrag); im Reiter stehen der Hinweis, dass die Wahl nur für künftig abgelegte Transkripte gilt und abgelegte bleiben, die Wahl „an · aus · Vorgabe (derzeit an)“ mit „Vorgabe“ gewählt und der Satz, dass das Board der Vorgabe der Instanz folgt.
- [x] Gegeben „Entwicklung“ mit eigenem Wert an bzw. aus, wenn `mi` den Reiter öffnet, dann ist „an“ bzw. „aus“ gewählt mit dem Satz, dass das Board einen eigenen Wert hat, und „Vorgabe (derzeit an)“ nennt die Vorgabe.
- [x] Gegeben dieselbe Lage ohne eigenen Wert, wenn `mi` „aus“ wählt, dann sendet die Seite genau eine Änderung, die Wahl ist gesperrt und die Anzeige unverändert, bis die Antwort kommt, danach ist „aus“ gewählt, auch nach Neuladen; wählt sie „Vorgabe“, sendet die Seite genau ein Zurücksetzen; die schon gewählte Wahl sendet nichts; es gibt keinen Bestätigungsdialog.
- [x] Gegeben `mi` bedient den Reiter nur per Tastatur, wenn sie mit den Pfeiltasten „aus“ wählt, dann gilt dasselbe wie beim Klick, mit höchstens einer Änderung je Wahl.
- [x] Gegeben eine Wahl, auf die keine Antwort kommt, wenn `mi` wartet, dann sagt der Reiter, dass keine Bestätigung kam und die Einstellung trotzdem gespeichert sein kann, und bietet „Neuen Stand laden“ an.
- [x] Gegeben `ra` hat den Reiter offen, wenn `mi` aus wählt oder zurück auf die Vorgabe stellt, dann zeigt die Seite von `ra` den neuen Stand ohne Neuladen.
- [x] Gegeben `mi` hat den Reiter offen und „Entwicklung“ den eigenen Wert an, wenn `sa` die Vorgabe auf aus stellt und `mi` zum Fenster zurückkehrt, dann zeigt der Reiter „Vorgabe (derzeit aus)“ und „Die Vorgabe wurde geändert: derzeit aus.“, und „an“ bleibt gewählt; ohne Vorgabewechsel erscheint der Hinweis nicht.
- [x] Gegeben `tk` (bearbeiten) und `jb` (eingeladen), wenn sie „Einrichten“ öffnen bzw. die Adresse von „Einrichten · Transkripte“ direkt aufrufen, dann gibt es keinen Reiter „Transkripte“ bzw. „kein Recht“ mit Weg zurück zum Board.
- [x] Gegeben 360 px Breite, hell und dunkel, wenn `mi` den Reiter ansieht und bedient, dann ist alles ohne waagrechtes Scrollen erreichbar, mit Kontrast 4,5:1 lesbar, und der gewählte Zustand ist nicht nur an der Farbe erkennbar.

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Transkripterfassung/` (A00106: Interactors `BoardTranskriptSetzen` und `BoardTranskriptZuruecksetzen`, `TranskripterfassungRepository` als einziger Schreiber von `dbo.BoardTranskriptwert`, Wertregel); keine Migration — die Tabelle samt `GesetztVonBenutzerId` besteht seit `0030_transkripterfassung.sql` und verweist per `BoardId` (Primärschlüssel); bräuchte der Bau doch eine, wäre 0045 die nächste freie Nummer (0044 hat #78); Zugang `Boardeinstellungszugang` (ADR-0082, auf `main` unter `Source/KanbanE.BL/Boards/Einstellungen/`); Web-Adapter neben dem Lese-Weg `GET /api/boards/{slug}/transkripte` (`Boardtranskriptendpunkt`); Oberfläche in `Source/KanbanE.Web/wwwroot/` (Reiter neben den übrigen Reitern von „Einrichten“, A00142); Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests`; die Hilfe `Testumgebung/Transkriptbestand.cs` entfällt.

## Technische Überlegungen

### Ablauf
1. **Setzen** `PUT /api/boards/{slug}/transkripte` `{"erfassen": true|false}` (ADR-0087 E1, E3)
   - 1.1 Sitzung (Key → 403 `anmeldung.sitzung-erforderlich` in der Middleware, vor Pfad und Board) → Pfad `slug`
   - 1.2 Sicht und Recht über den `Boardeinstellungszugang` → 404 / 403
   - 1.3 `application/json` (415), höchstens 1024 Byte vor dem Puffern (413), genau das Feld `erfassen` als JSON-Boolean (400 `anfrage.ungueltig`)
   - 1.4 Transaktion: Boardzeile `UPDLOCK, ROWLOCK` (im Zugang), Recht und Boardzustand unter der Sperre; Zeile `BoardTranskriptwert` mit `UPDLOCK` lesen; gleich → `Unveraendert`; sonst `UPDATE`, bei 0 Zeilen `INSERT`, Setzer und Zeit aus Aufrufer und Uhr; die Boardzeile wird nie geschrieben
   - 1.5 nur bei Änderung ein Ereignis `board.transkripte-gesetzt` `{alt, neu}`, Commit, Weckruf `board.transkripte-geaendert` ohne Inhalt, Protokollzeile `board.transkripte gesetzt boardId=… von=… nach=…`
2. **Zurücksetzen** `DELETE` an derselben Adresse, ohne Körper: wie 1.1, 1.2, 1.4 mit `DELETE` der Zeile (ohne Zeile → `Unveraendert`), 1.5 mit `neu = vorgabe`
3. **Antwort** aller drei Verben: `{erfassen, quelle, vorgabe}` über `Transkriptregel.Wirksam` (eine Lesestelle), `Cache-Control: no-store`; `vorgabe` ist neu und additiv
4. **Duplizieren**: unverändert (`Boardteile`, `WertKopierenAsync`, I0084)
5. **Reiter**: Stand aus dem Lese-Weg; „an“/„aus“ → ein `PUT`, „Vorgabe“ → ein `DELETE`; Sendesperre; Zustand aus der Antwort; Nachladen bei `board.transkripte-geaendert`, beim Öffnen und bei Fokus; Hinweis, wenn sich `vorgabe` gegenüber der letzten Lesung geändert hat

### Grobentwurf

**Wichtige Einstiegsstellen:** `PUT` und `DELETE /api/boards/{slug}/transkripte` neben dem bestehenden `GET`; Reiter „Transkripte“ unter „Einrichten“ (D0008); Strom-Weckruf `board.transkripte-geaendert`; Ereignisart `board.transkripte-gesetzt`.

**Vorplanung** (Bubbles der WBS, B1346–B1355 — welche es am Ende werden, entscheidet der entwickler):
- F0099: Körper lesen und Ereigniswort (B1346) · Repository lesen unter Sperre, setzen, löschen (B1347) · `BoardTranskriptSetzen` mit Wettlaufprobe (B1348) · `BoardTranskriptZuruecksetzen` (B1349) · Ereignis, Weckruf, Protokoll (B1350) · Endpunkte samt Beschreibung, Abweisungsfolge und `vorgabe` im Lese-Weg (B1351) · Treiber und Testfälle, Hilfe `Transkriptbestand` ersetzen, Kopie-Zeile über den Weg (B1352)
- F0100: Reiter mit Stand (B1353) · Wahl senden (B1354) · Nachladen bei Weckruf, Öffnen und Fokus (B1355)

Klassen nach A00106 und A00142:
- `BoardTranskriptSetzen`, `BoardTranskriptZuruecksetzen` (Interactors, je Handlung einer) — Ergebnis als geschlossene Menge `Gesetzt | Unveraendert | KeinRecht | BoardUnbekannt` mit Stand; `WertUngueltig` entsteht schon beim Lesen des Körpers.
- `TranskripterfassungRepository` (Ressourcenzugriff, besteht) — neu `LiesBoardwertUnterSperreAsync`, `SetzeBoardwertAsync`, `LoescheBoardwertAsync`.
- `Transkriptwahl` (Wertregel) — strenger Boolean aus dem Körper; das Ereigniswort `an | aus | vorgabe` an einer Stelle.
- `Transkriptregel.Wirksam` (besteht) bleibt die eine Auflösung.

Artboard (Quelle der Darstellung, keine Kriterien): `Dokumentation/Wireframes/D0008.dc.html`, Abschnitt `#transkripte` — gezeichnet nach dem Rahmen PO #82 (4) und freigegeben, bindend wie gezeichnet (PO #82 (5)). Die Reiterleiste des Artboards zeigt nach „Transkripte“ einen ausgegrauten Eintrag „Board“ vor „Rechte“; die Anwendung hat keinen Reiter „Board“, maßgeblich ist das Kriterium „nach ‚Berichte‘ und vor ‚Rechte‘“. Vorlage `Dokumentation/Auftrag/Wireframes/BoardEinrichten.html` (Eintrag „Transkripte“, Segment „an · aus · Vorgabe“).

### Änderungen an bestehenden Klassen
- `Boardtranskriptendpunkt` (`PUT`, `DELETE`, `vorgabe` in der Antwort); `TranskripterfassungRepository` (drei Methoden); `Strommeldung.ZusatzfelderJeArt` (`board.transkripte-geaendert` ohne Zusatzfelder); Ereignisarten (`board.transkripte-gesetzt`); Reiterleiste von „Einrichten“ (neuer Eintrag); Testumgebung (`Transkriptbestand` entfällt, Bausteine aus R00098 laufen über den Weg).

## Tests
Nach Skill `test-pyramide`: Modultests für den Körper und das Ereigniswort; Integration gegen SQL Server für Repository, beide Interactors (Recht und Boardzustand unter der Sperre mit Haken, Wettlauf mit Haken in beiden Reihenfolgen, je 50 Läufe, Mutanten „Lesen ohne Boardsperre“ und „Zurücksetzen schreibt den Vorgabewert“), Ereignis und Weckruf am Verteiler; Akzeptanz über den API-Treiber für Wege, Abweisungsfolge, Zugangsgrenze (`PUT`/`DELETE` ohne `.AuchMitKey()`, `GET` mit), 413-Grenze (Content-Length und chunked) und Kopie; Modultests mit verzögert antwortendem Fake für das Senden der Wahl; Browser-E2E nur für Darstellung, Recht, Live, Fokus, Breite und Theme (F0100) — kein Hot Path.

Ebene je Kriterium (Vorschlag planer): F0099 Akzeptanz (API-Treiber) bis auf die zwei Wettlaufkriterien (Integration mit Haken) und den Weckruf (Integration am Verteiler, eine Akzeptanzzeile für „kein Weckruf bei Vorgabewechsel“); Kopie Akzeptanz über den Duplizieren-Weg; F0100 Modultest (Treiber in-process) für genau eine Änderung, Sperre, „schon gewählt sendet nichts“, Tastatur, „keine Antwort“; Browser für Reiterleiste, Stand, Recht, Live, Fokus nach Vorgabewechsel, 360 px, hell/dunkel.

## Abhängigkeiten
- Abhängig von: I0026 Vorgabe „Transkripte erfassen“ setzen (grün, R00098), I0050 Board ansehen (grün), I0084 Board duplizieren (grün, Kopierschritt besteht); I0077 Klassen des Boards für den `Boardeinstellungszugang` (ADR-0082, mit #77 auf `main`) — kein zweiter Zugang; innerhalb: F0100 braucht F0099.
- Angriffsmatrix-I0082 liegt vor (`Dokumentation/Sicherheit/Angriffsmatrix-I0082.md`); ihre Entscheidungen gelten als Kriterien dieser Anforderung.
- Artboard D0008 `#transkripte` liegt vor, freigegeben (PO #82 (5)).
- Größe der API-Beschreibung nach #287 (R00134, Kurz- und Vollform); ohne #287 auf `main` gilt die Grenze aus PO #80.
- Blockiert: I0125 Transkript ablegen (das Abweisen bei „aus“, PO #82 (3)).

## Offene Fragen
- PO #82 (1)–(4) entschieden (eigener Reiter, `vorgabe` in der Antwort, Kriterium geteilt, Rahmen des Artboards); die Kriterien folgen ihnen.
- „zuletzt gesetzt von … am …“ im Reiter: entschieden, **weglassen** (PO #82 (a)); die Antwort `{erfassen, quelle, vorgabe}` trägt weder Setzer noch Zeit. ADR-0087 E7 und A00142 Z. 33 nennen die Zeile noch — Berichtigung durch den architekt.
- Eckpunkte für die Angriffsmatrix (security-reviewer, vor dem Bau von F0099), aus ADR-0087: Key schreibt (`PUT`, `DELETE` → 403 vor Pfad und Board), Key liest; Eingeladener, Bearbeiter, Superadmin auf fremdem Board; nicht sichtbares, archiviertes, gelöschtes Board (404 ohne Orakel, auch bei `DELETE`); Randformen `"true"`, `1`, `0`, `null`, fehlendes Feld, zweites Feld, doppelter Schlüssel, Liste, leerer Körper; `DELETE` mit Körper; Körper über 1 KiB (Content-Length, chunked); fremde Herkunft mit Sitzung; Wettlauf Setzen gegen Zurücksetzen; Weckruf und Protokoll ohne Anfragetext.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann nur der Superadmin entscheiden, ob Transkripte erfasst werden, und zwar für alle Boards zugleich. Ein Team, dessen Board keine Transkripte haben soll, etwa „Personal“, hat keinen Weg dazu. Der Wert je Board steht schon in der Datenbank, wird aber nur von einer Hilfe der Testumgebung geschrieben. Mit „an“, „aus“ und „Vorgabe“ am Board entscheidet der Administrator, der das Board verantwortet, selbst. Weil „Vorgabe“ den eigenen Wert löscht, statt den heutigen Vorgabewert zu kopieren, folgt ein zurückgesetztes Board auch künftigen Wechseln des Superadmins. Damit stimmt das Bild „dieses Board folgt der Vorgabe“ auch noch nach Monaten. Weil alle Leser dieselbe Auflösung nutzen und die Antwort die Vorgabe mitnennt, sehen Administrator, Agent und das spätere Ablegen (I0125) denselben Wert. So ist diese Anforderung der Hebel, ohne den I0125 nichts abweisen kann, und sie ist ohne I0125 abnehmbar.

## Missing-Docs
- Ob „Fokus“ das Zurückkehren zum Browserfenster oder zum Reiter meint, legt kein Dokument fest; diese Anforderung meint das Zurückkehren zum Fenster (sichtbar werden oder Fokus bekommen), wie A00142.

## Notizen

**Verworfene Alternativen** (ADR-0087 Entscheidungen 1 und 7):
- `PATCH` mit `null` als „zurück“: es gibt nur ein Feld, und `null` ist die zweideutigste Form von „ungesetzt“.
- `PUT` mit dem Dreiwert-Körper `true|false|"vorgabe"`: gemischter JSON-Typ an einem Feld.
- Drei Wege `…/an`, `…/aus`, `…/vorgabe`: drei Beschreibungen für ein Segment, und der Zustand steckt in der Adresse.
- Abschnitt in „Allgemein“: mischt Titel und Adresse mit einer Wirkungseinstellung.
- Abschnitt in „Berichte“: von PO #80 (5) ausgeschlossen.

**Schnitt** (planer #82): zwei Slices nach „Schnittstellen“ wie I0079–I0081.
- F0099 ist der Weg samt Ereignis, Weckruf und Kopie-Zeile. Er erfüllt das Fertig-Kriterium von I0082 ohne Oberfläche und ist für Administratoren mit Sitzung und lesende Agenten für sich nützlich.
- F0100 ist der Reiter „Transkripte“.
- Setzen und Zurücksetzen bleiben in einem Slice: sie teilen Zeile, Sperrfolge, Antwort, Ereignis und Weckruf, und erst beide zusammen zeigen „zurück heißt zurück“.
- Verworfen: ein eigener Slice „Kopie“. Der Kopierschritt besteht schon, nur die Akzeptanzzeile wandert auf den Weg.

Umfang (Zählung aus der WBS): F0099 hat 7 Bubbles (5 mit Aufwand `2`, 2 mit `2-4`), F0100 hat 3 Bubbles (1 mit `2`, 2 mit `2-4`). Zusammen sind es 10 Bubbles, gezählt. Die Bandbreite 20–28 Stunden ergibt sich aus den Bubble-Aufwänden (Richtwert, ungemessen). Nicht enthalten: Artboard D0008 `#transkripte`, Angriffsmatrix, Reviews.
