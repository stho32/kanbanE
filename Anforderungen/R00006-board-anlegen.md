---
id: R00006
status: Neu
datum: 2026-11-28
---

# R00006: Board anlegen

## Beschreibung

Ein angemeldeter Benutzer legt im Board-Umschalter ein neues Board mit einem Titel an. Das Board bekommt aus dem Titel eine feste Adresse (Slug), die Standardspalten „Zu erledigen“, „In Arbeit“ und „Erledigt“ mit der letzten als Abschlussspalte, einen eigenen Nummernkreis ab 1, und der Benutzer ist sein Administrator. Derselbe Ablauf steht Agenten über `POST /api/boards` offen. Eine schon vergebene Adresse und ein Titel, aus dem keine Adresse entsteht, werden mit Grund abgewiesen, und es bleibt nichts liegen.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Rechte je Board, der Ersteller ist Administrator), Zielbild 3 (Nummer aus Nummernkreisen), Zielbild 4 (jede Aktion eine Transaktion, unveränderliche Historie), Leitplanken 3 (Oberfläche spricht nur über die API), 6 (Rechte an einer Stelle), 7 (Integrität) und 12 (API p95 unter 300 ms).

## User Stories

Als Mitarbeiterin `mi`, die für ein neues Vorhaben einen eigenen Arbeitsplatz braucht,
möchte ich im Board-Umschalter ein Board mit einem Titel anlegen,
damit ich sofort ein Board mit den üblichen Spalten habe, das ich als Administratorin einrichten und teilen kann.

### US-1

**Board im Umschalter anlegen**

- **Gegeben** ich bin als `mi` angemeldet und habe noch kein Board
- **Wenn** ich im Umschalter in der Kopfzeile „Board anlegen“ wähle und „Entwicklung“ anlege
- **Dann** nennt der Umschalter „Entwicklung“ als aktuelles Board, und die Adresse im Browser endet auf `#/board/entwicklung`

### US-2

**Die Adresse ist schon vergeben**

- **Gegeben** ich habe „Entwicklung“ schon angelegt
- **Wenn** ich im Umschalter noch einmal „Entwicklung“ anlegen will
- **Dann** sehe ich „Es gibt schon ein Board unter der Adresse entwicklung.“, mein Titel bleibt im Feld stehen, der Umschalter nennt weiterhin „Entwicklung“ mit der Adresse `#/board/entwicklung`, und es gibt weiterhin nur ein Board „Entwicklung“

### US-3

**Aus dem Titel entsteht keine Adresse**

- **Gegeben** ich bin als `mi` angemeldet
- **Wenn** ich im Umschalter ein Board mit dem Titel „!!!“ anlegen will
- **Dann** sehe ich „Aus diesem Titel entsteht keine Adresse — er braucht mindestens einen der Buchstaben a–z, ä, ö, ü, ß oder eine Ziffer.“, und es ist kein Board entstanden

### US-4

**Ein Client legt das Board über die API an**

- **Gegeben** ein Client mit der Sitzung von `mi`
- **Wenn** er `POST /api/boards` mit `{"titel": "Käse & Öl!"}` sendet
- **Dann** antwortet kanbanE 201 mit `Location: /api/boards/kaese-oel`, das Board hat die Spalten „Zu erledigen“, „In Arbeit“ und „Erledigt“ mit „Erledigt“ als Abschlussspalte, seinen eigenen Nummernkreis mit der nächsten Nummer 1, und `mi` ist Administrator

### US-5

**Ohne Anmeldung kein Board**

- **Gegeben** eine eingerichtete Instanz
- **Wenn** ein Client ohne Sitzung `POST /api/boards` mit „Entwicklung“ sendet
- **Dann** antwortet kanbanE 401 `anmeldung.erforderlich`, und es gibt danach kein Board

### US-6

**Die Adresse ist lang und das Fenster schmal**

