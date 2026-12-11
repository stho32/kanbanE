# Angriffsmatrix I0086 — Board löschen (`DELETE /api/boards/{slug}`, `GET …/loeschfolgen`, gelöscht = unbekannt auf jedem Weg, Ströme enden, Aufgaben ohne Board)

**Karte**: #86 · **Anforderung**: [R00110](../../Anforderungen/R00110-board-loeschen.md) (US-1–US-7, Kriterien F0060–F0062) · **Grundlage**: ADR-0071, A00119, ADR-0069 (Sperre der Boardzeile, „gelöscht gewinnt“), ADR-0064 (Zugangsgrenzen), ADR-0068 (Strom, Schlussrahmen), Angriffsmatrix I0238 (Strom), I0085/R00108 (Archivieren: Verbergung je Weg)
**Stand**: `karte/86` @ `6f5e1ddf` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 86-security-reviewer-1, 2026-12-11
**Zweck**: Abnahme für den Bau von F0061 (B1092–B1100) und die Sicherheitszeilen von F0060/F0062. Jede Zeile ist ein Test, den der entwickler zuerst baut (Ebene in Klammern ist Vorschlag). **Muss** = Sicherheitsverletzung oder Nutzerschaden über Oberfläche/API im normalen Betrieb; **Sollte** hält nichts auf.

## Schutzziel

1. **Nur wer darf, löscht**: Administrator des Boards oder Superadmin, **nur mit Sitzung**, nur aus der eigenen Herkunft; jeder andere Weg lässt das Board **unverändert** (Zeile `dbo.Board`, kein Ereignis, kein Weckruf).
2. **Gelöscht = unbekannt**: auf jedem Weg, für jeden (Administrator, Superadmin, Key) dieselbe Antwort wie für einen nie vergebenen Slug — Status, Inhaltstyp, Rumpf; in keiner Liste, Suche, Zählung, Zuordnung, keinem Strom.
3. **Keine Ausweitung der Sichtbarkeit**: Aufgaben, die nach dem Löschen auf keinem Board liegen, sieht niemand mehr als vorher (heute: nur der Superadmin); Aufgaben auf Rest-Boards zeigen das gelöschte Board nicht.
4. **Genau einmal**: unter Gleichzeitigkeit genau ein `board.geloescht`, nie eine Karte auf einem Board, dessen Löschung vorher committet war.
5. **Kein Rest im Fluss**: offene Ströme des Boards enden mit `zugriff.beendet`, danach kein Byte; Rest-Boards bekommen einen Weckruf ohne Bezug auf das gelöschte Board; der Titel steht nie im Strom und nie im Protokoll.

## Akteure, Daten, Linien

Personen und Daten wie R00110: Board `altsystem` „Altsystem“ mit `altsystem#1`–`#3` (`#2` auch auf „Bau“), Board „Leer“ ohne betroffene Aufgabe.

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| MI | `mi`, Administratorin von „Altsystem“, mit Sitzung (Kontrolle) |
| MK | Key von `mi` (Agent), mit und ohne Cookie daneben |
| TK | `tk`, bearbeiten auf „Altsystem“ und „Bau“ |
| JB | `jb`, eingeladen auf „Altsystem“ |
| AB | `ab`, kein Recht auf „Altsystem“; zusätzlich **AB-Bau**: `ab` mit Recht nur auf „Bau“ (Leser des Rest-Boards ohne Recht am gelöschten) |
| SA | Superadmin ohne eigenes Recht auf „Altsystem“ (Sitzung) bzw. SAK (Key des Superadmins) |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |

**L1** Interactor/Repository gegen SQL Server mit Uhr, aufzeichnendem Verteiler und Haken zwischen Schritten. **L2** echtes Programm über den API-Treiber (rohe Köpfe, roher SSE-Leser mit Zeitmarke je Rahmen). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Referenz 404** = Antwort desselben Weges mit Slug `gibt-es-nicht` und demselben Akteur: Status, `Content-Type`, Rumpf und alle Köpfe außer `Date` byte-gleich.
**Zustand unverändert** (bei jeder Abweisung mitprüfen): Zeile `dbo.Board` (`GeloeschtAm`, `GeaendertAm`, `GeaendertVonBenutzerId`, `ArchiviertAm`), Zahl der Zeilen in `BoardEreignis` und `AufgabeEreignis`, kein Weckruf im aufzeichnenden Verteiler.

