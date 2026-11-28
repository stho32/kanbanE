# Anforderungen (Entwurf) — kanband

Entwurf aus dem Vorgänger kanbanD, geordnet nach den Abschnitten der Auftragsbeschreibung `Dokumentation/Auftrag/kanbanE-auftrag.md`. Die Auftragsbeschreibung ist die Vorgabe; dieser Entwurf liefert das Verhalten, das kanbanD heute zeigt, als prüfbare Kriterien dazu. IDs vergibt `/anforderung`, wenn der Betreiber den Slice will.

Lesart:
- **Herkunft** nennt die Zeilen in `herkunft.md`.
- **Notiz** `Auftrag ändert …`: der Auftrag weicht bewusst von kanbanD ab; das Kriterium folgt dem Auftrag.
- **Notiz** `offen → Fnn`: kanbanD kann es, der Auftrag schweigt; das Kriterium steht unter Vorbehalt der Antwort in `offene-fragen.md`.
- **Notiz** `nachträglich gefunden`: im Code gebaut, in keiner Anforderung von kanbanD beschrieben.
- Neues aus dem Auftrag ohne Gegenstück in kanbanD (Datenbank, Anmeldung, Rechte, Nummernkreise, Portfolio-Fever-Chart) steht nur als Rahmen hier; seine Kriterien entstehen aus dem Auftrag, nicht aus dem Vorgänger.

## 1 kanbanE, Datenbank, Mengengerüst (Kandidat für den Rahmen der Application)

### Betrieb ohne Ordner und ohne Browserstart (Kandidat für eine Interaction)
Herkunft: H534, H007, H010, H009, H008, H015
- [ ] Gegeben eine Konfiguration mit Datenbank, Adresse und Port 7420, wenn kanbanE startet, dann nimmt es auf Port 7420 Anfragen an und öffnet keinen Browser.
- [ ] Gegeben Port 7420 ist belegt, wenn kanbanE startet, dann startet es nicht und nennt den Port (offen → F11; kanbanD weicht auf den nächsten freien Port aus).
- [ ] Gegeben die Konfiguration nennt die Protokollstufe „warn“, wenn eine Anfrage abgewiesen wird, dann steht eine Zeile im Protokoll (offen → F12).
Notiz: Auftrag ändert Start: kein Ordner, kein Git, kein Browser.

### Eine Aktion, eine Transaktion (Kandidat für eine Interaction)
Herkunft: H003, H017, H014, H004, H019
- [ ] Gegeben eine Sammelanfrage über 3 Karten, deren dritte ungültig ist, wenn sie ausgeführt wird, dann ist keine der 3 Karten geändert und die Antwort ist 400 `{fehler}`.
- [ ] Gegeben eine Sammelanfrage mit 5001 Einträgen, wenn sie eingeht, dann antwortet kanbanE 400 „höchstens 5000“ und liest und schreibt nichts.
Notiz: Auftrag ändert „ein Commit je Aktion“ in „eine Transaktion je Aktion“.

### Kultur und Zeitpunkte (Kandidat für eine Interaction)
Herkunft: H001, H002, H006, H018, H016, H021
- [ ] Gegeben ein Zeiteintrag am 2026-11-13 10:34 Ortszeit (UTC+1), wenn er in der Oberfläche steht, dann lautet er „13.11.2026 10:34“, und die API liefert `2026-11-13T10:34+01:00`.
- [ ] Gegeben ein Bericht über die Zeitumstellung am 2026-10-25, wenn der Tag gezählt wird, dann hat er 25 Stunden und erscheint einmal.

### Protokoll abgewiesener Anfragen (Kandidat für eine Interaction)
Herkunft: H321, H335, H340, H345, H005
- [ ] Gegeben ein Aufruf mit ungültigem Key und Titel „Marke-XY“, wenn er mit 401 abgewiesen wird, dann steht eine Zeile mit Ursache im Protokoll, ohne „Marke-XY“ und ohne den Key.
- [ ] Gegeben 100 Anfragen werden in einer Sekunde mit 503 abgewiesen, wenn das Protokoll geschrieben wird, dann steht dort eine Episode mit Zahl und Dauer statt 100 Zeilen (offen → F13).

## 2 Anmeldung und Identität (Kandidat für einen Dialog)

### Handelnde Person (Kandidat für eine Interaction)
Herkunft: H022, H024, H023, H327, H046
- [ ] Gegeben ein angemeldeter Benutzer `st`, wenn er eine Karte bewegt, dann nennt die Historie `st` als handelnde Person.
- [ ] Gegeben ein Key des Benutzers `st` und `X-KanbanE-Wer: entw`, wenn `entw` eine Person der Art Agent ist und eine Karte anlegt, dann nennt die Historie `entw` und `st`.
- [ ] Gegeben ein Key des Benutzers `st`, wenn er `GET /api/wer` mit `X-KanbanE-Wer: entw` ruft, dann nennt die Antwort Benutzer `st` und Person `entw` (offen → F08).
Notiz: Auftrag ändert die Identitätswahl je Tab in Anmeldung; Anmeldung, Passwort, Superadmin und API-Keys sind neu und kommen aus dem Auftrag.

