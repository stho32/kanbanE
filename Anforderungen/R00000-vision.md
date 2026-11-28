---
id: R00000
titel: Vision — kanbanE
status: Lebend
angelegt: 2026-11-28
zuletzt-ergaenzt: 2026-11-28
---

# R00000: Vision — kanbanE

Kein Anforderungsdokument. Beschreibt das Gesamtziel der Anwendung.
Wird fortgeschrieben, nie abgehakt.

## Kurzfassung

kanbanE ist der Nachfolger von kanbanD: dasselbe Kanban für Menschen und Agenten, aber als langlaufende Instanz auf einem Server im LAN, mit einer SQL-Server-Datenbank statt Ordner und Git, mit Benutzern und Rechten je Board und mit einem vollständigen Archiv, aus dem Verlauf und Berichte bis zum Portfolio gerechnet werden. Mensch und Agent arbeiten gleichberechtigt, der Mensch in der Weboberfläche, der Agent über die REST-API.

Die ausführliche Vorgabe des Auftraggebers steht in `Dokumentation/Auftrag/kanbanE-auftrag.md`, die Wireframes unter `Dokumentation/Auftrag/Wireframes/`.

## Anlass

kanbanD trägt nicht mehrere Benutzer mit eigenen Rechten, und Git als Speicher skaliert nicht mit der Zahl der Boards, Aufgaben und gleichzeitigen Zugriffe. kanbanE behält, was sich an kanbanD bewährt hat, und ersetzt den Speicher und das fehlende Rechtemodell.

## Zielbild

1. **Ein Kanban für Menschen und Agenten auf einem Server im LAN**: Weboberfläche und REST-API gleichberechtigt im selben Prozess, jede Änderung sofort in allen offenen Sichten.
2. **Benutzer mit Rechten je Board**: eingeladen, bearbeiten, Administrator; ein Superadmin für die Instanz; API-Keys erben die Rechte ihres Benutzers, Agenten unterliegen zusätzlich WIP-Grenze, Menschen-Spalten und dem Verbot, Board-Einstellungen zu ändern.
3. **Aufgaben unabhängig von Boards**: GUID und Nummer aus Nummernkreisen, auf mehreren oder keinem Board, Abhängigkeiten als eigene Beziehung.
4. **Ein vollständiges Archiv in der Datenbank**: jede Aktion eine Transaktion, unveränderliche Historie, Nachtragen mit früherem Zeitpunkt für Übernahmen; Berichte und Verlauf werden daraus gerechnet.
5. **Berichte bis zum Portfolio**: Stundenzettel, Burndown, Durchlaufzeit, Wie lange noch, CFD, Durchsatz, Kosten, Projekt-Fever-Chart und Portfolio-Fever-Chart über viele Boards.
6. **Die Arbeit hinter der Karte als Verweis**: Zeiten, Kosten, Commit-Verweise und Transkripte an der Karte; das Review macht gitreviewA, das Lesen der Transkripte transcriptreviewA.
7. **Flüssig bei 1000 Boards und 100 000 Aufgaben**, vollständig per Tastatur, barrierefrei, hell und dunkel, auf Desktop, Tablet und Handy.

## Nutzer und Nutzen

- **Ein Team von 10–20 Menschen im LAN** arbeitet auf vielen Boards (bis etwa 1000) und sieht nur, wofür es Rechte hat — gemeinsame Boards statt einzelner Ordner, und jeder sieht nur, was ihn angeht.
- **Agenten, vor allem Instanzen der Software Factory**, arbeiten über die API mit den Rechten des Benutzers, dem ihr Key gehört — gleichberechtigt mit den Menschen und nachvollziehbar, wer eine Handlung ausgelöst hat.
- **Board-Administratoren** richten ihre Boards selbst ein und vergeben die Rechte darauf.
- **Der Superadmin** betreibt die Instanz: Benutzer, Ablageordner und die Vorgaben der ganzen Instanz.
- **Wer Projekte steuert**, sieht im Portfolio-Fever-Chart viele Projekte auf einen Blick; die Berichte kommen aus einem vollständigen Archiv statt aus der Git-Geschichte.