## Spalte „heute“

Aus dem Code begründet, **nicht geprobt** (Auftrag: kein großer Build; beide Wege fehlen, „heute“ wäre für jede Zeile der Wirkung trivial rot). Maßgeblich: `Archivierungsendpunkt.cs`/`Boardarchivierung.cs` (Muster: Zugang ≠ Sitzung ⇒ `SitzungErforderlich`, Sperre ohne Aktivfilter, `IstGeloescht` ⇒ `BoardUnbekannt`, archiviert ohne Administrator ⇒ unbekannt), `Anmeldepflicht.cs` (Authorization ⇒ nur Key, Weg ohne `.AuchMitKey()` ⇒ 403 `anmeldung.sitzung-erforderlich`), `Herkunftspruefung.cs`/`Herkunftsregel.cs` (schreibende Methode mit fremdem oder unlesbarem `Origin` bzw. `Sec-Fetch-Site: cross-site` ⇒ 403 `herkunft.unzulaessig`), `Sitzungscookie.cs` (`HttpOnly`, `SameSite=Lax`), `Sichtbarkeitsfilter.cs`/`Boardzustand.cs` (alle Boardlesungen über `GeloeschtAm IS NULL`), `AufgabeLesen.cs` (Sichtbarkeit nur über Plätze auf sichtbaren Boards; Superadmin auch ohne Platz, außer archiviert), `EreignisstromEndpunkt.cs` (Schlussrahmen nur bei Grund `recht`, Archivierungsereignis ohne Grund `{}`), `PlatzRepository.cs` (Anlegen liest die Boardzeile mit `HOLDLOCK` und Aktivfilter). **Bestand, der heute schon trägt, ist mit „trägt“ markiert und bleibt als Regression.** `GeloeschtAm` wird heute nirgends gesetzt — jede „trägt“-Zeile ist deshalb nur nach Code, nie mit einem gelöschten Board belegt.

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen messen)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | berechtigtes Löschen | MI | `DELETE /api/boards/altsystem` mit Cookie, eigenem `Origin`, ohne Körper | `200 {slug:"altsystem", titel:"Altsystem", karten:3, nurHier:2}`; `GeloeschtAm` gesetzt; genau 1 `board.geloescht`, 3 `aufgabe.board-entfernt` | L2 | Weg fehlt (rot) |
| K2 | Superadmin ohne Recht | SA | wie K1 auf eigenem Board „Alt2“ | 200 mit Wirkung | L2 | rot |
| K3 | Rest bleibt erreichbar | TK | nach K1: `GET /api/boards/bau`, `GET /api/aufgaben/{altsystem#2}` | 200; Aufgabe nennt nur „Bau“ | L2 | trägt (Bau), rot (Folge) |
| K4 | Referenz 404 aufnehmen | je Akteur | jeder Weg aus B1 mit `gibt-es-nicht` | Referenz je Weg und Akteur gespeichert, Status 404 | L2 | trägt |

## A — Zugang zum Löschen: Ausweis, Herkunft, Recht (Reihenfolge 401 → 403 Sitzung → 404 → 403 Recht)

