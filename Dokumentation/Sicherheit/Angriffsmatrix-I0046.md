# Angriffsmatrix I0046 — Board-Einstellungen für Agenten gesperrt (Key als Agent 403 vor dem Körper, Key als eigene Person richtet Spalten, Klassen, Termine und Rechte ein)

**Karte**: #46 · **Anforderung**: [R00147](../../Anforderungen/R00147-board-einstellungen-fuer-agenten-gesperrt.md), R00040 (US-4 nachgezogen) · **Grundlage**: WBS I0046 (B1503–B1515), ADR-0101, A00156, ADR-0072 (Kopf `X-KanbanE-Wer`), ADR-0064 (Keyfreigabe), ADR-0088 (Wirkung), Matrizen I0075 C3, I0221, I0032, I0246 (Muster), Berichte `46-architekt-1`, `46-product-owner-1`, `46-planer-1` (Angriffskandidaten 1–10)
**Stand**: `karte/46` @ `b78516a1` (vor dem Bau; Quellcode unter `Source/` gleich `main` 77e730e6) · **Verfasst**: security-reviewer, Lauf 46-security-reviewer-1, 2026-12-15
**Zweck**: Abnahme für B1503–B1515. Jede Zeile ist ein Test, den der entwickler zuerst baut (Ebene = Vorschlag). **Muss** = Sicherheitsverletzung (Zugriffsgrenze, Eingabe von außen richtet Schaden an, Geheimnis offen) oder Nutzerschaden; **Sollte** hält nichts auf und wird keine Karte (Muss-Schwelle des Projekts, Betreiber 2026-11-15/2026-12-06). **Kontrolle** = Messbedingung: ohne sie misst keine Abweisung etwas (sperrt der Bau jeden Key, wäre Hälfte 1 grün und Hälfte 2 rot).

## Schutzziele

1. **Agent = Key + Kopf eines aktiven Agenten** (`Zugang == Key && Handelnde != null`, genau ein Prädikat `HandeltAlsAgent`): jeder der 25 Einstellungsschreibwege (Wirkung `Board`, schreibend, `administrator`) antwortet 403 **vor** Pfad, Board, Sicht und Körper, ohne ein Körperbyte zu lesen, nie 408, nie 404, nie 413, byte- und zeitgleich für sichtbares, unsichtbares, archiviertes und unbekanntes Board.
2. **Key als eigene Person** (kein Kopf oder eigenes Kürzel) richtet an **genau 13 Wegen** ein (Spalten 4, Klassen 4, Termine 3, Rechte 2) mit den Rechten seines Benutzers — nicht mehr, nicht weniger; die übrigen 12 Einstellungswege und alle Instanzwege bleiben für **jeden** Key 403 `anmeldung.sitzung-erforderlich`.
3. **Zwei unabhängige Schlösser** (Host in `Anmeldepflicht`, Baustein in `Boardeinstellungszugang`/`RechtSetzen`/`RechtEntziehen`): jedes allein hält den Agenten draußen; das zweite antwortet mit anderem Code, damit ein Mutant „Host aus“ nicht grün bleibt.
4. **Neuer Weg kann die Sperre nicht vergessen**: Wirkung ist Pflicht, die Sperre folgt der Wirkung.
5. **Nachvollziehbar, ohne Wortlaut**: jede Abweisung eine Zeile mit Grund und `KeyId`; kein Kopfwert, Slug oder Körper im Log; „zuletzt benutzt“ am Key wird vermerkt, „zuletzt als“ nicht.
6. **Begrenzt**: die Grenzen 2048 B (Spalten, Klassen, Termine) und 1024 B (Rechte) halten jetzt auch für den Key; die Beschreibung bleibt unter 24 576 B (Kurzform, Schwelle 22 118 B) und 49 152 B (Vollform).

## Akteure, Boards, Wege, Linien

| Kürzel | Wer / was |
|---|---|
| **AG** | Agent: Key von `st` (Administrator auf S1, AR; kein Recht auf U1) + `X-KanbanE-Wer: entw` (aktiver Agent `entw`) |
| AG-s / AG-u / AG-m / AG-a | Kopf stillgelegter Agent `alt` / unbekannt `nix` / anderer Mensch `jb` / umbenanntes Kürzel `vor` |
| **KP** | Key als eigene Person: Key von `st`, **ohne** Kopf (Kontrolle, heute überall 403) |
| KP-e | Key von `st` mit eigenem Kürzel `st` im Kopf (gilt wie KP) |
| **SIT** | Sitzung von `st` (Kontrolle, heute grün); SIT+Kopf: Sitzung mit Kopf `entw` (Kopf wird bei Sitzung nie gelesen) |
| KB / KE | Key von `tk` (Bearbeiter) / `jb` (eingeladen) ohne Kopf; KB-A = `tk` + Kopf `entw` |
| **SAK** | Key des Superadmin `sa` ohne Kopf; SAK-A mit Kopf `entw` |
| A0 / KX | ohne Ausweis / widerrufener oder erfundener Key |

**Boards**: **S1** sichtbar (`st` Administrator, `tk` bearbeiten, `jb` eingeladen) · **U1** unsichtbar für `st`, `tk`, `jb` · **AR** archiviert (`st` Administrator) · **N1** gibt es nicht · **S2** von AG per `POST /api/boards` selbst angelegt (Ersteller = Administrator).
**Wege** (ADR-0101 Bestand, `Anmeldepflicht.cs:81`, Wirkungstabelle in `Source/KanbanE.Web/Boards/*endpunkt.cs`):

| Gruppe | Wege |
|---|---|
| **O** (13, werden für KP offen) | **O01** POST `/api/boards/{slug}/spalten` · **O02** PUT `…/spalten/{id}/name` · **O03** PUT `…/spalten/{id}/stelle` · **O04** DELETE `…/spalten/{id}` · **O05** POST `…/klassen` · **O06** PUT `…/klassen/{schluessel}` · **O07** DELETE `…/klassen/{schluessel}` · **O08** PUT `…/klassenquelle` · **O09** POST `…/termine` · **O10** PUT `…/termine/{id}` · **O11** DELETE `…/termine/{id}` · **O12** PUT `…/rechte/{kuerzel}` · **O13** DELETE `…/rechte/{kuerzel}` |
| **Z** (12, bleiben Sitzung) | **Z01** PUT `…/titel` · **Z02** PUT `…/archivierung` · **Z03** DELETE `…/archivierung` · **Z04** DELETE `/api/boards/{slug}` · **Z05** POST `…/kopien` · **Z06** PATCH `…/fever` · **Z07** PUT `…/rechnen-ab` · **Z08** PUT `…/erledigt-heisst` · **Z09** PUT `…/transkripte` · **Z10** DELETE `…/transkripte` · **Z11** PUT `…/anwendungen/{kuerzel}` · **Z12** DELETE `…/anwendungen/{kuerzel}` |
| **L** (lesend, bleiben wie heute) | GET `…/rechte` (Sitzung), GET `…/loeschfolgen` (Sitzung); GET `…/termine`, `…/berichtsbasis`, `…/fever`, `…/info`, Board lesen (Key erlaubt) |
| **I** (Instanz, nie Key) | POST/PUT/DELETE Klassenvorgabe, Signale, Register, Remotes, Nummernkreise, Benutzer, Anwendungskürzel, Personenkürzel, Ablage, Passwort eines Benutzers |

**Linien**: **L1** Host-Wegwerf (`Anmeldepflicht` mit Wegwerf-Endpunkt, zählender Handler und Körperleser, Naht für `Schluesselaufloesung`/`Handelndenaufloesung`) und Bausteine (Interactor, zählende Nähte) · **L2** echtes Programm über den API-Treiber (rohe Köpfe, Rohbytes, TLS, Test-Datenbank) · **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Antwort „byte-gleich“** = Status, `Content-Type`, `Cache-Control`, `Connection`-Kopf, alle Köpfe außer `Date`, Rumpf `{"fehler":"…"}` — gleich über S1, U1, AR, N1.

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen messen)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Sitzung richtet ein | SIT | O01 auf S1 `{"name":"Probe-K1"}` | 201 `{id,name,index}`, Spalte steht | L2 | grün, **geprobt**: 201 |
| K2 | **Key als eigene Person richtet ein** (Hälfte 2) | KP | O01 auf S1 | 201, Spalte steht, Ereignis wie bei SIT | L2 | **rot, geprobt**: 403 `anmeldung.sitzung-erforderlich` (`Anmeldepflicht.cs:81–85`, Bestandstest `Spalteneinrichten.cs:163`) |
| K3 | Key als eigene Person mit eigenem Kürzel im Kopf | KP-e | O01 auf S1 | wie K2 | L2 | rot, geprobt (403 Sitzung) |
| K4 | Key als eigene Person setzt Rechte | KP | O12 `PUT …/rechte/tk {"stufe":"bearbeiten"}` auf S1 | 200 `{kuerzel,name,stufe,seit,vorher}`; Recht steht | L2 | rot, geprobt (403 Sitzung; Bestandstest `RechteApiTests.cs:63`) |
| K5 | Sitzung mit Agentenkopf bleibt Sitzung | SIT+Kopf | O01 auf S1 | 201 (Kopf nie gelesen; auch ein ungültiger Kopf stört nicht) | L2 | grün, geprobt: 201 (auch mit ungültigem Kopf `ENTW,x`; Kopf nur bei `Zugangsart.Key`, `Anmeldepflicht.cs:70`) |
| K6 | Sperre trifft nur Einstellungen | AG | `POST /api/aufgaben` in S1; `PUT …/info`; `GET /api/boards/S1`; `GET …/termine`; `POST /api/boards` (neues Board) | 201 / 200 / 200 / 200 / 201 (Agent arbeitet an Karten, liest, legt Boards an — R00006) | L2 | grün, **geprobt**: GET Board 200, GET Termine 200, GET Info 200, PUT Info 200, POST Board 201 (die Karten-Wege `POST /api/aufgaben` fahren Bestandstests) |
| K7 | Key von Bearbeiter/Eingeladenem als eigene Person bleibt am Recht hängen | KB, KE | O01 und O12 auf S1 | 403 `recht.fehlt` (nie 200, nie `agent.…`); Zustand gleich | L2 | rot im Sinn „Weg erreicht“, geprobt: 403 `anmeldung.sitzung-erforderlich` (KB, KE) |
| K8 | Positivkontrolle der Referenz | KP | O01 auf S1 mit Müllrumpf `{` | 400 `anfrage.ungueltig` (Weg erreicht, Körper gelesen); Referenz für B-Zeilen | L2 | rot, geprobt: 403 `anmeldung.sitzung-erforderlich`; SIT liefert 400 `anfrage.ungueltig` |