## 3 Rechte (Kandidat für einen Dialog)

Kein Gegenstück in kanbanD („Full-Trust“, H533). Die Regeln für Agenten (Abschnitt 5) gelten zusätzlich zu den Rechten.

## 4 Einrichten: Erster Start, Personen, Klassen, Signale, Anwendungen (Kandidat für einen Dialog)

### Personen anlegen und stilllegen (Kandidat für eine Interaction)
Herkunft: H026, H031, H036, H037, H038, H039, H046
- [ ] Gegeben keine Person `entw`, wenn ein Benutzer `{kuerzel: "entw", name: "Entwickler", art: "agent"}` anlegt, dann antwortet die API 201 mit der Person.
- [ ] Gegeben eine Person `entw`, wenn sie erneut angelegt wird, dann antwortet die API 409 und nichts ändert sich.
- [ ] Gegeben das Kürzel `Entwickler1`, wenn es angelegt werden soll, dann antwortet die API 400 (1–8 Kleinbuchstaben oder Ziffern; offen → F07).
- [ ] Gegeben eine Person mit Zeiten, wenn sie stillgelegt wird, dann bleiben ihre Zeiten und Zuständigkeiten lesbar und sie erscheint nicht mehr in der Auswahl der Zuständigen.
- [ ] Gegeben eine stillgelegte Person, wenn sie zurückgeholt wird, dann erscheint sie wieder in der Auswahl (offen → F06).

### Klassen je Board mit Vorgabe der Instanz (Kandidat für eine Interaction)
Herkunft: H032, H050, H104, H045, H047, H053, H054, H052
- [ ] Gegeben die Instanz führt `bug` und `feature`, das Board keine eigenen Klassen, wenn das Board gezeigt wird, dann bietet es `bug` und `feature` an.
- [ ] Gegeben das Board führt eigene Klassen `{risiko}`, wenn eine Karte mit Klasse `bug` darauf liegt, dann steht `bug` als Text ohne Farbe auf der Karte und bleibt an der Aufgabe.
- [ ] Gegeben ein Board führt ausdrücklich keine Klassen, wenn es gezeigt wird, dann bietet es keine Klasse an.
- [ ] Gegeben eine Aufgabe nur auf Boards ohne `risiko`, wenn sie `risiko` bekommen soll, dann antwortet die API 400 mit Board und Schlüssel (offen → F24).
- [ ] Gegeben die Palette von 16 Klassenfarben, wenn eine Klasse eine Farbe bekommt, dann stammt sie aus der Palette (offen → F23).

### Signale (Kandidat für eine Interaction)
Herkunft: H029, H030, H196, H197, H118, H117
- [ ] Gegeben das Signal `fragen` ist eingerichtet, wenn ein Agent es an einer Aufgabe setzt, dann trägt die Karte eine pulsierende Fackel in der Signalfarbe und der Spaltenkopf zeigt die Zahl 1.
- [ ] Gegeben das Signal `xyz` ist nicht eingerichtet, wenn es gesetzt werden soll, dann antwortet die API 400.
- [ ] Gegeben eine Aufgabe fällig heute und nicht in der Abschlussspalte, wenn das Board gezeigt wird, dann trägt sie das Signal `due` (bernstein), bei überschrittener Fälligkeit rot; gespeichert wird `due` nicht.
- [ ] Gegeben „Signale oben“ ist an, wenn eine Spalte Karten mit und ohne Signal hat, dann stehen die mit Signal oben, sonst in Board-Reihenfolge; die gespeicherte Reihenfolge ändert sich nicht.
- [ ] Gegeben der Filter `signal:any`, wenn das Board gefiltert wird, dann bleiben nur Karten mit mindestens einem Signal (offen → F03); ein Klick auf die Signalzahl setzt `signal:<schlüssel>` (offen → F05).
- [ ] Gegeben reduzierte Bewegung im System, wenn eine Karte ein Signal trägt, dann pulsiert nichts.

### Register der Anwendungen und Bindung (Kandidat für eine Interaction)
Herkunft: H027, H028, H033, H034, H041, H103, H048, H043, H051
- [ ] Gegeben das Register führt `kd: kanbanD` mit Repository-Text `ssh://host/kanbanD`, wenn ein Agent die Anwendungen liest, dann bekommt er Kürzel, Name und den Text unverändert; kanbanE greift nie auf den Text zu.
- [ ] Gegeben ein Board ohne Bindung und genau eine registrierte Anwendung, wenn das Board gelesen wird, dann ist es an keine Anwendung gebunden.
- [ ] Gegeben ein Verweis ohne Kürzel, wenn er gesetzt werden soll, dann antwortet die API 400 (offen → F32).
Notiz: Auftrag ändert: keine implizite Bindung bei genau einer Anwendung, keine Erreichbarkeitsprüfung des Repositorys.