## Leitplanken

1. **Plattform**: .NET 10, ein Prozess liefert Weboberfläche und REST-API aus, die Oberfläche ist eingebettet; langlaufende Instanz auf einem Server im LAN, öffnet keinen Browser.
2. **Speicher**: Microsoft SQL Server, genau eine kanbanE-Instanz je Datenbank; Schema aus SQL-Migrationen, beim Start eingespielt; Anhänge und Transkripte im Ablageordner; eine Sicherung umfasst Datenbank und Ablageordner. In der Entwicklung steht eine lokale SQL-Server-Instanz für Test-Datenbanken bereit.
3. **Oberfläche**: JavaScript, übernommen aus `kanbanD/web/` und umgebaut; sie spricht nur über REST-API und Ereignisstrom, genau wie die Agenten — ein einziger Weg für Rechte, Regeln und Historie. Jede Gestaltung wird vor dem Bau freigegeben; die Wireframes des Auftrags sind der Ausgangspunkt.
4. **Wiederverwendung**: Quelltext von kanbanD darf übernommen werden — Oberfläche, Tokens und Schriften direkt, die Rust-Logik und die e2e-Szenarien als Vorlage für den Nachbau; Lizenzhinweise gehen mit.
5. **Kultur**: Oberfläche deutsch, Datumsangaben im deutschen Format und in Ortszeit; Zeitpunkte in der API mit Versatz zur UTC.
6. **Gleichberechtigung**: Mensch und Agent arbeiten gleichberechtigt; die Software Factory ist ein Agent ohne Sonderrechte; ein Agent darf nie mehr als sein Benutzer.
7. **Integrität**: Jede schreibende Aktion ist eine Transaktion; die Historie wird nie geändert.
8. **Mengengerüst**: 1000 Boards, 100 000 Aufgaben, 10–20 gleichzeitige Nutzer, Sammelanfragen bis 5000 Einträge; in diesem Umfang läuft kanbanE flüssig.
9. **Kein Bestand zu öffnen**: kanbanE liest keine Daten von kanbanD; eine Übernahme läuft über die API.
10. **ATDD mit eigenem Akzeptanztest-Projekt**: Akzeptanztests in einem eigenen Testprojekt der Solution, getrennt von Unit- und Integrationstests; vier Schichten (Testfall in der Fachsprache, Testsprache, Treiber, echtes Programm), Selektoren, URLs und Statuscodes nur im Treiber; ein Treiber für die REST-API und einer für den Browser, derselbe Testfall gegen beide, wo Oberfläche und API denselben Ablauf bieten; jeder Test gegen das echte Programm auf einer eigenen Test-Datenbank, die er anlegt und wieder löscht.
11. **Logging**:
    - Ziel: Konsole und Protokolldateien in einem Log-Ordner aus der Konfiguration, nicht im Ablageordner.
    - Format: eine JSON-Zeile je Eintrag mit Zeitpunkt samt Versatz, Stufe, Ereignis, Kennung der Anfrage, handelnder Person und Benutzer des Keys.
    - Rotation täglich und zusätzlich ab 50 MB, Aufbewahrung 30 Tage.
    - Standardstufe Information, Debug über die Konfiguration; Stufen Debug, Information, Warning, Error, Exception.
    - Eine Ausnahme wird auf Stufe Error mit dem Feld `ausnahme` (Typ der Ausnahme) protokolliert; Exception ist keine eigene Stufe.
    - Nie im Protokoll: Passwörter, API-Keys, Inhalte von Aufgaben und Anhängen; abgewiesene Anfragen nur mit Ursache.
    - Gesundheit: `GET /api/instanz` meldet zusätzlich den Zustand von Datenbank und Ablageordner.
