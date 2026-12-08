# Angriffsmatrix I0009 — Zustand von Datenbank und Ablageordner in `GET /api/instanz` (anonymer Weg, der bei jedem Seitenaufruf gerufen wird und in der Einrichtungssperre offen steht, bekommt Prüfungen mit Wirkung auf Datenbank und Dateisystem; Fläche: Flut und Fadenbindung, Leck von Pfad/Server/Ausnahmetext, Protokollflut, Vergiften des gemeinsamen Gedächtnisses, Gedächtnis umgehen)

**Karte**: #9 (I0009; B0949–B0955) · **Anforderung**: [R00097](../../Anforderungen/R00097-zustand-von-datenbank-und-ablageordner-melden.md) (US-1 bis US-6) · **Grundlage**: [ADR-0058](../ADRs/0058-zustand-in-get-api-instanz-datenbank-mit-select-1-und-3-s-ablage-ueber-ablagezustand-ein-gemeinsames-gedaechtnis-von-2-s-mit-einer-pruefung-zugleich-immer-200-nur-ok-oder-fehler.md) (Gedächtnis 2 s, eine Prüfung zugleich, Frist 3 s, immer 200, Auflage eine Untersuchung je Ablage), [ADR-0047](../ADRs/0047-ablageordner-aendern-neue-ablage-im-neuen-ordner-jede-datei-verweist-ueber-den-schluessel-auf-ihren-ordner-kein-umzug-durch-kanbane-nur-superadmin-mit-sitzung.md), [ADR-0017](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md), PO-Entscheidungen 2026-12-08 (1)–(5) (`AI-Team/po-entscheidungen.md` Z. 292–296)
**Stand**: `karte/9` @ `eabf309f` (**vor dem Bau**; Code von `Ablagezustand`, `InstanzInteractor`, `Instanzauskunft`, `Einrichtungsstand`, `Einrichtungssperre`, `Webanwendung.cs:139` gelesen, **nicht gefahren** — „heute“ ist aus dem Code abgeleitet; Zeilen mit `?` misst der entwickler beim ersten roten Lauf und trägt den Wert nach)
**Zweck**: Abnahme für den Bau. Jede Zeile ist **Muss** und wird vom entwickler als Test zuerst gebaut (je einmal rot gesehen); **(S)** = Sollte, hält nichts auf. „Je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor), nicht ein Beispiel. **Muss** ist (Betreiber-Schwelle 2026-11-15, bekräftigt 2026-12-06) nur, was die Sicherheit verletzt oder dem Nutzer schadet — eine falsche Gesundheitsmeldung und ein vom Angreifer lenkbares Ergebnis zählen dazu; was nur über künstliche Fehlerinjektion erreichbar ist, ist (S).

## Schutzziel

1. **Last unabhängig vom Anfrager.** Egal wie viele anonyme Aufrufe, wie schnell, mit welchen Köpfen oder Parametern: höchstens **eine** Prüfung von Datenbank und Ablage je 2 s, höchstens **eine** Datenbankverbindung durch diesen Weg zugleich, höchstens **eine** Untersuchung je Ablage zugleich (Auflage B0950). Keine Anfrage kann das Gedächtnis umgehen, verkürzen oder leeren.
2. **Kein Wartezeit-Hebel.** Jeder Aufruf antwortet spätestens nach 3 s (gestellte Uhr), auch bei hängender Datenbank oder hängendem Dateisystem; ein hängender Teil bindet weder Verbindungspool noch Arbeitsfäden über die eine laufende Prüfung hinaus.
3. **Nichts Fremdes im Ergebnis.** Ein Anfrager kann das gemeinsame Ergebnis nicht vergiften (Abbruch der Verbindung, Ausnahme, Rückwärtssprung der Uhr): die Antwort ist dieselbe ehrliche für alle.
4. **Nur der Zustand, nie das Detail.** Körper, Köpfe und Protokoll nennen nie Pfad, Servername, Datenbankname, Benutzer, Ausnahmetext, Zeit, Dauer; der Körper kennt genau fünf Schlüssel mit kleinen Werten.
5. **Der Weg bleibt offen, öffnet nichts.** `GET /api/instanz` bleibt in jedem Einrichtungsschritt anonym erreichbar; die Einrichtungssperre für alle anderen Wege bleibt unverändert; vor der Einrichtung steht in der Antwort nichts, was `einrichtung` nicht ohnehin sagt.
6. **Protokoll nur bei Wechsel.** Eine Flut erzeugt keine Flut von Zeilen.

## Akteure, Testwelt, Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz), auch viele zugleich — Hauptakteur |
| A1 | A0 mit **ungültigem** Ausweis (Cookie, Key) — soll sich wie A0 verhalten |
| SA | Superadmin mit Sitzung — Kontrolle (`GET /api/ablage` nennt den Pfad) |
| X | fremde Seite im Browser des Betreibers (`Origin` fremd) |