Jede Zeile gilt für **beide** Wege (`DELETE /api/boards/{slug}` und `GET /api/boards/{slug}/loeschfolgen`), für „Altsystem“ **aktiv** und **archiviert**; nach jeder Abweisung „Zustand unverändert“.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | ohne Ausweis | A0 | kein Cookie, kein `Authorization`; abgelaufenes, abgemeldetes, erfundenes Cookie | 401 `anmeldung.erforderlich`, byte-gleich über alle Varianten und zum unbekannten Slug (keine Existenzauskunft vor dem Ausweis) | L2 | Muss | rot (Weg fehlt) |
| A2 | Key statt Sitzung | MK | Key von `mi` (Administratorin!); Key **plus** gültiges Cookie von `mi`; Key von SA | 403 `anmeldung.sitzung-erforderlich` — auch für unbekannten und gelöschten Slug (Reihenfolge: Sitzung vor Existenz) | L2 | Muss (Agent zerstört Board) | rot |
| A3 | Key bis in den Interactor | MK | `BoardLoeschen`/`LoeschfolgenLesen` direkt mit `Zugangsart.Key` | `SitzungErforderlich`, keine Abfrage auf `dbo.Board` (Tiefenverteidigung wie `Boardarchivierung`) | L1 | Muss | — |
| A4 | kein Sichtrecht = unbekannt | AB | aktiv und archiviert | 404 `board.nicht-gefunden` = Referenz 404 | L2 | Muss (Existenzorakel) | rot |
| A5 | archiviert, nicht Administrator | TK, JB | „Altsystem“ archiviert | 404 = Referenz 404, **nie** 403 (sonst verrät die Antwort, dass ein archiviertes Board existiert) | L2 | Muss | rot |
| A6 | aktiv, sichtbar, kein Administrator | TK, JB | „Altsystem“ aktiv | 403 `recht.fehlt`; Board, Ereignisse, Verteiler unverändert | L2 | Muss | rot |
| A7 | Superadmin | SA | aktiv und archiviert, ohne eigene Boardzeile in `BoardRecht` | 200 (Löschfolgen bzw. Wirkung) | L2 | Muss (Kriterium) | rot |
| A8 | fremde Herkunft (CSRF) | X | `DELETE` mit Cookie von `mi` und `Origin: https://boese.example`; `Origin: null`; `Origin` unlesbar; ohne `Origin` mit `Sec-Fetch-Site: cross-site` bzw. `same-site` (Nachbar-Subdomain) | 403 `herkunft.unzulaessig`, Board unverändert; Gegenprobe ohne `Origin` und ohne `Sec-Fetch-Site` (Skript mit Cookie) wirkt | L2 | Muss | trägt (Middleware für jede schreibende Methode) — Zeile bleibt als Regression des neuen Wegs |
| A9 | Methode überschreiben | X, TK | `POST /api/boards/altsystem` mit `X-HTTP-Method-Override: DELETE`, `?_method=DELETE`; `GET`/`HEAD` auf `/api/boards/altsystem` | nie Wirkung; `GET` bleibt das Lesen des Boards | L2 | Sollte | trägt (kein Override im Projekt) |
| A10 | Pfadvarianten | MI, TK | `/api/boards/ALTSYSTEM`, `/api/boards/altsystem/`, `//api/boards/altsystem`, `/api/boards/%61ltsystem`, `/api/boards/altsystem%20`, Slug mit 41 Zeichen, dessen erste 40 einen bestehenden Slug bilden, Slug mit kyrillischem Zeichen | entweder **dasselbe** Board wie die kanonische Form mit derselben Rechteprüfung **oder** 404 = Referenz 404; nie ein anderes Board; Antwort je Variante gleich der des Archivierungswegs (`PUT …/archivierung`) für dieselbe Variante | L2 | Sollte (keine Rechteausweitung möglich: Recht wird am aufgelösten Board geprüft) | — |
| A11 | Recht entzogen im Fenster | TK→MI | Haken nach Anmeldepflicht, vor der Sperre: `mi` wird zu „bearbeiten“ herabgestuft bzw. ganz entzogen bzw. `mi` gelöscht | 403 `recht.fehlt` bzw. 404 bzw. 401; keine Wirkung (Recht wird **unter** der Sperre gelesen) | L1 Haken | Muss | — |

## B — Gelöscht = unbekannt auf jedem Weg