### Erster Start (Kandidat für eine Interaction)
Herkunft: H025, H044, H560, H055
Notiz: Auftrag ändert vollständig: statt „ich, Agenten, Board, Spalten“ fragt kanbanE Superadmin-Passwort und Ablageordner; Kriterien aus dem Auftrag und `Dokumentation/Auftrag/Wireframes/ErsterStart.html`.

## 5 Board (Kandidat für einen Dialog)

### Board ansehen und wechseln (Kandidat für eine Interaction)
Herkunft: H056, H059, H064, H110, H119, H092, H096, H093, H137
- [ ] Gegeben ein neues Board „Entwicklung“, wenn es angelegt wird, dann hat es die Spalten „Zu erledigen“, „In Arbeit“, „Erledigt“, und die letzte ist die Abschlussspalte.
- [ ] Gegeben ein Benutzer war zuletzt auf „Entwicklung“, wenn er sich neu anmeldet, dann öffnet sich „Entwicklung“ (Auftrag ändert: je Benutzer statt je Browser).
- [ ] Gegeben 1000 Boards, wenn der Umschalter geöffnet wird, dann zeigt er die zuletzt benutzten und findet die übrigen über die Suche.

### Board umbenennen, duplizieren, archivieren, löschen (Kandidat für eine Interaction)
Herkunft: H084, H132, H094, H095, H125, H167, H235
- [ ] Gegeben Board `entwicklung` mit Titel „Entwicklung“, wenn es in „Bau“ umbenannt wird, dann bleibt die Adresse `#/board/entwicklung` gültig (offen → F33).
- [ ] Gegeben ein archiviertes Board, wenn es zurückgeholt wird, dann steht es wieder im Umschalter mit allen Karten.
- [ ] Gegeben ein Board mit 3 Aufgaben, wenn es gelöscht wird, dann bestehen die 3 Aufgaben weiter und liegen auf einem Board weniger.
Notiz: Duplizieren ist neu im Auftrag und ersetzt die Boardvorlage über die Datei.

### Spalten einrichten (Kandidat für eine Interaction)
Herkunft: H060, H070, H071, H082, H089, H120, H097, H114, H066
- [ ] Gegeben eine Spalte „In Arbeit“ mit 2 Karten, wenn sie entfernt werden soll, dann wird das abgewiesen; leer lässt sie sich entfernen.
- [ ] Gegeben die Spalte „Prüfung“ wird in „Review“ umbenannt, wenn danach der Burndown gerechnet wird, dann zählen frühere Wechsel nach „Prüfung“ zu „Review“.
- [ ] Gegeben eine Spalte mit Notiz „nur Fertiges“, wenn das Board gezeigt wird, dann trägt der Kopf ⓘ mit diesem Tooltip, auch bei Tastaturfokus.
- [ ] Gegeben Datums-Trenner an, wenn eine Spalte Karten von heute, gestern und vom 10.11. hat, dann stehen „Heute“, „Gestern“ und „10.11.2026“ zwischen ihnen.
- [ ] Gegeben eine zugeklappte Spalte mit 7 Karten, wenn das Board gezeigt wird, dann steht sie als Streifen mit gedrehtem Namen und der Zahl 7.
- [ ] Gegeben eine Spalte mit 4 Karten, wenn im Menü des Spaltenkopfs „Alle 4 Karten archivieren“ gewählt wird, dann sind die 4 Karten in einer Transaktion archiviert (offen → F01).

### Regeln für Agenten (Kandidat für eine Interaction)
Herkunft: H075, H076, H077, H080, H081, H128, H129, H133
- [ ] Gegeben die Spalte „In Arbeit“ mit WIP 2 und 2 Karten, wenn ein Agent eine dritte hineinbewegt, dann antwortet die API 409 „Grenze erreicht“; ein Mensch darf es.
- [ ] Gegeben dieselbe Grenze, wenn ein Agent über Sammelbewegung, Anlegen, Zurückholen oder Ziehen eine Karte hineinbrächte, dann antwortet die API ebenfalls 409 (jeder Schreibweg).
- [ ] Gegeben die Spalte „Mensch benötigt“ mit Eigentümer `human`, wenn ein Agent eine Karte daraus bewegt, dann antwortet die API 403; hineinlegen darf er.
- [ ] Gegeben ein Agent mit dem Key eines Board-Administrators, wenn er Spalten ändert, dann antwortet die API 403 vor dem Rumpf.