| Linie | Was |
|---|---|
| L1 | Unit/Integration im Framework mit Fakes (`IDatenbankpruefung`, `IAblagedateisystem`), gestellter `TimeProvider`, Zähler |
| L2 | echtes Programm über den Einstieg (HTTPS, eigener Port, eigene Test-Datenbank auf dem gemeinsamen SQL Server — **nur** diese; nie `kanbanE_Demo`), Wegwerf-Ordner `<w>`; „grobe Schranke“ = Wanduhr höchstens 10 s, nie eine enge Zeit (keine harten Zeitziele) |
| L3 | nicht vorhanden (kein Webserver davor) — „nicht abgedeckt“ |

**Kontrollpaar**: K1 (beide ok, alle fünf Schlüssel, `no-store`) und K2 (`GET /api/ablage` des SA nennt `<w>/a` — beweist, dass die Marke im Leck-Test auffindbar wäre). Eine Matrix, deren Leck-Proben auch bei einem Leck grün bleiben (Marke falsch geschrieben, Protokolldatei leer), misst nichts: jede Leck-Zeile hat die Positivkontrolle „dieselbe Marke steht an der erlaubten Stelle“.

**Prüfmarken**: Pfad `<w>/MARKE-PFAD-7/a`; Verbindungszeichenfolge mit `Server=marke-srv-7`, Datenbank `marke_db_7`, Benutzer `marke_user_7`, Passwort `marke-pw-7` (nur in der **toten** Testinstanz/Fake-Ausnahme); Ausnahmetext `marke-ausnahme-7`.

## Zeilen

Spalten: **heute** = Zustand vor dem Bau (rot = Test scheitert, grün = Regression, `?` = am Bau messen); **danach** = erwartete Antwort.

### K Kontrollen

| # | Variante | Akteur | Anfrage | L1 | L2 | heute | danach |
|---|---|---|---|---|---|---|---|
| K1 | Kontrolle: eingerichtet, beides ok | A0 | `GET /api/instanz` | — | 200, Körper genau `{adresse, version, einrichtung:"abgeschlossen", datenbank:"ok", ablage:"ok"}`, `Cache-Control: no-store` | rot (Felder und Kopf fehlen) | wie Zelle |
| K2 | Kontrolle: Pfad ist auffindbar | SA | `GET /api/ablage` nach Entfernen von `<w>/a` | — | 200, Körper nennt den Pfad (Marke) | grün | grün |
| K3 | Kontrolle: Eintritt in der Einrichtung | A0 | `GET /api/instanz`, Schritt `offen`, Datenbank ok | — | 200 `einrichtung:"offen"`, `datenbank:"ok"`, `ablage:"offen"` | rot | wie Zelle |

### F Flut, Frist, Fäden, Verbindungen

