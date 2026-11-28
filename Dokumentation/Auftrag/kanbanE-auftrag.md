## kanbanE

- kanbanE ist der Nachfolger von kanbanD: dasselbe Kanban für Menschen und Agenten, aber mit Datenbank statt Ordner und Git.
- kanbanE ist eine .NET-10-Anwendung, die Weboberfläche und REST-API im selben Prozess ausliefert; die Oberfläche ist in das Programm eingebettet.
- kanbanE ist eine langlaufende Instanz auf einem Server (siehe Mengengerüst).
    - Die Konfiguration nennt die Verbindung zur Datenbank, Adresse und Port.
    - Einen Browser öffnet kanbanE beim Start nicht.
- Erreichbar im LAN, kein Betrieb im Internet, kein Cloud-Dienst.
- Eine festgelegte Kultur: Oberfläche deutsch, Datumsangaben im deutschen Format, Tage und Zeiten in Ortszeit; Zeitpunkte tragen in der API ihren Versatz zur UTC.
- Einen Import aus kanbanD enthält kanbanE nicht; wer einen Bestand übernehmen will, beauftragt damit eine KI, die über die API arbeitet.

## Datenbank

### SQL Server

- Speicher ist eine Microsoft-SQL-Server-Datenbank.
- Auf einer Datenbank läuft genau eine Instanz von kanbanE.
- Externe Anwendungen nutzen die API, nie die Datenbank direkt.
- In der Entwicklung gibt es eine lokale SQL-Server-Instanz.

### Migrationen

- Das Schema entsteht aus SQL-Migrationen.
- kanbanE spielt beim Start alle fehlenden Migrationen ein, bevor es Anfragen annimmt.
- Scheitert eine Migration, startet kanbanE nicht und nennt die Migration und den Fehler.

### Ablageordner

- In der Datenbank ist ein lokaler Ordner vermerkt, in dem kanbanE Anhänge ablegt, damit sie die Datenbank nicht zukleistern.
- Die Datenbank trägt nur den Eintrag zur Datei, die Datei liegt im Ablageordner.
- Transkripte der Agentenläufe liegen ebenfalls im Ablageordner (siehe Arbeit hinter der Karte).
- Den Ablageordner legt der Superadmin fest.
- Dateien erreicht man nur über kanbanE, mit Rechteprüfung, nie über einen Pfad.
- Fehlt eine Datei zu ihrem Eintrag, zeigt kanbanE den Eintrag mit dem Zustand „fehlt“ statt ihn zu verschlucken.
- Eine Sicherung besteht aus Datenbank und Ablageordner zusammen.

### Historie

- Jede schreibende Aktion über Oberfläche oder API ist eine Transaktion.
    - Zusammengesetzte Aktionen, z.B. Sammelanfragen, sind genau eine Transaktion.
- Scheitert eine Aktion, bleibt nichts liegen.
- Was kanbanD aus der Git-Geschichte rechnet, bildet kanbanE im SQL-Schema ab, über eigene Tabellen und Audit-Spalten:
    - Audit-Spalten an jeder fachlichen Tabelle: angelegt und zuletzt geändert, je mit Zeitpunkt und handelnder Person, bei einem API-Key zusätzlich dem Benutzer, dem der Key gehört.
    - Eine Tabelle der Spaltenwechsel: je Bewegung Aufgabe, Board, von Spalte, nach Spalte, Zeitpunkt und Person; Grundlage der Board-Berichte.
    - Eine Tabelle der Ereignisse je Aufgabe: Anlegen, Änderungen mit altem und neuem Wert, Archivieren, Zurückholen, Löschen; Grundlage des Karten-Verlaufs.
    - Eine Tabelle der Ereignisse je Board: Spalten und Einstellungen ändern, Rechte vergeben und entziehen, Umbenennen, Archivieren, Löschen.
    - Endgültig gelöschte Aufgaben und Boards bleiben in den Ereignissen nachvollziehbar.
- Diese Tabellen sind das vollständige Archiv; Verlauf und Berichte werden daraus gerechnet, nicht aus einem Abgleich alter Stände.
- Einträge der Historie werden nie geändert oder gelöscht.
- Nachtragen: Über die API lässt sich beim Anlegen, Bewegen, Kommentieren und Archivieren ein Zeitpunkt in der Vergangenheit mitgeben, z.B. bei einer Übernahme aus kanbanD.
    - Das darf nur ein Administrator des betroffenen Boards.
    - Ein Zeitpunkt in der Zukunft wird abgewiesen.
    - Die Historie trägt dann den mitgegebenen Zeitpunkt, vermerkt den Eintrag als nachgetragen und nennt daneben, wann und von wem er wirklich geschrieben wurde.
    - Berichte und Verlauf rechnen mit dem mitgegebenen Zeitpunkt.
    - In der Oberfläche gibt es das nicht; Zeiten und Kosteneinträge nehmen ihren Zeitpunkt wie in kanbanD ohnehin an.

### Nebenläufigkeit

- Gleichzeitige Schreibzugriffe über Oberfläche und API werden über Transaktionen geordnet.
- Sammelanfragen tragen höchstens 5000 Einträge.

## Mengengerüst

- kanbanE wächst über die Zeit auf etwa 1000 Boards und bis zu 100.000 Aufgaben auf diesen Boards.
- Es arbeiten etwa 10–20 Nutzer gleichzeitig.
- Bei diesem Umfang läuft kanbanE flüssig, in Oberfläche, API und Berichten.
- Daraus folgt:
    - Der Board-Umschalter zeigt die zuletzt benutzten Boards und sucht nach den übrigen.
    - Eine Spalte mit vielen Karten, z.B. die Abschlussspalte, lädt ihre Karten abschnittsweise beim Blättern; die Zahl im Kopf nennt alle.
    - Aufgabenliste, Archiv und API-Abfragen liefern seitenweise.
    - Suche und Filter laufen in der Datenbank.
    - Berichte rechnen auf dem Server und laden nicht alle Aufgaben in den Browser.
    - Live-Ereignisse gehen nur an die Sichten, die das betroffene Board oder die betroffene Aufgabe zeigen.