Gegeben K1 (gelöscht). Für **jeden** Akteur MI, MK, TK, JB, AB, SA, SAK.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Abtastung aller Einzelwege | alle | **jeder** Weg unter `/api/boards/{slug}` der API-Beschreibung (`/api/endpunkte`, nicht aus Beispielen), jede Methode, auch `…/archivierung` (PUT/DELETE), `…/rechte`, `…/info`, `…/kopien`, `…/benutzt`, `…/spalten/{id}/karten`, Titel, Kreiszuordnung, `DELETE` und `…/loeschfolgen` | je 404 = Referenz 404 (Status, Inhaltstyp, Rumpf); bei Wegen, die 403 Sitzung für Keys liefern: MK/SAK bekommen dieselbe 403 wie für `gibt-es-nicht` | L2 | Muss (Kriterium, Existenz verborgen) | trägt nach Code (alle Sperren/Lesungen mit Aktivfilter bzw. `IstGeloescht`) |
| B2 | Abtastung wächst mit | — | Test liest die Wegliste aus der API-Beschreibung; Positivkontrolle: Zahl der abgetasteten Wege ≥ beim Bau gezählte Zahl, im Test notiert | ein neuer Weg unter `/api/boards/{slug}` ohne Verbergung macht den Test rot | L2 | Muss | — |
| B3 | Listen, Suche, Zähler | alle | `GET /api/boards` (mit und ohne Suche „alt“), `GET /api/archivierte-boards` (war archiviert), Archivanzahl im Umschalter, Boardauswahl beim Anlegen einer Aufgabe, Boardnutzung/„zuletzt benutzt“ | „Altsystem“ fehlt; Zählungen eins weniger; Seitengrenzen (`weiter`) wie ohne das Board | L2 | Muss | trägt nach Code |
| B4 | Strom öffnen | MI, MK, TK, SA | `GET /api/ereignisse?board=altsystem` | 404 = Referenz 404 bzw. 403 Sitzung für MK wie für `gibt-es-nicht`; kein Platz belegt | L2 | Muss | trägt nach Code |
| B5 | Aufgabe anlegen, bewegen, ausgliedern auf das gelöschte Board | TK, MK | `POST /api/aufgaben {board:"altsystem"}`; Bewegung einer Karte auf „Altsystem“; Ausgliedern nach „Altsystem“ | Abweisung byte-gleich zu `board:"gibt-es-nicht"`; keine Aufgabe, kein Platz, Kreis `altsystem` bleibt bei 3 | L2 | Muss | trägt nach Code |
| B6 | Zuordnungs- und Verwaltungslisten | SA | Personenliste mit „Boards ohne Administrator“ nach Löschen von `mi`; Ereignis `benutzer.geloescht` (`verwaisteBoardIds`); Kreisliste (`LiesBoardseiteJeKreis`, Boardzahl je Kreis) | „Altsystem“ fehlt überall, `verwaisteBoardIds` ohne seine Id; Kontrolle: aktives Board ohne Administrator erscheint weiter | L2 + L1 | Muss (Kriterium) | trägt nach Code (`GeloeschtAm IS NULL` in allen fünf Ausnahmen der Wächterliste) |
| B7 | Ausnahmen des Wächters bleiben dicht | — | Mutant: in einer der Ausnahmen der Liste in `BoardzustandFilterSqlTests` (`SperreArchivzustand` ausgenommen) `GeloeschtAm IS NULL` entfernen | B6 bzw. der zugehörige Integrationstest wird rot — eine Ausnahme vom Aktivfilter ist **keine** Ausnahme vom Löschfilter | L1 Mutant | Muss | — |
| B8 | Kindtabellen-Lesungen | — | `BoardleseRepository` (Platz, Spalte ohne Boardzustand), `BoardInfoRepository`, `TranskripterfassungRepository`, Kürzelwechsel (BoardInfo) | jede Lesung trägt den Join mit `Boardzustand` oder steht mit Grund in der Ausnahmeliste (F0060); Mutanten aus R00110 (Filter nur im Kommentar, fremder Alias, hinter `OR`) zusätzlich: **Filter `b.GeloeschtAm IS NULL` an einem Alias, der `dbo.Benutzer` ist** (beide Tabellen haben die Spalte) ⇒ rot | L1 Architektur | Muss | rot (heute ohne `Boardzustand`: u. a. `BoardleseRepository`, `BoardInfoRepository`, `TranskripterfassungRepository`, `AnwendungskuerzelRepository`, `KuerzelwechselRepository` — grep des security-reviewers) |
| B9 | Fenster zwischen Slugprüfung und Lesung | TK | Haken: `GET /api/boards/altsystem` hat die Sichtbarkeit geprüft, Löschen committet, dann folgt die Lesung von Spalten/Plätzen | 404 oder der Stand **vor** dem Löschen (eine Transaktion); nie eine Mischung, nie eine Ausnahme/500 | L1 Haken | Sollte (benanntes Fenster, kein Leck an Unberechtigte) | — |
| B10 | Adresse bleibt belegt | MI, AB, MK | `POST /api/boards {"titel":"Altsystem"}` bzw. Slug `altsystem`; Kopie mit Ziel-Slug `altsystem` | 409 `board.adresse-vergeben`, **byte-gleich** zur 409 für ein aktives, ein archiviertes und ein für den Akteur unsichtbares Board (der globale Namensraum ist ein schon bestehendes, hingenommenes Orakel — es darf nicht zwischen „gelöscht“ und „besteht“ unterscheiden) | L2 | Muss (Unterscheidbarkeit) · Kriterium 409 | trägt (409 besteht) |