| # | Variante | Akteur | Anfrage | L1 | L2 | heute | danach |
|---|---|---|---|---|---|---|---|
| F1 | 100 gleichzeitige Aufrufe, gestellte Uhr | A0 | 100× `GET /api/instanz` (eingerichtet) | Datenbankprüfung **1**, Ablageuntersuchung **1**, alle 100 Antworten gleich | — | rot (nach Abschluss keine Datenbankprüfung; Ablageuntersuchung je Aufruf in `Ablagezustand.LiesAsync`) | wie Zelle |
| F2 | Gedächtnisgrenze | A0 | Aufrufe bei 0 s, 1,9 s, 2,0 s, 2,1 s (gestellte Uhr) | Prüfungen: 0 s → 1; 1,9 s → keine neue; 2,1 s → 2. Prüfung; 2,0 s: **eine** Seite festlegen (empfohlen: ab 2,0 s neu) und als Test festhalten | — | rot | wie Zelle |
| F3 | Uhr springt zurück (NTP, Zeitumstellung der VM) | A0 | Prüfung bei T; Uhr um 1 h zurück; Aufruf | nach höchstens 2 s **monotoner** Zeit (z. B. `GetTimestamp`) läuft eine neue Prüfung; das Ergebnis friert nicht ein (`jetzt − start < 2 s` ist bei Rückwärtssprung negativ und damit „gültig“ — der Fehlschluss im Bestandsmuster von `Ablagezustand.HoleOderStarteProbe`) | — | rot (Muster im Bestand; für das neue Gedächtnis zu vermeiden) | wie Zelle |
| F4 | Uhr springt vor | A0 | Prüfung bei T; Uhr +1 h; zwei Aufrufe | höchstens **eine** zusätzliche Prüfung, nicht je Aufruf | — | rot | wie Zelle |
| F5 | Dauerfeuer gegen echte Instanz | A0 | 200 Aufrufe/s über 10 s (vierfache Spitze, Vision Leitplanke 12) | — | Zähler des Servers (`sys.dm_exec_query_stats` für den `SELECT 1` der Prüfung, Differenz vor/nach): höchstens `10 s / 2 s + 1` = **6**; gleichzeitig offene Verbindungen dieses Weges (`sys.dm_exec_sessions` mit `program_name` der Instanz, alle 50 ms gelesen): höchstens **1** über der Ruhelast; Antwortrate bleibt antwortend (200) | rot (kein `SELECT 1` vorhanden → Zähler 0; nach Bau muss ≤ 6 gelten) | wie Zelle |
| F6 | Verbindungspool nicht erschöpfbar | A0 | Testinstanz mit `Max Pool Size=5`; 500 gleichzeitige Aufrufe; währenddessen `POST /api/sitzung` des SA | — | der SA-Aufruf antwortet 200 in grober Schranke (kein Warten auf den Pool, kein 500 `Timeout expired … pool`) | grün nach Abschluss (keine Verbindung), **rot vor Abschluss** (F7) | wie Zelle |
| F7 | Vor Abschluss der Einrichtung: Last je Aufruf | A0 | Schritt `offen` und Schritt `ablage`: 500 gleichzeitige Aufrufe | `Einrichtungsstand.LiesAsync` (liest Datenbank und `Ablageordner.LiesAsync`) läuft **einmal je Gedächtnis** (in die gemeinsame Prüfung oder hinter dasselbe Gedächtnis), nicht je Aufruf | Zähler wie F5: ≤ 6 in 10 s; Pool (F6) bleibt frei | rot (`Webanwendung.cs:139` liest je Aufruf: eine bis zwei Verbindungen je Aufruf, Pool 100 erschöpfbar, bei toter Datenbank 15 s Verbindungszeit je Aufruf) | wie Zelle |
| F8 | Hängende Datenbankprüfung | A0 | Fake blockiert; Aufrufe bei 0, 1, 2, 2,9, 3,1 s (gestellte Uhr) | jeder Aufruf **spätestens bei 3 s** der gestellten Uhr 200 mit `datenbank:"fehler"`, `ablage:"fehler"`; Prüfungen insgesamt **1** (kein zweiter Start, solange die erste läuft); der erste Aufrufer wartet nicht länger als die späteren | Verbindungszeichenfolge auf ein Blackhole (`192.0.2.1`, Testnetz): Antwort 200 `fehler` in grober Schranke 10 s, nach Wiederkehr (Zeichenfolge zurück, Neustart der Testinstanz) `ok` | rot (kein Feld; vor Abschluss 15 s Hängen je Aufruf) | wie Zelle |
| F9 | Hängendes Dateisystem — Fadenzahl | A0 | Fake `Untersuche` blockiert dauerhaft; Aufrufe jede Sekunde über 70 s gestellter Uhr (über Gedächtnis 2 s, Frist 10 s und Gedächtnis 60 s der Schreibprobe hinaus) | **Zähler gestartete Untersuchungen = 1**, auch nach der 10-s-Frist; jeder Aufruf 200 mit `ablage:"fehler"` nach ≤ 3 s; löst sich der Fake, startet die nächste Untersuchung (nicht früher) und `ablage` wird wieder `ok` | — | rot (`UntersucheInnerhalbDerFristAsync` startet je Aufruf `Task.Run`; nach 10 s bleibt jeder Faden hängen) | wie Zelle |
| F10 | Hängende Schreibprobe | A0 | `Schreibprobe` blockiert; Aufrufe über 130 s | Schreibproben gestartet **1** (Bestand `laeuftNoch`), Untersuchungen **1**, Antworten `ablage:"fehler"` | — | grün für die Probe, rot für die Untersuchung (F9) | wie Zelle |
| F11 | Zugleich anonym und SA bei hängendem Ordner | A0, SA | `GET /api/instanz` und `GET /api/ablage` abwechselnd | gemeinsame Untersuchung je Ablage **1**; `GET /api/ablage` behält seine 10-s-Frist und „erreichbar bei jedem Aufruf“ für den SA (kein 2-s-Gedächtnis dort); der anonyme Weg wartet ≤ 3 s | — | rot | wie Zelle |
| F12 | Ablage gewechselt, alte hängt (S) | SA, A0 | Zeile 1 hängt; SA legt Ordner 2 fest; weiter Flut | je `AblageId` höchstens eine; Gesamtzahl hängender Untersuchungen = Zahl der Ablagezeilen, **nicht** der Aufrufe (empfohlen als Sollte: eine Obergrenze je Prozess, siehe Entscheidung E3) | — | rot | wie Zelle |
| F13 | Gedächtnis umgehen — Köpfe und Adresse | A0 | `Cache-Control: no-cache`, `Pragma: no-cache`, `Cache-Control: max-age=0`, `If-None-Match: *`, `If-Modified-Since`, `Range`, `Accept-Encoding` wechselnd, `Host` gefälscht, `X-Forwarded-For` wechselnd, `X-Forwarded-Host`, `Connection: close` je Aufruf, zufälliger Abfragetext `?_=<n>`, `?refresh=1`, `?streng=1`, `?tief=1`, doppelte Parameter | **ein** Testfall je Aufzählung: Prüfzähler bleibt je Gedächtnis 1; Antwort byte-gleich zu der ohne Kopf/Parameter (kein 503, kein 304, kein `ETag`, keine zweite Fassung) | Wiederholung von F5 mit wechselnden Parametern: Zähler ≤ 6 | rot (kein Zähler) | wie Zelle |
| F14 | Abbruch des ersten Aufrufers vergiftet das Ergebnis | A0 | 100 Aufrufe zugleich; der erste trennt die Verbindung (`RequestAborted`) mitten in der gemeinsamen Prüfung; Varianten: der letzte, alle, jeder zweite | **99 reguläre Antworten** (200, echter Zustand), keiner `fehler`, kein 500, kein `OperationCanceledException` nach außen; die Prüfung läuft mit eigener Lebensdauer zu Ende (nicht an das `ct` des ersten Aufrufers gebunden); ein abgebrochenes Ergebnis kommt **nie** ins Gedächtnis; bei Abbruch **aller** läuft die Prüfung zu Ende und der nächste Aufrufer sieht ihr Ergebnis oder startet nach Ablauf neu | L2: dieselbe Probe mit abgebrochenen TCP-Verbindungen (`curl --max-time 0.05` parallel zu 20 regulären): reguläre Antworten bleiben 200 `ok` | rot | wie Zelle |
| F15 | Ausnahme im Prüfer vergiftet nicht (DB-Seite) | A0 | `IDatenbankpruefung` wirft nacheinander `SqlException`, `TimeoutException`, `InvalidOperationException` („Timeout expired … pool“), `SocketException`, `OperationCanceledException` (nicht vom Aufrufer); danach gesund | je Ausnahme: 200 `datenbank:"fehler"`; ein **fehlgeschlagener Task bleibt nicht im Gedächtnis kleben** (nach 2,1 s eine neue Prüfung, Ergebnis `ok`); Körper und Protokoll ohne Ausnahmetext | L2: tote und dann wieder erreichbare Test-Datenbank (`ALTER DATABASE … SET OFFLINE/ONLINE` nur der eigenen): `fehler` → `ok` | rot | wie Zelle |
| F16 | Unerwartete Ausnahme im Ablageteil (S) | A0 | `IAblagedateisystem` wirft `SecurityException`, `PathTooLongException`, `InvalidOperationException` (der Bestand fängt nur `IOException`, `UnauthorizedAccessException`, `ArgumentException`, `NotSupportedException`) | 200 `ablage:"fehler"`, kein 500, Task nicht kleben | — | rot (500 oder hängender Task, nur über Fehlerinjektion erreichbar → **Sollte**) | wie Zelle |