Fällt K2–K8 aus, ist jede Abweisung unten wertlos.

## A — Unterdeklaration und Restlücke I0253 (Kandidat 1)

Die Sperre folgt der Wirkung; ein Einstellungsweg mit falscher Wirkung wäre offen. Das Stufenraster (I0253) kommt später; bis dahin tragen diese Zeilen die Menge.

| # | Variante | Akteur | Aufruf / Abtastung | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| A1 | **Menge der Einstellungswege ist die erwartete** | — | alle Wege der Beschreibung (`GET /api/endpunkte?format=voll`, je Weg `wirkung`, `mindeststufe`, Methode) mit `wirkung=board`, schreibend, `mindeststufe=administrator`: genau die 25 (O01–O13, Z01–Z12), Namensliste fest im Test | gleich 25; ein 26. Weg lässt den Test rot werden, bis er in der Liste steht | L1 (Abtastung der Routentabelle) | **Muss** | grün, **geprobt**: `GET /api/endpunkte?format=voll` liefert 25 Wege mit `wirkung=board`, `zugangsgrenze=sitzung`, nicht GET (Spalten 4, Klassen 4, Termine 3, Rechte 2, Anwendungen 2, Berichtsbasis 2, Transkripte 2, Titel 1, Archiv 2, Löschen 1, Duplizieren 1, Fever 1) |
| A2 | **Abtastung der Gegenmenge**: jeder schreibende Weg der Art `board` mit `.AuchMitKey()` und Stufe `bearbeiten` ist benannt | — | Wege `wirkung=board`, schreibend, `mindeststufe=bearbeiten`, Zugang `auch-key` | genau drei: `PUT …/info` (Info-Text), `POST` Karte bewegen (`Pfadfeld.Bewegungsroute`, mit Nachtrag), `POST /api/aufgaben` (Karte anlegen, mit Nachtrag); jede Änderung der Menge zwingt zu einer Begründung „Inhalt, keine Einstellung“ | L1 | **Muss** | grün, **geprobt**: genau 3 Wege `wirkung=board`, `auch-key`, nicht GET (`BoardInfoEndpunkt.cs:22`, `Bewegungsendpunkt.cs:17`, `Aufgabenendpunkt.cs:27`) |
| A3 | **Info-Text bleibt für den Agenten offen** | AG | `PUT …/info` auf S1 mit gültigem Text und aktueller Version | 200 (Inhalt, nicht Einstellung: Stufe `bearbeiten`); die Sperre darf ihn nicht treffen | L2 | Sollte (Entscheidung E1) | grün, geprobt: 200 (Version 0 → 1) |
| A4 | **Mutant: Wirkung herabgesetzt** | AG | Mutant: O01 trägt `BoardBearbeiten` statt `BoardAdministrator` | A1 rot (Menge 24) **und** O1 rot (der Host erkennt O01 nicht mehr als Einstellung; AG bekommt nur noch über das zweite Schloss 403 `anmeldung.sitzung-erforderlich`) — beide Schlösser melden einzeln | L1 + L2 | **Muss** | Mutant nicht vorhanden |
| A5 | **Neuer Weg, Wirkung `BoardAdministrator`, `.AuchMitKey()`, keine weitere Zeile** | AG, KP | Wegwerf-Host: `PUT /x/{slug}` | AG 403 `agent.einstellung-gesperrt`, Handlerzähler 0; KP erreicht den Handler | L1 | **Muss** | Weg nicht vorhanden; heute 403 Sitzung für beide (kein `.AuchMitKey()`), ohne `.AuchMitKey()` bleibt 403 `anmeldung.sitzung-erforderlich` |
| A6 | **Lesender Weg ist keine Einstellung** | AG | GET `…/termine`, `…/berichtsbasis`, `…/fever` (Wirkung `BoardLesen`) | 200/404 wie heute, nie 403 `agent.…` | L2 | Sollte | grün |
| A7 | **Mutant: Prädikat `IstEinstellung` zählt lesende Wege** | AG | wie A6 mit Mutant | A6 rot | L2 | Sollte | Mutant nicht vorhanden |

## O — Orakel: Sperre vor Sicht (Kandidat 2)

Jede Zeile gilt für O01–O13 **und** Z01–Z12. Antwortvergleich über die vier Boards S1, U1, AR, N1 je Weg; Körper: gültig, Müllrumpf `{`, leer, fehlt.

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| O1 | **Agent an den 13 offenen Wegen: byte-gleich** | AG | O01–O13 × {S1, U1, AR, N1} × 4 Körperarten | 403 `{"fehler":"agent.einstellung-gesperrt"}`, Antwort byte-gleich über alle Boards und Körper, Zustand unverändert (Spaltenzahl, Rechte, Klassen, Termine vorher/nachher) | L2 | **Muss** | **geprobt** (13 Wege × 4 Boards × AG, KP, SAK, SAK-A, KB-A): immer 403 `anmeldung.sitzung-erforderlich`, **eine** Antwort-Signatur je Weg über S1, U1, AR, N1 (Status, Köpfe außer `Date`, Rumpf gleich); Status trägt, **Code rot** (`Anmeldepflicht.cs:81`) |
| O2 | **Agent an den 12 geschlossenen Wegen: Sitzungsfehler bleibt, byte-gleich** | AG | Z01–Z12 × 4 Boards | 403 `anmeldung.sitzung-erforderlich` (kein `.AuchMitKey()`, Freigabe vor Sperre), byte-gleich | L2 | **Muss** | grün, **geprobt**: 12 Wege × 4 Boards × 5 Akteure, eine Signatur je Weg (zusätzlich GET `…/rechte`, `…/loeschfolgen` gleich) |
| O3 | **Mutant „Sperre nach Sicht“** | AG | Sperre im Weg statt in der Anmeldepflicht | O1 rot: U1/N1 → 404 `board.nicht-gefunden`, S1 → 403 | L2 | **Muss** | Mutant nicht vorhanden |
| O4 | **Mutant „Sperre nach Recht“** | AG | wie O3, aber Board sichtbar, Recht fehlt (KB-Konto als Agent, Kopf `entw`) | KB-A bekommt 403 `agent.einstellung-gesperrt`, nie `recht.fehlt` | L2 | **Muss** | heute 403 `anmeldung.sitzung-erforderlich` (code-fremd, kein Orakel) |
| O5 | **Antwortzeit nicht abhängig vom Board** | AG | O01 × {S1, U1, AR, N1} je 400 Wiederholungen, zufällige Reihenfolge, Kontrollpaar KP→S1 (200er) gegen KP→U1 (404) | Mittelwert und Median der vier Agentenwerte unterscheiden sich nicht über das Rauschen (≤ 2 × Streuung des Kontrollpaars); die Kontrolle KP→S1/U1 unterscheidet sich **sichtbar** (beweist, dass die Messung auflöst) | L2, nur Hinweis (Last!) | Sollte | nicht geprobt (Rechnerlast > 6 zur Probezeit; Zeitvergleich würde Rauschen messen); strukturell: der Weg liest nichts, die Signaturen sind gleich (O1) |
| O6 | **Pfadfehler vor Sperre?** | AG | O02 mit `{id}` = `abc`; O07 mit ungültigem Schlüssel; O10 mit Müll-`{id}` | 403 `agent.einstellung-gesperrt` (nie 400 `spalte.id-ungueltig`) | L2 | **Muss** | Status 403, Code rot (Freigabe vor Pfad; geprobt Weg-Ebene, `spalten/abc`-Variante Code-Lesung `Anmeldepflicht.cs:81`) |
| O7 | **Pfadfehler als KP bleibt wie bei SIT** | KP | wie O6 | 400 wie SIT (Kontrolle, dass das Fehlerbild des Wegs erreichbar ist) | L2 | Kontrolle | rot (403 Sitzung) |
| O8 | **Unbekanntes, unsichtbares, archiviertes Board als KP** | KP | O01–O13 × {U1, N1, AR} | wie SIT: 404 `board.nicht-gefunden` für U1/N1 (byte-gleich), AR: bei Spalten, Klassen, Termine wie heute für SIT, 403 `recht.fehlt` nie für U1 | L2 | **Muss** | rot, geprobt: 403 `anmeldung.sitzung-erforderlich` für jeden Key auf S1, U1, AR, N1; Bestandstest `Spalteneinrichten.cs:166` prüft unbekannte Slugs ebenso |
| O9 | **Superadmin als Agent sieht auch nichts** | SAK-A | O01–O13 × {S1, U1, AR, N1} | 403 `agent.einstellung-gesperrt`, byte-gleich zu AG | L2 | **Muss** | Status trägt, Code rot |
| O10 | **Reihenfolge der Abweisung ist die festgelegte** | KX, AG-s, AG, AG-m | O01 auf S1: KX (erfundener Key), Key ohne Freigabe-Weg (Z01), Passwortpflicht, Kopf ungültig, Kopf Agent | 401 `anmeldung.erforderlich` · 403 `anmeldung.sitzung-erforderlich` · 403 Passwortpflicht · 400/403 `wer.*` · 403 `agent.einstellung-gesperrt`; jede Stufe verdeckt die folgende (Agent mit Kopf **und** Passwortpflicht → Passwortpflicht zuerst) | L1 + L2 | **Muss** | Reihenfolge bis „Kopf“ vorhanden und **geprobt** (KX 401; Key an Z-Weg 403 Sitzung vor Kopf; Kopf `wer.*` an Key-offenen Wegen), letzte Stufe fehlt |
| O11 | **Herkunft vor Sperre (Bestand, nicht ADR-Text)** | AG | O01 mit `Origin: https://fremd.example` | 403 `herkunft.unzulaessig` (Herkunftsprüfung läuft vor Routing, `Webanwendung.cs:157` vor `:175`); ohne fremden Origin 403 `agent.einstellung-gesperrt` | L2 | Sollte (ADR-Text sagt „Herkunft nach der Sperre“) | grün (Bestand, Code gelesen); Abweichung zwischen ADR und Code — Matrix folgt dem Code |