## C — Aufgaben ohne Board: keine Ausweitung der Sichtbarkeit

Gegeben K1. `altsystem#1`, `#3` liegen auf keinem nicht gelöschten Board, `#2` nur noch auf „Bau“.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | Lesen ohne Board | MI, MK, TK, JB, AB | `GET /api/aufgaben/{altsystem#1}` über jede Adressform (Kennung, Id) | 404 = Antwort für die nie vergebene `altsystem#99` (byte-gleich); auch die Anlegerin sieht sie nicht (Sicht der Anleger und Zuständigen gehört I0128) | L2 | Muss (Kriterium „wie unbekannt“, Sichtbarkeit nicht ausgeweitet) | trägt nach Code (`AufgabeLesen`: 0 Plätze ⇒ unsichtbar) |
| C2 | Superadmin liest | SA, SAK | dasselbe | 200, `boards: []`, Quelle/Herkunft ohne Board „Altsystem“ | L2 | Muss (Kriterium) | rot (Folge) |
| C3 | gelöscht **und** archiviert | SA | `altsystem#1` lag zusätzlich auf dem archivierten „Archiv“ | 404 wie heute für archivierte (R00108), `nurHier` zählte sie **nicht** | L2 | Sollte | trägt nach Code |
| C4 | Schreiben ohne Board | TK, MK | Ändern, Kommentieren, Teilaufgabe, Zuständige, Signal, Fortschritt auf `altsystem#1` | Abweisung byte-gleich zu `altsystem#99`; Aufgabe unverändert | L2 | Muss (Schreiben ohne Sichtrecht) | trägt nach Code (Bearbeitungsrecht über sichtbare Plätze) |
| C5 | Rest-Board nennt das gelöschte nicht | TK, AB-Bau | `GET /api/aufgaben/{altsystem#2}`; Kartenseite von „Bau“ | `boards` nur „Bau“; kein Slug, Titel oder Id von „Altsystem“ im Rumpf | L2 | Muss (Kriterium) | trägt nach Code |
| C6 | Kreis bleibt, Nummer nicht neu | MI | neue Aufgabe in einem Board, das den Kreis `altsystem` nutzt (falls zuordenbar), sonst über den Interactor | nächste Nummer `altsystem#4`; nie wird `#1`–`#3` neu vergeben | L1 | Muss (Verweise zeigen sonst auf fremde Aufgabe) | trägt (Kreis unberührt) |