### L Leck

| # | Variante | Akteur | Anfrage | L1 | L2 | heute | danach |
|---|---|---|---|---|---|---|---|
| L1 | Schlüssel- und Wertemenge (Allquantor über alle Zustände: ok/ok, ablage fehler, ablage schreibgeschützt, ablage offen, Datenbank fehler, unbekannt) | A0 | `GET /api/instanz` je Zustand | Körper-Schlüssel **genau** `{adresse, version, einrichtung, datenbank, ablage}`; Werte: `datenbank ∈ {ok, fehler}`, `ablage ∈ {ok, fehler, offen}`, `einrichtung ∈ {offen, ablage, abgeschlossen, unbekannt}`, alle klein; kein weiterer Schlüssel (kein `dauer`, `zeit`, `grund`, `fehler`, `ablageId`, `pfad`) | dieselbe Aufzählung über den Einstieg | rot (Felder fehlen) | wie Zelle |
| L2 | Marken im Körper | A0 | Zustände: Ordner `<w>/MARKE-PFAD-7/a` entfernt, schreibgeschützt (0500), Datenbank tot mit Marken in der Verbindungszeichenfolge, Ausnahme mit `marke-ausnahme-7` | Körper-Bytes enthalten **keine** Marke (Pfad, `<w>`, `marke-srv-7`, `marke_db_7`, `marke_user_7`, `marke-pw-7`, `marke-ausnahme-7`, Typnamen wie `SqlException`/`IOException`, `Exception`, Stackzeilen `at `); **Positivkontrolle**: K2 findet die Pfadmarke bei SA; die Marken stehen in der Verbindungszeichenfolge/Fake nachweislich | dieselben Zustände mit echter Instanz | rot (Prüfung fehlt) | wie Zelle |
| L3 | Marken in Köpfen | A0 | wie L2 | keine Marke in Antwortköpfen; kein `Server`-Detail über Bestand hinaus; keine `X-…`-Köpfe mit Zustand | `curl -i` | ? | wie Zelle |
| L4 | `Cache-Control: no-store` in **jedem** Zustand | A0 | `GET` und `HEAD` (falls erlaubt) in allen Zuständen aus L1, auch bei Fehler/`unbekannt`/hängender Prüfung (Antwort nach 3 s) | Kopf `Cache-Control: no-store` gesetzt, **bevor** die Prüfung läuft (nicht erst am Erfolgspfad); kein `ETag`, kein `Last-Modified`, kein `Expires` in der Zukunft; `If-None-Match`/`If-Modified-Since` → nie 304 | dieselbe Aufzählung | rot (heute kein `no-store` auf diesem Weg; nur `Anmeldepflicht`/`Bremsantwort` setzen es an anderen Stellen) | wie Zelle |
| L5 | Marken im Protokoll | A0 | Zustandswechsel mit Marken aus L2, **Debug-Stufe** an | die gesamte Protokolldatei enthält **keine** Marke; Zeilen genau: `datenbank.nicht-erreichbar ursache={Typ}` (nur der Typname), `ablage.nicht-erreichbar ablage={Id}` (Zahl), `ablage.dateisystem ursache={Typ}` (Debug); Ausnahme **nie** als Ausnahmeobjekt an Serilog (`Warning(fehler, …)` zeigt Text und Stack); **Positivkontrolle**: die erwartete Zeile steht in derselben Datei | L2: Protokolldatei der Testinstanz (Marke-Suche mit `grep -c`, Ergebnis 0; Positivkontrolle ≥ 1) | rot (Zeile `datenbank.*` fehlt) | wie Zelle |
| L6 | Steuerzeichen im Pfad (S) | SA, A0 | Ablagepfad mit Zeilenumbruch und Marke, danach Ausfall | Protokoll trägt keine Zeile mit dem Pfadanteil, keine zweite Protokollzeile durch Zeilenumbruch (Protokollfälschung); `ablage={Id}` bleibt Zahl | — | grün (Id statt Pfad im Bestand) | grün |
| L7 | Antwort bei unerwartetem Fehler | A0 | Fehler außerhalb der Prüfer (z. B. Serialisierung) | höchstens generischer Fehlerkörper des Bestands (`Abweisung`), nie Ausnahmetext, nie Stack, nie Entwicklerseite | — | ? | wie Zelle |