## Anmeldung

### Benutzer

- Ein Benutzer ist ein Mensch mit Anmeldename und Passwort.
- Das Passwort wird gehasht abgelegt.
- Benutzer melden sich in der Oberfläche an und ab.
- Benutzer ändern ihr Passwort selbst in der Oberfläche; dazu nennen sie das bisherige.
- Ein vom Superadmin vergebenes Passwort muss der Benutzer bei der nächsten Anmeldung ändern.
- Wiederholte Fehlversuche bei der Anmeldung werden gebremst.
- Es gibt keine E-Mails im System, also auch keinen Passwort-Reset per Link.
- Jeder Benutzer ist zugleich eine Person der Art Mensch (siehe Personen).

### Superadmin

- Es gibt genau einen Superadmin.
- Der Superadmin legt Benutzer an und löscht sie.
    - Beim Anlegen vergibt er ein Passwort und teilt es dem Benutzer mit.
- Vergisst ein Benutzer sein Passwort, setzt der Superadmin ein neues.
- Der Superadmin entsteht beim ersten Start: kanbanE fragt nach seinem Passwort, bevor es sonst etwas zulässt.
- Der Superadmin muss sein eigenes Passwort sicher verwahren.
- Notweg: Ein Befehl auf dem Server setzt das Passwort des Superadmins neu, z.B. `kanbanE --superadmin-passwort`.
    - Grund: Wer Zugang zum Server hat, kann ohnehin alles; einen Weg über E-Mail gibt es nicht.
- Nur der Superadmin pflegt, was für die ganze Instanz gilt:
    - Benutzer,
    - Ablageordner,
    - Klassen-Vorgabe und Signale,
    - Register der Anwendungen,
    - Vorgabe „Transkripte erfassen“,
    - boardübergreifende Nummernkreise.

### Benutzer löschen

- Ein gelöschter Benutzer kann sich nicht mehr anmelden; seine API-Keys gelten nicht mehr.
- Seine Person bleibt stillgelegt erhalten, damit Historie, Zeiten und Zuständigkeiten lesbar bleiben.
- War er der einzige Administrator eines Boards, verwaltet der Superadmin das Board, bis er einen neuen Administrator benennt.

### API-Keys

- Ein Benutzer legt 0:N API-Keys an, je mit einem Namen, und widerruft sie wieder.
- Ein API-Key ist für Automatisierungen gedacht, z.B. für eine KI, die die API nutzt.
- Der Benutzer ist der Meister des Keys: Er hat erlaubt, dass diese Automatisierung Zugriff hat.
- Ein API-Key erbt alle Rechte seines Benutzers, auf jedem Board, auf dem der Benutzer Rechte hat.
- Wer mit dem Key arbeitet, benennt sich weiter frei über den Wer-Header (siehe Identität); das bleibt wie in kanbanD.
- Der Key wird nur beim Anlegen einmal im Klartext gezeigt und gehasht abgelegt.
- Je Key ist sichtbar, wann er zuletzt benutzt wurde.

## Rechte

### Grundlagen

- Nicht jeder Benutzer hat Zugriff auf alle Boards und deren Ressourcen.
    - Ressourcen eines Boards sind seine Aufgaben mit Anhängen, Zeiten, Kommentaren, Kosten, Commits und Transkripten sowie seine Berichte.
- Der Superadmin sieht und bearbeitet alle Boards.
- Jeder Benutzer darf Boards anlegen; auf einem selbst angelegten Board ist er Administrator.
- Rechte gibt es je Board, nicht darunter.

### Rechte auf einem Board

- Ein Administrator eines Boards gibt anderen Benutzern Rechte auf diesem Board, in drei Stufen:
    1. Eingeladen: Der Benutzer sieht das Board und seine Ressourcen.
    2. Bearbeiten: Der Benutzer hat alle normalen Rechte zur Bearbeitung der abgebildeten Arbeit, z.B. Aufgaben anlegen, ändern, bewegen, archivieren, Timer, Kommentare, Anhänge.
    3. Administrator: Der Benutzer darf zusätzlich das Board selbst einrichten.
- Nur ein Administrator des Boards darf
    - Spalten einrichten (Name, Reihenfolge, WIP-Grenze, Notiz, Farbe, Eigentümer, Datums-Trenner),
    - Klassen des Boards und die Bindung an Anwendungen setzen,
    - Termine, Berichtsfilter, „Rechnen ab“, „Erledigt heißt“, Fever-Einstellungen und „Transkripte erfassen“ setzen,
    - das Board umbenennen, duplizieren, archivieren und löschen,
    - Rechte auf dem Board vergeben und entziehen.
- Ein Board hat immer mindestens einen Administrator; der letzte kann sich sein Recht nicht selbst nehmen.
- Der Board-Umschalter, die Suche, die Berichte, die Live-Ereignisse und die API zeigen nur, worauf der Benutzer Zugriff hat.
- Ein Zugriff ohne ausreichendes Recht wird mit 403 abgewiesen.

### Rechte an einer Aufgabe

- Die Rechte an einer Aufgabe kommen von den Boards, auf denen sie liegt.
    - Sehen darf sie, wer eines ihrer Boards sieht.
    - Bearbeiten darf sie, wer auf einem ihrer Boards bearbeiten darf.
    - Endgültig löschen darf sie nur, wer auf allen ihren Boards bearbeiten darf.
- Auf ein Board legen darf man eine Aufgabe, die man sieht, wenn man auf dem Zielboard bearbeiten darf; vom Board nehmen darf, wer auf diesem Board bearbeiten darf.
- Eine Aufgabe ohne Board sehen und bearbeiten nur der Benutzer, der sie angelegt hat, und der Superadmin.
- Verweist eine Karte auf eine Aufgabe, die der Benutzer nicht sehen darf, z.B. bei „wartet auf“, steht dort nur die Nummer, kein Titel.

