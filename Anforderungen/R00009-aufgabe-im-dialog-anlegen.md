---
id: R00009
status: Neu
datum: 2026-11-28
---

# R00009: Aufgabe im Dialog anlegen

## Beschreibung

Eine angemeldete Mitarbeiterin legt auf ihrem Board eine Aufgabe an, ohne die Tastatur loszulassen: `n` öffnet das Fenster „Neue Aufgabe“, sie tippt den Titel, und Strg+Enter legt die Aufgabe an. Die Karte liegt danach oben in der ersten Spalte, trägt die nächste Nummer des Boards (`#n`) und hat die Anlegende als Zuständige. Umschalt+Strg+Enter legt an und lässt das Fenster für die nächste Aufgabe offen. Agenten und andere Clients legen über dieselbe API an, wie es das Fenster tut.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 3 (Aufgaben unabhängig von Boards: GUID und Nummer aus Nummernkreisen), Zielbild 4 (jede Aktion eine Transaktion, unveränderliche Historie), Zielbild 7 (vollständig per Tastatur), Leitplanken 3 (Oberfläche nur über die API), 7 (Integrität), 10 (derselbe Testfall gegen API und Browser) und 12 (API p95 unter 300 ms).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md)
- [Board-Reihenfolge](../Dokumentation/Domaenenwissen/D00021-board-reihenfolge.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)

„Kürzel“ steht im Domänenwissen ([Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)); „Zuständige“ fehlt dort noch (Offene Fragen).

## User Stories

Als Mitarbeiterin `mi`, die neue Arbeit sofort auf ihrem Board festhält,
möchte ich mit `n` ein Fenster öffnen, nur den Titel tippen und mit Strg+Enter anlegen,
damit die Aufgabe ohne Griff zur Maus oben in der ersten Spalte liegt, mit Nummer und mit mir als Zuständiger.

### US-1

**Aufgabe per Tastatur anlegen**

- **Gegeben** ich bin als `mi` auf „Entwicklung“ angemeldet, und das Board hat noch keine Aufgabe
- **Wenn** ich `n` drücke, „Login reparieren“ eingebe und Strg+Enter drücke
- **Dann** schließt sich das Fenster, der Kopf von „Zu erledigen“ zeigt 1, und oben in „Zu erledigen“ liegt `#1` „Login reparieren“ mit mir (`mi`) als Zuständiger; nach dem Neuladen sehe ich dasselbe

### US-2

**Mehrere hintereinander anlegen**

- **Gegeben** auf „Entwicklung“ liegt schon `#1` „Login reparieren“
- **Wenn** ich `n` drücke, „Logout reparieren“ mit Umschalt+Strg+Enter anlege und danach „Passwort vergessen“ mit Strg+Enter
- **Dann** bleibt das Fenster nach „Logout reparieren“ offen, der Titel ist leer und ich kann sofort weiterschreiben; danach ist das Fenster zu, und „Zu erledigen“ zeigt von oben `#3` „Passwort vergessen“, `#2` „Logout reparieren“, `#1` „Login reparieren“

### US-3

**Tippen in einem Feld öffnet kein Fenster**

- **Gegeben** ich bin auf „Entwicklung“ und schreibe im Umschalter unter „Board anlegen“ einen Titel
- **Wenn** ich dabei `n` tippe
- **Dann** steht das `n` im Feld, und kein Fenster „Neue Aufgabe“ öffnet sich

### US-4

**Ohne Titel entsteht nichts**

- **Gegeben** ich habe mit `n` das Fenster „Neue Aufgabe“ geöffnet
- **Wenn** ich ohne Titel Strg+Enter drücke
- **Dann** bleibt das Fenster offen und sagt mir, dass der Titel 1 bis 200 Zeichen braucht, der Fokus steht im Titel, und auf dem Board entsteht keine Karte

### US-5

**Ein Client legt über die API an**