### P Protokollflut

| # | Variante | Akteur | Anfrage | L1 | L2 | heute | danach |
|---|---|---|---|---|---|---|---|
| P1 | Flut bei dauerhaftem Fehler | A0 | 10 000 Aufrufe über 60 s gestellter Uhr, Datenbank und Ablage fehler von Anfang an | **eine** Zeile `datenbank.nicht-erreichbar` und **eine** `ablage.nicht-erreichbar`; sonst keine Zeile aus diesem Weg auf Warnung oder Information (kein „je Aufruf“, kein „je Prüfung“) | Protokolldatei vor/nach: Zeilen dieses Weges ≤ 2 | rot | wie Zelle |
| P2 | Wechselfolge R00097 US-5 | A0 | Prüfer ergibt `ok, fehler, fehler, ok`, je nach Gedächtnis | genau **zwei** Zeilen (Warning, Information); Anfangszustand `ok` angenommen (Start verweigert bei toter Datenbank), also **keine** Zeile `wieder-erreichbar` beim ersten `ok` | — | rot | wie Zelle |
| P3 | Flattern (S) | A0 | Prüfer wechselt bei jeder Prüfung `ok`/`fehler` über 60 s | höchstens eine Zeile je Wechsel **und** je Gedächtnis (≤ 30 Zeilen/min, nicht je Aufruf); Empfehlung: kein Ratenbegrenzer, nur die Obergrenze durch das Gedächtnis dokumentieren | — | — | wie Zelle |
| P4 | Verdoppelung durch Ablagezustand | A0 | Fehler im Ablageordner, Aufrufe über `GET /api/instanz` **und** `GET /api/ablage` abwechselnd | `ablage.nicht-erreichbar` **einmal** (der Bestand `ProtokolliereWechsel` läuft bei jedem `LiesAsync`; der Wechsel liegt an `Ablagezustand`, nicht am Verbraucher — zwei Verbraucher dürfen keine zweite Zeile erzeugen) | — | grün (ein Dictionary je `Ablagezustand`) | grün |
| P5 | Ablagewechsel „solange sie läuft, gilt `erreichbar: false`“ | A0 | Untersuchung hängt 12 s, endet erfolgreich; Aufrufe dazwischen | die Zeile `ablage.nicht-erreichbar` entsteht **nicht** durch das Weiterlaufen der einen Untersuchung bei **jedem** weiteren Aufruf (höchstens je Richtung eine); und `ablage.wieder-erreichbar` folgt genau einmal | — | rot | wie Zelle |

### E Einrichtung, Sperre, Zustandsfolge