## Einrichten

### Erster Start

- Auf einer leeren Datenbank spielt kanbanE die Migrationen ein und fragt im Browser nach dem Passwort des Superadmins.
- Danach fragt es nach dem Ablageordner.
- Boards und Benutzer entstehen im normalen Betrieb, nicht in einem Einrichtungsdialog.

### Personen

- Personen gelten für die ganze Instanz.
- Eine Person hat Kürzel, Name und Art: Mensch (`human`) oder Agent (`agent`).
- Personen werden stillgelegt, nie entfernt.
- Kontributoren gibt es in drei Ausprägungen:
    - Benutzer: ein Mensch, der sich anmeldet; seine Person entsteht mit dem Benutzer,
    - Agenten: Personen der Art Agent, die mit einem API-Key an der API arbeiten; jeder Benutzer kann sie anlegen, auch über die API,
    - abgebildete Menschen: ihnen werden Karten und Zeiten zugeordnet, ohne dass sie sich je anmelden; jeder Benutzer kann sie anlegen.
- Einen Menschen legt nur der Superadmin still; einen Agenten jeder Benutzer.
- Die Auswahl von Zuständigen sucht in den Personen, statt alle zu zeigen.

### Identität

- Im Browser ist die handelnde Person der angemeldete Benutzer.
- An der API weist sich ein Aufruf mit einem API-Key aus und nennt bei jedem schreibenden Aufruf `X-KanbanE-Wer: <kürzel>`.
    - Das Kürzel ist eine Person der Art Agent oder der Benutzer des Keys selbst.
    - Als ein anderer Mensch kann ein Key nicht handeln.
    - Ohne Wer-Header handelt der Benutzer des Keys.
- Schreibende Aktionen verlangen eine Identität.
- Die Historie nennt beides: die handelnde Person und den Benutzer, dem der Key gehört.

### Klassen

- Eine Klasse hat Schlüssel, Bezeichnung und Farbe.
- Klassen gelten je Board:
    - Ein Board ohne eigene Klassen zeigt die Klassen der Instanz als Vorgabe.
    - Trägt das Board eigene Klassen, gelten nur diese, gemischt wird nicht; ein Board kann auch ausdrücklich keine Klassen führen.
    - Eigene Klassen beginnen als Kopie der Vorgabe.
- Die Aufgabe behält ihren einen Schlüssel; kennt das Board ihn nicht, steht er als Text ohne Farbe auf der Karte.

### Signale

- Signale sind in der Instanz definiert, z.B. „Ich habe Fragen“, „in Arbeit“, „Wartet auf Systemressourcen“, je mit Farbe.
- Eine Aufgabe trägt 0:N Signale; sie erscheinen als pulsierende Fackel auf der Karte und als Zahl im Spaltenkopf.
- Eine Karte mit Signal steht in Signalfarbe; der Schalter „Signale oben“ sortiert nur die Anzeige.
- Fälligkeit wirkt als eingebautes Signal (`due`).

### Anwendungen

- Ein Register führt je Anwendung Kürzel und Name, z.B. `kd: kanbanD`, wahlweise mit einer Angabe zum Repository als Text, z.B. seiner Adresse.
    - kanbanE greift auf kein Repository zu; die Angabe ist nur für Menschen und Agenten.
- Ein Board bindet 0:N registrierte Anwendungen; das setzt ein Administrator des Boards.
    - Ein Board ohne Bindung ist an keine Anwendung gebunden.
- Die Herkunft einer Aufgabe nennt die Anwendung mit Kürzel, z.B. `kd:I0007` oder `kd:R00014`; kanbanE löst sie nicht auf.
- kanbanE liest, schreibt und zeigt weder Vision noch Anforderungen noch WBS; die Aufgaben sind der Stand.

## Board

### Grundlagen

- Ein Board besitzt seine Struktur: Titel, Spalten in Reihenfolge und je Spalte die Aufgaben in Reihenfolge.
- Die letzte Spalte ist die Abschlussspalte.
- Dieselbe Aufgabe kann auf mehreren Boards liegen; eine Aufgabe auf keinem Board bleibt in der Aufgabenliste sichtbar.
- Das zuletzt benutzte Board wird je Benutzer gemerkt.
- Ein Board kann
    - von jedem Benutzer angelegt (mit den Standardspalten „Zu erledigen“, „In Arbeit“, „Erledigt“),
    - umbenannt,
    - dupliziert,
    - archiviert und zurückgeholt und
    - gelöscht werden.
- Duplizieren kopiert die Struktur ohne Aufgaben: Spalten mit ihren Einstellungen, Klassen, Bindung, Termine, Berichtsfilter und Fever-Einstellungen.
    - Es ersetzt das Kopieren der Board-Datei aus kanbanD; eine Boardvorlage ist ein gewöhnliches Board, das man dupliziert.
    - Wer dupliziert, ist Administrator der Kopie; Rechte anderer werden nicht kopiert.
- Löschen entfernt das Board; seine Aufgaben bleiben erhalten und liegen danach auf einem Board weniger.

### Spalten

- Spalten lassen sich anlegen, umbenennen, umsortieren und, wenn leer, entfernen.
- Eine Spalte kann tragen:
    - eine WIP-Grenze,
    - eine Notiz, angezeigt als ⓘ mit Tooltip,
    - eine Hintergrundfarbe,
    - einen Eigentümer, z.B. `human`,
    - Datums-Trenner: Heute, Gestern, Datum zwischen den Karten.
- Spalten lassen sich zum Streifen mit gedrehtem Namen zusammenklappen; die Zahl der Karten steht im Kopf.
- Spalten sind gewöhnliche Spalten, durch die Aufgaben wandern.
- Eine Spalte behält ihre Identität beim Umbenennen; Historie und Berichte folgen der Spalte, nicht dem Namen.

### Regeln für Agenten

- Die Regeln gelten, wenn die handelnde Person von der Art Agent ist; sie gelten zusätzlich zu den Rechten, die der API-Key von seinem Benutzer erbt.
    - Ein Agent darf damit nie mehr als sein Benutzer, aber an diesen Stellen weniger.