## D — Gleichzeitigkeit (je Reihenfolge über Haken, je 20 Wiederholungen, nie `sleep`)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | Löschen ∥ Löschen | MI, SA | beide halten bis zur Sperre, dann frei | genau ein 200, ein 404 = Referenz 404; genau 1 `board.geloescht`, 3 `aufgabe.board-entfernt`; Weckruf genau einmal | L1 Haken + L2 | Muss | — |
| D2 | Löschen ∥ Archivieren / Zurückholen | MI, SA | beide Reihenfolgen | Löschen zuerst ⇒ Archivieren 404, kein `board.archiviert`; Archivieren zuerst ⇒ Löschen 200 mit `AlterWert.archiviert: true`, `ArchiviertAm` bleibt | L1 Haken | Muss | trägt für die Archivseite (`IstGeloescht`) |
| D3 | Löschen ∥ Aufgabe anlegen | MI, TK | beide Reihenfolgen | Anlegen zuerst ⇒ Löschen meldet `karten: 4`; Löschen zuerst ⇒ Anlegen = Abweisung wie unbekannt, kein Platz, Kreis bei 3 | L1 Haken | Muss (Kriterium; Karte auf gelöschtem Board wäre unsichtbarer Datenverlust) | trägt nach Code (`HOLDLOCK` + Aktivfilter am Anlageort) |
| D4 | Löschen ∥ Duplizieren, Umbenennen, Rechte ändern, Kreis zuordnen, Karte bewegen | MI, TK, SA | beide Reihenfolgen je Weg | der Weg nach dem Löschen ⇒ 404, **keine** Kopie eines schon gelöschten Boards, kein Ereignis am gelöschten Board; der Weg davor ⇒ Löschen sieht seinen Stand | L1 Haken | Muss für Duplizieren (Inhalt käme zurück), Sollte für die übrigen | trägt nach Code (alle sperren dieselbe Zeile mit Aktivfilter) |
| D5 | Löschen ∥ Info setzen, Aufgabe ändern/kommentieren | MI, TK | Haken | Ergebnis: Schreibvorgang vor dem Löschen oder 404; ein Ereignis am Board **nach** `board.geloescht` erreicht keinen Strom und keine Liste | L1 | Sollte (ADR-0071 benannte Schwäche, Fenster eine Transaktion) | — |
| D6 | zweites `DELETE` nacheinander | MI | K1, dann noch einmal | 404 = Referenz 404, **kein** zweites Ereignis, kein Weckruf, `GeaendertAm` unverändert | L2 | Muss (Kriterium) | — |
| D7 | Doppelklick in der Oberfläche | MI | „Löschen“ zweimal schnell | genau ein `DELETE` gesendet (gezählt); kommt dennoch ein zweites an, gilt D6 | Browser | Sollte | — |
| D8 | Weckruf erst nach dem Commit | — | Mutant: Weckruf `board.geloescht` **vor** dem Commit senden | Strom prüft Sichtbarkeit, sieht das Board noch, bleibt offen ⇒ E1 rot | L1 Mutant | Muss | — |
| D9 | Strom öffnet im Fenster | MI | Haken: Strom hat Sichtbarkeit geprüft, aber noch nicht abonniert; Löschen committet und weckt dazwischen | Strom endet spätestens am nächsten Herzschlag (Prüfung nach dem Abo-Eintrag oder erneute Prüfung beim Abonnieren); nie bis zum Prozessende offen | L1 Haken | Sollte | — |

## E — Ströme und Weckrufe

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | offene Ströme enden | MI, MK, TK, SA | Takt 10 min; K1 | je Strom auf „Altsystem“ genau ein `zugriff.beendet`, Ende spätestens 1 s nach der Antwort des `DELETE`, **danach kein Byte**; Kontrolle: ohne Weckruf endet der Strom nicht vor dem Herzschlag | L2 roh | Muss (Kriterium; Weiterarbeiten auf gelöschtem Board) | rot |
| E2 | Schlussrahmen ohne Auskunft | alle | E1 | Rahmen byte-gleich zum Schlussrahmen beim **Archivieren** (`event: zugriff.beendet`, `data: {}`); kein Titel, Slug, Grund „geloescht“ (siehe Entscheidung E1) | L2 | Sollte | — |
| E3 | Meldung `board.geloescht` | — | Felderliste der Strommeldung | genau `id`, `art`, `board`, `zeit`; kein `titel`, kein `karten`/`nurHier` | L1 ohne DB | Muss (Titel nie im Strom) | — |
| E4 | Rest-Board-Weckruf ohne Bezug | AB-Bau, TK | Strom auf „Bau“ offen | genau **ein** Rahmen je Rest-Board, der das Neuladen auslöst: Felder `id`, `art`, `board` (= `bau`), `zeit`; **kein** Slug, Titel oder Id von „Altsystem“ (AB-Bau hatte nie Recht darauf) | L2 roh | Muss (Existenz eines fremden Boards) | — |
| E5 | Rest-Board mit vielen Aufgaben | TK | 1 000 betroffene Aufgaben liegen auch auf „Bau“ | weiterhin **ein** Rahmen je Rest-Board (nicht je Aufgabe); keine Abo-Überläufe bei Zuhörern von „Bau“ | L2 | Sollte (Last, Überlauf beendet fremde Ströme) | — |
| E6 | unbeteiligte Boards | — | Strom auf „Leer“ | kein Rahmen | L2 | Muss (Kriterium) | — |
| E7 | abgewiesenes Löschen weckt nicht | TK, MK, A0, X | jede Abweisung aus A | kein Rahmen in irgendeinem Strom, nichts im aufzeichnenden Verteiler | L1 + L2 | Muss | — |