### Karte (Kandidat für eine Interaction)
Herkunft: H062, H067, H154, H074, H083, H087, H088, H184, H111, H112, H065
- [ ] Gegeben eine Aufgabe mit offenen Teilaufgaben „A“ und „B“, wenn die Karte gezeigt wird, dann steht „A“ mit Kästchen darauf; abhaken zeigt danach „B“.
- [ ] Gegeben zwei Zeiteinträge 1:10 und 0:20 und ein laufender Timer seit 5 min, wenn die Karte gezeigt wird, dann zeigt sie Σ 1:35 und zählt weiter.
- [ ] Gegeben eine Aufgabe mit Preisetikett 1,50 USD und einem Kosteneintrag 0,30 USD, wenn die Karte gezeigt wird, dann steht genau ein Betrag: 0,30 USD.
- [ ] Gegeben die Aufgabe wartet auf eine offene Aufgabe #7, wenn die Karte gezeigt wird, dann steht „wartet auf #7“; ist #7 erledigt oder archiviert, verschwindet es.
- [ ] Gegeben eine Karte, wenn das Kontextmenü per Rechtsklick, Menütaste oder Umschalt+F10 geöffnet wird, dann nennt es alle Aktionen mit Kürzel und nur die, die der Benutzer darf.
- [ ] Gegeben eine Karte, wenn „Verweis kopieren“ gewählt wird, dann liegt die eindeutige Bezeichnung mit Titel in der Zwischenablage (offen → F18).

### Bewegen, Mehrfachauswahl, Rückgängig (Kandidat für eine Interaction)
Herkunft: H057, H069, H073, H063, H079, H090, H131, H105, H106, H113, H121, H136
- [ ] Gegeben ein Zug über die API ohne Index nach „In Arbeit“ mit 3 Karten, wenn er ausgeführt wird, dann steht die Karte oben.
- [ ] Gegeben 3 ausgewählte Karten, wenn sie nach „Erledigt“ bewegt werden, dann geschieht das in einer Transaktion mit 3 Spaltenwechseln.
- [ ] Gegeben eine Karte wurde von „A“ nach „B“ bewegt, wenn Strg+Z gedrückt wird, dann liegt sie wieder an ihrer alten Stelle in „A“, und die Historie trägt zwei Bewegungen.

### Filtern und Suchen (Kandidat für eine Interaction)
Herkunft: H061, H117, H116, H314, H185
- [ ] Gegeben der Filter `login`, wenn „login“ nur in einem Kommentar einer Karte steht, dann bleibt diese Karte sichtbar.
- [ ] Gegeben `class:none`, wenn gefiltert wird, dann bleiben nur Karten ohne Klasse (offen → F03).
- [ ] Gegeben `origin:"thin air"`, wenn gefiltert wird, dann bleiben nur Karten ohne Herkunft (offen → F03).
- [ ] Gegeben der Bereich „meine“, wenn das Board gezeigt wird, dann bleiben nur Karten, bei denen der Benutzer zuständig ist (offen → F04).
- [ ] Gegeben 100.000 Aufgaben, wenn über alle Boards gesucht wird, dann rechnet die Datenbank und die erste Seite kommt seitenweise.

### Live (Kandidat für eine Interaction)
Herkunft: H058, H068, H072, H078, H085, H091, H124, H123, H122, H134
- [ ] Gegeben zwei offene Sichten auf „Entwicklung“, wenn ein Agent eine Karte bewegt, dann zeigen beide die Bewegung ohne Neuladen.
- [ ] Gegeben die Verbindung reißt ab, wenn sie zurückkommt, dann lädt die Seite nach und meldet „Wieder verbunden“.
- [ ] Gegeben zwei schnelle eigene Änderungen, deren erste Antwort später ankommt, wenn beide Antworten da sind, dann gilt der Stand der zweiten.
- [ ] Gegeben eine Anfrage antwortet 15 s nicht, wenn die Frist abläuft, dann meldet die Seite „Keine Verbindung zum Server — nichts geändert.“ (offen → F21).
Notiz: Auftrag ändert: Änderungen an Dateien vorbei gibt es nicht mehr; Ereignisse nur zu Sichtbarem.

## 6 Aufgabe (Kandidat für einen Dialog)

### Anlegen (Kandidat für eine Interaction)
Herkunft: H138, H147, H148, H150, H153, H218, H186, H187, H108, H107
- [ ] Gegeben der Titel `Login reparieren @mi class:bug label:ui due:morgen I0007`, wenn angelegt wird, dann ist `mi` zuständig, Klasse `bug`, Label `ui`, fällig morgen, Herkunft `I0007`, Titel „Login reparieren“.
- [ ] Gegeben eine eingefügte Liste mit 3 Zeilen, wenn angelegt wird, dann entstehen 3 Aufgaben in einer Transaktion.
- [ ] Gegeben Umschalt+Strg+Enter, wenn angelegt wird, dann bleibt der Dialog für die nächste Aufgabe offen.
- [ ] Gegeben der Dialog ist mit dem Benutzer als Zuständigem vorbelegt, wenn `@mi` getippt wird, dann ist nur `mi` zuständig (offen → F19).

### Duplizieren und Vorlagen (Kandidat für eine Interaction)
Herkunft: H166, H167, H188, H231
- [ ] Gegeben eine Karte mit Schlüssel, 2 Zeiten, 1 Kommentar und erledigter Teilaufgabe, wenn sie dupliziert wird, dann hat die Kopie neue GUID und Nummer, die Teilaufgabe offen, keinen Schlüssel, keine Zeiten, keinen Kommentar.
- [ ] Gegeben Duplizieren in der Oberfläche, wenn die Kopie entsteht, dann liegt sie in derselben Spalte und trägt „(Kopie)“ im Titel (offen → F34).