- **Gegeben** es gibt ein Board mit einer Adresse aus 40 Zeichen und mein Fenster ist 320 px breit
- **Wenn** ich ein Board mit demselben Titel anlegen will
- **Dann** sehe ich die ganze Adresse in der Meldung „Es gibt schon ein Board unter der Adresse …“, und die Seite lässt sich nicht quer scrollen

### US-7

**Das Anlegen lässt sich nicht bestätigen**

- **Gegeben** ich lege „Planung“ an, und die Verbindung bricht ab oder es kommt 15 Sekunden keine Antwort
- **Wenn** die Frist abläuft
- **Dann** bleibt „Planung“ im Feld, ich lese „Das Anlegen konnte nicht bestätigt werden. Das Board kann trotzdem angelegt worden sein.“, und der Umschalter und die Adresse zeigen unverändert mein bisheriges Board

## Funktionale Anforderungen

- Jeder angemeldete Benutzer darf ein Board anlegen; er wird dessen Administrator. Das gilt später auch für den Key eines Agenten: Der Benutzer des Keys wird Administrator, der Agent selbst ändert die Einstellungen des Boards trotzdem nie (Entscheidung des product-owner, Karte #49; Kriterium bei I0046).
- Der Titel wird getrimmt und muss 1 bis 100 Zeichen lang sein, gezählt in Unicode-Codepunkten.
- Der Slug entsteht aus dem Titel: Kleinschreibung, `ä→ae`, `ö→oe`, `ü→ue`, `ß→ss`, jede Folge anderer Zeichen außer `a–z` und `0–9` wird ein `-`, Ränder ohne `-`, auf 40 Zeichen gekürzt und danach wieder ohne `-` am Ende. Danach ändert er sich nie.
- Bleibt aus einem Titel nach dieser Regel kein Zeichen übrig (etwa „!!!“ oder „日本語“), ergibt er keinen Slug und wird abgewiesen.
- Ein Slug, den es schon gibt, wird nicht ein zweites Mal vergeben; das Anlegen wird mit 409 abgewiesen.
- Ein neues Board hat genau die Spalten „Zu erledigen“, „In Arbeit“ und „Erledigt“ in dieser Reihenfolge; die letzte ist die Abschlussspalte.
- Ein neues Board hat einen eigenen Nummernkreis ohne Präfix, dessen erste Nummer 1 ist.
- Das Anlegen steht als Ereignis „angelegt“ in der Historie des Boards, mit Benutzer und Zeitpunkt.
- Der Umschalter in der Kopfzeile bietet „Board anlegen“ an. Nach dem Anlegen ist das neue Board das aktuelle, und die Adresse der Oberfläche ist `#/board/<slug>`.

## Nicht-funktionale Anforderungen

- Integrität: Nummernkreis, Board, drei Spalten, Administratorrecht und Ereignis entstehen in einer Transaktion. Scheitert ein Schritt, bleibt nichts davon (Leitplanke 7, ADR-0013).
- Nebenläufigkeit: Über die Eindeutigkeit des Slugs entscheidet allein der Schlüssel der Datenbank, keine Abfrage vorab (ADR-0013, Punkt 6).
- Integrität: Die Historie ist nur anhängend; `UPDATE` und `DELETE` auf die Ereignistabelle werden abgewiesen (ADR-0014).
- Live: Das Ereignis wird erst nach dem Commit gemeldet (ADR-0007, ADR-0014 Punkt 8). Bis I0070 nimmt ein leerer Verteiler es an.
- Sicherheit: Anlegen verlangt eine Anmeldung und eine Anfrage aus der eigenen Herkunft (Vorgaben aus R00005). Der Endpunkt prüft keine Rechte selbst; das tut `Rechte` (ADR-0007).
- Leistung: Anlegen im 95. Perzentil unter 300 ms (Leitplanke 12, grobe Schranke, kein Gate).
- Protokoll: Der Titel ist Benutzereingabe und steht nie im Wortlaut im Protokoll, nur der Slug oder die Board-Id.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. In allen Beispielen sind `mi` und `jb` angemeldete Benutzer ohne Superadmin-Recht; bis I0019 legt die Testsprache beide an (R00005).

### Anlegen

- [ ] Gegeben `mi` hat noch kein Board, wenn er im Umschalter „Board anlegen“ wählt und „Entwicklung“ anlegt, dann nennt der Umschalter „Entwicklung“ als aktuelles Board, und die Adresse ist `#/board/entwicklung`. (Browser-E2E: einziger Oberflächenweg des Slices)
- [ ] Gegeben `mi`, wenn ein Client `POST /api/boards` mit `{"titel": "Entwicklung"}` sendet, dann ist die Antwort 201 mit `Location: /api/boards/entwicklung`, und der Rumpf nennt Slug `entwicklung`, Titel „Entwicklung“, genau drei Spalten in der Reihenfolge „Zu erledigen“, „In Arbeit“, „Erledigt“, von denen nur „Erledigt“ Abschlussspalte ist, den eigenen Nummernkreis `entwicklung` ohne Präfix mit der nächsten Nummer 1 und das Recht `administrator`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben `mi` hat „Entwicklung“ angelegt, wenn die Rechte und die Historie des Boards gelesen werden, dann ist `mi` Administrator, `jb` hat auf diesem Board kein Recht, auch nicht „eingeladen“, und die Historie enthält genau ein Ereignis `board.angelegt` mit `mi` als Benutzer, Slug und Titel, nicht nachgetragen; der Verteiler bekam es erst, als es schon gespeichert war. (Integrationstest gegen `BoardAnlegen`, `Rechte` und aufzeichnenden Verteiler; die Historie lesend über das Repository, bis I0043 sie über die API liefert)

### Adresse aus dem Titel

- [ ] Gegeben die Titel „Käse & Öl!“, „  --A  B--  “ und 39 × „a“ gefolgt von „ b“ (41 Zeichen), wenn daraus der Slug entsteht, dann lautet er `kaese-oel`, `a-b` bzw. 39 × `a`: Rohform `a…a-b` mit 41 Zeichen, auf 40 gekürzt `a…a-`, das `-` am Ende gestrichen. Jeder erzeugte Slug passt auf `^[a-z0-9-]{1,40}$` und beginnt und endet nicht mit `-`. (Unit: Titel prüfen und Slug ableiten)
- [ ] Gegeben `mi`, wenn ein Client die Titel „“, „   “, „!!!“, „日本語“ oder einen Titel aus 101 Zeichen sendet, dann ist die Antwort jeweils 400 `{fehler}` mit dem Grund (leer, zu lang, ohne Adresse), und es gibt danach kein Board. Ein Titel aus genau 100 Zeichen wird angelegt. (Unit für die Regel; Akzeptanztest über den API-Treiber für „!!!“, 101 und 100 Zeichen)

### Vergeben und nichts halb

- [ ] Gegeben das Board `entwicklung` von `mi`, wenn `mi` „entwicklung!“ anlegt, dann ist die Antwort 409 `{fehler}` mit der Adresse `entwicklung`, und es gibt weiterhin genau ein Board, einen Nummernkreis `entwicklung`, drei Spalten, eine Rechtezeile und ein Ereignis `board.angelegt`. Legen 20 Clients gleichzeitig „Entwicklung“ an, ist genau eine Antwort 201 und 19 sind 409, mit denselben Zahlen. (Akzeptanztest über den API-Treiber für den einzelnen Konflikt; Integrationstest gegen `BoardAnlegen` für die 20 gleichzeitigen, gezählt je Tabelle)
- [ ] Gegeben das Einfügen der dritten Spalte scheitert, wenn `mi` „Entwicklung“ anlegt, dann gibt es danach weder Board noch Nummernkreis noch Spalte noch Rechtezeile noch Ereignis, und der Verteiler bekam nichts; dasselbe Anlegen ohne den Fehler gelingt. (Integrationstest gegen `BoardAnlegen` mit Haken am Repository)

### Nur angemeldet, Fehler sichtbar

- [ ] Gegeben eine eingerichtete Instanz, wenn ein Client ohne Sitzung `POST /api/boards` mit „Entwicklung“ sendet, dann ist die Antwort 401 `{"fehler": "anmeldung.erforderlich"}`; mit der Sitzung von `mi` und `Origin: https://fremd.example` ist sie 403 `{"fehler": "herkunft.unzulaessig"}`. In beiden Fällen gibt es danach kein Board. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben `mi` hat „Entwicklung“ angelegt (der Umschalter nennt „Entwicklung“, die Adresse ist `#/board/entwicklung`), wenn er im Umschalter erneut „Entwicklung“ bzw. „!!!“ anlegen will, dann sieht er „Es gibt schon ein Board unter der Adresse entwicklung.“ bzw. „Aus diesem Titel entsteht keine Adresse — er braucht mindestens einen der Buchstaben a–z, ä, ö, ü, ß oder eine Ziffer.“, seine Eingabe bleibt stehen, der Fokus bleibt im Feld, und es ist kein weiteres Board entstanden. Nach diesen beiden Fällen und nach „Abbrechen“ oder Esc nennt der Umschalter weiterhin „Entwicklung“, und die Adresse bleibt `#/board/entwicklung`, bis eine neue 201 eintrifft. Gegeben ein Board mit der Adresse aus 40 × `a` und ein Fenster von 320 px Breite, dann steht die 409-Meldung mit allen 40 Zeichen der Adresse sichtbar im Fenster, und die Seite scrollt nicht quer (`scrollWidth` gleich `clientWidth`). (Browser-E2E: Fehlerpfad durch die Oberfläche und Darstellung bei 320 px)
- [ ] Gegeben `mi` legt „Planung“ an, und die Antwort bleibt aus (Netzabbruch oder 15 s ohne Antwort, die Frist je Anfrage), wenn die Frist abläuft, dann bleibt der Titel „Planung“ im Feld, die Meldung lautet „Das Anlegen konnte nicht bestätigt werden. Das Board kann trotzdem angelegt worden sein.“ (nicht „nicht geklappt“), der Fokus steht auf der Meldung, „Anlegen“ ist wieder bedienbar, und Umschalter und Adresse bleiben unverändert; erst eine spätere 201 ändert sie. (Browser-E2E mit verzögert oder gar nicht antwortendem Server; die Frist ist im Test verkürzbar, kein Warten auf die Wanduhr)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0009 und ADR-0013 (Punkt 7: je Tabelle ein Schreiber):

- Topic `Boards`: `Source/KanbanE.BL/Boards/` mit `BoardAnlegen`, Titel- und Slug-Regel und dem Repository für `Board` und `Spalte`; darin `Boards/Rechte/` für `BoardRecht` (A00015, A00024).
- Topic `Nummernkreise`: `Source/KanbanE.BL/Nummernkreise/` (A00025). Topic `Ereignisse`: `Source/KanbanE.BL/Ereignisse/` mit `IEreignisverteiler` (A00026).
- Topic `Benutzer`: `AngemeldeterBenutzer` bekommt den Schlüssel des Benutzers (A00021).
- Migration: `Source/KanbanE.BL/Migrationen/NNNN_boards.sql`, nächste freie Nummer beim Bau.
- Host: `Source/KanbanE.Web/Boards/` mit dem Endpunkt `POST /api/boards`; die Oberfläche liegt in `Source/KanbanE.Web/wwwroot/`.
- Tests: `Source/KanbanE.BL.Tests/Boards/` (Titel und Slug), `Source/KanbanE.BL.IntegrationTests/` mit `Boards/`, `Nummernkreise/`, `Ereignisse/`, `Migrationen/` sowie `Source/KanbanE.AcceptanceTests/` (Testfälle „Board anlegen“).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0080–B0090). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **`POST /api/boards`** (B0088): Einrichtungssperre, Herkunft und Anmeldepflicht aus R00003/R00005 greifen vorher; nicht JSON → 415, Feld `titel` fehlt → 400
2. **`BoardAnlegen.Ausfuehren(benutzer, titel)`** (B0087)
   - 2.1 Titel prüfen und Slug ableiten (B0082): `TitelUngueltig` mit Grund → 400
   - 2.2 eine `InTransaktionAsync`:
     - 2.2.1 eigenen Nummernkreis anlegen (B0083)
     - 2.2.2 Board einfügen; Verletzung des eindeutigen Slugs → `SlugVergeben`, Rollback → 409 (B0084)
     - 2.2.3 drei Spalten einfügen (B0084)
     - 2.2.4 `Rechte.Gewaehren(tx, board, benutzer, Administrator)` (B0085)
     - 2.2.5 `Ereignisse.Anhaengen(tx, board.angelegt)` (B0086)
   - 2.3 nach dem Commit `IEreignisverteiler.Melden(ereignis)` (B0086, bis I0070 leer)