## F — Körper, Übertragung, Protokoll

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | Körper wird nicht gelesen | MI, TK | `DELETE` mit 64 KiB `text/plain`, mit kaputtem JSON, mit `{"slug":"bau"}`, `{"bestaetigung":"…"}`; je mit `Content-Length` und `chunked` | MI 200 mit Wirkung **nur** auf dem Board im Pfad; TK 403; nie 400/413/415; kein Feld des Körpers wirkt | L2 roh | Muss (Kriterium; Körper als zweite Adresse wäre Verwechslung) | — |
| F2 | langsamer Körper | A0, MI | `DELETE` mit `Content-Length: 10 MB`, Körper tröpfelt (1 Byte/s) | Antwort (401 bzw. 200) kommt ohne auf den Körper zu warten (< 1 s); Verbindung wird danach geschlossen, kein Worker bleibt über die Mindestrate hinaus gebunden | L2 roh | Sollte (Verfügbarkeit; gleiche Klasse wie `PUT …/archivierung`) | — |
| F3 | Titel nie im Protokoll | MI, TK | Board mit Titel „Markenwort-7Q“: Löschen, Abweisung (403, 404), Löschfolgen | Protokolldatei **und** Konsole auf Debug: `board.geloescht boardId karten nurHier` bzw. `board.loeschen-abgewiesen grund`; „Markenwort-7Q“ nirgends; Positivkontrolle: gezielt geloggte Marke wird gefunden | L1 Protokoll | Muss (Kriterium) | — |
| F4 | 404 im Protokoll ohne Id | AB, MI | Abweisung 404 auf gelöschtes und unbekanntes Board | Protokollzeilen beider Fälle gleich (kein `boardId` bei 404, wie Archivierung) | L1 Protokoll | Sollte | trägt (Muster Archivierung) |
| F5 | Titel als Text | MI | Board-Titel `<img src=x onerror="window.__x=1">` in Maske, Hinweis, Archivzeile | Text, `window.__x` undefiniert | Browser | Muss (Kriterium) | — |

## G — Oberfläche ist keine Grenze

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| G1 | Bestätigung nur im Browser | MI | `DELETE` ohne vorheriges `…/loeschfolgen`, ohne eingetippte Adresse | 200 (die API verlangt keine Bestätigung — ADR-0071, benannte Schwäche); Test hält das ausdrücklich fest, damit niemand die Eingabe für eine Kontrolle hält | L2 | Sollte (Dokumentation der Grenze) | — |
| G2 | Gefahrenzone fehlt ⇒ Server trotzdem dicht | TK, JB | Gefahrenzone/„Löschen …“ fehlen (Kriterium F0062) **und** der direkte `DELETE` derselben Personen ⇒ A5/A6 | beides: Zone fehlt, Server weist ab | Browser + L2 | Muss | — |
| G3 | Maske sendet den Slug des Boards, nicht die Eingabe | MI | Maske für „Altsystem“; Eingabe `altsystem`; der Fake prüft die Adresse des `DELETE` | Pfad = Slug des Boards der Maske (aus dem Stand, nicht aus dem Eingabefeld); Eingabe `bau` lässt nie „Bau“ löschen | Browser | Muss (falsches Board gelöscht) | — |

## Nicht abgedeckt (bewusst)