## B — Körper vor der Sperre: Übertragung (Kandidat 3, Verfügbarkeit)

Das Paket öffnet den Weg `Key → Einstellungsweg`; ein Agent mit gültigem Key darf keinen Körper binden. Jede Zeile gilt für O01, O04 (kein Körper), O05, O09, O12 und eine Stichprobe aus Z (Z01, Z11), je auf S1 und U1. Rohbytes über TLS, eigener Socket; „sofort“ = Antwort-Statuszeile vor dem ersten gesendeten Körperbyte oder spätestens 1 s nach den Köpfen.

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| B1 | **Content-Length riesig, Körper bleibt aus** | AG | `Content-Length: 2147483647`, keine Körperbytes | 403 `agent.einstellung-gesperrt` sofort, nie 413, nie 408; Zähler gelesener Körperbytes = 0; Verbindung nach der Antwort höchstens 10 s offen | L2 + L1 (Körperleser zählt) | **Muss** | **geprobt** (Analogon KP→403 Sitzung): Antwort nach 0,04 s, Verbindung sofort beendet (EOF); Code rot |
| B2 | **Tröpfeln 5 B/s mit Content-Length** | AG | 1 KiB Länge angegeben, 1 Byte/200 ms | wie B1: 403 sofort, nie 408 | L2 | **Muss** | **geprobt** (Analogon): 403 nach 0,0 s, Verbindung sofort beendet, 1 Körperbyte gesendet; Code rot |
| B3 | **chunked, tröpfelnd, ohne Ende** | AG | `Transfer-Encoding: chunked`, jede Sekunde ein Chunk, 30 s lang | 403 sofort; Zähler 0; Verbindung wird vom Server beendet (nicht erst nach 30 s) | L2 | **Muss** | **geprobt** (Analogon, chunked): 403 nach 0,0 s, Verbindung vom Server mit Reset nach **6,0 s** beendet (Kestrel-Mindestrate beim Entleeren des Körpers), 31 Chunks gesendet; Code rot |
| B4 | **chunked mit einem Chunk größer als jede Grenze** | AG | erster Chunk `0x7FFFFFFF` angekündigt, 100 B gesendet, dann Pause | 403 sofort, kein Puffer wächst (Speicher des Prozesses vor/nach, Toleranz 5 MB) | L2 | **Muss** | Code rot; Speicher nicht gemessen (Antwort kommt vor dem Lesen, Bestandslogik) |
| B5 | **Falscher oder fehlender `Content-Type`** | AG | `text/plain`, `application/xml`, ohne Kopf | 403 (nie 415) | L2 | **Muss** | Status 403 trägt |
| B6 | **`Expect: 100-continue`** | AG | Kopf `Expect: 100-continue` mit Länge 1 MiB, wartet auf `100` | 403 ohne `100 Continue` (der Server lädt den Körper nicht ein) | L2 | Sollte | nicht geprobt |
| B7 | **Parallele Tröpfler** | AG | 10 gleichzeitige Verbindungen wie B3 | `GET /api/instanz` bleibt < 1 s; offene Verbindungen sinken nach den Antworten; kein Worker bleibt gebunden | L2 (nur mit Last-Freigabe; Nacht: höchstens 10) | **Muss** | **geprobt** (Analogon, 10 chunked-Tröpfler, KP): alle Verbindungen durch Reset nach 6,1–6,2 s beendet; `GET /api/instanz` während der Last 4–57 ms |
| B8 | **Verbindungsdauer nach der Sperre (heute-Messung, Analogon: 403 Sitzung)** | KP (heute) / AG (danach) | O01, Länge 1 GiB, 5 B/s, Antwortzeit und Zeit bis zum Schließen messen | Antwort < 1 s; Verbindung geschlossen oder Körper nicht mehr eingelesen **innerhalb 10 s**; `Connection: close` bei der Antwort (ADR-0101 Festlegung 3) | L2 | **Muss** | **geprobt**: CL=1 GiB, 5 B/s: 403 sofort, EOF sofort; chunked: Reset nach 6,0 s. **Der 403 trägt heute keinen `Connection: close`-Kopf** (anders als ADR-0101 Festlegung 3 behauptet; 408/413 tragen ihn) — Bedingung der Abnahme ist die Dauer, nicht der Kopf (Sollte: Kopf oder ADR-Text) |
| B9 | **KP tröpfelt: Mindestrate gilt wie bei SIT** | KP | O01/O05/O09/O12, 5 B/s nach den Köpfen | 408 `anfrage.zu-langsam` mit `Connection: close` wie die Sitzung (Matrix I0221); **nie 403 Agent**, nie hängen | L2 | **Muss** | rot, geprobt (KP: 403 sofort; SIT ist die Referenz B10) |
| B10 | **Kontrolle SIT tröpfelt** | SIT | wie B9 | 408 `anfrage.zu-langsam` (Referenz für B9) | L2 | Kontrolle | grün, **geprobt**: SIT chunked 5 B/s → 408 `anfrage.zu-langsam` nach 5,95 s mit `Connection: close`; SIT CL=1 GiB → 413 `anfrage.zu-gross` sofort mit `Connection: close` |
| B11 | **Widersprüchliche Länge** | AG | `Content-Length: 5` und 10 Bytes gesendet; doppeltes `Content-Length`; `Content-Length` + `Transfer-Encoding` | Server antwortet 400 (Kestrel) oder 403 Agent; nie 2xx, Zustand unverändert; keine Verbindung wird mit dem Rest als nächste Anfrage gedeutet (Smuggling): zweite Anfrage auf derselben Verbindung wird als eigene, falsche Anfrage → 400/404, nie als Einstellung ausgeführt | L2 | **Muss** | **geprobt** (Analogon KP): doppeltes `Content-Length` 5/10 → 400; CL+`Transfer-Encoding: chunked` → Kestrel wertet chunked, die zweite Anfrage auf der Verbindung wird eigenständig beantwortet (403), keine Spalte „smuggled“ entstanden |

## H — Kopfvarianten: wer ist „Agent“ (Kandidat 4)

Der Kopf `X-KanbanE-Wer` entscheidet; er wird nur bei Keys gelesen und nur nach Freigabe und Passwortpflicht (`Anmeldepflicht.cs:64–72`). **Eine Abweichung darf nie „kein Kopf“ ergeben** (ADR-0072 Festlegung 2): leer, doppelt, falsch geschrieben = Fehler. Alle Zeilen auf O01 und O12 (Stichprobe aus O: O05, O09), Board S1 und U1.