3. **Antwort** 201 mit `Location: /api/boards/<slug>` und `{slug, titel, spalten: [{id, name, abschluss}], nummernkreis: {art: "eigen", kennung, naechste: 1}, recht: "administrator"}`; Fehlercodes als Vorschlag `board.titel-leer`, `board.titel-zu-lang`, `board.titel-ohne-adresse`, `board.adresse-vergeben` (mit `slug`)
4. **Oberfläche** (B0089): Umschalter in der Kopfzeile → „Board anlegen“ → Titel → `POST` (Frist 15 s, F21) → Umschalter und Adresse `#/board/<slug>` bzw. Meldung je Fehlercode; Formularzustand und aktuelles Board werden unabhängig geführt: Fehler, Abbruch und unbestätigter Ausgang ändern weder Boardname noch Adresse
5. **Akzeptanztest** (B0090): Testsprache „Board anlegen“, derselbe Testfall gegen API- und Browser-Treiber, wo beide den Ablauf bieten (Leitplanke 10)

Artboard: `Dokumentation/Wireframes/D0007.dc.html` (Dialog D0007 Board). Der gestalter zeichnet es vor dem Bau. Für diesen Slice gelten nur der Umschalter in der Kopfzeile mit „Board anlegen“ und die Zustände: kein Board, Eingabe, wird gesendet, vergeben, ohne Adresse, fehlgeschlagen, nicht bestätigt, abgebrochen, angelegt (freigegeben von product-owner, Karte #49). Das Artboard bindet auch die dauerhafte Live-Region („Board wird angelegt …“) und die Fokusfolge. Ausgangspunkt ist die Kopfzeile von `Dokumentation/Auftrag/Wireframes/Board.html` und `BoardHandy.html`. Das geöffnete Menü zeigt kein Wireframe; Vorlage ist das Popover „Boards“ aus kanbanD `web/ansicht.js:564`, ausgelegt nach Material 3. Liste und Suche im Umschalter gehören I0051, das Board selbst I0050.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Migration `NNNN_boards.sql`; der Endpunkt `POST /api/boards` in `Program.cs` bzw. `KanbanE.Web/Boards/`; der Umschalter in der Kopfzeile von `index.html`.

- `Boardtitel` (DTO, immutable): getrimmter Titel und Slug.
- `Boardtitelpruefung` (Operation, pur): Titel → `Boardtitel` oder `TitelUngueltig` (leer, zu lang, ohne Adresse).
  - `Titelergebnis Pruefe(string titel)`
- `Boardanlageergebnis` (DTO, immutable): `Angelegt` (Board), `TitelUngueltig` (Grund), `SlugVergeben` (Slug).
- `Boardrepository` (Operation, Ressourcenzugriff): Board und Spalten in der Transaktion einfügen, Schlüsselverletzung übersetzt.
- `Nummernkreisrepository` (Operation, Ressourcenzugriff): `long EigenenAnlegen(SqlTransaktion tx, string slug)`
- `Rechte` (Operation, Ressourcenzugriff im Unterordner `Boards/Rechte/`): `void Gewaehren(SqlTransaktion tx, int boardId, int benutzerId, Boardstufe stufe)`, `bool Darf(AngemeldeterBenutzer benutzer, int boardId, Boardstufe stufe)`
- `Ereignisse` (Operation, Ressourcenzugriff): `GeschriebenesEreignis Anhaengen(SqlTransaktion tx, Boardereignis ereignis)`
- `IEreignisverteiler` (Interface, zwei Implementationen: leer, aufzeichnend im Test): `void Melden(GeschriebenesEreignis ereignis)`
- `BoardAnlegen` (Integration, Interactor der Interaction): `Boardanlageergebnis Ausfuehren(AngemeldeterBenutzer benutzer, string titel)`

### Änderungen an bestehenden Klassen

- `AngemeldeterBenutzer` (Topic `Benutzer`): bekommt `Id`; `Sitzung.Aufloesen` füllt sie (heute `(Anmeldename, IstSuperadmin)`, I0012/I0014).
- `index.html`: Umschalter in der Kopfzeile mit „Board anlegen“, Adresse `#/board/<slug>`.
- Testsprache und Treiber (B0079): Benutzer `jb` anlegen, Board anlegen über API und Browser, Zeilen je Tabelle zählen.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. Die Titel- und Slug-Regel ist pure Logik. Transaktion, Nebenläufigkeit, Rechte und Historie laufen gegen `BoardAnlegen` auf einer echten Test-Datenbank. Antwortform, Fehlercodes, Anmeldung und Herkunft laufen gegen das echte Programm über den API-Treiber. Der Browser kommt nur für den Weg über den Umschalter und dessen Fehlerpfad zum Einsatz.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Boardtitelpruefung`: Umlaute, Folgen von Sonderzeichen, Ränder, Kürzung an der 40, Grenzen 100/101, leer, ohne Adresse; Rücklese-Probe gegen `^[a-z0-9-]{1,40}$`.

**Integration:** Migration (Tabellen, Eindeutigkeit, Trigger 50001, `TRUNCATE` dokumentiert), Nummernkreis, Board und Spalten, Rechte, Ereignis, `BoardAnlegen` mit 20 gleichzeitigen Aufrufen, mit Haken an der dritten Spalte und mit aufzeichnendem Verteiler.
**E2E:** Der API-Treiber prüft 201 mit Rumpf und `Location`, 400, 409, 401 und 403. Der Browser-Treiber prüft das Anlegen im Umschalter, die beiden Meldungen samt unverändertem aktuellem Board, die 409 bei 320 px und den unbestätigten Ausgang (verzögerter oder ausbleibender Server).

## Abhängigkeiten

- Abhängig von: R00005 Anmelden und abmelden (I0014, rot, im Bau auf `karte/14`) mit Anmeldepflicht, Herkunftsprüfung und `AngemeldeterBenutzer`; R00003 Superadmin-Passwort festlegen (I0012, rot, auf `karte/12`) mit `dbo.Benutzer`; ADR-0007, ADR-0013, ADR-0014, A00015, A00021, A00024–A00026.
- Blockiert: I0025 Boardübergreifende Nummernkreise, I0050 Board ansehen, I0051 Board wechseln, I0083 Board umbenennen, I0084 Board duplizieren, I0085 Board archivieren und zurückholen, I0086 Board löschen, I0087 Rechte vergeben und entziehen (alle `Braucht` I0049).

## Offene Fragen

- Keine blockierenden. Der Hinweis der Meldung „nicht bestätigt“ (im Artboard: Board-Liste im Umschalter nachsehen) zeigt auf I0051; bis dahin steht in der Meldung nur der Satz, dass das Board trotzdem angelegt sein kann (Entscheidung des product-owner, Karte #49). Vorläufig gilt die Empfehlung (planer, Karte #49):
  - Die 409 verrät einem Benutzer die Adresse eines Boards, das er nicht sieht (nicht Titel oder Inhalt). Empfehlung: 409 beibehalten, kein angehängtes Suffix; Frage an den product-owner.
  - Das Kriterium „Agent legt Board an, ändert aber dessen Einstellungen nie“ (PO #49) gehört zu I0046, weil Keys und Board-Einstellungen hier fehlen.
  - Nach dem Neuladen kennt die Oberfläche bis I0050 kein aktuelles Board; dazu gibt es hier kein Kriterium.
  - Die Fehlercodes und die Felder `abschluss` und `naechste` im Rumpf sind Vorschlag; das Kriterium verlangt nur, dass Abschlussspalte und nächste Nummer in der Antwort stehen.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Nach der Anmeldung steht `mi` vor einer leeren Instanz: Ohne Board gibt es keinen Ort für Aufgaben, Rechte oder Berichte. Kann `mi` im Umschalter ein Board anlegen, entsteht in einer Transaktion alles, was die folgenden Slices voraussetzen: die feste Adresse für Links und Bezeichnungen wie `entwicklung#12`, Spalten mit eigener Identität für Historie und Berichte, der eigene Nummernkreis für die erste Aufgabe und das Administratorrecht, ohne das niemand das Board einrichten oder teilen könnte. Weil die Eindeutigkeit allein der Schlüssel entscheidet und alles in einer Transaktion steht, entstehen auch bei gleichzeitigen Anfragen weder doppelte noch halbe Boards. Das Ereignis `board.angelegt` legt den Anfang der Historie, aus der später Verlauf und Berichte gerechnet werden. Darum ist das Anlegen der Hebel: Ein späterer Nachbau von Schlüssel, Kreis oder Historie müsste jedes schon gebaute Fachobjekt umziehen.

## Missing-Docs

- Wie sich in .NET 10 mit `Microsoft.Data.SqlClient` die Verletzung eines eindeutigen Index (2601/2627) innerhalb von `InTransaktionAsync` übersetzen lässt, ohne die Transaktion in einem unbrauchbaren Zustand zurückzulassen; die Probe des architekt belegt nur die Fehlernummern.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Optionen stehen in ADR-0013 und ADR-0014):
- Nur die API, der Umschalter später mit I0050: verworfen, weil das Fertig-Kriterium das Anlegen „im Umschalter“ verlangt und der Mensch sonst kein Board anlegen könnte.
- Anlegen samt Board-Ansicht mit Spalten nach dem Neuladen: verworfen, weil das I0050 Board ansehen vorwegnimmt und den Slice über eine zweite Interaction streckt.
- Spalten beim Anlegen frei wählen (kanbanD `{titel, spalten?}`): verworfen; der Auftrag nennt nur die Standardspalten, das Einrichten gehört I0075.

**Außerhalb dieses Slices:** Board ansehen und zuletzt benutztes Board öffnen (I0050), Liste und Suche im Umschalter (I0051), Kürzel `b` (I0161), Umbenennen (I0083), Duplizieren (I0084), Archivieren (I0085), Löschen samt „Slug nie wieder vergeben“ (I0086), Rechte vergeben (I0087), Sichtbarkeit 404/403 beim Lesen (I0090), Anlegen mit Key und Agentenregel (I0031, I0046), Ereignisstrom (I0070), Historie über die API (I0043).

**Umfang:** I0049: 11 Bubbles — 6 Standardmuster (2h), 5 unklar (2–4h): 22–32h, ungemessen (die bestätigten Ist-Zeiten aus R00002 liegen mit 0,01–0,05 h unter der Untergrenze von 0,4 h je Bubble und sind kein Beleg; Richtwerte wie R00005).