| # | Variante | Akteur | Anfrage | L1 | L2 | heute | danach |
|---|---|---|---|---|---|---|---|
| E1 | Weg in **jedem** Schritt offen | A0 | `GET /api/instanz` in den Schritten `offen`, `ablage`, `abgeschlossen` | Antwort 200 in allen dreien | dieselbe | grün | grün (Regression) |
| E2 | Nachbarn bleiben gesperrt | A0 | `GET /api/ablage`, `GET /api/wer`, `POST /api/sitzung`, `GET /api/boards/…` im Schritt `offen` und `ablage` | Antworten wie heute (409 `einrichtung.offen`/`einrichtung.ablage-fehlt` bzw. Freigabe nach Liste); **die Freigabeliste `FreigegebeneWege` ist unverändert** (Test über die Liste) | dieselbe | grün | grün (Regression) |
| E3 | Schritt `offen`: nur das Bekannte | A0 | `GET /api/instanz` | Antwort `ablage:"offen"`, `datenbank:"ok"`; kein Wert, der einen Ordner oder den Stand des Superadmins verrät; Körper-Schlüssel wie L1 | — | rot | wie Zelle |
| E4 | `offen` nie nach Abschluss | A0 | Abschluss; danach jede Lage: Ablagezeile fehlt (Löschen in der Datenbank), Datenbank tot, Datenbank wieder da | `ablage ∈ {ok, fehler}`, **nie** `offen` nach gemerktem Abschluss | — | rot | wie Zelle |
| E5 | Tote Datenbank, Abschluss gemerkt | A0 | Einrichtung abgeschlossen, Datenbank ausgeschaltet | `einrichtung:"abgeschlossen"` (gemerkt), `datenbank:"fehler"`, `ablage:"fehler"`; **keine** Datenbankabfrage für `einrichtung` | echte Test-Datenbank offline | rot (Weg liest nach Abschluss nie; `datenbank` fehlt) | wie Zelle |
| E6 | Tote Datenbank, Abschluss **nicht** gemerkt (Neustart bei toter Datenbank ist nicht möglich — Start verweigert; Fall: Einrichtung läuft, Datenbank fällt aus) | A0 | Schritt `offen`, Datenbank ausgeschaltet | 200 `einrichtung:"unbekannt"`, `datenbank:"fehler"`, `ablage:"fehler"`; **kein** 500 (heute fliegt die Ausnahme aus `Einrichtungsstand.LiesAsync` aus dem Handler); Oberfläche bleibt benutzbar (Browser-Fall) | dieselbe | rot (500 bei toter Datenbank vor Abschluss) | wie Zelle |
| E7 | Ungültiger Ausweis wie keiner | A1 | `GET /api/instanz` mit abgelaufenem/kaputtem Sitzungscookie, ungültigem Key (`Authorization`), Key eines gelöschten Benutzers | Antwort 200 und **byte-gleich** zu der ohne Ausweis (kein 401, kein Orakel über Ausweisform) | dieselbe | ? | wie Zelle |
| E8 | Nebenwirkung der Abfrage | A0 | `GET /api/instanz` in jedem Schritt | schreibt **nichts** (Datenbank, Ablageordner: keine `.probe`-Datei häufiger als die 60-s-Schreibprobe des Bestands, keine Zeile in der Datenbank); ändert den Einrichtungsstand nicht außer dem Merken des Abschlusses (Bestand) | Zählen der Dateien in `<w>/a` nach Flut: ≤ 1 `.probe`-Schreibvorgang je 60 s | rot für die Probendateien (Flut nach Abschluss berührt heute den Ordner nicht, nach dem Bau über Gedächtnis 60 s) | wie Zelle |
| E9 | Zeitgleich: Einrichtung abschließen und Abfrage (S) | A0, SA | Ablage festlegen, während Aufrufe laufen | keine Antwort mit `einrichtung:"abgeschlossen"` und `ablage:"offen"` zugleich (ein Zeitpunkt für beide Felder); `offen` darf bis zum Ablauf des Gedächtnisses weiterkommen, nie `fehler` | — | rot | wie Zelle |

### M Methode, Pfad, Körper, Übertragung, Herkunft

| # | Variante | Akteur | Anfrage | L1 | L2 | heute | danach |
|---|---|---|---|---|---|---|---|
| M1 | Andere Methoden | A0 | `POST`, `PUT`, `PATCH`, `DELETE`, `OPTIONS`, `TRACE`, `X-HTTP-Method-Override: GET` auf `/api/instanz` | keine startet eine Prüfung (Zähler 0), Antwort wie heute (405/409/404), kein Zustand im Körper | dieselbe | grün | grün (Regression) |
| M2 | Pfadvarianten | A0 | `/api/instanz/`, `//api/instanz`, `/API/INSTANZ`, `/api/instanz%2F`, `/api/instanz/..;/x`, `/api/instanz.json`, `/api/instanz?a=%00` | Verhalten wie heute (Routing unverändert); jede Variante, die 200 liefert, liefert denselben Körper **und** `no-store` **und** läuft durch dasselbe Gedächtnis (Zähler je Gedächtnis 1); keine Variante liefert mehr als die fünf Schlüssel | dieselbe | ? | wie Zelle |
| M3 | Körper bei `GET` wird nie gelesen | A0 | `Content-Length: 1073741824`, nur 1 Byte gesendet; `Transfer-Encoding: chunked` ohne Ende; ungültiges JSON; `Content-Type: application/xml` | Antwort 200 sofort (der Handler liest keinen Körper, kein 400/411/413/415); kein Puffern | 200 solche Aufrufe gleichzeitig, danach Aufruf mit Ausweis: Antwort in grober Schranke 10 s, Speicher des Prozesses wächst nicht um die angekündigte Größe | grün | grün (Regression: Handler `Webanwendung.cs:139` hat keinen Parameter vom Körper; der Bau darf keinen `[FromBody]`, `Request.ReadFormAsync`, `Request.Body` einführen — Test über die Endpunktbeschreibung) |
| M4 | Langsam tröpfeln (Kopfzeilen und Körper) | A0 | Kopfzeile Byte für Byte über 20 s; Körper 1 Byte/s | der Prüfzähler startet **nie** vor vollständigem Kopf; ein tröpfelnder Aufrufer löst höchstens **die eine** Prüfung aus; Verbindungs-/Kopf-Zeitgrenzen des Servers bleiben wie im Bestand (nicht Gegenstand des Pakets) | dieselbe | ? | wie Zelle |
| M5 | Herkunft | X | `GET /api/instanz` mit `Origin: https://fremd.example`, `Access-Control-Request-Method` | **kein** `Access-Control-Allow-Origin`, kein `Vary`-Zwang, keine neue CORS-Richtlinie (der Bau fügt keine hinzu) — eine fremde Seite im Browser des Betreibers kann den Zustand nicht lesen | dieselbe | grün (kein CORS im Bestand) | grün |
| M6 | Host und Weiterleitung gefälscht | A0 | `Host: marke-host-7`, `X-Forwarded-Host/For/Proto` | `adresse` in der Antwort kommt aus der Konfiguration, **nie** aus Anfragekopf (Marke im Körper: 0 Treffer); Gedächtnis ist **kein** Schlüssel je Host | dieselbe | grün | grün |