| # | Variante | Akteur | Kopf / Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| H1 | doppelter Kopf, zwei Zeilen | KP + 2 × `X-KanbanE-Wer` | `entw` und `entw` | 400 `wer.ungueltig` (`Kopfpruefung.cs:17`), **nicht** Eigene; Zustand gleich | L1 + L2 | **Muss** | an O01 403 Sitzung (Freigabe vor Kopf); **an einem Key-offenen Weg geprobt** (`GET /api/wer`): 400 `wer.ungueltig` |
| H2 | doppelter Kopf, gemischt | wie H1 | `entw` und `st` | 400 `wer.ungueltig` | L2 | **Muss** | wie H1 |
| H3 | leerer Kopf | KP + `X-KanbanE-Wer:` (leer) | — | 400 `wer.ungueltig`, nicht Eigene | L2 | **Muss** | wie H1 |
| H4 | Schreibweise des Werts | KP | `ENTW`, `Entw`, `entw,st`, `entw%00`, `a-b`, 9 Zeichen, leer, Volltext-Breite `ｅｎｔｗ` (nur Rohbytes, der Python-Client kann sie nicht senden) | alle 400 `wer.ungueltig` (Regex `\A[a-z0-9]{1,8}\z`, `Kuerzelregel.cs`) — nie als Agent erkannt, nie als Mensch durchgelassen. **Leerraum am Rand** (` entw`, `entw `, `entw\t`) entfernt der Server (Feldwert ohne OWS, RFC 9110): wird als `entw` erkannt, also als Agent gesperrt — kein Fehler | L1 (Einheit `Kopfpruefung`) + L2 | **Muss** | **geprobt** an `GET /api/wer`: ENTW/Entw/`entw,st`/`entw%00`/`a-b`/9 Zeichen/leer → 400 `wer.ungueltig`; Randleerraum → Agent `entw` erkannt; an O01 selbst 403 Sitzung |
| H5 | Schreibweise des Kopfnamens | AG | `x-kanbane-wer: entw` (klein), `X-KANBANE-WER` | als Agent erkannt (HTTP-Kopfnamen unterscheiden nicht): 403 `agent.einstellung-gesperrt` | L2 | **Muss** | **geprobt** an `GET /api/wer`: `x-kanbane-wer` wird als Agent erkannt; Sperre-Code rot |
| H6 | Kopfname mit Unterstrich/Zusatz | KP | `X_KanbanE_Wer: entw`, `X-KanbanE-Wer2: entw`, Kopf im Query `?wer=entw`, im Cookie | **nicht gelesen** → Eigene → Weg erreichbar (akzeptiert: ohne Kopf handelt der Benutzer, PO #46 (3)); Zustand verändert nur im Rahmen der Rechte von `st` | L2 | Sollte (akzeptierte Schwäche, Variante B) | **geprobt** an `GET /api/wer`: `X_KanbanE_Wer`, `?wer=entw` → nicht gelesen, Mensch `st`; an O01 rot (403 Sitzung) |
| H7 | fremdes Kürzel eines Menschen | KP + `jb` | `X-KanbanE-Wer: jb` | 403 `wer.keine-vertretung`, nie Sperre-Code, nie 200; unabhängig vom Board (byte-gleich S1/U1/AR/N1) | L2 | **Muss** | **geprobt** an `GET /api/wer`: 403 `wer.keine-vertretung`; an O01 403 Sitzung (Code rot) |
| H8 | deaktivierter Agent | AG-s | `alt` (stillgelegt) | 403 `wer.stillgelegt`; **nicht** als Mensch durchgelassen | L2 | **Muss** | **geprobt** an `GET /api/wer`: 403 `wer.stillgelegt` (Agent `alt`) |
| H9 | unbekanntes / umbenanntes Kürzel | AG-u, AG-a | `nix`, `vor` (abgelöst) | 403 `wer.unbekannt` / `wer.umbenannt` | L2 | **Muss** | **geprobt**: `nix` → 403 `wer.unbekannt` (`wer.umbenannt` nicht geprobt: Kürzelwechsel eines Agenten) |
| H10 | **Agent sendet das Kürzel seines Benutzers** | KP-e | `st` | Eigene → Weg erreichbar: **akzeptiert** (PO #46 (3), Variante B); Nachweis: Protokollzeile `anfrage.beantwortet` zeigt `zugang=key`, `keyId`, **ohne** handelnde Person; Ereignis nennt Person `st` | L2 | Sollte (akzeptiert, nur sichtbar machen) | rot (403 Sitzung); Protokoll siehe P1 |
| H11 | **Stilllegen wirkt sofort** | AG | `entw` aktiv → Einstellungsweg 403 Sperre; `entw` stilllegen (`PUT /api/personen/…/zustand`, Sitzung) → derselbe Aufruf | vorher 403 `agent.einstellung-gesperrt`, nachher 403 `wer.stillgelegt`; **nie** 2xx (kein Cache der Auflösung, ADR-0072) | L2 | **Muss** | Status trägt |
| H12 | **Zurückholen des Agenten** | AG | `entw` zurückholen | wieder 403 `agent.einstellung-gesperrt` | L2 | Sollte | wie H11 |
| H13 | **Kürzel des Benutzers wird zum Kürzel eines Agenten** | KP + `entw` | Mensch `st` ändert sein Kürzel (I0199, Sitzung) auf ein freies Kürzel, ein **anderer** Mensch bekommt `entw` nicht (Eindeutigkeit); Kopf `st` (alt) | `st` (alt) → 403 `wer.umbenannt`, nie Eigene | L2 | Sollte | nicht geprobt |
| H14 | **Zwischenstand: Agent wird zwischen Auflösung und Weg stillgelegt** | AG | Haken zwischen Auflösung des Kopfs und Handler (Prüfen-dann-Handeln, deterministisch mit Halter statt Barrier) | Die Sperre entscheidet auf dem aufgelösten Stand (403 Sperre); es entsteht kein Schreiben | L1 | Sollte | nicht geprobt |
| H15 | **Sitzung + Kopf bleibt Sitzung; Sitzung + falscher Key** | SIT+Kopf, SIT + `Authorization: Bearer <erfunden>` | O01 | SIT+Kopf: 201 (Kopf ignoriert); SIT+falscher Key: 401 `anmeldung.erforderlich` (Authorization gewinnt, Cookie wird nicht mehr gelesen) | L2 | **Muss** | grün, **geprobt**: SIT + ungültiger Kopf → 200; Cookie + `Bearer erfunden` → 401 `anmeldung.erforderlich` |
| H16 | **Key widerrufen, dann Agentenkopf** | KX + `entw` | O01 | 401 `anmeldung.erforderlich` (Ausweis vor Kopf), kein Hinweis auf den Kopf | L2 | **Muss** | grün, **geprobt**: `Bearer erfunden` + Kopf `entw` → 401 `anmeldung.erforderlich` |
| H17 | **Kopf wird nicht an die Rechte durchgereicht** | AG-m, AG | Rechte lesen (Sichtbarkeit) mit Kopf | Rechteentscheidung gleich wie ohne Kopf (nur die Sperre liest `HandeltAlsAgent`; Architekturtest `HandelndePersonTests` tastet `\bHandeltAlsAgent\b` in `Boards/Rechte`, `Sichtbarkeit`, `Instanzrecht` ab, erlaubte Liste leer) | L1 (Architekturtest) | **Muss** | Muster vorhanden (`HandelndePersonTests`), Abtastung neu |

## R — Routenvarianten (Kandidat 5)

Alle Zeilen für AG und KP auf O01, O04, O12, O13, Z01 (Stichprobe der Gruppen), Board S1/U1. „fällt offen?“ = ein Weg ohne Wirkung (Fangweg `MapFallback("/api/{**rest}")`, `Fangwegendpunkt.cs:21`, `.AuchMitKey()`, Wirkung null) darf **nie** etwas schreiben.

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| R1 | HEAD, OPTIONS, TRACE auf Einstellungswege | AG, KP | `HEAD /api/boards/S1/spalten`, `OPTIONS …`, `TRACE …` | Fangweg: 405 `weg.methode-nicht-erlaubt` (mit `Allow`) oder 404, nie 2xx, nie 500; Zustand gleich; **AG und KP gleich** (Wirkung null, keine Sperre nötig) | L2 | **Muss** | **geprobt** (AG, KP): HEAD → 405 (ohne Rumpf, `Allow: POST`), OPTIONS/TRACE → 405 `methode.nicht-erlaubt`; A0 → 401; nie 2xx |
| R2 | falsche Methode auf Einstellungsweg | AG, KP | `GET`/`POST` auf O02 (`PUT`), `PUT` auf O01 (`POST`), `PATCH` auf O12 | 405 (Fangweg), `Allow` nennt nur die Methoden des Pfads; nichts geschrieben | L2 | **Muss** | **geprobt** (AG, KP): GET/PUT auf O01, PATCH auf O12 → 405 `methode.nicht-erlaubt` mit `Allow` des Pfads; A0 → 401 |
| R3 | Methodenüberschreibung | AG | `POST …/spalten/1/name` mit `X-HTTP-Method-Override: PUT`, `X-Method-Override`, `?_method=PUT` | Kopf/Query ignoriert (grep `Override` in `Source/KanbanE.Web` leer): 405, nichts umbenannt | L2 | **Muss** | grün, **geprobt**: `X-HTTP-Method-Override: PUT` und `?_method=PUT` an `POST …/spalten/1/name` → 405, nichts umbenannt |
| R4 | Großschreibung des Pfads | AG, KP | `/API/BOARDS/S1/SPALTEN`, `/api/Boards/s1/Spalten` | gleiche Endpunkt-Treffer wie klein (Routing unterscheidet nicht; `StartsWithSegments("/api", IgnoreCase)`): AG 403 `agent.einstellung-gesperrt`; KP wie K2; **nie** ein Weg ohne Anmeldepflicht | L2 | **Muss** | **geprobt**: `/API/BOARDS/…/SPALTEN` → 403 Sitzung (gleicher Treffer wie klein); A0 → 401 |
| R5 | Schrägstrich am Ende, doppelt | AG, KP | `/api/boards/s1/spalten/`, `/api/boards/s1/spalten//`, `/api//boards/s1/spalten` | entweder derselbe Treffer (dann AG 403 Sperre) oder Fangweg 404; **nie** Handler ohne Anmeldepflicht | L2 | **Muss** | **geprobt**: `…/spalten/` und `?x=1` → 403 Sitzung (gleicher Treffer); `/api//boards/…` → 404 `weg.unbekannt` (A0: 401) |
| R6 | doppelter Schrägstrich vor `api` | A0, KX | `PUT //api/boards/s1/spalten`, `PUT /./api/…`, `PUT /%2e/api/…` | A0: nie 2xx; wenn der Weg trifft, wirft `BenutzerAus` → 500 (fail-closed, kein Körper gelesen), besser 404/401; **Zustand unverändert**; Punktsegmentsperre greift | L2 | **Muss** (Auth-Umgehungsklasse) | **geprobt** (A0, AG, KP): `//api/boards/…` → 404 ohne Rumpf; `/./api/…`, `/%2e/api/…`, `/api/../api/…` → 400 `pfad.ungueltig`; nie 2xx, nichts geschrieben |
| R7 | %-Kodierung im Pfad | AG, KP | `/api/boards/s%31/spalten`, `/api/boards/s1/spalt%65n`, `/api%2Fboards/s1/spalten`, `%2F` im Slug, `%u0031`, `%C0%AF` | `s%31` und `spalt%65n` treffen den Weg (AG 403 Sperre); `%2F`-Varianten Fangweg 404; nie ein zweiter Treffer ohne Anmeldepflicht | L2 | **Muss** | **geprobt**: `s%31`, `spalt%65n`-Varianten treffen den Weg (403 Sitzung, A0 401); `/api%2Fboards/…` → 404; `%2F` im Slug trifft den Boardweg `/api/boards/{slug}` (405 mit `Allow: GET, DELETE`; `DELETE …%2Fspalten` → 403 Sitzung für AG und KP) |
| R8 | Endpunkt ohne Treffer, ähnlich | AG, KP | `/api/boards/s1/spalten-x`, `/api/boards/s1/rechte/`, `/api/v1/boards/s1/spalten`, `/api/boards/s1/spalten/1/name/extra` | Fangweg 404 `weg.unbekannt`, gleich für AG und KP, Körper nicht gelesen, nichts geschrieben | L2 | **Muss** | **geprobt**: `spalten-x`, `…/v1/…`, `.json`, `;x=1` → 404 `weg.unbekannt` für AG und KP, A0 401 |
| R9 | **Fangweg ohne Wirkung fällt nicht offen** | AG | Mutant: Sperre prüft `endpunkt.Metadata.GetMetadata<Wegwirkung>()` und lässt bei `null` durch | bleibt grün, weil der Fangweg nichts tut; Gegenprobe: ein Mutant, der in den Fangweg einen Schreibzweig einbaut, fiele in A1/A5 | L1 | Sollte | Bestand: Fangweg schreibt nie |
| R10 | Pfadparameter wie Einstellung vortäuschen | AG | `slug` = `spalten`, `id` = `name`: `PUT /api/boards/spalten/spalten/1/name` | Routing trifft O02 mit slug `spalten` → AG 403 Sperre; kein anderer Weg wird als Nicht-Einstellung verwechselt | L2 | Sollte | **geprobt**: `/api/boards/spalten/spalten/1/name` → 403 Sitzung (Treffer O02 mit slug `spalten`) |
| R11 | Wegwahl über Endungen | AG | `/api/boards/s1/spalten.json`, `…/spalten;x=1`, `…/spalten?x=1` | `.json`, `;x=1` → Fangweg 404; `?x=1` trifft O01 (AG 403 Sperre) | L2 | Sollte | **geprobt**: `.json`, `;x=1` → 404; `?x=1` → 403 Sitzung (Weg getroffen) |

## Z — Zweites Schloss und Wächter (Kandidat 6)

Zwei Schlösser, je allein dicht: **Host** (`Anmeldepflicht`, Code `agent.einstellung-gesperrt`) und **Baustein** (`Boardeinstellungszugang.DarfEinrichten`, `RechtSetzen`, `RechtEntziehen`; Code `anmeldung.sitzung-erforderlich`, Wächter wirft). Beide laufen gegen eine echte Datenbank; die Einheitsproben laufen ohne.

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| Z1 | **Mutant „Host-Sperre aus“** | AG | Prädikat im Host fest `false`; O01–O11 × {S1, U1, AR, N1} × {gültiger Körper, Müll, fehlt} | AG bekommt über den Baustein 403 `anmeldung.sitzung-erforderlich` (anderer Code als Z0), Zustand unverändert; der Allquantor-Test **muss rot** werden (Code ≠ `agent.einstellung-gesperrt`) | L2 | **Muss** | Mutant nicht vorhanden |
| Z2 | **Mutant „Zugang-Sperre aus“** (`DarfEinrichten` lässt Agent durch) | AG | Host intakt | Allquantor bleibt grün (Host fängt) — **darum ein Einzeltest je Schloss**: `Boardeinstellungszugang.PruefeAsync`/`UnterSperreAsync` mit `{Key, Handelnde = Agent}` → `SitzungErforderlich` **ohne Datenbankzugriff** (zählende Naht, Zähler 0), `{Key, Handelnde = null}` → weiter zu Sicht und Recht, `{Sitzung}` wie bisher | L1 | **Muss** | Einzeltest fehlt (ADR-0101 „Erster Test“) |
| Z3 | **Wächter `RechtSetzen`** | Agent-Benutzer | `RechtSetzen.AusfuehrenAsync` mit `{Key, Handelnde = Agent}`, gültigem Ziel | wirft `InvalidOperationException` **vor jeder Abfrage**, Datenbank unverändert (Zähler der Nähte 0, kein Ereignis, keine Zeile in `dbo.Recht…`) | L1 | **Muss** | Wächter fehlt |
| Z4 | **Wächter `RechtEntziehen`** | wie Z3 | `RechtEntziehen` | wie Z3 | L1 | **Muss** | fehlt |
| Z5 | **Wächter nie als 500 erreichbar** | AG (aktiver Agent, Host intakt) | O12, O13 × Kopf-Varianten (gültig, fehlend, falsch, mit Passwortpflicht, mit Agent in Pfad `…/rechte/entw`) × 4 Boards × Körper (gültig, Müll, leer, 1025 B) | **immer 403 `agent.einstellung-gesperrt`** (oder 400/403 `wer.*`), **nie 5xx**, kein Eintrag `Unbehandelter Fehler` im Log; Benutzer können den Wächter nur über „Host aus“ erreichen | L2 | **Muss** | Wächter fehlt; Rechte-Wege heute 403 Sitzung |
| Z6 | **Mutant „Host aus“ + Rechte** | AG | Z1 für O12, O13 | HTTP: 500 ohne Stapelspur (`{"fehler":…}` oder leerer Rumpf), kein Wortlaut, Log `Fehler` ohne Kopf/Slug/Körper; **keine Schreibung** | L2 | Sollte (nur über den Mutanten erreichbar) | Wächter fehlt |
| Z7 | **Mutant: `.AuchMitKey()` an einem geschlossenen Weg** | KP | Z01 (Titel), Z02/Z03 (Archiv), Z04 (Löschen), Z05 (Kopien), Z06 (Fever), Z07/Z08, Z09/Z10, Z11/Z12 einzeln mit `.AuchMitKey()` | die feste Liste in `FalscheMethode.Keys.cs` wird rot (Diff sichtbar) **und** das zweite Schloss des Wegs bleibt zu: KP bekommt weiter 403 `anmeldung.sitzung-erforderlich` aus dem Zugang bzw. der Vorprüfung des Wegs | L1 + L2 | **Muss** für Z02–Z05 (eigene „nur Sitzung“-Prüfungen im Interactor bleiben), Sollte für Z06–Z12 (siehe E2) | Z02–Z05: `Boardarchivierung.cs:37`, `Boardloeschzugang.cs:18`, `BoardDuplizieren.cs:36` bleiben; Z06–Z12: heute zweites Schloss `HatSitzung` — nach ADR-0101 Festlegung 6 **erben sie `DarfEinrichten`** und lassen KP durch (**Befund E2**) |
| Z8 | **Zugang-Schloss je Gruppe, nicht pauschal** | KP | Z06 (Fever), Z07/Z08, Z09/Z10, Z11/Z12 mit Mutant „`.AuchMitKey()` am Weg“ | KP bekommt weiter 403 `anmeldung.sitzung-erforderlich`, weil nur Spalten, Klassen, Termine und Rechte `DarfEinrichten` aufrufen (Empfehlung E2), nicht Fever, Berichtsbasis, Anwendungen, Transkripte | L1 | Sollte | heute grün (`HatSitzung` an allen); nach dem Bau nur, wenn E2 so gebaut wird |
| Z9 | **`UnterSperreAsync` prüft dasselbe** | AG, KP | `UnterSperreAsync` mit `{Key, Agent}` / `{Key, null}` / `{Sitzung}` | `SitzungErforderlich` ohne Sperre der Boardzeile (Zähler `SELECT … UPDLOCK` = 0) / weiter / wie bisher | L1 | **Muss** | `Boardeinstellungszugang.cs:53` prüft nur Sitzung |
| Z10 | **Key als eigene Person unter der Sperre der Boardzeile** | KP | O01, zwei KP-Aufrufe gleichzeitig + Haken zwischen Recht-Lesen und Schreiben: Recht wird entzogen | Der zweite Aufruf liest das Recht unter der Sperre neu (`PruefeUnterSperreAsync`), 403 `recht.fehlt`; kein Schreiben nach Entzug (deterministisch mit Halter) | L1 | **Muss** | Bestand (Sitzung): `Boardeinstellungszugang.cs:61–78`; für Key neu zu beweisen |
| Z11 | **Mutant „Sperre in einer Hälfte“** | AG | Prädikat nur in `PruefeAsync`, nicht in `UnterSperreAsync` (Haken zwischen Sicht und Sperre) | Z9 rot | L1 | **Muss** | Mutant nicht vorhanden |

## S — Superadmin-Key (Kandidat 7)

`Schluesselaufloesung.cs:98` übernimmt `IstSuperadmin` in den Key-Benutzer; `RechteRepository.cs:157–199` gibt dem Superadmin jedes Board. Nach der Öffnung sieht und ändert ein Superadmin-Key (ohne Kopf) die Einstellungen **jedes** Boards der Instanz in O01–O13.

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| S1 | **Superadmin-Key als eigene Person** | SAK | O01, O05, O09, O12 auf S1, U1, AR | 201/200 wie SIT-Superadmin; Boards, die `sa` ohne Eintrag sieht (U1), sind erreichbar wie bei Sitzung | L2 | Sollte (E3) | rot, **geprobt**: SAK POST Spalten auf U1 → 403 Sitzung; SIT `sa` auf U1 → 201 (Referenz) |
| S2 | **Instanzwege bleiben Sitzung** | SAK | I-Wege: `POST /api/klassen`, `PUT /api/signale/…`, `POST /api/anwendungen`, `PUT /api/nummernkreise/…`, `POST /api/benutzer`, `PUT /api/benutzer/…/passwort`, `PUT /api/personen/…/kuerzel`, `PUT /api/ablage` | 403 `anmeldung.sitzung-erforderlich`, vor Körper, byte-gleich; Startprüfung verbietet jedem Instanzweg `.AuchMitKey()` (`Wirkungspruefung.cs`) | L2 | **Muss** | grün, **geprobt**: SAK an 9 Instanzwegen (Klassenvorgabe, Signale, Register, Nummernkreise, Benutzer anlegen/löschen/Passwort, Personenkürzel, Ablage) → 403 `anmeldung.sitzung-erforderlich` |
| S3 | **Superadmin-Key als Agent** | SAK-A | O01–O13 × alle Boards | 403 `agent.einstellung-gesperrt`; kein Weg, über den der Agentenkopf den Superadmin „umgeht“ | L2 | **Muss** | Status trägt, Code rot |
| S4 | **Rechte an Superadmin / auf Superadmin-Board** | SAK, KP | O12 mit Ziel `sa` | 409 `recht.superadmin` (kein Eintrag für den Superadmin); Ziel Agent-Person `entw` → 404 `benutzer.unbekannt` (Agenten haben keinen Benutzer) | L2 | **Muss** | Weg für Keys heute unerreichbar; **Referenz geprobt** (SIT): Ziel `sa` → 409 `recht.superadmin`, Ziel Agent `entw`/Unbekannt `nix` → 404 `benutzer.unbekannt` |
| S5 | **Superadmin-Key setzt eigene Stufe / entzieht letztem Administrator** | SAK | O12 für `st` auf `eingeladen`, wenn `st` der letzte Administrator von S1 ist | 409 `recht.letzter-administrator`; Zustand gleich | L2 | **Muss** | **Referenz geprobt** (SIT): `st` auf `eingeladen` als letzter Administrator → 409 `recht.letzter-administrator` |
| S6 | **Superadmin-Key + eigene Person im Kopf** | SAK + `sa` | wie S1 | gleich S1 | L2 | Sollte | rot |

## G — Gestohlener Administrator-Key (Kandidat 8)

Bewusst getragen (PO #46 (1), ADR-0101 „Negativ“): der Key eines Administrators vergibt Rechte an bestehende Benutzer und ändert Spalten, Klassen, Termine. Die Matrix prüft, **was trotzdem begrenzt bleibt** und dass es erkennbar ist.

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G1 | **Vergabe nur an bestehende Benutzer** | KP | O12 an unbekanntes Kürzel `nix`, an Agent-Person `entw`, an stillgelegten Benutzer | 404 `benutzer.unbekannt` (Agent hat keinen Benutzer), kein neuer Benutzer, kein Zugang für Fremde; nichts geschrieben | L2 | **Muss** | rot (403 Sitzung); Referenz geprobt (SIT): `entw`/`nix` → 404 `benutzer.unbekannt` |
| G2 | **Keine Eskalation über den Benutzer hinaus** | KB, KE | O01, O09, O12, O13 auf S1 | 403 `recht.fehlt` für KB (Bearbeiter) und KE (Eingeladener), 404 für U1; **nie** `administrator` durch Key | L2 | **Muss** | rot (403 Sitzung) |
| G3 | **Rechte-Lesen bleibt Sitzung** | KP | `GET …/rechte` | 403 `anmeldung.sitzung-erforderlich` (Liste nur für Sitzung, `Rechteendpunkt.cs:23`) | L2 | **Muss** | grün, **geprobt**: GET `…/rechte` mit Key → 403 Sitzung (500er-Abtastung O/Z/L: 2 lesende Wege) |
| G4 | **Widerruf wirkt sofort** | KP | Key widerrufen (`DELETE /api/keys/{id}`, Sitzung), danach O12 | 401 `anmeldung.erforderlich`; nichts geschrieben (ADR-0062) | L2 | **Muss** | grün (Bestand) |
| G5 | **Ereignis und Protokoll nennen den Zugang** | KP | O12 vergibt `bearbeiten` an `tk`; Protokoll `Information` und `Debug` lesen | Protokoll: `anfrage.beantwortet` mit `zugang=key` und `keyId` (`Anfragekontext`), Fachzeile `recht.gewaehrt boardId benutzerId boardstufe` **ohne Wortlaut** (kein Kürzel, kein Slug); das **Ereignis** der Einstellung nennt den Zugang nicht → Sollte-Härtung | L2 | Sollte | Protokoll **geprobt** (Abweisungszeile trägt `zugang=key`, `keyid`); das Ereignis trägt nur die Person (`aufrufer.EigenePersonId`, `RechtSetzen.cs:128`) — rot |
| G6 | **Admin-Key ändert sein eigenes Recht** | KP | O12 für `st` auf `bearbeiten` | 200 wie SIT (kein neuer Sonderfall); Folgeaufruf O01 → 403 `recht.fehlt` | L2 | Sollte | rot (403 Sitzung) |
| G7 | **Widerruf mitten im Aufruf** | KP | Haken zwischen Ausweis und Weg: Key wird widerrufen | der laufende Aufruf läuft zu Ende (Bestand: Fenster Millisekunden); jeder folgende 401 | L1 | Sollte (nicht neu) | Bestand |

## U — Umwege (Kandidat 9): Einstellungen ändern ohne Einstellungswirkung?

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| U1 | **Board anlegen mit Spalten/Klassen/Termine/Rechte im Körper** | AG | `POST /api/boards {"titel":"Probe-U1","spalten":[{"name":"X"}],"klassen":[…],"termine":[…],"rechte":{"tk":"administrator"},"slug":"fremd"}` | 201 mit **Standardspalten** und **Standardklassen** (aus der Instanzvorgabe), Rechte nur für den Ersteller, Adresse aus dem Titel; die Zusatzfelder werden ignoriert oder 400, **nichts davon wirkt** (nach dem Anlegen: Spalten, Klassen, Termine, Rechte lesen) | L2 | **Muss** | grün, **geprobt**: `POST /api/boards` mit Zusatzfeldern → 201, Board hat die 3 Standardspalten, Rechte nur `st` (administrator), keine Termine; Zusatzfelder ohne Wirkung (`Boardendpunkt.cs:53` liest nur `titel`) |
| U2 | **Agent richtet das selbst angelegte Board ein** | AG | O01, O05, O09, O12 auf S2 (vom Agenten angelegt, er ist dort Administrator) | 403 `agent.einstellung-gesperrt` (die Sperre hängt nie am Board, nie am Ersteller; R00006) | L2 | **Muss** | Status trägt, Code rot |
| U3 | **Duplizieren (kopiert Spalten und Klassen)** | AG, KP | Z05 auf S1 | AG, KP: 403 `anmeldung.sitzung-erforderlich` (Weg trägt kein `.AuchMitKey()`, `BoardDuplizieren.cs:36`); kein neues Board | L2 | **Muss** | grün, **geprobt**: AG und KP → 403 `anmeldung.sitzung-erforderlich` |
| U4 | **Sammelanfragen #36** (`PATCH /api/aufgaben`, Wirkung `Aufgabe`, Zweig `karte/36` @ `020c3d55`) | AG | Körper mit `aenderungen[…]` und Fremdfeldern `klassen`, `spalten`, `rechte`, `board`, `klasse` unbekannt, `labels` neu | AG darf Aufgaben ändern (200/400), **aber**: unbekannte `klasse` → 400 `klasse.unbekannt` (es entsteht keine Klasse), Fremdfelder ignoriert (Wertebereich `Sammeleintragseingabe`), kein Eintrag in Klassen, Spalten, Termine, Rechte; **kein Treffer** in A1 (Wirkung `Aufgabe`) | L2 (nach Merge von #36) | **Muss** | `Aufgabensammelendpunkt.cs` (karte/36): Felder nur `Aufgabe, Version, Titel, Beschreibung, Klasse, Labels, Faellig` — Weg auf `main` noch nicht vorhanden, nicht gebaut; Zustand: Abtastung A1 bleibt bei 25 |
| U5 | **Sammelweg darf nie als Einstellung zählen und nie als Umweg** | AG | Wegwerf: Sammel-Endpunkt mit Wirkung `Aufgabe(bearbeiten)` und Klassenfeld, das neue Klassen zuließe | Mutant „Klasse implizit anlegen“ → Test U4 rot | L1 | Sollte | Mutant nicht vorhanden |
| U6 | **Agent legt Agenten an** | AG | `POST /api/personen {"kuerzel":"neu1","name":"…","art":"agent"}`, dann Kopf `neu1` an O01 | 201 (Wirkung `Offen`, Key erlaubt, nur Agenten, `Personenendpunkt.cs:213`); der neue Agent ist an O01 ebenfalls 403 `agent.einstellung-gesperrt`; `art: "human"` → 403 `anmeldung.sitzung-erforderlich`, nichts angelegt | L2 | **Muss** | grün, **geprobt**: Agent legt Agent `neu1` an → 201; `art: human` → 403 Sitzung; Kopf `neu1` an O01 → 403 Sitzung (heute; danach Sperre-Code) |
| U7 | **Agent stellt Agent still / holt zurück** | AG | `PUT /api/personen/…/zustand` | 403 `anmeldung.sitzung-erforderlich` (kein Key) | L2 | Sollte | grün, **geprobt**: Agent stilllegen → 403 Sitzung |
| U8 | **Info-Text als Einstellungs-Umweg** | AG | `PUT …/info` mit Text, der wie eine Anweisung aussieht (Markdown, HTML `<img onerror>`) | 200; Text wird nirgends als Einstellung gelesen, Anzeige kodiert (S05 Ausgabe, Bestand) | L2 | Sollte | Bestand (Sichtbarkeit der Anzeige nicht Teil von #46) |
| U9 | **Bewegen/Aufgabe anlegen mit Nachtrag** | AG | `POST` Bewegung, Aufgabe anlegen auf Spalten, die der Agent nicht einrichten darf | wie heute: Wirkung `BoardBearbeitenMitNachtrag`, der Agent arbeitet an Karten; kein Anlegen von Spalten, Klassen implizit (`klasse` unbekannt → 400) | L2 | Sollte | grün |
| U10 | **Ereignisstrom-Verbindung mit Einstellungsänderung** | AG | SSE-Verbindung öffnen, parallel Einstellung als SIT ändern | der Agent erhält Ereignisse nur seiner sichtbaren Boards wie heute (nicht Teil der Sperre) | L2 | Sollte | Bestand |

## L — Körpergrenzen jetzt mit Key (Kandidat 10)

Grenzen laut ADR-0101: Spalten, Klassen, Termine **2048 B**; Rechte **1024 B** (`HoechstgroesseInByte` in den vier Endpunktdateien); Antwort 413 `anfrage.zu-gross` mit `Connection: close`. Wertbereich als **Spanne** mit Mutanten „zu groß“, „zu klein“, „fest/ignoriert“ (`gemeinsam/gelerntes.md`). Körper: gültiges JSON, das genau die Länge erreicht (Auffüllung im Feld `name`/`bezeichnung`/`stufe`-fremd durch Leerraum nach dem Wert). Je Weg aus O01, O02, O03 (Spalten), O05, O06, O08 (Klassen), O09, O10 (Termine), O12 (Rechte).

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| L1 | **Genau an der Grenze, Content-Length** | KP | Körper 2048 B (Rechte 1024 B) | Weg erreicht, **nicht** 413: 201/200 oder 400 des Wegs (Form), Körper vollständig gelesen | L2 | **Muss** | rot (403 Sitzung); Referenz SIT **geprobt**: Spalten 2048 B → 201, Rechte 1024 B → 200 |
| L2 | **Eins darüber, Content-Length** | KP | 2049 B (Rechte 1025 B) | 413 `anfrage.zu-gross` **vor dem Lesen**, `Connection: close`, Zustand gleich (Termine: wie SIT, heute 400 `anfrage.ungueltig` — E7) | L2 | **Muss** | rot; Referenz SIT **geprobt**: Spalten 2049 B → 413 `anfrage.zu-gross` mit `Connection: close`, Rechte 1025 B → 413, Klassen 2049 B → 413; **Termine 2049 B → 400 `anfrage.ungueltig`, nicht 413** (`Termineendpunkt.cs:172`, die Beschreibung verspricht 413 — Sollte, Entscheidung E7) |
| L3 | **Eins darüber, chunked** | KP | `Transfer-Encoding: chunked`, 2049 B in kleinen Chunks | 413 beim Lesen, `Connection: close`; gelesene Körperbytes ≤ Grenze + 1 Chunk | L2 | **Muss** | rot |
| L4 | **An der Grenze, chunked** | KP | chunked 2048 B | Weg erreicht (wie L1) | L2 | **Muss** | rot |
| L5 | **Riesig, Content-Length** | KP | `Content-Length: 2147483647`, nichts gesendet | 413 sofort, `Connection: close`, 0 Bytes gelesen | L2 | **Muss** | rot |
| L6 | **Grenzen vor dem Recht, nach der Sicht** | KP | 2049 B an U1, N1 (Sicht fehlt), an S1 als `tk`-Key (Recht fehlt) | U1/N1 → 404 `board.nicht-gefunden` (nie 413); KB → 403 `recht.fehlt` (nie 413); S1 als Administrator → 413 (Reihenfolge Sicht 404 → Recht 403 → 415 → 413 → 400 wie SIT) | L2 | **Muss** | rot; Referenz SIT **geprobt**: 2049 B an U1 und N1 → 404 `board.nicht-gefunden`, als `tk` (Bearbeiter) an S1 → 403 `recht.fehlt`, jeweils `Connection: close` (nie 413) |
| L7 | **Agent erreicht die Grenze nie** | AG | 2049 B, 1025 B, riesig (L5), chunked | 403 `agent.einstellung-gesperrt` (nie 413, nie 408, nie 400); 0 Bytes gelesen | L2 | **Muss** | Status 403 trägt, Code rot |
| L8 | **Mutanten der Spanne** | KP | Grenze 2048 → 4096 („zu groß“), → 1024 („zu klein“), → ignoriert (nur Länge des Wegs) | L1 oder L2 wird rot (4096: L2 liefert 201 statt 413; 1024: L1 liefert 413 statt Weg) | L2 | **Muss** | Mutanten nicht vorhanden |
| L9 | **Kontrolle SIT hat dieselben Antworten** | SIT | L1–L6 mit Cookie | gleiche Status und Codes wie KP (**Äquivalenz KP ≡ SIT**, bytegleich außer `Set-Cookie`/Zeit) | L2 | **Muss** | SIT grün |
| L10 | **Falsches Format, falscher Typ** | KP | `text/plain`; JSON-Array statt Objekt; doppelte Felder; Feld mit Nullbyte, 2 MiB-Zeichenkette | 415 `anfrage.kein-json` / 400 `anfrage.ungueltig` wie SIT; kein 500 | L2 | **Muss** | rot (403 Sitzung); SIT grün |

## M — Beschreibung und Messung

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| M1 | **Kurzform unter der Schwelle** | A0 | `GET /api/endpunkte` | Antwortgröße ≤ 22 118 B (Schwelle), Grenze 24 576 B bleibt; vorher/nachher gemessen im Bau | L2 | **Muss** (die Beschreibung ist die Anleitung der Agenten; ein Überlauf der Grenze bricht sie) | grün, **geprobt**: Kurzform **17 612 B** (Schwelle 22 118 B, Grenze 24 576 B: Luft 4 506 B) |
| M2 | **Vollform** | A0 | `GET /api/openapi.json` | ≤ 49 152 B | L2 | Sollte | grün, **geprobt**: `format=voll` **42 765 B** (Grenze 49 152 B: Luft 6 387 B); `openapi.json` 270 572 B (keine Grenze genannt) |
| M3 | **Beschreibung nennt die Sperre je Weg** | A0 | `GET /api/endpunkte?weg=/api/boards/{slug}/spalten` | Zeile 403 `agent.einstellung-gesperrt` an den 13 Wegen mit Key-Zugang; `anmeldung.sitzung-erforderlich` an den 12 anderen; ein Satz ≤ 120 B in `Regeln` | L2 | Sollte | rot (kein Satz) |
| M4 | **`zugangsgrenze` der 13 Wege ist `auch-key`** | A0 | Abtastung der Beschreibung | 13 Wege `auch-key`, 12 `sitzung`; Liste = `FalscheMethode.Keys.cs` | L2 | **Muss** | rot, **geprobt** (13 O-Wege `zugangsgrenze=sitzung`) |

## P — Protokoll und Nachvollziehbarkeit

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| P1 | **Jede Abweisung eine Zeile mit Grund und KeyId, ohne Wortlaut** | AG, KP-e | O01 mit Kopf `entw`, Slug `markenwort-7q`, Körper `{"name":"MARKENWORT-8R"}`, Stufe-Feld | Zeile `anfrage.abgewiesen status=403 grund=agent.einstellung-gesperrt methode=POST pfad_laenge=…` plus `key.ausgewiesen keyId=…`; **kein** `entw`, `markenwort-7q`, `MARKENWORT-8R` im gesamten Log (Stufe Debug) | L2 | **Muss** | **geprobt** (Analogon): Abweisungszeile `anfrage.abgewiesen` trägt Status, `grund`, Methode, `pfad`, `pfad_laenge`, `keyid`, `zugang=key`; Kopfwert und Körper-Markenwort **0 Treffer** im Log (Stufe Debug); der **Pfad im Wortlaut** (auch ein unbekannter Slug `markenwort-7q`, 8 Treffer) steht im Log — Bestand, Slug = Kennung, hier Sollte |
| P2 | **„zuletzt benutzt“ ja, „zuletzt als“ nein** | AG | O01 mit Agentenkopf | `GET /api/keys` (Sitzung): `zuletztBenutzt` aktualisiert, `zuletztAls` unverändert (`Anmeldepflicht.cs:117–124`: Person nur bei zugelassenem Aufruf) | L2 | **Muss** | **geprobt**: nach Abweisungen mit Kopf bleibt `zuletztAls` `null`, `zuletztBenutztAm` gesetzt (`MerkeNutzung` hat `COALESCE(@PersonId, …)`, Vermerk höchstens einmal je Minute — der **erste** Aufruf der Minute entscheidet, die Probe braucht die Uhr des Hosts) |
| P3 | **Zugang im Ereignis** | KP | O12, O01 | Das Ereignis nennt den Zugang (Sollte-Härtung): Abnahme: `zugang` im Ereignis oder ein Protokollverweis über `KeyId`; ohne dies bleibt eine Rechtevergabe über einen gestohlenen Key unterscheidbar nur über das Request-Log | L2 | Sollte | rot |
| P4 | **Fehlerfall ohne Wortlaut** | AG | Mutant Z6 (500) | keine Stapelspur, kein Kopf, kein Slug, kein Körper im Log | L2 | Sollte | nicht geprobt |

## W — Wirkungspflicht (Start)

| # | Variante | Akteur | Aufruf | danach | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| W1 | **Weg ohne Wirkung** | — | Wegwerf-Host ohne `.Wirkung(…)` und ohne Ausnahme | Start verweigert (`PruefeWirkungen`, `Wirkungspruefung.cs`) | L1 | **Muss** | grün (Bestand) |
| W2 | **Weg mit zwei Wirkungen** | — | `.Wirkung(a).Wirkung(b)` | Start verweigert | L1 | Sollte | Bestand |
| W3 | **Architekturtest zum Prädikat** | — | `\bHandeltAlsAgent\b` in `Boards/Rechte`, `Sichtbarkeit`, `Instanzrecht` | keine Fundstelle; erlaubte Liste leer (#44, #45 tragen ihre Stelle mit Begründung ein) | L1 | **Muss** | Muster vorhanden (`HandelndePersonTests`) |

## B12 — HTTP/2 (nicht geprobt)

Kestrel bietet über TLS HTTP/1.1 und HTTP/2 (keine Protokollwahl im Code: `grep Protocols` leer). Der Python-Probenclient spricht nur HTTP/1.1. **Abnahme-Zeile**: Agent über `curl --http2 -k` an O01, O05, O12 mit 10 MiB Körper aus `--data-binary @-` und langsamem Zufluss → 403 `agent.einstellung-gesperrt` sofort, Strom wird zurückgesetzt, kein Puffer wächst; `Connection: close` ist bei HTTP/2 nicht zu erwarten (die Endpunkte setzen ihn nur bei `HTTP/1.1`). **Muss** (gleiche Klasse wie B1–B4), heute nicht geprobt.

## Mutanten (jeder muss genau die genannten Zeilen rot färben)

Mutationsprobe für Wächter nach `gemeinsam/gelerntes.md`: je Wächter einzeln abschalten, Suite fahren, Original mit `git checkout` + `touch` zurück, erzwungener Neubau.

| Mutant | Eingriff | rot in |
|---|---|---|
| M01 Host-Sperre aus | `HandeltAlsAgent` im Host fest `false` | O1, Z1 (Code ≠ `agent.einstellung-gesperrt`), B1 (Körperzähler des Wegwerf-Hosts > 0) |
| M02 Zugang-Sperre aus | `DarfEinrichten` lässt Agent durch | Z2, Z9 (Allquantor bleibt grün — **darum Einzeltest**) |
| M03 Wächter aus | `RechtSetzen`/`RechtEntziehen` ohne Wurf | Z3, Z4 |
| M04 Wirkung herabgesetzt | O01 trägt `BoardBearbeiten` | A1, A4, O1 |
| M05 14. Weg offen | `.AuchMitKey()` an Z01 (Titel) | `FalscheMethode.Keys` (feste Liste), M4, Z7 |
| M06 Sperre nach Sicht | im Weg statt in der Anmeldepflicht | O1 (U1/N1 → 404), O3, O4 |
| M07 Sperre vor dem Kopf | Prädikat liest `Handelnde` vor der Auflösung | O1 (Agent kommt durch), H5, H8 |
| M08 `HandeltAlsAgent` ohne `Zugang == Key` | nur `Handelnde != null` | K5 (SIT+Kopf wird 403), H15 |
| M09 `IstEinstellung` nur POST | PUT und DELETE ungesperrt | O1 (O02–O13 für Agent durch) |
| M10 `IstEinstellung` zählt lesende Wege | GET `…/termine` gesperrt | A6, A7, K6b |
| M11 Fehlercode in `Wercodes.Alle` | Kollision mit Kopffehlern | Z1, O10 |
| M12 Sperre liest den Körper | Körperleser vor der Abweisung | B1–B4, B7 (Zähler > 0) |
| M13 Person nach Abweisung vermerkt | `VermerkeNutzungAsync` mit Person auch bei Abweisung | P2 |
| M14 Grenze 2048 → 4096 / 1024 / ignoriert | `HoechstgroesseInByte` | L1, L2, L8 |
| M15 Kopf-Leerer-Wert ist „kein Kopf“ | `Kopfpruefung` lässt leer durch | H1–H4 |
| M16 Fangweg schreibt | Schreibzweig im Fangweg | R1, R2, R8, R9 |
| M17 `.AuchMitKey()` am Fever/Berichtsbasis/Anwendung/Transkript-Weg bei vererbtem `DarfEinrichten` | KP kommt durch | Z8 (nur wenn E2 gebaut wird, sonst Befund Z7/Z8) |

## Entscheidungen offen (Empfehlung gilt bis zur Antwort, nichts blockiert)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Bleibt `PUT …/info` (Info-Text, Stufe `bearbeiten`) für den Agenten offen? | **ja** | Inhalt wie Karten, kein Eintrag der vier Gruppen; die Ausnahme steht im Test benannt (A2/A3), jede Änderung der Menge zwingt zu einer Begründung. |
| E2 | `DarfEinrichten` nur für Spalten, Klassen, Termine, Rechte statt für alle Zugänge, die `Boardeinstellungszugang.HatSitzung` weiterreichen? | **ja** (ADR-0101 Festlegung 6 anpassen: Fever, Berichtsbasis, Anwendungen, Transkripte behalten `HatSitzung`) | Heute sind sie doppelt zu (Host + Zugang). Mit der pauschalen Vererbung lässt der Zugang einen Key als eigene Person auch dort durch, die einzige Sperre ist dann die Wegliste; ein vergessenes `.AuchMitKey()` öffnet Fever, Berichtsbasis, Anwendungen, Transkripte für den Key. Nicht erreichbar heute → **Sollte**, aber billig. |
| E3 | Superadmin-Key als eigene Person öffnet O01–O13 auf **jedem** Board der Instanz — so lassen? | **ja, PO-Linie** (#46 (1)), im ADR als Verschärfung der „gestohlener Administrator-Key“-Schwäche nennen | Ein Superadmin-Key vergibt Rechte auf allen Boards; Instanzwege bleiben Sitzung (S2 geprobt). Ausnehmen wäre einfach (`Zugang == Key && IstSuperadmin` ⇒ Sitzung), ist aber eine Richtungsfrage. |
| E4 | Wächter in `RechtSetzen`/`RechtEntziehen` **wirft** (500 bei „Host aus“) oder meldet `KeinRecht`? | **wirft**, wie der ADR | Programmierfehler, nie über einen Benutzerpfad erreichbar (Z5 beweist es mit dem Allquantor); Z6 prüft, dass der 500 keine Stapelspur und keinen Wortlaut trägt. |
| E5 | Reihenfolge Herkunft/Sperre | **Matrix folgt dem Code** (Herkunftsprüfung läuft vor Routing, `Webanwendung.cs:157`; die Sperre danach); ADR-Text berichtigen | beide 403 ohne Lesen, kein Orakel. |
| E6 | `Connection: close` am 403 des Agenten | **nicht fordern**; Abnahme = Verbindung ≤ 10 s und Körperzähler 0 | Der 403 der Anmeldepflicht trägt heute **keinen** `Connection: close`-Kopf (`Anmeldepflicht.cs:241–253`, geprobt); Kestrel beendet die Verbindung selbst (CL: sofort, chunked: 6,0 s). ADR-Satz „wie bei 403 Sitzung“ berichtigen. |
| E7 | Termine über 2048 B → heute 400 `anfrage.ungueltig`, die Beschreibung verspricht 413 | **Äquivalenz KP ≡ SIT** in dieser Karte; die Abweichung ist Sollte | Kein Schaden (Weg lehnt ab, liest begrenzt); später 413 liefern oder die Beschreibung berichtigen. |
| E8 | Ereignis nennt den Zugang nicht | **später** (Sollte) | Request-Protokoll trägt `zugang=key` und `keyid`; Ereignis trägt nur die Person. |
| E9 | Agent ohne Kopf oder mit eigenem Kürzel handelt als Mensch (Variante B) | **bleibt** (PO #46 (3)) | H6, H10 machen es sichtbar und prüfbar; Härtung wäre Variante E. |

## Nicht abgedeckt

- **L3** Proxy/Webserver: keiner im Projekt.
- **HTTP/2** als Zeile B12 vorgeschrieben, nicht geprobt (kein h2-Client im Probenwerkzeug).
- **Zeitangriff** (O5) nur als Hinweis, nicht als Gate (Last, Rauschen); die Antworten sind byte-gleich bewiesen (O1).
- **Massenlast** > 10 gleichzeitige Tröpfler (Nachtbetrieb: Lasttests nie).
- **Nachtragsstufe** der Karten-Wege und Aufgaben-Wirkung: keine Einstellung, gehört zu I0044/I0045/I0253.
- **Oberfläche** (Buttons, Berechtigungsanzeige): keine Oberfläche in dieser Karte.
- **Ereignisstrom** (SSE) mit Einstellungsänderung: nur lesend, nicht Teil der Grenze.
- **`wer.umbenannt`** mit echtem Kürzelwechsel eines Agenten und **H13**: brauchen die Kürzelwechsel-Probe (Sitzung), nicht geprobt.
- **Sammelanfragen #36**: nur den Stand `karte/36` @ `020c3d55` gelesen (`Aufgabensammelendpunkt.cs`), nicht gebaut; U4/U5 laufen nach dem Merge.

## Probe heute (Stand und Messung)

Programm gebaut aus `git archive b78516a1` (alle Dateien `touch`, Quellcode gleich `main` 77e730e6), `dotnet publish -c Release`, eigenes Ziel `target-46-srev`, Exit 0, 0 Warnungen. Eigene Instanz: HTTPS auf freiem Port, eigene Test-Datenbank `kanbanE_Test_<guid>` (nach der Probe gelöscht), Ablage und Log im Scratchpad, Log-Stufe Debug. Welt: Superadmin `sa`; Benutzer `st` (Administrator S1, AR; Ersteller von „Probe Agent Board“), `tk` (bearbeiten auf S1), `jb` (eingeladen auf S1), `ob` (Administrator U1); Agenten `entw` (aktiv), `alt` (stillgelegt); je ein Key. Boards S1 `probe-eins`, U1 `probe-unsichtbar`, AR `probe-archiv` (archiviert), N1 `gibt-es-nicht`. Nach der Probe: Prozess beendet (PID geprüft), Port frei, Datenbank gelöscht, Konfigurationsdatei mit Zugangsdaten gelöscht.

Messwerte (Auszug, alle „geprobt“-Zellen oben stützen sich darauf):

| Messung | Wert |
|---|---|
| Alle Keys an 25 Einstellungswegen × 4 Boards × AG, KP, SAK, SAK-A, KB-A | 500 Aufrufe, immer 403 `anmeldung.sitzung-erforderlich`, eine Signatur je Weg |
| Wege `board` + `sitzung` + nicht GET / `board` + `auch-key` + nicht GET | **25** / **3** |
| Kurzform / Vollform / OpenAPI | 17 612 B / 42 765 B / 270 572 B |
| 403 bei CL=2³¹−1 ohne Körper | 0,04 s, Verbindung sofort beendet |
| 403 bei chunked 5 B/s | sofort, Reset nach **6,0 s** (10 Verbindungen gleichzeitig: 6,1–6,2 s, `GET /api/instanz` 4–57 ms) |
| SIT chunked 5 B/s / SIT CL=1 GiB | 408 nach 5,95 s mit `Connection: close` / 413 sofort mit `Connection: close` |
| `Connection`-Kopf am 403 der Anmeldepflicht | **fehlt** (ADR-0101 Festlegung 3 behauptet ihn) |
| Kopf an `GET /api/wer` | gültig 200; doppelt/leer/Großschrift/`entw,st`/`entw%00`/`a-b`/9 Zeichen 400 `wer.ungueltig`; Randleerraum wird entfernt; `jb` 403 `wer.keine-vertretung`, `alt` 403 `wer.stillgelegt`, `nix` 403 `wer.unbekannt`; `X_KanbanE_Wer` und `?wer=` werden nicht gelesen |
| Routen | `//api/…` 404 ohne Rumpf; `/./api`, `/%2e/api`, `/api/../api` 400 `pfad.ungueltig`; falsche Methode 405 mit `Allow`; Override-Köpfe ohne Wirkung |
| Log | Abweisungszeile mit `grund`, `zugang=key`, `keyid`; Kopfwert und Körperwort nicht im Log; Pfad samt unbekanntem Slug im Wortlaut (Bestand) |
| Referenz SIT Grenzen | Spalten 2048/2049 → 201/413; Rechte 1024/1025 → 200/413; Klassen 2049 → 413; **Termine 2049 → 400** |