### Aufgabenfenster und Adresse (Kandidat für eine Interaction)
Herkunft: H139, H163, H168, H169, H170, H171, H173, H175, H183, H219, H220, H222, H221, H243, H248, H249
- [ ] Gegeben eine Aufgabe ohne Kosten, Commits und Transkripte, wenn das Fenster öffnet, dann bietet es Inhalt, Zeiten, Details und Verlauf an, Verlauf zuletzt.
- [ ] Gegeben die Adresse `#/board/entwicklung/aufgabe/<guid>`, wenn ein Benutzer ohne Zugriff ihr folgt, dann sieht er eine Meldung statt der Aufgabe.
- [ ] Gegeben ein Entwurf der Beschreibung, wenn Esc gedrückt wird, dann ist der Entwurf verworfen; eine abgewiesene Eingabe bleibt stehen.
- [ ] Gegeben eine Aufgabe ohne Board, wenn ihr Link geöffnet wird, dann zeigt `#/aufgaben/aufgabe/<guid>` die Aufgabenliste mit dem Fenster (offen → F28).
Notiz: Auftrag ändert: Ansicht „Datei“ entfällt; Adresse mit GUID statt Nummer.

### Beschreibung als Markdown (Kandidat für eine Interaction)
Herkunft: H149, H176, H177, H178, H225, H244
- [ ] Gegeben die Beschreibung `<script>x</script> **fett**`, wenn sie gezeigt wird, dann steht der Skripttext als Text und „fett“ fett.
- [ ] Gegeben eine Tabelle mit 2 Spalten und eine geschachtelte Liste, wenn die Beschreibung gezeigt wird, dann erscheinen beide als Tabelle und Liste.
- [ ] Gegeben eine Teilaufgabe `[Doku](https://x)`, wenn sie gezeigt wird, dann ist „Doku“ ein Link (offen → F15).

### Teilaufgaben, Kommentare, Zuständige, Anhänge, Herkunft (Kandidat für eine Interaction)
Herkunft: H140, H151, H155, H156, H141, H229, H152, H154, H144, H180, H181, H230, H226, H198, H202, H207, H233
- [ ] Gegeben drei schnell getippte Teilaufgaben, wenn der Server langsam antwortet, dann stehen alle drei in Tippreihenfolge.
- [ ] Gegeben ein Kommentar aus Leerzeichen, wenn er angehängt werden soll, dann antwortet die API 400; Kommentare lassen sich nur anhängen.
- [ ] Gegeben ein Anhang, dessen Datei im Ablageordner fehlt, wenn das Fenster öffnet, dann steht der Anhang mit dem Zustand „fehlt“.
- [ ] Gegeben ein Anhang über 50 MB, wenn er hochgeladen wird, dann antwortet die API 413 (offen → F14).
- [ ] Gegeben die Herkunft `xx:I0007` mit nicht registriertem `xx`, wenn sie gesetzt wird, dann antwortet die API 400 (offen → F27).
- [ ] Gegeben eine entfernte Herkunft, wenn „rückgängig“ gewählt wird, dann steht sie wieder an der Aufgabe.

### Abhängigkeiten (Kandidat für eine Interaction)
Herkunft: H146, H182, H184, H245
- [ ] Gegeben Aufgabe A braucht B und B braucht C, wenn C A brauchen soll, dann wird das als Kreis abgewiesen.
- [ ] Gegeben A braucht B, wenn B erledigt wird, dann verschwindet „wartet auf“ an A.
Notiz: Auftrag ändert: eigene Beziehung über GUID statt Label `braucht:<n>`.

### Zeiterfassung (Kandidat für eine Interaction)
Herkunft: H142, H143, H157, H158, H161, H179, H238, H224, H210, H211, H212, H213
- [ ] Gegeben ein Timer läuft 15 s, wenn er gestoppt wird, dann entsteht kein Zeiteintrag.
- [ ] Gegeben ein laufender Timer, wenn kanbanE neu startet, dann läuft der Timer mit seinem Beginn weiter.
- [ ] Gegeben zwei laufende Timer, wenn die Kopfzeile gezeigt wird, dann steht „2 laufen“, und ein fremder Timer lässt sich stoppen.
- [ ] Gegeben ein Eintrag `st@2026-11-13T10:00+01:00`, wenn er über diese Kennung korrigiert wird, dann ändern sich Beginn und Ende dieses Eintrags.
- [ ] Gegeben ein Timer läuft seit 10 h, wenn die Seite gezeigt wird, dann ist er als vergessen markiert.