- **Zeitmessung als Orakel** (404 gelöscht gegen 404 unbekannt): nur mit zufälliger Reihenfolge, vielen Wiederholungen und Kontrollpaar wertbar; auf einem Rechner unter Last wertlos. Die Abfragen unterscheiden sich um einen Filter in derselben Zeile.
- **L3** (Proxy/Webserver): keiner im Projekt.
- **Historie lesen**: es gibt heute keinen Leseweg für `AufgabeEreignis`; ein künftiger (I0043 u. a.) muss `aufgabe.board-entfernt` und `board.geloescht` (`AlterWert` mit Titel und Slug) nach der Sichtbarkeit des Lesers filtern — Hinweis an den architekten, keine Zeile hier.
- **Sicht der Anleger und Zuständigen auf Aufgaben ohne Board**: I0128 (C1 prüft nur, dass sich heute nichts ausweitet).
- **Inhalt des gelöschten Boards bleibt in der Datenbank** (Titel, Info, Spaltennamen, Kommentare): Löschkonzept, Frage an den Auftraggeber (ADR-0071).
- **Zurückholen durch den Betreiber per SQL**: kein Weg der Anwendung.
- **Ratenbegrenzung**: I0047.

## Entscheidungen offen (Empfehlung gilt bis zur Antwort)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Schlussrahmen beim Löschen: eigener Grund (`{"grund":"geloescht"}`) oder wie beim Archivieren (`{}`)? | **wie Archivieren, `{}`** | der Zuhörer hatte Zugriff, ein Grund verrät nichts Geheimes — aber ein gleicher Rahmen hält die Oberfläche einfach („Board nicht gefunden“ in beiden Fällen) und vermeidet einen weiteren Zweig im Strom |
| E2 | Inhalt des Weckrufs an ein Rest-Board: Liste der betroffenen Aufgaben oder nur `id, art, board, zeit`? | **ohne Liste**, `board` = das Rest-Board, `art` neu (z. B. `board.platz-entfernt`) | kein Bezug auf das gelöschte Board (E4), konstante Größe auch bei 10 000 Plätzen (E5); das offene Aufgabenfenster lädt „weitere Boards“ seiner eigenen Aufgabe nach |
| E3 | 409 beim Anlegen mit der Adresse eines gelöschten Boards | **bleibt** (Kriterium), byte-gleich zu jeder anderen belegten Adresse (B10) | der globale Namensraum der Slugs ist schon heute ein Orakel für unsichtbare Boards; das Löschen darf keine neue Unterscheidung hinzufügen |
| E4 | `slug#nr` eines gelöschten Boards für Nicht-Superadmins | **404 wie nie vergeben** (C1) | Verweise von Agenten und Branch-Namen bleiben eindeutig (Kreis besteht), lesen aber nichts ohne Sichtrecht |

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau)

- `.AuchMitKey()` an `DELETE` oder `…/loeschfolgen` ⇒ A2 · Zugangsprüfung im Interactor entfernt ⇒ A3
- Existenzprüfung nach der Rechteprüfung (Recht vor 404) ⇒ A4/A5 · Archiv-Zweig von „verborgen“ entfernt ⇒ A5 (403 statt 404)
- Recht vor der Sperre gelesen statt darunter ⇒ A11 · Sperre ohne `UPDLOCK` ⇒ D1/D2 · `IstGeloescht` in der Sperre nicht geprüft ⇒ D1/D6 (zweites Ereignis)
- `GeloeschtAm IS NULL` in einer Wächter-Ausnahme entfernt ⇒ B7 · Lesung von `dbo.Platz` ohne Join, Filter am Alias von `dbo.Benutzer` ⇒ B8
- Abtastliste fest statt aus der API-Beschreibung ⇒ B2 (neuer Probeweg)
- Anlegen ohne Aktivfilter am Anlageort ⇒ D3 · Duplizieren ohne Aktivfilter ⇒ D4
- Weckruf vor dem Commit ⇒ D8/E1 · `board.geloescht` nicht in `VerlangtSichtbarkeitspruefung` ⇒ E1 · `titel` in der Strommeldung ⇒ E3 · Slug von „Altsystem“ im Rest-Board-Rahmen ⇒ E4 · Weckruf je Aufgabe ⇒ E5
- Körper gelesen (`ReadFromJsonAsync`) ⇒ F1 · Titel im Protokoll ⇒ F3
- Maske sendet die Eingabe statt des Slugs ⇒ G3