- **Gegeben** ein Client mit der Sitzung von `mi` und das Board „Entwicklung“ ohne Aufgaben
- **Wenn** er `POST /api/aufgaben` mit dem Titel „Login reparieren“, dem Board `entwicklung` und ohne Zuständige sendet
- **Dann** antwortet kanbanE 201 mit einer GUID, der Nummer `entwicklung#1`, der Spalte „Zu erledigen“ und ohne Zuständige; `GET /api/wer` nennt den Anmeldenamen und das Kürzel `mi`

### US-6

**Ohne Recht keine Aufgabe**

- **Gegeben** `mi` hat „Entwicklung“ angelegt, und ich bin als `jb` ohne Recht darauf angemeldet
- **Wenn** ich über die API auf `entwicklung` und auf `gibtsnicht` eine Aufgabe anlegen will
- **Dann** ist beide Male die Antwort 404 mit demselben Inhalt, und `mi` sieht auf „Entwicklung“ keine neue Karte

## Funktionale Anforderungen

- `n` öffnet auf dem Board das Fenster „Neue Aufgabe“, aber nur, wenn gerade kein Text getippt wird und kein anderes Fenster offen ist (Auftrag: „`n` (überall)“).
- „+ Neue Aufgabe“ in der Kopfzeile des Boards und „+“ im Kopf einer Spalte öffnen dasselbe Fenster; „+“ gibt seine Spalte als Ort vor, sonst ist es die erste Spalte des Boards.
- Strg+Enter (auch Meta+Enter) legt an und schließt das Fenster; Umschalt+Strg+Enter legt an, leert den Titel und lässt das Fenster mit dem Fokus im Titel offen.
- Das Fenster belegt die Zuständigen mit dem Kürzel der Anlegenden vor und sendet es ausdrücklich (F19); die API setzt ohne Angabe keine Zuständigen.
- Eine neue Aufgabe bekommt eine GUID, die nächste Nummer aus dem Default-Nummernkreis des Boards und einen Platz oben in ihrer Spalte, vor jeder Karte, die vorher angelegt war; keine andere Karte wird dafür verschoben.
- Der Titel ist getrimmt 1–200 Zeichen ohne Steuerzeichen (Vorschlag ADR-0016, Offene Fragen). Er trägt mindestens ein sichtbares Zeichen (Buchstabe, Ziffer, Satzzeichen oder Symbol; ein Titel nur aus Leer-, Format- oder Kombinationszeichen wirkt leer) und keine Zeichen, die die Textrichtung umschalten (U+202A–U+202E, U+2066–U+2069); alles andere lautet `400 titel.ungueltig` (Nacharbeit nach dem Sicherheits-Review, Sollte 6). Ein einzelnes Ersatzzeichen irgendwo im Körper ist 400 `anfrage.ungueltig`, nicht `titel.ungueltig` (R00060, PO 2026-12-03). Ab R00061 prüft der Titel die gemeinsame Zeichenregel: auch Zeilen- und Absatztrenner, LRM/RLM/ALM und unsichtbare Formatzeichen sind `titel.ungueltig`, ZWJ/ZWNJ nur zwischen zwei sichtbaren Zeichen erlaubt (PO 2026-12-03).
- Zuständige sind 0 bis 20 Kürzel bekannter Benutzer; doppelte Kürzel zählen einmal.
- Anlegen verlangt die Stufe „bearbeiten“ auf dem Board. Ein Board ohne Recht und ein nicht vorhandenes Board ergeben dieselbe Antwort 404 (PO-Entscheidung #49); „eingeladen“ ergibt 403.
- Anlegen ist eine Transaktion: Aufgabe, Zuständige, Platz, Nummer, das Ereignis „angelegt“ und der Zugang in ihre Spalte entstehen zusammen oder gar nicht; ein Fehlschlag verbraucht keine Nummer.
- Die Karte auf dem Board zeigt ab jetzt Nummer, Titel und Zuständige statt des Platzhalters aus R00007 (PO-Entscheidung #50).

## Nicht-funktionale Anforderungen

- Nebenläufigkeit: 20 gleichzeitige Anlegen auf einem Board ergeben lückenlose Nummern ohne Doppel, ohne Verklemmung und ohne Wiederholungsschleife (ADR-0016, Qualitätsszenario 1).
- Leistung: Anlegen und die Board-Sicht antworten im 95. Perzentil unter 300 ms, auch während 20 gleichzeitiger Anlegen (Leitplanke 12; Probe ADR-0016: Schreiber 244 ms, Leser 118 ms; grobe Schranke, die Abnahme sind die Zähler).
- Sicherheit: Der Weg verlangt eine Anmeldung und gilt der Herkunftsprüfung aus R00005; die Rechte prüft allein der Helfer von `Rechte` (ADR-0007). Der Anfragekörper ist auf 16 KiB begrenzt, vor dem Lesen (ADR-0016 Punkt 9).
- Bedienung: ein Auslöser je Aktion — eine gehaltene Taste und ein zweiter Druck während der Anfrage legen keine zweite Aufgabe an (F21).
- Protokoll: jede Antwort des Anlegens nennt Board, Aufgabe und Ergebnis, nie den Titel (Leitplanke 11).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. In allen Beispielen sind `mi` (Kürzel `mi`) und `jb` (Kürzel `jb`) angemeldete Benutzer ohne Superadmin-Recht; bis I0019 legt die Testsprache beide an (R00005). `mi` hat „Entwicklung“ angelegt (R00006) mit den Spalten „Zu erledigen“, „In Arbeit“, „Erledigt“; `jb` hat darauf kein Recht, außer ein Beispiel nennt es. Rechte außer dem Administrator vergibt bis I0087 die Testumgebung.

### Anlegen im Fenster

- [ ] Gegeben `mi` auf „Entwicklung“ mit den Aufgaben `#1` und `#2` in „Zu erledigen“, wenn sie `n` drückt, „Login reparieren“ eingibt und Strg+Enter drückt, dann schließt sich das Fenster, der Kopf von „Zu erledigen“ zeigt 3, und die oberste Karte ist `#3` „Login reparieren“ mit der Zuständigen `mi`, darunter `#2` und `#1`; nach dem Neuladen zeigt das Board dasselbe. Derselbe Testfall über die API ergibt 201 mit einer GUID und der Nummer `entwicklung#3`. (Browser-E2E: Hot Path; derselbe Testfall gegen den API-Treiber)
- [ ] Gegeben `mi` auf „Entwicklung“ mit `#1` in „Zu erledigen“, wenn sie im Fenster „Login reparieren“ mit Umschalt+Strg+Enter und danach „Logout reparieren“ mit Strg+Enter anlegt, dann ist das Fenster nach der ersten Aufgabe offen, der Titel leer, der Fokus im Titel und `#2` „Login reparieren“ schon oben auf dem Board; nach der zweiten ist das Fenster zu, und „Zu erledigen“ zeigt `#3`, `#2`, `#1` in dieser Reihenfolge. (Browser-E2E)
- [ ] Gegeben `mi` auf „Entwicklung“ mit dem Fokus im Titelfeld von „Board anlegen“, wenn sie `n` tippt, dann steht `n` im Feld, und kein Fenster „Neue Aufgabe“ öffnet sich. Gegeben das Fenster mit „Login reparieren“, wenn sie Strg+Enter gedrückt hält (ein Druck und neun wiederholte Ereignisse) oder bei einer Antwort, die 2 s braucht, ein zweites Mal drückt, dann entsteht genau eine Aufgabe, und der Kopf von „Zu erledigen“ steigt um 1. (Browser-E2E: Tastatur, Browser-Eigenes; die Kombinationen Meta, Umschalt und `repeat` zusätzlich als Test gegen das Tastenregister)

### Zuständige, Platz und Nummer

- [ ] Gegeben die Benutzerin mit dem Anmeldenamen `michaela` und dem Kürzel `mi`, wenn sie im Fenster „Login reparieren“ anlegt, dann ist `mi` (nicht `michaela`) die Zuständige. Gegeben ein Client mit der Sitzung von `mi`, wenn er ohne Zuständige anlegt, hat die Aufgabe keine; mit `mi, mi` genau eine; mit `mi, xy` ist die Antwort 400 `zustaendige.unbekannt`; mit 21 verschiedenen Kürzeln 400 `zustaendige.ungueltig` — in beiden Fehlfällen entsteht keine Aufgabe, und liegt vorher nur `#1` auf dem Board, bekommt die nächste angelegte `#2`. (Test gegen das Modul der Oberfläche mit Fake-API für das Kürzel; Akzeptanztest über den API-Treiber)
- [ ] Gegeben „Zu erledigen“ mit den Karten A und B in dieser Board-Reihenfolge, wenn `mi` erst X und dann Y anlegt, dann ist die Reihenfolge Y, X, A, B, und die Plätze von A und B sind unverändert; legt sie Z mit der Spalte „In Arbeit“ an (wie „+“ im Spaltenkopf), liegt Z oben in „In Arbeit“; eine Spalte eines anderen Boards ist 400 `spalte.ungueltig`. Keine Antwort enthält eine Position. (Integrationstest gegen `AufgabeAnlegen` und `BoardAnsehen`; „+“ im Spaltenkopf und „+ Neue Aufgabe“ als Test gegen das Modul der Oberfläche)
- [ ] Gegeben „Entwicklung“ ohne Aufgaben, wenn 20 Anlegen gleichzeitig laufen und jedes zehnte nach dem Einfügen scheitert, dann sind 20 − 2 = 18 Aufgaben angelegt mit den Nummern 1 bis 18, jede genau einmal, auf 18 verschiedenen Plätzen; keine Verklemmung, keine Wiederholung, je Anlegen genau ein Zählerschritt und ein Platzwert; eine Board-Sicht, die währenddessen gelesen wird, antwortet im 95. Perzentil unter 300 ms. (Integrationstest gegen SQL Server mit Zählern; die Zeit ist Lastbeobachtung, die Zähler sind das Urteil)
- [ ] Gegeben „Entwicklung“ mit vier Aufgaben (Kreis bei 4), wenn das Anlegen von „Login reparieren“ beim Speichern der Zuständigen, beim Platz, bei der Historie oder beim Zählen scheitert, dann gibt es danach keine neue Aufgabe, keine Zuständige, keinen Platz und keinen Eintrag in der Historie, der Kreis steht bei 4, und keine Sicht wird benachrichtigt; das nächste gelingende Anlegen bekommt `#5`. Ohne Fehler hinterlässt das Anlegen genau ein Ereignis „angelegt“ und einen Zugang nach „Zu erledigen“ in der Historie, und die Benachrichtigung kommt erst nach dem Speichern. (Integrationstest mit Haken am Repository, Positivkontrolle ohne Haken)

### Eingaben, Rechte und Grenzen

- [ ] Gegeben `mi`, wenn sie als Titel „  Login reparieren  “, einen Titel aus 200 Zeichen, einen leeren, einen aus Leerzeichen, einen aus 201 Zeichen oder einen mit Zeilenumbruch sendet, dann entstehen „Login reparieren“ und die 200 Zeichen, die übrigen sind 400 `titel.ungueltig`; ohne Board ist die Antwort 400 `board.fehlt`; bei jeder 400 entsteht keine Aufgabe. (Unit für die Regel; Akzeptanztest über den API-Treiber)
- [ ] Gegeben `jb` ohne Recht auf „Entwicklung“, wenn er dort und auf `gibtsnicht` anlegt, dann sind beide Antworten 404 mit Byte für Byte demselben Rumpf `{"fehler": "board.nicht-gefunden"}`; ist `jb` eingeladen, ist die Antwort 403 `recht.fehlt`; ohne Sitzung 401 `anmeldung.erforderlich`; der Superadmin legt ohne Rechtezeile an (201). Ein Körper mit `Content-Length: 16385` und ein chunked gesendeter Körper von 1 MiB ergeben 413 `anfrage.zu-gross`, ohne dass der Speicher des Prozesses um 1 MiB wächst; ein gültiger Körper von 16 000 Bytes legt an. Keine abgewiesene Anfrage legt eine Aufgabe an: die Zahl im Kopf von „Zu erledigen“ ist davor und danach gleich. (Akzeptanztest über den API-Treiber, Zeilen gezählt)

### Fehler sichtbar

- [ ] Gegeben das Anlegen antwortet nach 2 s mit 500, wenn `mi` „Login reparieren“ mit Strg+Enter anlegt, dann bleibt das Fenster offen, zeigt während der Anfrage, dass angelegt wird, danach „Die Aufgabe konnte nicht angelegt werden.“ mit „Erneut versuchen“, und der Titel bleibt; antwortet „Erneut versuchen“ mit 201, schließt das Fenster, und die Karte liegt oben. Ein leerer Titel zeigt im Fenster „Der Titel braucht 1 bis 200 Zeichen.“ mit dem Fokus im Titel; eine abgelaufene Sitzung (401) führt zur Anmeldeseite. Bleibt die Antwort aus (Netzabbruch oder Frist von 15 s), dann bleibt das Fenster offen, der Titel bleibt, und es zeigt „Die Aufgabe konnte nicht bestätigt werden. Sie kann trotzdem angelegt worden sein.“ mit „Erneut versuchen“. (Browser-E2E mit verzögert antwortendem Server; die Frist ist im Test verkürzbar, kein Warten auf die Wanduhr)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0009 und ADR-0016:

- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/` mit `AufgabeAnlegen`, der Eingaberegel und dem Repository für `Aufgabe` und `AufgabeZustaendige` (A00031).
- Topic `Boards`: `Source/KanbanE.BL/Boards/Platzierung/` mit `Platzieren` (A00032); Ort zum Anlegen lesen im Topic `Boards`; das Lese-Repository aus I0050 (A00028) liest die Felder der Karte mit.
- Topics `Nummernkreise` (`Naechste`), `Ereignisse` (`aufgabe.angelegt`, Zugang) und `Benutzer` (Kürzel im angemeldeten Benutzer, Frage nach bekannten Kürzeln).
- Migration: `Source/KanbanE.BL/Migrationen/NNNN_aufgabe.sql`, nächste freie Nummer beim Bau (nach den Migrationen aus I0049 und I0050).
- Host: `Source/KanbanE.Web/Aufgaben/` mit `POST /api/aufgaben`; `Source/KanbanE.Web/Anmeldung/Werantwort.cs` mit `kuerzel`.
- Oberfläche: `Source/KanbanE.Web/wwwroot/tasten.js` (A00034), `aufgabe-neu.js` (A00033), Karte der Board-Sicht (A00030).
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/` (Eingaberegel), `Source/KanbanE.BL.IntegrationTests/Aufgaben/` und `…/Boards/` (Repositories, Interactor, Migration, Gleichzeitigkeit) und `Source/KanbanE.AcceptanceTests/` (Testfälle „Aufgabe anlegen“, Baustein „Aufgaben anlegen“ der Testumgebung).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0116–B0130). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Öffnen** (B0128, B0129): Tastenregister `n` im Ort „Board“ bzw. „+ Neue Aufgabe“ / „+“ → `<dialog>` mit `showModal()`; Kürzel aus `GET /api/wer` (B0117) als Vorbelegung
2. **Absenden** Strg+Enter bzw. Umschalt+Strg+Enter → `POST /api/aufgaben {titel, board, zustaendige, spalte?}` (B0126); während der Anfrage gesperrt, `repeat` ignoriert
3. **Anlegen** `AufgabeAnlegen.Ausfuehren(benutzer, slug, titel, zustaendige, spalte?)` (B0125)
   - 3.1 Titel und Zuständigenliste prüfen (B0118): ungültig → 400
   - 3.2 Kürzel auflösen (B0119): unbekannt → 400 `zustaendige.unbekannt`
   - 3.3 Recht „bearbeiten“ über `Rechte`: unsichtbar → 404, eingeladen → 403
   - 3.4 eine Transaktion: Board und Spalte unter Lesesperre (B0120) → Aufgabe und Zuständige (B0121) → Platz oben (B0122) → Ereignis und Zugang (B0124) → **zuletzt** nächste Nummer (B0123) und Eintrag in die eigene Zeile (B0121) → Commit
   - 3.5 nach dem Commit `IEreignisverteiler.Melden`
4. **Antwort** 201 `{id, nummer: {kreis, nummer, anzeige}, titel, board, spalte: {id, name}, zustaendige}` ohne `Location` (bis I0035)
5. **Sicht** (B0127, B0129): Fenster zu oder geleert; die Spalte wird einmal neu gelesen; die Karte zeigt `#Nummer Titel` und die Kürzel; fremde Sichten sehen sie beim nächsten Laden (Live mit I0070)
6. **Akzeptanztest** (B0130): Testsprache „Aufgabe anlegen“, derselbe Testfall gegen API- und Browser-Treiber (Leitplanke 10)

Artboard: `Dokumentation/Wireframes/D0010.dc.html` (Dialog D0010 Neue Aufgabe) gibt es noch nicht; der gestalter zeichnet es vor dem Bau (Zeichenauftrag im Bericht der Karte #94). Für diesen Slice gelten dann das Fenster über dem Board in seinen Zuständen (leer mit Vorbelegung, Eingabe, wird angelegt, Titel ungültig, fehlgeschlagen mit „Erneut versuchen“, offen für die nächste) und die Karte mit Nummer, Titel und Zuständigen in der Board-Sicht von `D0007.dc.html`. Ausgangspunkt sind `Dokumentation/Auftrag/Wireframes/Board.html` („+ Neue Aufgabe“, Kartenzeile) und `BoardHandy.html` („+ Neu“).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Migration `NNNN_aufgabe.sql`; der Weg `POST /api/aufgaben` in `KanbanE.Web/Aufgaben/`; `tasten.js` und `aufgabe-neu.js` in `wwwroot/`, eingebunden in die Board-Sicht.

- `Aufgabeneingabe` (DTO, immutable): getrimmter Titel, Zuständige ohne Doppel.
- `Aufgabeneingabepruefung` (Operation, pur): Titel + Kürzel → `Aufgabeneingabe` oder `TitelUngueltig` / `ZustaendigeUngueltig`.
- `Anlageort` (DTO, immutable): Board-Id, Standard-Kreis-Id, Spalte-Id, Spaltenname.
- `Aufgabenrepository` (Operation, Ressourcenzugriff): `void Einfuegen(SqlTransaktion tx, Guid id, Aufgabeneingabe eingabe, AngemeldeterBenutzer benutzer, DateTimeOffset zeitpunkt)`, `void NummerEintragen(SqlTransaktion tx, Guid id, int kreisId, long nummer)`
- `Platzierung` (Operation, Ressourcenzugriff): `void Platzieren(SqlTransaktion tx, int boardId, int spalteId, Guid aufgabeId, Platzwunsch wunsch)`
- `AufgabeAnlegen` (Integration, Interactor der Interaction): `Aufgabenanlageergebnis Ausfuehren(AngemeldeterBenutzer benutzer, string slug, string titel, Kuerzelliste? zustaendige, int? spalteId)` mit `Angelegt | TitelUngueltig | ZustaendigeUngueltig | ZustaendigeUnbekannt | BoardNichtGefunden | KeinRecht | SpalteUngueltig`.

### Änderungen an bestehenden Klassen

- `AngemeldeterBenutzer` (Topic `Benutzer`, mit `Id` aus I0049): zusätzlich `Kuerzel`; `Werantwort` zusätzlich `kuerzel`.
- `Nummernkreise` (aus I0049): `Naechste(tx, kreis, 1)`.
- `Ereignisse` (aus I0049): Arten `aufgabe.angelegt` und Zugang in `Spaltenwechsel`.
- Lese-Repository der Board-Sicht (aus I0050): Karten mit Nummer, Titel und Zuständigen; Platzhalter der Oberfläche entfällt.
- Testumgebung (aus I0050): Baustein „Aufgaben anlegen“ statt von Hand eingefügter Plätze, soweit praktisch; Plätze ohne Aufgabe brechen am neuen Fremdschlüssel.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. Eingaberegel und Tastenkombinationen sind pure Logik. Platz, Nummer, Historie, Fehlerpfade und Gleichzeitigkeit laufen gegen den Interactor auf einer echten Test-Datenbank. Antwortform, Rechte, 404-Rümpfe und Körpergrenze laufen über den API-Treiber gegen das echte Programm. Der Browser kommt für den Hot Path (`n` → Titel → Strg+Enter), für Umschalt+Strg+Enter, für die Tastatur-Schutzregeln und für die Fehler im Fenster zum Einsatz.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Aufgabeneingabepruefung`: Trimmen, 0/1/200/201 Codepunkte, Steuerzeichen, Doppel, 20/21 Kürzel.
- `kombinationAus` und Schutzregeln des Tastenregisters (Modultest ohne Browser).

**Integration:** Migration (gefilterter Index, Fremdschlüssel, Trigger), Repositories für Aufgabe, Platz, Nummer und Historie, Interactor mit Rechten, Haken an vier Stellen und 20 gleichzeitigen Aufrufen samt Zählern.
**E2E:** Der API-Treiber prüft Antwortform, Fehlercodes, Rechte, 404-Rümpfe Byte für Byte und 413. Der Browser-Treiber prüft Anlegen per Tastatur, Offenlassen, `n` im Eingabefeld, die gehaltene Taste und die Fehler im Fenster mit verzögertem Server.

## Abhängigkeiten

- Abhängig von: R00007 Board ansehen (I0050, rot, noch nicht gebaut) mit `Platz`, Lese-Repository und Board-Sicht; R00006 Board anlegen (I0049, rot, im Review) mit `Board`, `Spalte`, `Nummernkreis`, `BoardRecht`, `Ereignisse` und `AngemeldeterBenutzer` mit `Id`; R00005 Anmelden und abmelden (I0014) mit Anmeldepflicht, Herkunftsprüfung und `GET /api/wer`; ADR-0016, A00031–A00034.
- Blockiert: I0095 Schnelleingabe mit Kürzeln, I0096 Mehrere Aufgaben aus einer Liste, I0097 Aufgabe duplizieren, I0098 Nummer aus dem Nummernkreis, I0099 Aufgabe über ihre Adresse öffnen, I0062 Karte bewegen, I0035 Aufgaben seitenweise lesen, I0036 Sammelanfragen, I0037 Reservieren und freigeben und weitere mit `Braucht` I0094.

## Offene Fragen

- Keine blockierenden. Vorläufig gelten die Empfehlungen (planer, Karte #94; WBS „Offene Fragen“), Fragen an den product-owner:
  - Das Kürzel einer Person ist unveränderlich (Voraussetzung für Zuständige am Kürzel, ADR-0016 Entscheidung 2 A).
  - Der Titel hat 1–200 Zeichen.
  - Ein Wiederholen nach verlorener Antwort legt eine zweite Aufgabe an; das wird hingenommen, bis I0039 den `key` bringt.
- Mehr als 20 Zuständige sind 400 `zustaendige.ungueltig` (ADR-0016 nennt die Grenze, nicht den Code; Bestätigung durch den architekt).
- R00009 trägt die 20 gleichzeitigen Anlegen; I0098 übernimmt den Test als Bestand.
- „Kürzel“ steht im Domänenwissen ([Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)); „Zuständige“ fehlt dort noch (Frage an den fachspezialist).

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Nach R00007 sieht `mi` ihr Board, kann aber nichts darauf legen; ein Kanban ohne Karten ist kein Werkzeug. Öffnet `n` ein Fenster, in das sie nur den Titel tippt, und legt Strg+Enter die Aufgabe mit ihr als Zuständiger oben in die erste Spalte, dann erfasst sie Arbeit in Sekunden, ohne die Tastatur loszulassen, und Umschalt+Strg+Enter macht daraus eine Folge mehrerer Aufgaben. Weil Aufgabe, Platz, Nummer und Historie in einer Transaktion entstehen und die Nummer als letzter Schritt gezogen wird, bekommen auch 20 gleichzeitige Anlegende lückenlose Nummern, und ein Fehlschlag hinterlässt nichts. Weil der Platz oben aus einer fallenden Folge kommt, wird dabei keine andere Karte verschoben. Dieser Schreibweg ist der Hebel für alles Weitere: jede Karten-Interaction braucht zuerst eine Aufgabe, die es gibt.

## Missing-Docs

- Wie Kestrel in .NET 10 einen chunked gesendeten Körper über der Grenze von `IHttpMaxRequestBodySizeFeature` abweist (413 beim Lesen oder Abbruch der Verbindung); R00007 hat dieselbe Lücke für die Grenze 0.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Optionen stehen in ADR-0016):
- Erst der Weg über die API, das Fenster als eigener Slice: verworfen, weil Oberfläche und API ein Ablauf auf zwei Wegen sind und derselbe Testfall gegen beide läuft (WBS „Ein Ablauf, zwei Wege“, Leitplanke 10); das Fenster allein wäre nur eine Bubble.
- Ein Fenster „mit allen Feldern“ wie im Auftrag: verworfen, weil Klasse, Labels, Fälligkeit, Herkunft und Beschreibung ihre eigenen Karten haben (I0095 und D0011); hier entstehen nur Titel und Zuständige.
- Die 20 gleichzeitigen Anlegen erst mit I0098: verworfen, weil die Nummernvergabe hier entsteht und ein Fehler darin sonst bis I0098 unbemerkt bliebe.

**Außerhalb dieses Slices:** Schnelleingabe mit Kürzeln (I0095), Liste (I0096), Duplizieren (I0097), Aufgabe ohne Board und Nummer ausdrücklich setzen (I0098), Adresse der Aufgabe und `Location` (I0099, I0035), `key` gegen doppeltes Anlegen (I0039), Bewegen und Neuordnen (I0062, I0129), Verlauf mit Zugang und Anlegen als einer Zeile (I0043), Live in fremden Sichten (I0070), Personen und Agenten als Zuständige (I0019, I0133), Hilfe `?` und Tastenfolgen (D0018).

**Änderung 2026-11-28** (PO-Entscheidung #94, `AI-Team/po-entscheidungen.md`): Fehlerpfad-Kriterium um den unbestätigten Ausgang ergänzt, Frist 15 s je Anfrage (F21, PO-Entscheidung #49, wie R00006 und D0010) statt der vorgeschlagenen 10 s; Transaktionspunkt „Zugang in ihre Spalte“ statt „in die erste Spalte“ („+“ legt in jeder Spalte an); Zusatz „Wortlaute sind Vorschlag bis zur Freigabe des Artboards D0010“ im Kriterium und unter „Offene Fragen“ gestrichen (Wortlaute vom PO bestätigt).

**Umfang:** I0094: 15 Bubbles — 11 Standardmuster (2h), 4 unklar (2–4h): 30–38h, ungemessen (die bestätigten Ist-Zeiten aus R00002 und R00003 liegen mit 0,01–0,27 h unter der Untergrenze von 0,4 h je Bubble und sind kein Beleg; Richtwerte wie R00007).