### Durchläufe, Kosten, geschätzte Zeit (Kandidat für eine Interaction)
Herkunft: H159, H160, H164, H174, H237, H240, H242, H227, H228, H204, H215
- [ ] Gegeben ein Betrag 0,305, wenn er gesetzt wird, dann antwortet die API 400 (höchstens zwei Nachkommastellen, geführt in ganzen Cent).
- [ ] Gegeben ein Preisetikett mit Spanne 0,60–1,60 USD, wenn die Karte es zeigt, dann steht „≈ 1,10 $“ (Mitte, kaufmännisch auf Cent gerundet).
- [ ] Gegeben derselbe Kosteneintrag `entwickler@2026-11-10T09:00` ein zweites Mal, wenn er angelegt wird, dann antwortet die API 409 und schreibt nichts.
- [ ] Gegeben ein Kosteneintrag mit Zeitpunkt in der Zukunft oder Spalte, auf der die Aufgabe nicht liegt, wenn er angelegt wird, dann antwortet die API 400.
- [ ] Gegeben geschätzte Zeit 0 oder 100.001 Minuten, wenn sie gesetzt wird, dann antwortet die API 400; 1 bis 100.000 gelten.

### Archiv und Löschen (Kandidat für eine Interaction)
Herkunft: H145, H165, H172, H241, H203, H205, H194, H236
- [ ] Gegeben eine Aufgabe auf „A“ und „B“, wenn sie archiviert und mit Board „C“ zurückgeholt wird, dann liegt sie auf „A“, „B“ und „C“.
- [ ] Gegeben ein laufender Timer und eine Reservierung, wenn die Aufgabe archiviert wird, dann ist der Timer gestoppt und die Reservierung entfernt.
- [ ] Gegeben eine Aufgabe mit 2 Anhängen, wenn sie endgültig gelöscht wird, dann sind Aufgabe, Plätze und Einträge in einer Transaktion weg und die Dateien danach.

### Verlauf der Karte (Kandidat für eine Interaction)
Herkunft: H162, H239, H193, H223
- [ ] Gegeben eine Aufgabe wurde angelegt, umbenannt und zweimal bewegt, wenn der Verlauf gezeigt wird, dann stehen 4 Einträge mit Person und Zeitpunkt, neueste zuerst.
Notiz: Auftrag ändert die Quelle: Tabelle der Ereignisse statt Git-Geschichte.

## 7 Aufgabenliste (Kandidat für einen Dialog)

### Liste, Zuordnung zu Boards (Kandidat für eine Interaction)
Herkunft: H250, H251, H253, H252, H109, H254
- [ ] Gegeben eine Aufgabe ohne Board, wenn die Liste gezeigt wird, dann steht sie darin.
- [ ] Gegeben eine Zeile wird auf „Entwicklung · In Arbeit“ gezogen, wenn losgelassen wird, dann liegt die Aufgabe dort zusätzlich.
- [ ] Gegeben das Zeilenmenü einer Aufgabe auf zwei Boards, wenn „Von Board nehmen“ geöffnet wird, dann nennt es beide Boards (offen → F02).

## 8 Personen (Kandidat für einen Dialog)

### Personenübersicht mit Tagesleiste (Kandidat für eine Interaction)
Herkunft: H255, H256, H257, H258
- [ ] Gegeben `st` hat heute 09:00–10:30 und 13:00–14:00 erfasst, wenn die Übersicht gezeigt wird, dann stehen zwei Balken auf der Leiste 0–24 Uhr; ein Blättern auf gestern zeigt gestern.
- [ ] Gegeben `st` arbeitet auf einem Board, das der Betrachter nicht sieht, wenn die Übersicht gezeigt wird, dann fehlt diese Arbeit.

## 9 Berichte (Kandidat für einen Dialog)

### Gemeinsame Filterleiste und Board-Einstellungen der Berichte (Kandidat für eine Interaction)
Herkunft: H262, H273, H268, H282, H285, H280, H267, H289, H307, H099, H101, H299, H300, H308
- [ ] Gegeben der Filter „Spalte Eingang ausschließen“ ist am Board gespeichert, wenn ein anderer Benutzer einen Bericht des Boards öffnet, dann gilt der Filter auch für ihn.
- [ ] Gegeben „Rechnen ab 01.11.2026“, wenn der Burndown gerechnet wird, dann beginnt er am 01.11.2026.
- [ ] Gegeben eine Aufgabe außerhalb der Abschlussspalte am 05.11. archiviert, wenn der Bestand am 06.11. gezählt wird, dann zählt sie nicht.
- [ ] Gegeben eine Aufgabe mit „Zählen in Wie lange noch: nein“, wenn die Prognose rechnet, dann steht sie unter „Nicht enthalten“ (Liste offen → F26).