12. **Last und Antwortzeiten** (grobe Schranken, gemessen auf erzeugtem Bestand in voller Größe):
    - Gleichzeitig: 20 Menschen und bis zu 30 Agenten, Spitze rund 50 Anfragen je Sekunde, rund 100 offene Ereignisströme.
    - Messbestand: 1000 Boards, 100 000 Aufgaben, eine Abschlussspalte mit 10 000 Karten, ein Jahr Historie.
    - Oberfläche: Board in unter 1 s bedienbar, auch mit voller Abschlussspalte; Filter und Suche unter 1 s.
    - API: einzelne Objekte lesen und schreiben im 95. Perzentil unter 300 ms; Sammelanfragen mit 5000 Einträgen unter 10 s.
    - Live: eine Änderung in unter 1 s in allen betroffenen Sichten.
    - Berichte: jeder Board-Bericht unter 3 s, Portfolio-Fever-Chart mit 100 Boards unter 5 s.
    - Flut: jenseits der Grenzen (Anfragen je Key und Sekunde, Ereignisströme je Benutzer) 503 mit `Retry-After`; Uploads begrenzt, Transkripte 10 MB, Anhänge 25 MB.
13. **Betrieb**: Im ersten Entwurf ist kanbanE ein CLI-Programm, das von Hand gestartet wird; keine Ausführung als Dienst unter Windows oder Linux.
14. **Lizenz**: MIT, wie kanbanD.
15. **HTTPS mit eigener Zertifizierungsstelle**: kanbanE spricht nur HTTPS. Beim ersten Start erzeugt es eine eigene Zertifizierungsstelle und damit das Serverzertifikat für Hostname und IP-Adressen; das Stammzertifikat lässt sich herunterladen (Anmeldeseite, CLI-Befehl). Jeder Rechner vertraut ihm einmal, Agenten nennen es als CA-Datei; danach ist das Zertifikat gültig, auch nach seiner Erneuerung. Fremde Zertifikate (PFX) sind nicht vorgesehen.

## Ausdrücklich nicht Ziel

- Kein Cloud-Dienst, kein Betrieb im Internet.
- Kein direkter Zugriff externer Anwendungen auf die Datenbank; keine zweite Instanz auf derselben Datenbank.
- Keine E-Mails, auch kein Passwort-Reset per E-Mail.
- Keine Rechte unterhalb eines Boards, z.B. je Spalte oder je Aufgabe.
- Kein eingebauter Import aus kanbanD.
- Keine Dateien als Speicher: Aufgaben und Boards lassen sich nicht mit Editor oder Git an kanbanE vorbei ändern.
- Kein Git-Client und kein Review-Werkzeug; das Review macht gitreviewA.
- Kein Leser für Transkripte; das Lesen macht transcriptreviewA.
- Kein Funktionsgleichstand mit Kanbanflow: keine Mobile-Apps, keine Fremd-Integrationen, keine Benachrichtigungen, keine @-Mentions.
- Kein Projektmanagement-Werkzeug: kein Gantt, keine Kapazitäts- und Terminplanung.
- Kein Ersatz für Vision, Anforderungen und WBS.
- Keine weiteren Aufgabenquellen wie E-Mail oder Formulare.

## Offene Richtungsfragen

- **Betrieb als Dienst**: Ob und wann kanbanE nach dem ersten Entwurf als Dienst unter Windows oder Linux läuft, ist offen.

## Ergänzungshistorie

| Datum | Ergänzung |
|---|---|
| 2026-11-28 | Vision angelegt (Nachfolger von kanbanD, SQL Server, Rechte je Board, JavaScript-Oberfläche aus kanbanD, ATDD mit eigenem Akzeptanztest-Projekt, Logging, Lastprofil, CLI-Betrieb, MIT, HTTPS mit eigener Zertifizierungsstelle) |
| 2026-11-28 | Leitplanke 11 (Logging) ergänzt: eine Ausnahme ist ein Eintrag der Stufe Error mit dem Feld `ausnahme` (Typ der Ausnahme), Exception ist keine eigene Stufe; die Nennung „Exception“ in der Stufenliste ist damit so zu lesen, dass Ausnahmen ins Protokoll kommen, nicht als Rangstufe (Quelle: PO-Entscheidung #6 I0006, `AI-Team/po-entscheidungen.md`, 4136169) |