- WIP-Grenze: Ein Agent, der eine Karte in eine volle Spalte bringen würde, bekommt 409 „Grenze erreicht“, auf jedem Schreibweg; ein Mensch darf überziehen.
- Spalten mit Eigentümer `human`: Ein Agent nimmt keine Karte aus einer solchen Spalte (403).
- Board-Einstellungen ändert ein Agent nie (403), auch nicht mit dem Key eines Administrators.
    - Handelt der Key als sein Benutzer selbst, gelten dessen Rechte ohne diese Regeln.

### Karte

- Eine Aufgabe erscheint auf dem Board als Karte. Die Karte zeigt
    - Nummer, Titel, Klasse in Farbe, Zuständige, Labels, Fälligkeit, Herkunft,
    - die erste offene Teilaufgabe mit Kästchen zum Abhaken,
    - die Gesamtzeit Σ h:mm, live,
    - das Alter der Karte in ihrer Spalte,
    - geschätzte Zeit und Kosten (genau ein Betrag: Ist, sonst Preisetikett),
    - Signale, Reservierung als Schloss und „wartet auf“ mit der Nummer der anderen Karte.
- Direkt an der Karte: Timer ▶/■, „+ mich“, Umbenennen per Doppelklick, Fälligkeit per Knopf.
- Kontextmenü (Rechtsklick, Menütaste, Umschalt+F10): alles, was man mit einer Karte tun kann, mit Kürzel daneben.

### Bewegen

- Bewegt wird per Ziehen, per Tastatur (Umschalt+Pfeile, `1`–`9` in Spalte n) oder über die API.
- Ein Zug über die API ohne Index setzt die Karte oben in die Zielspalte (bewusst LIFO).
- Mehrfachauswahl bewegt, archiviert und ändert mehrere Karten in einer Transaktion.
- Rückgängig: Nach Bewegen, Anlegen und Entfernen bietet ein Hinweis „rückgängig“ an, Strg+Z macht die letzte Aktion rückgängig.
    - Rückgängig ist eine Gegenaktion mit eigenem Eintrag in der Historie, kein Löschen aus der Historie.

### Filtern und Suchen

- Filter auf dem Board mit `/`: freier Text (auch in Beschreibung, Kommentaren und Teilaufgaben), Nummer (`#12`, `NUM-1234`), `@kürzel`, `class:`, `origin:`, `label:`, `is:archived`.
- Eine Suche über alle Boards, auf die der Benutzer Zugriff hat, findet Aufgaben nach denselben Kriterien.

### Live

- Jede Änderung erscheint sofort in allen offenen Sichten, egal ob Oberfläche oder API sie verursacht.
- Änderungen werden als Ereignisstrom an die Browser gemeldet; ein Benutzer bekommt nur Ereignisse zu dem, was er sehen darf.
- Die Verbindung trägt einen sichtbaren Herzschlag; reißt sie ab, verbindet die Seite neu und meldet „Wieder verbunden“.
- Eigene Änderungen gehen nach einem Verbindungsfehler nicht verloren; nur die neueste Antwort wird übernommen.

## Aufgabe

### Grundlagen

- Eine Aufgabe ist unabhängig von Boards; sie weiß nicht, auf welchem Board und in welcher Spalte sie liegt.
- Dieselbe Aufgabe kann weiter auf mehreren Boards oder auf keinem liegen; die Mechaniken bleiben wie in kanbanD.
- Eine Aufgabe hat eine GUID als ID, ausreichend zufällig, damit es auch bei mehreren Millionen Aufgaben keine Überschneidung gibt.
- Dazu hat sie eine Nummer aus einem Nummernkreis (siehe Nummernkreise) und trägt
    - Titel, Klasse, Zuständige, Labels, Fälligkeit, Herkunft,
    - optional einen Fremdschlüssel (`key`, siehe Agenten),
    - Signale, Reservierung, geschätzte Zeit,
    - Preisetikett und Kosteneinträge,
    - Commit-Verweise und Transkript-Einträge,
    - Abhängigkeiten zu anderen Aufgaben,
    - Zählen in Berichten (Burndown, Prognose),
    - Archiviert,
    - Beschreibung in Markdown, Teilaufgaben, Zeiten, Kommentare und Durchläufe.

### Nummernkreise

- Jedes Board hat einen Default-Nummernkreis.
- Ein neues Board hat einen eigenen Nummernkreis, der bei 1 beginnt.
    - Der eigene Nummernkreis eines Boards trägt kein Präfix; die Nummer steht als `#12`.
    - Wo Aufgaben aus verschiedenen Nummernkreisen zusammen stehen, z.B. in Aufgabenliste und Suche, steht der Name des Boards davor, z.B. `entwicklung#12`.
- Der Superadmin legt boardübergreifende Nummernkreise mit Präfix an, z.B. „NUM“, und stellt sie als Default-Nummernkreis für ein oder mehrere Boards ein; diese Boards werden dann aus demselben Nummernkreis bedient.
    - Das Präfix ist eindeutig und ändert sich nicht mehr.
    - Stellt er ein Board um, behalten die vorhandenen Aufgaben ihre Nummern; nur neue kommen aus dem neuen Nummernkreis.
- Eine Aufgabe bekommt ihre Nummer aus dem Default-Nummernkreis des Boards, auf dem sie angelegt wird.
    - Eine Aufgabe, die ohne Board angelegt wird, hat noch keine Nummer; sie bekommt sie, wenn sie zum ersten Mal auf ein Board gelegt wird.