### Einzelne Berichte (Kandidat für je eine Interaction)
Herkunft: H259, H301, H298, H260, H263, H281, H290, H292, H264, H265, H266, H275, H284, H291, H270, H271, H272, H274, H279, H286, H102, H295, H302, H277, H278, H283, H294, H276, H100, H287, H288, H269, H261
- [ ] Stundenzettel-CSV: Gegeben ein Eintrag 10:00–11:30 von `st`, wenn exportiert wird, dann steht `#12;Titel;st;human;…;90;I0007` unter dem Kopf `aufgabe;titel;person;art;beginn;ende;dauer_min;herkunft` mit BOM und Semikolon.
- [ ] Burndown: Gegeben am 02.11. 3 neue, 1 zurückgekommene und 1 selbsterzeugte Aufgabe, wenn der Tag gezeigt wird, dann steht „+5: davon selbsterzeugt 1, zurückgekommen 1, Neues 3“.
- [ ] Durchlaufzeit: Gegeben eine Aufgabe 3 Tage von „In Arbeit“ bis „Erledigt“, wenn Cycle Time zwischen diesen Spalten gerechnet wird, dann zählt sie mit 3 Tagen.
- [ ] Wie lange noch: Gegeben Messbasis 90 Tage, wenn eine Karte bewegt wird, dann rechnet die Prognose live neu; erreicht der Zugang den Abgang, steht der Hinweis.
- [ ] Projekt-Fever-Chart: Gegeben Zieltermin, Puffer und Perzentil, wenn der Tag gerechnet wird, dann speichert kanbanE einen Punkt je Board und Tag in der Datenbank.
- [ ] Durchsatz: Gegeben Auflösung Woche, wenn gezeigt wird, dann stehen Abgang und Zugang als zwei Balken mit Zahlen; drei Durchschnitte je Tag (offen → F25).
- [ ] Kosten: Gegeben Einträge in USD und EUR, wenn der Bericht gezeigt wird, dann steht je Währung eine Summe, je Rolle aufklappbar.
Notiz: Auftrag ändert: Rechnung auf dem Server statt im Browser (kanbanD rechnet in `web/berichte.js` und schreibt den Fever-Cache vom Browser aus); Portfolio-Fever-Chart ist neu.

## 10 Agenten (Kandidat für einen Dialog ohne eigenen Bildschirm)

### API-Beschreibung, Fehlerform, Instanz (Kandidat für eine Interaction)
Herkunft: H309, H312, H313, H318, H319, H320, H341, H322, H323, H324, H326, H325, H346
- [ ] Gegeben ein Rumpf mit falschem Typ, wenn er eingeht, dann antwortet die API 400 `{fehler}`, nie 422 Klartext.
- [ ] Gegeben ein Pfadparameter `abc` statt GUID, wenn er eingeht, dann antwortet die API 400 `{fehler}`.
- [ ] Gegeben ein Aufruf ohne Key, wenn er `GET /api/openapi.json` ruft, dann bekommt er die OpenAPI-3.1-Beschreibung.
- [ ] Gegeben `GET /api/instanz`, wenn gerufen, dann nennt die Antwort Adresse und Version.
Notiz: `GET /api/zustand` → F09; Berichtsdaten über die API → F10.

### Reservierungen und Ziehen (Kandidat für eine Interaction)
Herkunft: H311, H336, H330, H329, H331, H334
- [ ] Gegeben zwei Instanzen ziehen gleichzeitig aus „Bereit“ mit 1 freien Karte, wenn beide fertig sind, dann hat genau eine die Karte und die andere bekommt keine.
- [ ] Gegeben eine Reservierung, wenn 24 h vergehen, dann ist die Karte wieder frei.

### Sensoren: idempotentes Anlegen und „Befund erledigt sich“ (Kandidat für eine Interaction)
Herkunft: H315, H316, H317, H342, H328
- [ ] Gegeben Schlüssel `k4` auf Board „Entwicklung“ offen, wenn derselbe Schlüssel erneut angelegt wird, dann antwortet die API 200 unverändert; archiviert wird sie wieder geöffnet.
- [ ] Gegeben Schlüssel ` k4 ` mit Leerzeichen, wenn danach gefiltert wird, dann trifft er `k4` wie beim Anlegen.
Notiz: Auftrag ändert: Schlüssel je Board eindeutig, von der Datenbank erzwungen.

## 11 Arbeit hinter der Karte (Kandidat für einen Dialog)

### Commit-Verweise (Kandidat für eine Interaction)
Herkunft: H347, H348, H350, H411, H412, H400, H401, H405, H420
- [ ] Gegeben die Verweise `kd:3f2a9c1` und `xx:9c6b91f` mit unbekanntem `xx`, wenn beide in einem Aufruf hinterlegt werden, dann antwortet die API 400 und keiner ist gespeichert.
- [ ] Gegeben `kd:3f2a9c1` ist hinterlegt, wenn derselbe Aufruf wiederholt wird, dann antwortet die API 200 ohne Änderung.
- [ ] Gegeben 2 Paare alt → neu, wenn ersetzt wird, dann stehen die neuen Verweise an den Plätzen der alten; mehr als 500 Paare oder eine Kette werden abgewiesen.
- [ ] Gegeben ein Kurz-Hash mit 7 Zeichen, wenn er hinterlegt wird, dann wird er so gespeichert (offen → F30).
Notiz: Auftrag ändert: keine Prüfung im Repository, kein Diff, keine Review-Seite.