## Ergebnis der Bewertung: Orakel über Zeitverhalten (Datenbank tot gegen Ablage tot)

- **Was ein Angreifer messen kann**: Datenbank unerreichbar (Verbindung verweigert) antwortet sofort mit `datenbank:"fehler"`; Datenbank hängt (Blackhole) antwortet nach 3 s; Ablage hängt (Einhängung) nach 3 s mit `ablage:"fehler"`; Ablage weg (Ordner entfernt) sofort. Der Körper nennt beide Teile ohnehin.
- **Neues Wissen aus der Zeit allein**: „hängt“ gegen „ist weg“ — das verrät dem Anonymen, dass die Ablage auf einer Netzeinhängung oder einem langsamen Gerät liegt, und dass die Datenbank auf eine unerreichbare Adresse zeigt statt auf einen abgelehnten Port. Wert: gering, nur bei laufendem Ausfall sichtbar, höchstens alle 2 s messbar (Gedächtnis), unter Last verrauscht.
- **Bewertung: (S), nicht Muss.** Es gibt keinen Weg zu Pfad, Servername, Datenbankname oder Ausnahmetext; die einzige zusätzliche Information ist die Art des Ausfalls. Maßnahme **nicht** empfohlen (Antwortzeit künstlich auf 3 s ziehen würde jede Seite der Oberfläche bremsen und die Verfügbarkeit verschlechtern); stattdessen: keine Unterscheidung im Wert (bleibt `fehler`), keine Dauer und keine Zeit im Körper (Zeile L1). Prüfung gegen die Messung: `ablage:"fehler"` und `datenbank:"fehler"` bei „hängt“ und „weg“ bleiben **byte-gleich** im Körper (Zeile L1, Variante je Zustand); nur die Zeit darf sich unterscheiden.
- **Nicht verwechseln**: die Schreibprobe (Gedächtnis 60 s) lässt eine Wirkung erkennen, wenn der Ordner erst nach 60 s wieder schreibbar wird — es gilt der Ausnahmefall „schreibgeschützt“, der sich wie „weg“ meldet (PO-Entscheidung 3, Zeile L2).

## Entscheidungen offen (mit Empfehlung)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Grenze des Gedächtnisses bei genau 2,0 s: neu oder noch gültig? | **Ab 2,0 s neu prüfen** (`< 2 s` gilt noch) | Aussage „höchstens eine Prüfung je 2 s“ bleibt wahr; F2 legt es fest |
| E2 | Wo läuft das Gedächtnis: am Wanduhr-`TimeProvider.GetUtcNow()` oder an der monotonen Zeit (`GetTimestamp`)? | **Monoton** (`TimeProvider.GetTimestamp`/`GetElapsedTime`), mit gestellter Uhr testbar | F3: ein Rückwärtssprung der Wanduhr friert sonst jedes Ergebnis ein; dasselbe Muster steckt im Bestand für 60 s (`Ablagezustand.HoleOderStarteProbe`) — für den Bestand **Sollte**, für das neue Gedächtnis **Muss** |
| E3 | Gesamtobergrenze gleichzeitiger Untersuchungen im Prozess über alle `AblageId` (F12)? | **Nein jetzt**; je `AblageId` genügt (Auflage ADR-0058) | Ablagen entstehen nur durch den Superadmin; eine Obergrenze wäre Umfang ohne Bedarf; (S) |
| E4 | Soll die Abbruch-Lebensdauer (F14) so gelöst sein, dass die geteilte Prüfung **kein** `ct` eines Aufrufers bekommt? | **Ja**: eigene Lebensdauer (`CancellationToken.None` oder Anwendungsende), der Aufrufer wartet nur (`WaitAsync(ct)`) | sonst kann jeder anonyme Aufrufer das Ergebnis für alle vergiften; ein Abbruch des Wartenden bricht nur das Warten ab |
| E5 | Einrichtungsstand vor Abschluss: in die gemeinsame Prüfung oder in ein eigenes 2-s-Gedächtnis? | **In dieselbe gemeinsame Prüfung** (ein Lauf: Datenbank, dann Einrichtungsstand/Ablagezeile, dann Ablage) | F7: eine Prüfung, ein Zähler, ein Gedächtnis; sonst bleibt eine zweite ungedeckelte Lastquelle auf demselben Weg |
| E6 | Soll `datenbank:"fehler"` vor der Einrichtung dem Anonymen sichtbar sein? | **Ja** (PO-Entscheidung 4/5) | Wer die Datenbank nicht erreicht, sieht ohnehin einen Fehler; der Zustand ist kein Geheimnis, die Art (Server, Datenbank, Ausnahme) bleibt verborgen (L1/L2/L5) |
| E7 | Wird bei `datenbank:"fehler"` die Ablage trotzdem untersucht? | **Nein** (ADR-0058: nicht lesen, `ablage:"fehler"`) | der Ordner ist ohne Zeile unbekannt; spart die Fadenlast bei Datenbankausfall |
| E8 | Anfragen der Oberfläche (Seitenaufruf) und der Überwachung teilen das Gedächtnis? | **Ja** (ein Gedächtnis für alle) | die Last ist die Obergrenze, nicht die Rate; je Anfrager getrennt öffnete den Hebel |