- Eine Nummer wird atomar vergeben: Zwei Aufgaben bekommen nie dieselbe Nummer desselben Nummernkreises; eine Nummer wird nie wiederverwendet, auch nicht nach dem Löschen.
- Eine einmal vergebene Nummer ist fix, solange sie niemand über die API ausdrücklich neu setzt: Hat eine Karte über den Nummernkreis „NUM“ die Nummer „NUM-1234“ bekommen, bleibt das ihre Nummer, auch wenn sie auf weitere Boards gelegt wird oder ihr Board einen anderen Default-Nummernkreis bekommt.
- Eindeutig über alle Boards sind die GUID sowie Nummernkreis und Nummer zusammen.
    - Links und Verweise zwischen Aufgaben nutzen die GUID; die Nummer ist für Menschen.
- Über die API lässt sich die Nummer einer Aufgabe ausdrücklich setzen, beim Anlegen und nachträglich, z.B. bei einer Übernahme aus kanbanD.
    - Gesetzt wird Nummernkreis und Nummer; ist die Nummer in diesem Nummernkreis schon vergeben, kommt 409.
    - Der Nummernkreis zählt danach hinter der höchsten vergebenen Nummer weiter.
    - Das darf, wer Administrator eines Boards der Aufgabe ist; die Änderung steht in der Historie.
    - In der Oberfläche lässt sich eine Nummer nicht ändern.

### Anlegen

- `n` (überall), „+“ im Spaltenkopf oder „+ Neue Aufgabe“ öffnet einen Dialog mit allen Feldern.
- Strg+Enter legt an, Umschalt+Strg+Enter legt an und lässt den Dialog für die nächste offen.
- Mehrere auf einmal: Eine eingefügte Liste ergibt je Zeile eine Aufgabe in einer Transaktion.
- Schnelleingabe mit Kürzeln im Titel: `@mi class:bug label:ui due:morgen I0007` setzt die Felder; eine Vorschau zeigt, was erkannt wurde.
- Duplizieren: Die Kopie bekommt eine neue GUID und eine neue Nummer; sie kopiert Beschreibung, Teilaufgaben (offen), Klasse, Zuständige, Labels, Fälligkeit und Herkunft, aber keinen Fremdschlüssel, keine Zeiten, Kommentare, Anhänge und keinen Verlauf.
    - Eine Kartenvorlage ist eine gewöhnliche Karte, die man dupliziert; es gibt kein eigenes Vorlagenformat.

### Aufgabenfenster

- Die Aufgabe öffnet sich als Fenster über dem Board; die Adresse `#/board/<slug>/aufgabe/<guid>` lässt sich als Link weitergeben.
    - Wer dem Link folgt, ohne die Aufgabe sehen zu dürfen, bekommt eine Meldung statt der Aufgabe.
- Ansichten des Fensters:
    - Inhalt: Titel, Beschreibung, Teilaufgaben, Anhänge, rechts Spalte, Klasse, Labels, Fälligkeit, Herkunft und Zuständige,
    - Zeiten,
    - Details (u.a. Durchläufe, Zählen in Berichten),
    - Kosten, nur bei Preisetikett oder Kosteneintrag,
    - Commits, nur bei Commit-Verweisen,
    - Läufe, nur bei Transkripten,
    - Verlauf, immer zuletzt.
- Die Ansicht „Datei“ aus kanbanD entfällt.
- Aktionen im Kopf stehen in einem Menü.
- Die Beschreibung wird als Markdown gerendert (Tabellen, Links, Listen, Code, Kommentare); über das Stift-Symbol wird sie bearbeitet, der Text bleibt auswählbar.
- Esc verwirft einen Entwurf; eine abgelehnte Eingabe bleibt stehen.

### Inhalt

- Teilaufgaben: anlegen, abhaken, bearbeiten, per Ziehen ordnen, schnell hintereinander tippen ohne auf den Server zu warten.
- Kommentare: anhängen; Agenten hängen ihre Berichte als Kommentar an.
- Zuständige: Personen hinzufügen und entfernen.
- Anhänge: hochladen, laden, entfernen; die Dateien liegen im Ablageordner.
- Herkunft: Verweise als Text, entfernbar mit Rückgängig.
- Abhängigkeiten: Eine Aufgabe braucht 0:N andere Aufgaben.
    - Die Abhängigkeit ist eine eigene Beziehung zwischen zwei Aufgaben über ihre GUID, kein Label mehr wie in kanbanD.
    - Karte und Fenster zeigen „wartet auf“ mit der Nummer der anderen Aufgabe, solange diese nicht erledigt oder archiviert ist.
    - Eine Aufgabe kann nicht sich selbst brauchen, auch nicht über einen Kreis.

### Zeiterfassung

- Ein Timer lässt sich ohne Umstand starten und stoppen und zeigt die mitlaufende Dauer.
- Start und Stopp sind je eine Aktion; ein laufender Timer übersteht einen Absturz.
- Mehrere Timer dürfen gleichzeitig laufen; fremde Timer lassen sich stoppen; die Kopfzeile zeigt „N laufen“.
- Läufe unter 20 s werden verworfen.
- Vergessene Timer werden sichtbar gemacht.
- Zeiten lassen sich nachtragen (Dauer oder Beginn/Ende) und über ihre Kennung `wer@zeitpunkt` korrigieren und löschen.

### Durchläufe

- Eine Aufgabe trägt Durchläufe als Daten: je Durchlauf Phase, Ergebnis (bestanden, Befund, entfällt), Dauer und Text.

### Kosten

- Preisetikett: eine Schätzung je Aufgabe mit Währung, Betrag oder Spanne min/max und Basis.
- Kosteneinträge: angefallene Kosten je Rollenlauf mit Zeitpunkt, Rolle, Spalte, Betrag, Währung und Tokens; Kennung `rolle@zeitpunkt`.
- Kosten werden als ganze Cent geführt.

### Archiv und Löschen

- Archiviert ist eine Eigenschaft der Aufgabe und gilt für alle Boards, auf denen sie liegt.
    - Archivieren stoppt laufende Timer und entfernt die Reservierung.
    - Zurückgeholt liegt sie wieder auf allen Boards, auf denen sie vorher lag; ein dabei genanntes weiteres Board kommt hinzu.
- Endgültig löschen entfernt die Aufgabe, ihre Plätze auf den Boards, ihre Anhänge und Transkripte in einer Transaktion, die Dateien im Ablageordner danach.