### Transkripte und Läufe (Kandidat für eine Interaction)
Herkunft: H357, H360, H361, H410, H413, H422, H425, H395, H396, H406
- [ ] Gegeben „Transkripte erfassen“ ist auf einem von zwei Boards der Karte aus, wenn ein Transkript abgelegt wird, dann antwortet die API 409 `{erfassung: "aus", boards}` vor dem Lesen der Datei.
- [ ] Gegeben eine Datei ohne gzip-Kennbytes oder über 10.485.760 Byte, wenn sie abgelegt wird, dann antwortet die API 400 bzw. 413.
- [ ] Gegeben Transkript und Kosteneintrag mit Kennung `entwickler@2026-11-13T10:34+01:00`, wenn die Ansicht „Läufe“ gezeigt wird, dann steht eine Zeile mit Größe, Zustand und Kosten des Laufs.
- [ ] Gegeben 1000 Transkripte an einer Karte, wenn ein weiteres kommt, dann antwortet die API 409 (offen → F29).

## 12 Oberfläche (Kandidat für den Rahmen aller Dialogs)

### Tastatur (Kandidat für eine Interaction)
Herkunft: H431, H432, H433, H462, H480, H481, H478
- [ ] Gegeben die Seite Board, wenn `g p` gedrückt wird, dann öffnet die Seite Personen.
- [ ] Gegeben eine gewählte Karte, wenn `3` gedrückt wird, dann liegt sie in der dritten Spalte.
- [ ] Gegeben `?`, wenn gedrückt, dann zeigt die Hilfe die Kürzel des Orts.
- [ ] Gegeben das Aufgabenfenster, wenn `t` gedrückt wird, dann startet der Timer (offen → F17).

### Barrierefreiheit (Kandidat für eine Interaction)
Herkunft: H440, H441, H442, H444, H448, H451, H453, H454, H463, H464, H466, H473, H503, H504, H505, H508, H509, H485, H500, H501, H514, H515
- [ ] Gegeben ein Menü wird mit Esc geschlossen, wenn es zu ist, dann liegt der Fokus wieder auf seinem Auslöser.
- [ ] Gegeben jedes Text-Hintergrund-Paar beider Themen, wenn gemessen wird, dann ist der Kontrast mindestens 4,5:1.
- [ ] Gegeben jedes Bedienziel, wenn gemessen wird, dann ist es mindestens 24 px, bei Touch 44 px.

### Breiten, Themen, Navigation, Lizenzen (Kandidat für eine Interaction)
Herkunft: H436, H437, H438, H443, H465, H470, H455, H471, H474, H475, H476, H484, H486, H487, H488, H506, H512, H520, H518
- [ ] Gegeben eine Breite von 320 px, wenn jede Seite gezeigt wird, dann scrollt nichts quer und nichts ist abgeschnitten.
- [ ] Gegeben das dunkle Thema, wenn es gewählt wird, dann gilt es nach dem Neuladen weiter (Ort der Speicherung offen → F20).
- [ ] Gegeben die ausgelieferte Anwendung, wenn `LIZENZEN` geöffnet wird, dann nennt sie jede eingebettete Schrift und jedes Paket mit Lizenztext.

### Fenstertitel (Kandidat für eine Interaction)
Herkunft: H479, H452
- [ ] Gegeben 2 laufende Timer auf der Seite Board „Entwicklung“, wenn der Titel gesetzt wird, dann lautet er „(2 ▶) Board · Entwicklung — kanbanE“ (offen → F16).

### Bedienqualität (Kandidat für nichtfunktionale Kriterien)
Herkunft: H435, H439, H456, H461, H086, H467, H468, H469, H482, H483, H502, H507, H510, H519
- [ ] Gegeben ein aufgeklapptes Feld mit Fokus, wenn ein fremdes Live-Ereignis neu zeichnet, dann bleiben Klappe, Fokus und Scrollposition.
- [ ] Gegeben ein Knopf wird zweimal schnell gedrückt, wenn die Aktion läuft, dann geht genau eine Anfrage hinaus.
Notiz: offen → F21; Gestaltungsregeln → F22.

## Nicht übernommen (laut Auftrag entfallen)

- Ordner, Git, Dateiwächter, defekte Dateien, Board-Datei als Vorlage, kanbanD.md zeilengenau: H534, H535, H545, H547, H548, H550, H551, H555, H563, H564, H565, H562, H578, H579
- WBS-Sicht, Wirkungen, Plausibilität, Phasen: H536, H537, H538, H539, H540, H541, H543, H544, H553
- Review-Seite, Diff je Commit und Gesamt-Diff, Nachfolger, Commit-Liste mit Git-Zustand: H349, H351, H352, H353, H354, H358, H359, H407, H404, H403, H421, H423, H424, H426, H428
- Laufansicht: H362, H366, H370, H371, H372, H382, H390, H408, H427
- Ansicht „Datei“, Einrichtungsdialog, Identitätswahl, Einstellungs-Vorschau, implizite Bindung, alte Kostenposten: H221, H044, H024, H561, H048, H566