## Nicht abgedeckt

- **L3** (Webserver/Proxy davor): im Projekt nicht konfiguriert.
- **Echte hängende Einhängung** (NFS/SMB-Aussetzer): braucht privilegierten Mount; ersetzt durch Fake `IAblagedateisystem` (F9, F10) und, wo möglich, Blackhole-Adresse für die Datenbank (F8). Die Zählergrenze beweist die Auflage.
- **Slowloris auf Kopf-/Verbindungsebene (Kestrel `RequestHeadersTimeout`, `MaxConcurrentConnections`)**: nicht Gegenstand des Pakets; M4 prüft nur, dass kein Prüfstart vor vollständigem Kopf geschieht. Anmerkung für den Director: dieselbe Fläche besteht für jeden anonymen Weg.
- **Einrichtungssperre-Middleware liest den Einrichtungsstand bei jedem `/api`-Aufruf vor Abschluss** (`Einrichtungssperre.Setze`, Bestand): anonyme Last auf andere Wege vor Abschluss; nicht Teil von I0009, aber dieselbe Klasse wie F7 — Anmerkung (S), keine Karte aus dem Bericht (Fenster nur bis zum Abschluss der Einrichtung).
- **Bestandsmuster `Ablagezustand` 60-s-Gedächtnis an der Wanduhr** (F3-Muster): (S) für den Bestand.
- **Verschlüsselung/Zertifikat der Verbindung zur Datenbank**: nicht Gegenstand.
- **Browser-Darstellung** bei `ablage:"fehler"`/`unbekannt`: im Browser-Fall von ADR-0058, nicht sicherheitsrelevant.

## Reihenfolge für den Bau

1. K1, F1, F2 (Kern B0949) — ein Zähler, eine gestellte Uhr; dabei F3/F4 (monotone Zeit) schon mit dem Gedächtnis, nicht nachträglich.
2. F9, F10, F11 (B0950, Auflage) — Zähler-Probe je Ablage.
3. F8, F15, F14 (B0951 Datenbank) — Frist, Ausnahme, Abbruch; E5/E6/E7 mit.
4. L1, L2, L4, L5 (B0952–B0954) — Whitelist, Marken, `no-store`, Protokoll mit Positivkontrolle.
5. F5, F6, F7, F13, M1–M6, E1–E9 (B0955) — L2 gegen echte Instanz, Browser-Fall.

## Quellen

- Rolle `security-reviewer` der Factory (Auftragsart „Angriffsmatrix vor dem Fix“), `rollen/security-reviewer/angriffsmatrix.md`
- [Angriffsmatrix-I0229](Angriffsmatrix-I0229.md) (Aufbau), ADR-0058, ADR-0047, ADR-0017
- Code: `Source/KanbanE.Web/Start/Webanwendung.cs:139`, `Source/KanbanE.BL/Instanz/{InstanzInteractor,Instanzauskunft,Einrichtungsstand}.cs`, `Source/KanbanE.BL/Ablage/Ablagezustand.cs` (`UntersucheInnerhalbDerFristAsync`, `HoleOderStarteProbe`, `ProtokolliereWechsel`), `Source/KanbanE.Web/Einrichtung/Einrichtungssperre.cs`
- OWASP ASVS 4.0.3 V11 (Geschäftslogik, Ratenbegrenzung), V7 (Protokollierung), V8 (Datenschutz — Fehlertexte), V14 (Konfiguration, Cache-Köpfe); OWASP Cheat Sheet „Denial of Service“, „Logging“