### Verlauf

- Der Verlauf einer Karte wird aus der Tabelle der Ereignisse gerechnet: Anlegen, Änderungen, Bewegungen, Archivierungen, Löschungen, je mit Person und Zeitpunkt.
- Bewegungen auf Boards, die der Benutzer nicht sehen darf, stehen im Verlauf ohne den Namen des Boards.

## Aufgabenliste

- Die Aufgabenliste zeigt alle Aufgaben, die der Benutzer sehen darf, dazu seine Aufgaben ohne Board und das Archiv, seitenweise und filterbar.
- Zeilen lassen sich auf eine Spalte eines Boards oder ins Archiv ziehen.
- Eine Aufgabe lässt sich auf ein Board legen und von einem Board nehmen.

## Personen

- Die Personenübersicht zeigt je Person, woran sie arbeitet und welche Timer laufen.
- Eine Tagesleiste 0–24 Uhr zeigt die erfassten Zeiten; im Datum lässt sich blättern.
- Gezeigt wird nur Arbeit auf Boards, die der Betrachter sehen darf.

## Berichte

### Grundlagen

- Auswertungen werden aus den Tabellen der Historie gerechnet; Grundlage der Board-Berichte ist die Tabelle der Spaltenwechsel.
- Ein Bericht eines Boards steht jedem offen, der das Board sieht.
- Berichte über Boards hinweg, z.B. Stundenzettel, rechnen nur mit Boards, die der Benutzer sehen darf.
- Eine gemeinsame Filterleiste gilt für alle Berichte eines Boards:
    - Zeitraum (heute bis dieses Jahr oder eigener),
    - Farben und Spalten ausschließen,
    - nur Personen, nur Labels.
- Die Filter werden am Board gespeichert, für alle, die das Board ansehen.
- „Rechnen ab“ lässt die Board-Berichte erst an einem Tag beginnen, z.B. nach einer Neuplanung.
- „Erledigt heißt“ legt je Board die Zielspalte fest, die als erledigt zählt.
- Eine Aufgabe lässt sich aus Burndown oder Prognose ausnehmen.
- Verworfene Aufgaben zählen ab dem Archivtag nicht mehr zum Bestand.
- Diagramme lassen sich im Vollbild zeigen; der Tooltip nennt das Datum mit Jahr.

### Berichte im Einzelnen

- Stundenzettel und CSV-Export der Zeiteinträge.
- Zeiten nach Aufgabe und Person.
- Burndown nach Zeitraum, mit Zugang und Abgang je Tag, Rückläufern und dem selbsterzeugten Anteil des Zugangs.
- Durchlaufzeit: Lead und Cycle Time zwischen wählbaren Spalten, Kennzahlen und Verteilung.
- Wie lange noch: Monte-Carlo-Prognose je Spalte aus dem Durchsatz des Boards, live.
    - Messbasis: die letzten N Tage, Standard 90, gleitend.
    - Zweite Prognose „mit Zugang wie in der Messbasis“; Hinweis, wenn der Zugang den Abgang erreicht.
    - Termine (Name, Datum, Farbe, Linie, Stärke) als Linien im Diagramm, je Spalte die Wahrscheinlichkeit, den Termin zu halten.
- Projekt-Fever-Chart (CCPM): je Tag Fortschritt gegen Pufferverbrauch bis zum Zieltermin vor den Zonen grün, gelb und rot.
    - Einstellbar: Puffer, Perzentil, Woche, Zonen, Auflösung Tag/Woche/Monat, Zielspalte.
    - Gewonnener Puffer wird als solcher beschriftet.
    - Die gerechneten Tage werden in der Datenbank festgehalten, je Board und Tag ein Punkt.
- Kumulativer Fluss (CFD): gestapelte Bänder je Spalte über die Zeit.
- Durchsatz je Periode (Tag, Woche, Monat), Von-Spalte wählbar, Zugang als zweiter Balken, Zahlen an den Balken.
- Bestand nach Labels: zwei Label-Präfixe gegeneinander als Tabelle.
- Kosten: Summe je Währung, Zeitraum, Spaltenabschnitt, Aufgabenliste, Kosten je Rolle aufklappbar.

### Portfolio-Fever-Chart

- Zusätzlich zum Projekt-Fever-Chart je Board gibt es Portfolio-Fever-Charts: mehrere Projekte auf einen Blick.
- Ein Portfolio-Fever-Chart wird ausdrücklich angelegt: Man benennt es und wählt dann die Boards aus.
    - Es kann 0:N Portfolio-Fever-Charts geben; Name und Auswahl lassen sich später ändern, das Chart lässt sich löschen.
- Das Portfolio-Fever-Chart zeigt je ausgewähltem Board genau einen Punkt: den aktuellen letzten Punkt seines Projekt-Fever-Charts, Fortschritt gegen Pufferverbrauch.
    - Es zeigt keine Verläufe.
    - Beide Achsen sind Prozentwerte; damit stehen Projekte verschiedener Größe und Dauer vergleichbar nebeneinander.
    - Jeder Punkt trägt den Namen seines Boards; ein Klick öffnet das Projekt-Fever-Chart des Boards.
- Den Punkt rechnet kanbanE mit den Fever-Einstellungen des jeweiligen Boards (Puffer, Perzentil, Zielspalte, Zieltermin).
- Der Hintergrund zeigt die Zonen grün, gelb und rot; das Portfolio-Fever-Chart hat dafür eigene Zonen, weil die Boards verschiedene tragen können.
- Ein ausgewähltes Board ohne Zieltermin oder Puffer hat keinen Punkt; es steht unter dem Diagramm als „ohne Fever-Einstellung“.
- Neben dem Diagramm steht eine Liste der Boards nach Pufferlage, das kritischste zuerst, und die Zahl der Boards je Zone; so bleibt auch ein großes Portfolio lesbar.
- Das Diagramm rechnet live mit, wenn sich auf einem der Boards etwas bewegt.
- Rechte:
    - Jeder Benutzer legt eigene Portfolio-Fever-Charts an und wählt dafür Boards, die er sehen darf.
    - Ein Portfolio-Fever-Chart sehen sein Anleger und der Superadmin.
    - Verliert der Anleger den Zugriff auf ein Board, verschwindet dessen Punkt aus seinem Chart.

## Agenten

### API

- Mensch und Agent arbeiten gleichberechtigt; der Agent nutzt die REST-API.
- Jeder Aufruf weist sich mit einem API-Key aus (siehe Anmeldung); ohne gültigen Key kommt 401.
    - Ausgenommen ist nur die Beschreibung der API selbst.
- `GET /api` beschreibt alle Endpunkte, `GET /api/openapi.json` vollständig als OpenAPI 3.1, `GET /api/endpunkte` knapp als JSON.
- Ein Objekt kommt direkt, eine Liste verpackt und seitenweise; Abfragen filtern nach Board, Spalte, Klasse, Signal, Zuständigen, Label, Schlüssel, Reservierung und Archiv.
- Eine Aufgabe wird über ihre GUID angesprochen; Nummernkreis und Nummer finden sie ebenfalls.
- Fehler kommen einheitlich als `{fehler}` mit eigenem Statuscode: 400 Form, 401 ohne gültige Anmeldung, 403 verboten, 404, 409 Konflikt bzw. Grenze, 503 überlastet.
- `GET /api/instanz` nennt Adresse und Version der Instanz.
- Abgewiesene Anfragen stehen mit Ursache im Protokoll, ohne Inhalte und ohne den Key.

### Reservierungen und Ziehen

- Jede laufende Agenten-Instanz nennt im Header `X-KanbanE-Instanz` eine selbst gewählte Kennung.
- `POST /api/boards/{slug}/ziehen {von, nach?}` nimmt atomar die oberste freie Karte einer Spalte,
    - reserviert sie 24 h für diese Instanz,
    - macht die Person zuständig und
    - zieht sie oben in die Folgespalte.
- Zwei Instanzen bekommen nie dieselbe Karte.
- Menschen sehen Reservierungen als Schloss und in der Liste der Reservierungen eines Boards und können sie freigeben.

### Sensoren und Befunde

- Idempotentes Anlegen über einen Fremdschlüssel (`key`): neu → 201, offen → 200 unverändert, archiviert → wieder geöffnet.
    - Der Fremdschlüssel ist je Board eindeutig, nicht über die ganze Instanz; so stoßen die Schlüssel fremder Boards nicht zusammen.
    - Die Datenbank erzwingt die Eindeutigkeit; Dubletten wie in kanbanD kann es nicht geben.
- „Befund erledigt sich“: Ein Sensor meldet zu einem Schlüssel, dass der Befund weg ist; kanbanE erledigt die Karte oder meldet es in der Menschen-Spalte.

### Software Factory

- Die Software Factory ist ein Agent wie jeder andere: Sie nutzt nur die API und hat keine Sonderrechte.
- Eine Factory-Instanz ist genau einem Board einer kanbanE-Instanz zugewiesen.
- Zugang:
    - Die Factory-Instanz arbeitet mit dem API-Key eines Benutzers, der auf diesem Board bearbeiten darf.
    - Empfohlen ist ein eigener Benutzer je Factory, damit der Meister ihrer Keys eindeutig ist.
    - Handelnde Person ist die Rolle des Auftrags, z.B. `entwickler`; je Rolle gibt es eine Person der Art Agent, die die Factory-Instanz über die API anlegt.
- Lesen:
    - Die Factory-Instanz liest Spalten, Reihenfolge und Aufgaben des Boards über die API und erfährt Änderungen über den Ereignisstrom.
    - Die Auftragsdetails kommen aus der Aufgabe; Vorbedingungen der Auftragstemplates prüft sie an Labels und Klasse.
    - Eine Aufgabe, die auf eine andere wartet, vergibt sie nicht.
- Vergabe:
    - Die Factory-Instanz vergibt Aufträge selbst; „Ziehen“ nutzt sie nicht, weil es die Karte schon bei der Vergabe verschiebt.
    - Bei der Vergabe reserviert sie die Karte in kanbanE mit ihrer eigenen Kennung; Menschen sehen am Schloss, was gerade läuft.
    - Laufen mehrere Aufträge zur selben Karte, hält die eine Reservierung, bis der letzte fertig ist.
    - Bei Ergebnis, Abbruch oder Timeout gibt sie die Karte frei; dauert ein Auftrag länger als die 24 h der Reservierung, erneuert sie sie.
- Ergebnis:
    - Die Factory-Instanz verschiebt die Karte in die Zielspalte und nennt dabei den Platz am Ende der Spalte, damit die Reihenfolge des Product Owners gilt und eine fertige Karte nicht vordrängelt.
    - Ist die Zielspalte an ihrer WIP-Grenze, bekommt sie 409; die Karte bleibt in ihrer Spalte, und die Factory-Instanz versucht es später erneut.
    - Den Abschlusskommentar hängt sie als Kommentar an, unter der Rolle des Auftrags.
    - Kosten trägt sie als Kosteneintrag ein, das Transkript legt sie mit derselben Kennung `rolle@zeitpunkt` ab, im neutralen Zeilenformat (siehe transcriptreviewA).
    - Die Hashes der entstandenen Commits hinterlegt sie als Commit-Verweise an der Karte.
- Eskalation:
    - Die Eskalationsspalte, z.B. „Mensch benötigt“, ist eine Spalte mit Eigentümer `human`: Die Factory-Instanz legt Karten hinein, nimmt aber keine heraus.
    - Die Eskalationsspalte trägt keine WIP-Grenze, damit eine Eskalation nie abgewiesen wird.
- Der Product Owner der Factory ist eine eigene Person der Art Agent und legt Aufgaben über die API an.
- Für Branches liefert kanbanE die eindeutige Bezeichnung der Aufgabe: Nummernkreis und Nummer, beim eigenen Nummernkreis eines Boards den Namen des Boards und die Nummer.

## Arbeit hinter der Karte

### Commits

- Eine Aufgabe trägt die Commits, die für sie entstanden sind, als Verweis `<kürzel>:<hash>`; das Kürzel nennt eine registrierte Anwendung.
- Agenten übermitteln die Hashes selbst über die API; auch ein Mensch kann sie eintragen und entfernen.
- kanbanE speichert die Verweise nur: Es prüft Form und Kürzel, aber nicht, ob es den Commit gibt.
    - Mehrere Verweise in einem Aufruf gelten alles oder nichts; schon hinterlegte werden übersprungen, der Aufruf ist wiederholbar.
- Nach einem Rebase ersetzt ein Agent alte durch neue Verweise in einem Aufruf.
- Die Ansicht „Commits“ im Aufgabenfenster listet die Verweise und lässt die Hashes kopieren, z.B. als Aufruf für gitreviewA.

### Kein Review in kanbanE

- Das Review von Git-Commits ist nicht Aufgabe von kanbanE; das kann gitreviewA besser.
- Gegenüber kanbanD entfallen damit
    - der Zustand eines Commits (auf Zweig, verwaist, fehlt) und die Suche nach Nachfolgern,
    - Diff je Commit und Gesamt-Diff der Karte,
    - die Review-Seite samt Syntaxfarben, Gesehen-Haken und Patch je Datei.

### Transkripte

- Ein Agent legt das Transkript seines Laufs als gezippte JSON-Lines-Datei (höchstens 10 MB) an der Karte ab, mit derselben Kennung `rolle@zeitpunkt` wie sein Kosteneintrag.
- Die Datei liegt im Ablageordner; die Datenbank trägt den Eintrag an der Karte.
- Abgelegt wird nur, wenn „Transkripte erfassen“ für alle Boards der Karte an ist.
    - Die Vorgabe der Instanz setzt der Superadmin, den Wert je Board ein Administrator des Boards.
- kanbanE speichert die Transkripte nur und gibt sie wieder heraus; es liest ihren Inhalt nicht.
- Die Ansicht „Läufe“ im Aufgabenfenster listet die Läufe einer Aufgabe: je Lauf Zeitpunkt, Rolle, Spalte, Größe, Zustand der Datei und die Kosten des Laufs aus dem Kosteneintrag gleicher Kennung.
    - Ein Transkript lässt sich herunterladen und löschen.
    - Die Ansicht nennt je Lauf die Adresse zum Herunterladen und den Aufruf für alle Läufe der Aufgabe, z.B. `transcriptreviewA --aufgabe <adresse>`.

### Kein Lesen von Transkripten in kanbanE

- Das Lesen und Auswerten von Transkripten ist nicht Aufgabe von kanbanE; das macht transcriptreviewA.
- Gegenüber kanbanD entfällt damit die Laufansicht ganz: Ergebnis und Dauer, Tokens je Schritt, Zeitachse, Filter, Blättern zwischen den Läufen, der Satz der Einträge und die Commits des Laufs.

## Oberfläche

- Ein eigenes Design; jede Gestaltung wird vor dem Bau freigegeben, vom Auftraggeber oder vom Product Owner in seinem Auftrag.
- Neue Seiten gegenüber kanbanD:
    - Anmelden, Abmelden und Passwort ändern,
    - Benutzerverwaltung und Einstellungen der Instanz für den Superadmin,
    - Verwaltung der eigenen API-Keys für jeden Benutzer,
    - Rechte eines Boards für seine Administratoren,
    - Portfolio-Fever-Charts.
- Hell und dunkel; dieselbe Oberfläche auf Desktop, Tablet und Handy, kein zweiter Modus.
- Vollständig per Tastatur bedienbar, nach Kanbanflow-Konvention:
    - `g b`/`g a`/`g p`/`g s`/`g z`/`g v`/`g e` wechseln die Seite, `b` Board,
    - auf dem Board Pfeile, Enter, `n`, `t`/Leertaste, `m`, `p`, F2, `a`/Entf, `c`, `/`, Strg+Z,
    - `?` zeigt die Kürzel des Orts.
- Was ein Benutzer nicht darf, wird ihm nicht als Aktion angeboten.
- Barrierefreiheit: Fokusführung in Fenstern und Menüs, Kontrast 4,5:1 in beiden Themen, Zielgrößen 24 px bzw. 44 px bei Touch, Struktur für Hilfstechnik.
- Navigation: seltene Ziele (Aufgaben, Personen, Einrichten) im Menü „Mehr“.
- Lizenzhinweise der eingebetteten Schriften und Pakete werden mitgeliefert.

## Ausdrücklich nicht

- Kein Cloud-Dienst, kein Betrieb im Internet.
- Kein direkter Zugriff externer Anwendungen auf die Datenbank.
- Keine zweite Instanz auf derselben Datenbank.
- Keine E-Mails, auch kein Passwort-Reset per E-Mail.
- Keine Rechte unterhalb eines Boards, z.B. je Spalte oder je Aufgabe.
- Kein eingebauter Import aus kanbanD.
- Keine Dateien als Speicher: Aufgaben und Boards lassen sich nicht mehr mit einem Editor oder mit Git an kanbanE vorbei ändern.
- Kein Git-Client und kein Review-Werkzeug: kanbanE greift auf kein Repository zu; Commits sind nur Verweise an der Karte, das Review macht gitreviewA.
- Kein Leser für Transkripte: kanbanE speichert sie nur, das Lesen macht transcriptreviewA.
- Kein Funktionsgleichstand mit Kanbanflow: keine Mobile-Apps, keine Fremd-Integrationen, keine Benachrichtigungen, keine @-Mentions.
- Kein Projektmanagement-Werkzeug: kein Gantt, keine Kapazitäts- und Terminplanung.
- Kein Ersatz für Vision, Anforderungen und WBS.
- Keine weiteren Aufgabenquellen wie E-Mail oder Formulare.
