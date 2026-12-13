# Angriffsmatrix I0078 — Anwendungen binden (`PUT|DELETE /api/boards/{slug}/anwendungen/{kuerzel}`, Feld `anwendungen` in `GET /api/boards/{slug}`, `DELETE /api/anwendungen/{kuerzel}` mit neuem Ausgang `anwendung.gebunden`, Kopierschritt beim Duplizieren)

**Karte**: #78 · **Anforderung**: [R00132](../../Anforderungen/R00132-anwendungen-binden.md) (US-1–US-5, Kriterien F0089–F0092) · **Grundlage**: ADR-0083, A00135, A00136, PO-Entscheidungen #78 (1) mehrere Anwendungen je Board und (2) aktive und archivierte Boards halten fest, gelöschte nicht, ADR-0064 (Zugangsgrenzen), ADR-0066 (Kopieren, Wächter `Boardteile`), ADR-0073 (Fehlerform), ADR-0078/0082 (`Boardeinstellungszugang`, Abweisungsfolge), ADR-0079/A00129 (Punktsegmentsperre), A00130 (Pfadwerte), X00013 (fremder Text), Angriffsmatrizen I0077 (Klassen des Boards, gleiche Bauart), I0075 (Spaltenzugang, Sperrfolge), I0084/I0086 (Duplizieren, gelöscht = unbekannt), I0108 (Sperre der Anwendung beim Setzen der Herkunft), I0201 (Kürzelwechsel)
**Stand**: `karte/78` @ `25df996a` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 78-security-reviewer-1 (2026-12-12)
**Zweck**: Abnahme für den Bau von F0089–F0092 (B1282–B1296). Jede Zeile ist ein Test, den der entwickler zuerst baut (Ebene als Vorschlag). **Muss** = Sicherheitsverletzung (Zugriffsgrenze umgangen, Eingabe von außen richtet Schaden an, Geheimnis offen) oder Nutzerschaden (Datenverlust, falscher Stand, Programm nicht mehr bedienbar, Absturz); **Sollte** hält nichts auf und wird keine Karte (Projektschwelle, Betreiber 2026-11-15/2026-12-06).

## Schutzziele

1. **Nur wer darf, ändert die Bindungen eines Boards**: Administrator des Boards oder Superadmin, **nur mit Sitzung**; jeder Key bekommt 403 vor allem anderen (Agenten ändern keine Board-Einstellungen, Vision Zielbild 2, I0046). Jede Abweisung und jede unveränderte Handlung lässt **alle** Tabellen zeilengleich und weckt niemanden.
2. **Kein Orakel über fremde Boards und das Register**: Wer ein Board nicht sehen darf (kein Recht, archiviert, gelöscht, erfunden), erfährt weder Bindungen noch deren Fehlen; alle diese Fälle antworten **byte-gleich** 404. Das Lesen der Register-Anwendungen (`GET /api/anwendungen`, auch mit Key) trägt **nie** eine Bindung, Zahl oder Boardangabe; Zahl und Art der haltenden Boards erfährt nur der Superadmin, nur im 409 des Entfernens, nur als zwei ganze Zahlen (nie Slug, Titel, Kürzel von Boards).
3. **Bindung verweist auf die Identität, nicht auf Text**: nie eine Zeile ohne Anwendung (Fremdschlüssel ohne Kaskade), nie eine Bindung auf eine entfernte Anwendung, auch nicht über Duplizieren oder Wettlauf; ein Kürzelwechsel (I0201) lässt Bindungszeilen byte-gleich und der Kopf zeigt das neue Kürzel.
4. **Eine Wahrheit „gebunden“**: Boardlesen, Kopf, Reiter, Kopie und Zählen beim Entfernen lesen **dieselbe** Tabelle; ein archiviertes Board hält fest, ein gelöschtes nie (Szenario „Entfernen gelingt, Bindungen des gelöschten Boards entfallen“).
5. **Pfad ist die einzige Adresse**: Board nur aus `{slug}`, Anwendung nur aus `{kuerzel}`; der Kürzelwert kann nie einen anderen Weg adressieren (`..`, kodierte Punkte, Schrägstrich) — der Weg `DELETE /api/boards/{slug}/anwendungen/..` liegt **eine Normalisierung** neben `DELETE /api/boards/{slug}` (Board löschen).
6. **Fremdtext bleibt Text**: Name der Anwendung (bis 60 Codepunkte, vom Superadmin gepflegt, aber später im Kopf jedes Sehenden) erscheint in Kopf, Reiter, Registermeldung und Verlauf nur als Text; Repository-Text, `klonAdresse`, Remotes erscheinen **nirgends** neben der Bindung; der Strom trägt weder Name noch Kürzel noch Id der Anwendung.
7. **Kein Weg sperrt den Betrieb**: Binden, Lösen, Entfernen und Duplizieren verklemmen sich nie (Sperrfolge Boardzeile → Anwendung → Bindungszeile, ADR-0083 E5); kein Weg hält eine Sperre, während er auf einen Körper wartet; kein Wettlauf endet in 500.

## Akteure, Daten, Linien

Daten wie R00132: Register `gw` „gitreviewA“, `kd` „kanbanD“, `tr` „transcriptreviewA“, **`mk` mit Name `<b>x</b>`** und `lg` mit 60-Zeichen-Name; Boards „Entwicklung“ (aktiv), „Altprojekt“ (archiviert), „Weg“ (gelöscht), „Betrieb“ (aktiv, ungebunden), **„Geheim“** (nur `mi` sieht es; an `gw` gebunden, damit jede Abweisung gegen eine **echte** Bindung probiert wird).

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| MI | `mi`, Administratorin von „Entwicklung“, „Betrieb“, „Geheim“, Sitzung (Kontrolle) |
| MK | Key von `mi`, mit und ohne Cookie daneben |
| MA | Administrator nur von „Betrieb“ (fremd auf „Entwicklung“ und „Geheim“) |
| TK | `tk`, bearbeiten auf „Entwicklung“ und „Betrieb“, **kein** Recht auf „Geheim“; TKK = Key von `tk` |
| JB | `jb`, eingeladen auf „Entwicklung“ |
| AB | `ab`, kein Recht |
| SA / SAK | Superadmin ohne eigenes Recht (Sitzung) bzw. sein Key |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |

**L1** Interactor/Repository gegen SQL Server (RCSI an, wie die Instanz) mit Uhr, aufzeichnendem Verteiler und Haken zwischen Schritten. **L2** echtes Programm über den API-Treiber (rohe Köpfe, **rohe Pfade ohne Normalisierung** — `curl --path-as-is` bzw. Socket —, roher SSE-Leser). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Referenz 404** = Antwort desselben Weges und Akteurs mit Slug `gibt-es-nicht`: Status, `Content-Type`, Rumpf, alle Köpfe außer `Date` byte-gleich.
**Zeilen gleich** (bei jeder Abweisung und jeder unveränderten Handlung mitprüfen): Zahl der Zeilen **aller** Tabellen (Zählung über `sys.tables`), `dbo.BoardAnwendung` byte-gleich (inkl. `GebundenAm`, `GebundenVonBenutzerId`), `dbo.BoardEreignis` nicht gewachsen, `dbo.Anwendung` und `dbo.Anwendungskuerzelregister` unverändert, kein Weckruf im aufzeichnenden Verteiler.

## Spalte „heute“

Weg, Tabelle, Lesestelle, `anwendungen` im Boardlesen und der Ausgang `Gebunden` fehlen: „heute“ ist für jede Zeile mit Wirkung trivial rot und **nicht geprobt** (Auftrag: kein Build). **trägt** = Bestand trägt nach Code und bleibt als Regression: `Anmeldepflicht` (Key auf Weg ohne `.AuchMitKey()` ⇒ 403 `anmeldung.sitzung-erforderlich` in der Middleware, vor Pfad und Board), `Herkunftspruefung` (fremder `Origin`/`Sec-Fetch-Site` ⇒ 403 `herkunft.unzulaessig`), Punktsegmentsperre (`pfad.ungueltig` auf dem Rohziel, A00129), `Anwendungskuerzel` (`\A[a-z0-9]{1,8}\z`), `DELETE /api/anwendungen/{kuerzel}` (Superadmin, ohne `.AuchMitKey()`, 409 `anwendung.verwendet` mit `aufgaben`), `Anwendungsabfrage` (nur aktuelles Kürzel; abgelöstes ist „nicht registriert“, I0201 A1), `Jsonanfrage.LiesBegrenztAsync`.

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen messen)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Binden | MI | `PUT /api/boards/entwicklung/anwendungen/kd`, Cookie, eigener `Origin`, kein Körper | 200 `{anwendungen:[{kuerzel:"kd",name:"kanbanD"}]}`; 1 Zeile in `BoardAnwendung`; 1 Ereignis `board.anwendung-gebunden` (`anwendungId`, nie Kürzel); 1 Weckruf | L2 | rot (Weg fehlt) |
| K2 | Superadmin ohne Recht | SA | wie K1 auf „Betrieb“; `DELETE …/kd` auf „Entwicklung“ nach Bindung | 200 bzw. 204 mit Wirkung | L2 | rot |
| K3 | Lösen | MI | `DELETE /api/boards/entwicklung/anwendungen/kd` | 204, Körper leer; Zeile weg; 1 Ereignis `board.anwendung-geloest`; 1 Weckruf | L2 | rot |
| K4 | Lesen | JB, MK | `GET /api/boards/entwicklung` (JB: Cookie; MK: Key von `mi`) | `anwendungen` = `[{kuerzel,name}]` nach Kürzel, **genau zwei Felder**; ungebundenes „Betrieb“: `[]` | L2 | rot (Feld fehlt) |
| K5 | Entfernen ohne Bindung | SA | `DELETE /api/anwendungen/tr` (nie gebunden, nie Herkunft) | 204 (Bestand); Bindungen gelöschter Boards zu `tr` entfallen | L2 | trägt |
| K6 | Referenz 404 aufnehmen | je Akteur | jeder neue Weg und `GET /api/boards/{slug}` mit Slug `gibt-es-nicht` | Referenz je Weg und Akteur gespeichert | L2 | — |

## A — Zugang: Ausweis, Herkunft, Recht (Folge 401 → 403 Sitzung → 400 Pfad → 404 Board → 403 Recht → 400 Körper → 400 Register)

Jede Zeile gilt für **beide** Wege (`PUT`, `DELETE`); nach jeder Abweisung „Zeilen gleich“.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | ohne Ausweis | A0 | kein Cookie/`Authorization`; abgelaufenes, abgemeldetes, erfundenes Cookie | 401 `anmeldung.erforderlich` byte-gleich über alle Varianten, auch für Slug `gibt-es-nicht`, Kürzel `..`, Kürzel `xx` | L2 | Muss | trägt (Middleware) |
| A2 | Key statt Sitzung | MK, SAK, TKK | Key von `mi` (Administratorin!); Key **plus** gültiges Cookie; Key des Superadmins; auch für Slug `gibt-es-nicht`, `archiv`, „Weg“, „Geheim“, Kürzel `..`/`KD`/`xx`, 3-KiB-Körper | 403 `anmeldung.sitzung-erforderlich` byte-gleich, **vor** Pfad, Board, Körper; keine Bindung entsteht | L2 | **Muss** (Agenten ändern keine Einstellungen) | trägt, sobald beide Wege **ohne** `.AuchMitKey()` gebildet sind |
| A3 | Key bis in den Interactor | MK | `AnwendungBinden`/`AnwendungLoesen` direkt mit `Zugangsart.Key` | Abweisung `SitzungErforderlich` (`OhneSitzung`), keine Abfrage auf `dbo.Board` oder `dbo.Anwendung` (Tiefenverteidigung) | L1 | Sollte | — |
| A4 | Abtastung der Zugangsgrenze | — | Abtastung A00063 über die API-Beschreibung | beide neuen Wege `zugangsgrenze=sitzung`, das Lesen `GET /api/boards/{slug}` unverändert `sitzung+key`; Mutant `.AuchMitKey()` an einem Weg ⇒ rot | L2 | Muss (Pre-Mortem ADR-0083) | — |
| A5 | kein Sichtrecht = unbekannt | AB, TK, MA (auf „Geheim“) | beide Wege auf „Geheim“ (an `gw` gebunden), mit registriertem (`gw`), nicht registriertem (`xx`) und ungültig geformtem **aber nach A00130 gültigem** Kürzel (`zz`), mit und ohne Körper | 404 `board.nicht-gefunden` = Referenz 404, unabhängig von Kürzel und Körper (**nie** 403, nie `bindung.anwendung-unbekannt`); `gw` bleibt gebunden | L2 | **Muss** (Existenzorakel: ein 400 `bindung.anwendung-unbekannt` für `xx` gegen 404 für `gw` verriete die Bindung) | rot |
| A6 | archiviert oder gelöscht | MI, TK, SA | „Altprojekt“, „Weg“ (beide mit Bindung an `kd`/`gw`) | 404 = Referenz 404 für **jeden**, auch Administratorin und Superadmin; Bindungszeilen unverändert; nie 403/409 | L2 | **Muss** | rot |
| A7 | sichtbar, nicht Administrator | TK, JB | beide Wege auf „Entwicklung“ mit `kd` (gebunden), `gw` (nicht gebunden), `xx` (unbekannt), Körper leer/3 KiB/kaputt, falscher Inhaltstyp | 403 `recht.fehlt` byte-gleich über alle Varianten (Recht vor Körper und Register); kein Hinweis darauf, ob die Anwendung existiert oder gebunden ist | L2 | **Muss** | rot |
| A8 | Superadmin ohne Boardrecht | SA | beide Wege auf „Entwicklung“, „Betrieb“, „Geheim“ | wie MI (K2), Zeile `GebundenVonBenutzerId` = Superadmin | L2 | Muss (Kriterium) | rot |
| A9 | fremde Herkunft (CSRF) | X | Cookie von `mi` und `Origin: https://boese.example`; `Origin: null`; ohne `Origin` mit `Sec-Fetch-Site: cross-site`/`same-site`; `<form method=POST>`-Ersatz: `POST …/anwendungen/kd` mit `_method=PUT` | 403 `herkunft.unzulaessig` bzw. 404/405 (kein Override), Zeilen gleich; Gegenprobe ohne `Origin` und ohne `Sec-Fetch-Site` wirkt | L2 | **Muss** (seitenübergreifendes Binden/Lösen mit der Sitzung des Opfers) | trägt (Middleware) |
| A10 | Methode überschreiben | X, TK | `POST …/anwendungen/kd` mit `X-HTTP-Method-Override: DELETE`; `?_method=DELETE`; `GET`/`HEAD`/`OPTIONS`/`PATCH` auf beiden Pfaden; `PUT` auf `…/anwendungen` (ohne Kürzel) | nie Wirkung (404/405) | L2 | Sollte | trägt (kein Override im Projekt) |
| A11 | Recht entzogen im Fenster | MI→TK | Haken nach der Anmeldepflicht, vor der Sperre der Boardzeile: `mi` herabgestuft bzw. entzogen | 403 bzw. 404, keine Wirkung (Recht unter der Sperre erneut gelesen) | L1 Haken | Muss | — |
| A12 | Board archiviert im Fenster | MI | Haken vor der Sperre: Board wird archiviert/gelöscht | 404, keine Bindung (Boardzustand unter der Sperre erneut gelesen) | L1 Haken | Muss (Kriterium „archiviert hält nur, was vorher war“) | — |
| A13 | Passwortpflicht | MI mit `MussPasswortAendern` | beide Wege | 403 der Passwortpflicht, Zeilen gleich | L2 | Sollte | trägt (Middleware) |
| A14 | Folge der Abweisungen | TK, MI | TK: nichtleerer Körper **und** unbekanntes Kürzel; MI: nichtleerer Körper **und** unbekanntes Kürzel; MI: ungültig geformtes Kürzel **und** nichtleerer Körper | TK 403 (nicht 400); MI 400 `anfrage.ungueltig` (Körper) **vor** 400 `bindung.anwendung-unbekannt`; ungültige Form `anwendung.kuerzel-ungueltig` **vor** jeder Abfrage | L2 | Sollte (Gleichlauf, kein Orakel) | — |
| A15 | Superadmin ändert nichts Fremdes | SA | K1/K2 auf „Entwicklung“ | nur `BoardAnwendung` von „Entwicklung“ und dessen Ereignis ändern sich; `dbo.Anwendung`, andere Boards, Rechte unverändert | L1 | Muss | — |
| A16 | `DELETE /api/anwendungen/{kuerzel}` nur Superadmin | MI, TK, MK, SAK, A0 | MI (Administratorin eines gebundenen Boards): `DELETE /api/anwendungen/kd`; Keys; ohne Ausweis | MI/TK 403 `recht.fehlt` **vor** Zählen, byte-gleich mit und ohne Bindung (**keine** Zahl, kein `boards`); MK/SAK 403 `anmeldung.sitzung-erforderlich`; A0 401; Bindungen und Register unverändert | L2 | **Muss** (Zahl der haltenden Boards ist Auskunft über fremde Boards) | trägt (Pflegerecht), Gleichlauf nach dem Umbau zu prüfen |

## B — Pfad `{slug}` und `{kuerzel}` (die Klasse der Pfadwerte)

Der neue Pfadwert trägt Benutzereingabe unter dem Elternpfad `DELETE /api/boards/{slug}` (**Board löschen**) und `DELETE /api/boards/{slug}/…`. Wird `..` normalisiert, **adressiert die Anfrage einen anderen Weg**. L2 **roh** (kein Clientcode normalisiert vorab).

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Punktsegmente | MI | `DELETE /api/boards/entwicklung/anwendungen/..`, `PUT …/anwendungen/..`, `…/anwendungen/.`, `%2e%2e`, `%2E%2E`, `.%2e`, `%252e%252e`, `/anwendungen/../spalten/5`, `/anwendungen/..%2f..%2f`, `/anwendungen/kd/..` | **nie** wirkt ein anderer Weg: „Entwicklung“ bleibt (`GeloeschtAm` NULL, `dbo.Spalte` gleich, `BoardAnwendung` gleich); Antwort 400 `pfad.ungueltig` (Sperre am Rand, A00129) oder 400 `anwendung.kuerzel-ungueltig` — nie 204 | L2 roh | **Muss** (Datenverlust durch Pfadnormalisierung) | rot (Weg fehlt); Sperre trägt |
| B2 | Pfadwert-Wächter | — | Allquantor-Test A00130 über die Tabelle aller Pfadwertregeln; `{kuerzel}` unter `/api/boards/{slug}/anwendungen` als neue Zeile; Kandidaten `.`, `..`, `...`, `%2e`, `.a`, `a.`, `a.b` | jede Regel lehnt jeden ab; Routentest: ein `{param}` ohne Eintrag ⇒ rot; Mutant Regel auf `[a-z0-9.]` ⇒ rot | L1 | Muss (A00130, Rückschrittsschutz) | rot (Zeile fehlt) |
| B3 | Form des Kürzels | MI, AB, A0 | `KD`, `Kd`, `neun12345` (9), leer (`…/anwendungen/`), `kd%20`, `kd%0A`, `kd%00`, `k%C3%B6`, `ｋｄ` (Vollbreite), `kd/`, `kd%2fx`, `kd;x`, `%6bd` (= `kd`), `%256bd` (literal), `x-y` | ungültig ⇒ 400 `anwendung.kuerzel-ungueltig` **vor jeder Abfrage**, identisch für Board `gibt-es-nicht`, „Geheim“ und AB (kein Board-404 davor, keine Auskunft); `%6bd` = `kd` ⇒ behandelt wie `kd`; Kürzel mit Leerzeichen/Zeilenumbruch am Ende wird nie als `kd` erkannt (`$` vs `\z`, BIN2-/Auffüll-Falle von `CONVERT(VARCHAR(8))`) | L2 | Muss („nie eine andere Anwendung, nie 500“) | trägt für die Form (`Anwendungskuerzel`); Weg fehlt |
| B4 | gültig geformt, nicht registriert | MI | `PUT …/anwendungen/xx` und `DELETE …/anwendungen/xx` | 400 `bindung.anwendung-unbekannt`, **auch für `DELETE`** (nicht stilles 204, nicht 404 `anwendung.unbekannt`); Zeilen gleich | L2 | Muss (Kriterium; ein stilles 204 verwischt Tippfehler) | rot |
| B5 | abgelöstes Kürzel | MI, SA | `kd` → `kx` (I0201), danach `PUT …/anwendungen/kd`; `PUT …/anwendungen/kx` | `kd`: 400 `bindung.anwendung-unbekannt` (abgelöst ist nicht registriert, **nie** die Anwendung unter dem alten Kürzel); `kx`: Wirkung; auch `DELETE …/kd` ⇒ 400 | L2 | Muss (Verweis per Identität, Auflösung nur über das aktuelle Kürzel) | rot |
| B6 | Slug-Varianten | MI, TK | `/api/boards/ENTWICKLUNG/…`, Schrägstrich am Ende, `//api/…`, `%65ntwicklung`, `entwicklung%00` | dasselbe Board mit derselben Rechteprüfung oder 404 = Referenz 404; Antwort je Variante gleich der von `PUT …/titel` | L2 | Sollte | — |
| B7 | Anwendung eines anderen Boards im Pfad | MI | `PUT|DELETE /api/boards/entwicklung/anwendungen/gw` während nur „Geheim“ an `gw` gebunden ist | `PUT`: 200, bindet **nur** „Entwicklung“, „Geheim“ unverändert; `DELETE`: 204 unverändert (nicht gebunden), „Geheim“ **unverändert** (kein Lösen auf anderem Board) | L2 | **Muss** (Klasse gehört zum Board im Pfad) | rot |
| B8 | Id/Slug im Körper statt im Pfad | MI | `PUT …/anwendungen/kd` mit Körper `{"boardId":{Geheim},"slug":"geheim","anwendungId":1}` bzw. `DELETE` mit Körper | 400 `anfrage.ungueltig` (Körper nicht leer), nichts geschrieben; „Geheim“ unverändert | L2 | Muss (Massenzuweisung) | rot |

## C — Körper, Übertragung, Verfügbarkeit

Beide Wege nehmen **keinen** Körper. Der Körper wird weder gelesen noch gewartet, solange eine Sperre (Boardzeile, Anwendung) gehalten wird.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | leerer Körper ist leer | MI | `Content-Length: 0`; kein `Content-Length`; `Content-Type: application/json` ohne Körper; `Transfer-Encoding: chunked` mit Endchunk `0` | wirkt wie K1/K3; kein 415 für den leeren Körper | L2 roh | Muss (Kontrolle: sonst sperrt jeder Client mit Standardkopf) | — |
| C2 | nicht leerer Körper | MI | 1 Byte (`x`), `{}`, 3 KiB, `null` per `Content-Length` und per `chunked` | 400 `anfrage.ungueltig`, Zeilen gleich, **kein Puffer > 1 Byte** gelesen | L2 roh | Muss (Kriterium: kein Körper) | — |
| C3 | Körper tröpfelt, Sperre frei | MI, MI2 | MI öffnet `PUT …/anwendungen/kd` mit `Content-Length: 1000000` und sendet 1 Byte/s (nie ganz); parallel ein zweiter Administrator desselben Boards `PUT …/titel`, und der Superadmin `POST /api/anwendungen` sowie `DELETE /api/anwendungen/tr` und `PUT …/anwendungen/gw` auf **anderem** Board | alle drei antworten ohne Wartezeit (< Testschranke, grob); mit Haken: **zu keinem Zeitpunkt hält der trödelnde Aufruf eine Sperre** (Zugangsprüfung ohne Sperre; Körperprüfung nach erstem Rechtelesen und **vor** der Sperre der Boardzeile; Recht unter der Sperre erneut); der trödelnde Aufruf endet mit 408 bzw. 400 nach Mindestrate; Mutant „Körper nach der Sperre geprüft“ ⇒ rot | L1 Haken + L2 roh | **Muss** (Programm nicht mehr bedienbar: ein Administrator hält mit Körper-Tröpfeln die Registersperre und alle Boardzeilen-Schreiber) | — |
| C4 | `Content-Length` gelogen | A0, TK, MI | `Content-Length: 10000000` ohne Körper; `Content-Length` widersprüchlich doppelt | A0/TK: 401/403 sofort ohne Lesen, `Connection: close`; MI: 400 sofort; nie 500 | L2 roh | Sollte (Verfügbarkeit, Muster Boardtitel) | trägt nach Code |
| C5 | Inhaltstyp | MI | `application/json`, `text/plain`, `multipart/form-data`, `application/x-www-form-urlencoded`, fehlend — jeweils **ohne** Körper | alle wirken gleich (kein Körper erwartet); kein 415 | L2 | Sollte (Formular-CSRF ist an A9 gescheitert) | — |
| C6 | Wirkung der Form auf Folgezustand | MI | 400/403/404 auf jedem Weg | `BoardAnwendung`, `BoardEreignis`, `Anwendung` byte-gleich; `MAX(Id)` von `dbo.BoardEreignis` nicht gewachsen | L1 | Muss | — |

## D — Lesen: `anwendungen` in `GET /api/boards/{slug}` (kein Orakel, kein Repository-Text)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | genau zwei Felder, nie Repository | JB, TK, MI, MK | „Entwicklung“ an `kd` und `gw`; `kd` mit Repository-Text `ssh://host/geheim`, Zuordnung zu einem Remote (`klonAdresse`) | `anwendungen` = `[{kuerzel,name},{kuerzel,name}]` **ausschließlich**; Rohrumpf enthält weder `ssh://host/geheim`, `repository`, `klonAdresse`, `remotes` noch `id`/`anwendungId`/`gebundenAm`/`gebundenVon…`; Allquantor über alle Boardantworten: Schlüsselmenge je Eintrag genau {kuerzel,name} | L2 | **Muss** (Repository-Text ist ab Key-Leser für Agenten bewusst offen nur über `GET /api/anwendungen`; hier nie) | rot |
| D2 | Key sieht dasselbe wie der Benutzer | MK, TKK | `GET /api/boards/entwicklung` mit Key | gleiche `anwendungen` wie mit Sitzung; **ohne** Repository-Text; für „Geheim“ mit `tkk`: 404 = Referenz 404 | L2 | Muss | rot |
| D3 | Leser sieht nur Boards, die er sehen darf | TK, AB, A0 | `GET /api/boards/geheim` (TK, AB); Boardliste, Übersicht (A00131), Suche | 404 = Referenz 404; **kein** Feld `anwendungen` in Boardliste/Übersicht/Suche/Aufgabenfenster irgendwo (kein neues Feld ohne eigene Matrix) | L2 | **Muss** (Bindung eines unsichtbaren Boards) | trägt (Sicht); Feld fehlt |
| D4 | Reihenfolge und Vollständigkeit | JB | 0, 1, 2, 10 Bindungen; Kürzel `a1`, `A1`-ähnlich nicht möglich, `b`, `a10`, `a2` | nach Kürzel **binär** (`a1`, `a10`, `a2`, `b`); 0 ⇒ `[]` (nie `null`, nie fehlend); ungebundenes „Betrieb“ bei einem Register mit einer Anwendung ⇒ `[]` | L2 + L1 | Muss (Kriterium) | rot |
| D5 | Eine Abfrage | JB | Zählprobe: Boardlesen mit 0, 1, 10 Bindungen | gleiche Zahl Datenbankanweisungen für `anwendungen` (1) | L1 | Sollte (NFA) | — |
| D6 | Eine Wahrheit, vier Leser | MI, JB | Abtastung über alle Boards ({ungebunden, 1, 2, archiviert, gelöscht}): Boardantwort, Kopf (Oberfläche), Reiter, Kopie (`BindungenKopierenAsync` liest dieselbe Tabelle), Zählen beim Entfernen | je Board gleiche Menge `{AnwendungId}`; Mutant „Zählen/Kopie über anderes Kriterium (`GeloeschtAm` nicht ausgeschlossen, Kürzeltext)“ ⇒ rot | L1 | Muss (falscher Stand) | — |
| D7 | gelöschtes Board erbt nichts | MI | „Weg“ mit Bindung an `kd` löschen; neues Board mit **gleichem** Titel/Slug anlegen (I0086) | das neue Board nennt **keine** Anwendung; `BoardAnwendung`-Zeile des alten Boards bleibt unwirksam (andere `BoardId`) | L2 | **Muss** (Erbschaft über Slug) | — |
| D8 | Kürzel nur aus Identität | JB | `kd` → `kx` (I0201), danach `GET /api/boards/entwicklung` | `kx` „kanbanD“; `BoardAnwendung`-Zeilen **byte-gleich** vor und nach dem Wechsel; Verlauf von „Entwicklung“ nicht gewachsen; Mutant „Bindung als Kürzeltext“ ⇒ rot | L1 + L2 | Muss (Kriterium) | — |
| D9 | `GET` ändert nichts | JB | Boardlesen 100-mal | keine Ereignisse, keine Weckrufe, keine Schreibzugriffe auf `BoardAnwendung` | L1 | Sollte | — |

## E — Entfernen aus dem Register (`DELETE /api/anwendungen/{kuerzel}`, Ausgang `anwendung.gebunden`)

Bestand: nur Superadmin, nur Sitzung, nach Zählung der Herkünfte (`anwendung.verwendet`); neu: danach Zählung der Bindungen (aktive und archivierte Boards getrennt; gelöschte halten nicht fest).

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | 409 mit zwei Zahlen | SA | `kd` an „Entwicklung“ (aktiv), „Altprojekt“ (archiviert), „Weg“ (gelöscht) | 409 `{"fehler":"anwendung.gebunden","boards":1,"archiviert":1}` **genau diese drei Felder** (kein Slug, kein Titel, keine Liste, kein `aufgaben`); `kd` bleibt, alle Bindungen bleiben, **auch die des gelöschten Boards** (nichts gelöscht bei Abweisung) | L2 | **Muss** (Kriterium; Zusatzfelder nur in `Zusatzfelder` der Fehlerform A00121) | rot |
| E2 | nur gelöschte halten nicht | SA | `kd` nur an „Weg“ (gelöscht) | 204; `BoardAnwendung`-Zeilen zu `kd` weg (keine verwaisten); `kd` aus dem Register | L2 + L1 | Muss (Kriterium) | rot |
| E3 | Herkunft vor Bindung | SA | `kd` Herkunft einer Aufgabe **und** an „Entwicklung“ gebunden | 409 `anwendung.verwendet` mit `aufgaben` (**ohne** `boards`/`archiviert`); nach Entfernen der Herkunft: 409 `anwendung.gebunden` | L2 | Muss (Kriterium; Vertrag bleibt) | trägt (Teil 1) |
| E4 | Zählung: aktiv ≠ archiviert, beide >0 | SA | 3 aktive, 2 archivierte; nur archivierte (2); nur aktive (3); 0 | Zahlen exakt; Mutante „archivierte nicht gezählt“, „gelöschte gezählt“, „aktive und archivierte vertauscht“ ⇒ rot; 0 ⇒ Entfernen gelingt | L1 | Muss (Kriterium, F0092) | — |
| E5 | Abweisung schreibt nichts | SA | E1, E3 | alle Tabellen zeilengleich; kein Weckruf; keine Protokollzeile mit Kürzel-Mengen (nur `anwendung.abgewiesen grund=…`) | L1 | Muss | — |
| E6 | Nichts außer der Zahl | SA | E1 | die Antwort enthält **weder** Titel noch Slug eines Boards; ein Board, das der Superadmin „nicht sieht“, gibt es nicht (Superadmin sieht jedes), dennoch bleibt die Form Zahlen-only | L2 | Sollte (PO #78: nur Zahlen) | — |
| E7 | zweites Entfernen / unbekannt | SA | `DELETE` zweimal; Kürzel `xx` | 404 `anwendung.unbekannt` (Bestand); ungültige Form 400 `anwendung.kuerzel-ungueltig` | L2 | Sollte (Regression) | trägt |
| E8 | Fremdschlüssel als zweiter Riegel | — | Schematest: (a) `DELETE FROM dbo.Anwendung` für eine gebundene Anwendung; (b) `INSERT` in `BoardAnwendung` für nicht vorhandene `AnwendungId`/`BoardId`; (c) doppelte Zeile `(BoardId, AnwendungId)`; (d) Löschen eines Boards (weich) lässt Zeilen stehen | (a)–(c) von der Datenbank abgewiesen (547/2627), nie Kaskade; (d) kein Verlust | L1 | Muss (Szenario 2 der ADR: nie gebunden an Nichts) | — |
| E9 | 547 wird 409, nie 500 | SA | Haken zwischen Zählen und Löschen: ein Binder fügt die Zeile nach der Zählung ein (Mutant: Binder ohne Sperre der Anwendung) | Entfernen endet mit 409 `anwendung.gebunden` (Ausgang `Gebunden`), nicht 500; keine verwaiste Bindung | L1 Haken | **Muss** (Absturz, falscher Stand) | — |
| E10 | Entfernen löscht Bindungen gelöschter Boards in derselben Transaktion | SA | Haken nach dem Löschen der Bindungen, vor dem Löschen der Anwendung: Fehler (Fehlerinjektion) | Rollback: Bindungen gelöschter Boards **wieder da** oder beide weg, nie Anwendung weg und Bindungen da, nie Bindungen weg und Anwendung da, **wenn der Fehler vor dem Commit kam** (ganz oder gar nicht) | L1 Haken | Muss (falscher Stand) | — |

## F — Duplizieren (Kopie trägt die Bindungen, nie einen halben Zustand)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | Kopie trägt die Einstellung | MI | „Entwicklung“ (`gw`, `kd`) und „Betrieb“ (keine) duplizieren | Kopie 1: genau `gw`, `kd` (gleiche `AnwendungId`, `GebundenVonBenutzerId` = Kopierer, `GebundenAm` neu); Kopie 2: **keine** Zeile; Originale byte-gleich | L2 + L1 | Muss (Kriterium) | rot |
| F2 | Wächter | — | Architekturtest `Boardteile` mit Fixture, in dem `dbo.BoardAnwendung` **nicht leere Zeilen** trägt; Mutanten „Eintrag in `Boardteile` fehlt“, „Kopierschritt ohne `BindungenKopierenAsync`“, „kopiert `BoardId` der Vorlage statt der Kopie“ | rot ohne Eintrag, grün mit; Kopie nennt dieselben Anwendungen wie die Vorlage; `BleibtBeimLoeschenWeil` benannt | L1 | Muss (DoD ADR-0066) | rot |
| F3 | Vorlage nicht sichtbar / archiviert / gelöscht | AB, MI, TK | Duplizieren von „Geheim“ (AB), „Altprojekt“, „Weg“ | wie I0084: 404 = Referenz 404, **keine** Kopie, keine Bindung irgendwo | L2 | Muss (Orakel, keine Auskunft über fremde Bindungen durch eine Kopie) | trägt (Bestand) |
| F4 | Key dupliziert | MK | `POST /api/boards/entwicklung/duplizieren` mit Key | 403 `anmeldung.sitzung-erforderlich` (Bestand), keine Kopie | L2 | Muss (Regression) | trägt |
| F5 | Kopie gibt keinen Zugang zu Fremdem | TK/JB | Eingeladener (sehen genügt, ADR-0066) dupliziert „Entwicklung“ (an `kd`, `gw`) | Kopie nennt `kd`, `gw` (Register ist für jeden Angemeldeten lesbar — keine Ausweitung); Kopierer wird Administrator der Kopie, **nicht** der Vorlage; Vorlage unverändert | L2 | Sollte | — |
| F6 | Wettlauf Lösen ∥ Duplizieren | MI | Haken im Duplizieren nach dem Sperren der Anwendungen; im Lösen nach dem Löschen der Zeile; beide Reihenfolgen, je 50 Läufe | Kopie trägt **ganz** den Stand vor oder **ganz** nach dem Lösen; nie eine Bindung auf eine Anwendung, die die Vorlage nicht (mehr) trug **und** die inzwischen entfernt wurde; **kein 1205** | L1 Haken | **Muss** (falscher Stand, Verklemmung) | — |
| F7 | Wettlauf Entfernen ∥ Duplizieren | MI, SA | Vorlage an `kd`: Haken im Duplizieren nach Sperre/Kopie vor Commit bzw. im Entfernen nach dem Zählen; beide Reihenfolgen | genau eines: Kopie trägt `kd` **und** `kd` ist im Register (Entfernen 409 `anwendung.gebunden`), **oder** Entfernen gelang, weil kein Board gebunden war (dann keine Kopie mit `kd`); nie Kopie mit `kd` und `kd` entfernt; **nie 500/547 an den Nutzer**: ein 547 im Kopieren führt zu Abbruch **ohne** halbe Kopie (Transaktion) mit definierter Antwort | L1 Haken | **Muss** (Kriterium; ADR-0083 Szenario 2) | — |
| F8 | Wettlauf Binden ∥ Duplizieren | MI | Binden von `gw` an die Vorlage ∥ Duplizieren der Vorlage | Kopie trägt Stand vor oder nach dem Binden **ganz** (mit oder ohne `gw`); kein 2627 an `(BoardId, AnwendungId)`; kein 1205 | L1 Haken | Sollte (Kopie ohne `gw` ist rechtmäßig) | — |
| F9 | Kopie in der Mitte der Zeilen: Atomarität | MI | Fehlerinjektion nach dem Kopierschritt der Bindungen (vor Commit) | **keine** Kopie, keine `BoardAnwendung`-Zeile der Kopie (nicht „Kopie ohne Bindungen“) | L1 | Muss (falscher Stand) | — |
| F10 | Duplizieren verbraucht nichts | MI | `mi` dupliziert „Entwicklung“ n-mal | `dbo.Anwendung` unverändert; je Kopie ≤ 50 Bindungen (Registergrenze); Ereignisse der Vorlage nicht in der Kopie | L1 | Sollte | — |

## G — Gleichzeitigkeit: Binden, Lösen, Entfernen, Sperrfolge

Je Reihenfolge über Haken, je 50 Wiederholungen, nie `sleep`. Sperrfolge für alle Schreiber: **Boardzeile → Anwendung (Primärschlüssel, `UPDLOCK, HOLDLOCK, FORCESEEK`) → Bindungszeilen**; das Entfernen nimmt nie die Boardzeile.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| G1 | Binden ∥ Binden, gleiche Anwendung, ein Board | MI, MI2 | `PUT …/kd` zweimal gleichzeitig | beide 200 mit demselben Ergebnis, **eine** Zeile, **ein** Ereignis, **ein** Weckruf; nie 2627/500 | L1 Haken | Muss (Kriterium: zweites Binden ändert nichts) | — |
| G2 | Binden ∥ Lösen, gleiche Anwendung | MI, MI2 | `PUT …/kd` ∥ `DELETE …/kd` | Endzustand eines der beiden, Ereignisse passen zur Reihe der Zustände (`gebunden`→`geloest` oder umgekehrt, kein Ereignis ohne Änderung); kein 500 | L1 Haken | Muss | — |
| G3 | Binden verschiedener Anwendungen | MI, MI2 | `PUT …/kd` ∥ `PUT …/gw` auf einem Board | beide gebunden (Handlungen vertauschen sich); kein Verlust, kein 1205 | L1 Haken | Muss (Kriterium der Entscheidung 2) | — |
| G4 | Binden ∥ Entfernen der Anwendung, beide Haken-Reihenfolgen | MI, SA | Haken im Binder nach dem Auflösen des Kürzels; Haken im Entfernen nach dem Zählen (ADR-0083 „Erster Test“) | genau **eine** Handlung gewinnt: Bindung da **und** `kd` im Register (Entfernen 409), oder `kd` entfernt **und** keine Zeile auf `kd` (Binder 400 `bindung.anwendung-unbekannt`); 0 verwaiste Bindungen; 0 Verklemmungen; **nie 500** | L1 Haken | **Muss** (Kriterium; Szenario 2) | — |
| G5 | Mutant ohne Sperre der Anwendung beim Binder | — | `UPDLOCK` am Primärschlüssel entfernt | G4 rot | L1 Mutant | Muss (ADR-0083 „Durchsetzung“) | — |
| G6 | Binden ∥ Anlegen/Entfernen im Register | MI, SA | Binder hält Primärschlüssel von `kd`; Superadmin legt `zz` an / entfernt `tr` (Registersperre über `dbo.Anwendung`) | **keine Verklemmung (1205)**; Registerhandlung wartet auf die kurze Handlung des Binders, nicht länger; Gegenprobe beider Reihenfolgen | L1 Haken | Muss | — |
| G7 | Binden auf zwei Boards ∥ | MI, MA | `kd` binden an „Entwicklung“ und an „Betrieb“ gleichzeitig | beide Zeilen, beide 200, kein 1205 (zwei Boardzeilen, **eine** Anwendung: Sperre der Anwendung serialisiert, nicht verklemmt); `kd` mit Haken zwischen Auflösen und Einfügen | L1 Haken | Muss | — |
| G8 | Kürzelwechsel ∥ Binden | MI, SA | `kd` → `kx` (I0201) ∥ `PUT …/kd` bzw. `PUT …/kx`, Haken zwischen Pfadprüfung und Auflösen | `kd` nach dem Wechsel: 400 `bindung.anwendung-unbekannt` **oder** gebunden an dieselbe Identität (Auflösung und Sperre in **einer** Transaktion unter dem Primärschlüssel, ADR Entscheidung 3 „Wechsel des Kürzels ist unschädlich“); die Bindung zeigt immer auf die **Identität**, die das Kürzel zur Zeit der Auflösung trug; nie auf eine andere Anwendung; nie 500 | L1 Haken | **Muss** (falsche Anwendung gebunden) | — |
| G9 | Neue Anwendung mit Kürzel, das ein Wettlauf-Gewinner frei machte | SA | `kd` → `kx`; **neue** Anwendung `kd` anlegen (abgelöstes Kürzel bleibt vergeben, I0201); `PUT …/kd` | Anlegen einer neuen Anwendung `kd` ⇒ 409 `anwendung.kuerzel-vergeben` (Bestand, abgelöstes Kürzel bleibt vergeben); `PUT …/kd` ⇒ 400 `bindung.anwendung-unbekannt`; nie bindet `kd` die Anwendung `kx` oder eine neue | L2 | Sollte (Regression I0201) | trägt |
| G10 | Binden ∥ Board archivieren/löschen/zurückholen | MI | Haken im Binder nach der Sperre; im Archivieren/Löschen vor der Sperre | Binder sieht den Zustand **unter** der Sperre (A12): Bindung nur auf einem aktiven Board; bei Archivierung danach bleibt die Zeile (archiviert hält fest); kein Wirkung auf gelöschtes | L1 Haken | Muss | — |
| G11 | Entfernen ∥ Board archivieren/löschen | SA, MI | Haken im Entfernen nach dem Zählen (Join auf `dbo.Board` ohne Sperrhinweis, RCSI); das Board wird danach archiviert bzw. gelöscht | Entfernen entscheidet nach seinem Lesestand: aktiv/archiviert ⇒ 409; ist es gelöscht ⇒ Bindung entfällt mit; **nie** „Anwendung entfernt, Bindung eines aktiven/archivierten Boards bleibt“ (FK 547 ⇒ 409); kein 1205 | L1 Haken | Muss | — |
| G12 | Entfernen ∥ Herkunft setzen | SA, TK | Bestand I0108 E6, jetzt mit Bindung | unverändert: genau eines gewinnt, kein 500 | L1 Haken | Sollte (Regression) | trägt |
| G13 | Sperrfolge als Abtastung | — | Abtastung über alle Pfade, die `dbo.BoardAnwendung`/`dbo.Anwendung`/`dbo.Board` sperren (Binder, Löser, Kopierer, Entferner, Boardlöschen): eine einzige Reihenfolge | Test über alle Pfade, nicht einer; Mutant „Binder nimmt Anwendung vor Boardzeile“ ⇒ Verklemmung provoziert ⇒ rot | L1 | Muss | — |
| G14 | Mutanten der Sperre | — | Boardzeile ohne Sperre; Recht nicht unter der Sperre erneut gelesen; Anwendung nicht gesperrt (G5); `INSERT` ohne `WHERE NOT EXISTS`; `DELETE` mit `WHERE`, das andere Boards trifft; Entfernen zählt gelöschte Boards mit; Entfernen zählt archivierte nicht | je Mutant mindestens eine Zeile aus A11, A12, E4, G1, G4 rot | L1 Mutant | Muss | — |

## H — Fremdtext und Oberfläche (Reiter, Kopf, Register)

Daten: Register mit `mk` Name `<b>x</b>` und Name `"><img src=x onerror="window.__x=1">`, `lg` Name aus 60 Zeichen (Surrogatpaare/Breitzeichen); Repository-Text `javascript:alert(1)`.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| H1 | Name als Text überall | MI, JB, SA | `mk` gebunden; Reiter „Anwendungen“, Kopf der Board-Sicht, Meldung des Registers (409 `anwendung.gebunden`), Ansage in Live-Regionen, `title`, `aria-label` | Text, `window.__x` bleibt undefiniert, kein neues Element (`textContent`, nie `innerHTML`); Ansage trägt den Text, nicht Markup | Browser + Modultest | **Muss** (Eingabe von außen richtet Schaden an: gespeichertes XSS im Kopf **jedes** Sehenden) | rot |
| H2 | Kopf: Chip kein Link | JB | Kopf mit `kd` (Repository-Text `javascript:alert(1)`) | Chip ist `span`/Text, **kein** `<a>`, kein `href`, kein `onclick`; Repository-Text nirgends im DOM | Browser | Muss (Kriterium, Fremdtext) | rot |
| H3 | Kürzel im Kopf als Text | JB | Kürzel aus API (`gw`, `kd`) | `textContent`; Kürzel nie in `class`, `id`, `data-`, Selektoren oder URL-Fragmenten | Modultest | Sollte | — |
| H4 | Seite ohne Recht | TK, JB | „Einrichten“, direkter Aufruf der Adresse des Reiters | Reiter fehlt bzw. „kein Recht“ mit Weg zurück; Server weist trotzdem ab (A7) | Browser + L2 | Muss | — |
| H5 | Seite sendet nie `..` | MI | Kürzel aus Daten (Register ist durch B3 sauber); Fake liefert `..`/`a/b`/`k d` als Kürzel | Client kodiert (`encodeURIComponent`) oder sendet nicht; Server weist trotzdem ab (B1) | Modultest | Sollte | — |
| H6 | Zustand der Antwort, nicht optimistisch | MI | Fake antwortet verzögert, dann 403/404/400 | Haken zeigt den **Stand des Servers**; bei Fehler Meldung in Worten (kein Code, kein Stacktrace, kein Name) und Neuladen; ein zweites Fenster folgt dem Weckruf | Modultest | Sollte (Kriterium) | — |
| H7 | Meldung nennt keine fremden Boards | SA | Registermeldung bei `anwendung.gebunden` | nur die zwei Zahlen und „zuerst zu lösen“; **kein** Boardtitel, kein Slug, kein Name eines Benutzers | Browser | Muss (Orakel/Datenschutz; nur Zahlen, PO #78) | rot |
| H8 | Handy 320 px / 60-Zeichen-Name | JB | Kopf mit 12 Anwendungen | kein Verdecken des Umschalters; voller Name per `title` als Text (nicht als HTML) | Browser | Sollte (Lehre #275, Barrierefreiheit) | — |
| H9 | Eigene Seite, fremde Herkunft | X | `PUT` aus fremder Seite (Cookie des Opfers) | A9 | L2 | Muss | trägt |

## I — Strom, Ereignis, Protokoll

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| I1 | Weckruf ohne Inhalt | MI | K1, K3 mit Anwendung `mk` (Name `Markenwort-7Q`), Kürzel `kd` | roher SSE-Rahmen je Art `board.anwendung-gebunden`/`-geloest`: Felder genau `id, art, board, zeit` (**ohne** Name, Kürzel, `anwendungId`, `von/nach`); „Markenwort-7Q“ und `kd` kommen im Rohstrom nie vor | L2 | **Muss** (Kriterium: Weckruf trägt weder Name noch Kürzel) | rot |
| I2 | abgewiesene und unveränderte Handlung weckt nicht | A0, MK, TK, AB, X, MI | jede Abweisung aus A–C; zweites `PUT`; `DELETE` einer nicht gebundenen Anwendung | kein Rahmen in irgendeinem Strom, nichts im aufzeichnenden Verteiler, **kein Ereignis**, keine Protokollzeile `board.bindung` | L1 + L2 | **Muss** (Kriterium) | — |
| I3 | Strom nur für Sichtberechtigte | TK, AB, A0 | offene Ströme von „Entwicklung“ (TK) und „Geheim“ (AB); `mi` bindet `kd` an „Geheim“ | Rahmen nur im Strom des geänderten Boards und nur für Berechtigte; AB/TK bekommen nichts über „Geheim“; Key liest den Strom nach Bestand (I0046), nie ein Inhalt | L2 | **Muss** | trägt nach Code |
| I4 | Weckruf erst nach dem Commit | — | Mutant: Weckruf vor dem Commit | zuhörende Sicht liest den alten Stand ⇒ Test rot | L1 Mutant | Sollte | — |
| I5 | Nachladen prüft Recht | TK, entzogen | offene Sicht von TK; `mi` entzieht TK das Recht, dann bindet | Nachladen ⇒ 404/Ende des Stroms, nie neue Anwendungen nach dem Entzug | L2 | Sollte | trägt nach Code |
| I6 | Register weckt niemanden | SA | Anlegen/Ändern/Kürzel/Entfernen im Register | kein Weckruf (Bestand, Entscheidung 7); Kopf zeigt es beim nächsten Laden | L1 | Sollte (Regression) | trägt |
| I7 | Verlauf trägt Identität | MI, JB | Verlauf von „Entwicklung“ nach K1/K3 | Ereignis `board.anwendung-gebunden|-geloest` mit `anwendungId`, **nie** Kürzel/Name/Repository (Wechsel I0201 schreibt den Verlauf nicht um); Leser nur Sichtberechtigte des Boards; kein Eintrag im **Aufgaben**verlauf | L1 + L2 | Sollte | — |
| I8 | Protokoll ohne Name | MI, TK, SA | `mk` (Name `Markenwort-7Q`): Binden, Lösen, Abweisungen 400/403/404, 409 des Entfernens | Protokolldatei/Konsole (Debug): `board.bindung gebunden|geloest boardId=… anwendungId=…` bzw. `board.bindung.abgewiesen grund=…`; **kein** Name, **kein** Repository-Text, kein Kürzel nötig; Positivkontrolle: `boardId` steht drin | L1 Protokoll | Muss (Name in der Protokolldatei: Leseweg für Admins, X00001) | — |
| I9 | 404 im Protokoll ohne Unterscheidung | AB | 404 Board bzw. nicht sichtbar | Protokollzeilen gleich | L1 | Sollte | — |

## K — Verfügbarkeit und Wachstum

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| K1 | Zeilen je Board begrenzt | MI | alle 50 Anwendungen (Registergrenze) an ein Board binden | 50 Zeilen ist die Obergrenze (Registerzahl); eine 51. gibt es nicht; kein eigenes Wachstum | L1 | Sollte | — |
| K2 | Binden/Lösen-Schleife schreibt Ereignisse | MI | 1000-mal `PUT`/`DELETE` im Wechsel | jede **wirksame** Handlung ein Ereignis (Tabelle wächst linear mit den Handlungen eines Kontos, nicht mit unwirksamen Wiederholungen); Bestand der Ratenbegrenzung (I0047) greift gleich wie bei `PUT …/titel` | L2 | Sollte (Härtung; gleiche Klasse wie jede Boardeinstellung mit Konto, kein neuer Weg ohne Konto) | — |
| K3 | Lesen wächst nicht mit unsichtbaren Boards | TK | 1000 Aufrufe `GET /api/boards/{slug}` | Zahl der Anweisungen für `anwendungen` konstant (1) | L1 Zählprobe | Sollte | — |
| K4 | Nachlade-Verstärkung | MI | 50 Binden/Lösen in Folge | jede offene Sicht lädt je Weckruf **ein** Board nach; Entprellen nach Bestand | Modultest | Sollte (Härtung) | — |
| K5 | Weg ohne Konto bindet nichts | A0 | A1 | 401 sofort; kein Lesen eines Körpers; kein Datenbankzugriff vor der Anmeldung | L2 | Muss (Verfügbarkeit ohne Konto) | trägt |

## Nicht abgedeckt (bewusst)

- **Zeitmessung als Orakel** (404 fremd gegen 404 unbekannt; `bindung.anwendung-unbekannt`): nur mit zufälliger Reihenfolge und vielen Wiederholungen wertbar, auf dem Rechner unter Last wertlos; die Abfragen unterscheiden sich um eine Bedingung derselben Zeile.
- **L3**: kein Proxy im Projekt.
- **Bindungen mit API-Key**: ausgeschlossen (PO #78, I0046), geprüft in A2–A4.
- **Repository-Text, Remotes, `klonAdresse` im Kopf**: nicht Umfang; D1/H2 beweisen nur, dass sie nicht erscheinen.
- **Chips als Link, Liste der haltenden Boards im 409, Weckruf bei Änderungen im Register**: nicht Umfang (ADR-0083); I6 und E1 beweisen das Fehlen.
- **Zurückholen eines archivierten Boards** (Zusatzweg): Zählung beachtet beide Zustände (G11); eine eigene Matrix gehört zur Karte, die den Weg baut.
- **Anwendung nur an archivierten Boards (Sackgasse)**: bewusste Folge der PO-Entscheidung (2); der Superadmin löst auf einem archivierten Board **nicht** (404, A6) — er muss es zurückholen oder löschen; als „Nicht gelöst“ in ADR-0083 geführt, keine Sicherheitsgrenze (Sollte-Hinweis an die Oberfläche: die Meldung sagt, wohin).
- **Barrierefreiheit der Seite, Kontrast, Umbruch** (F0090/F0091): Sache von Gestalter und Review; nur H8 als Sollte.
- **Datenschutz der Bindungsdaten nach Boardlöschung** (Zeilen bleiben bis zum Entfernen der Anwendung): Entscheidung des Löschkonzepts (ADR-0071), hier nur „unwirksam und nicht lesbar“ (D7).
- **Homoglyphen im Namen** (kyrillisches „а“): nur der Superadmin vergibt Namen, keine Rechteausweitung — Fachfrage.

## Entscheidungen offen (Empfehlung gilt bis zur Antwort)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Wohin gehört die Prüfung des Körpers in der Folge (R00132 NFA: Sitzung → Pfad → Sichtbarkeit → Recht → Körper → Register), wenn die Sperre der Boardzeile **vor** dem Körper steht (R00132 Ablauf 1.2 → 1.3)? | **Körper (leer ja/nein) vor der Sperre prüfen**, nach einem ersten Lesen von Sicht und Recht ohne Sperre; die Sperre danach, Recht und Zustand unter der Sperre noch einmal. Beobachtbare Folge unverändert; **kein Lesen von Körper unter einer Sperre** (C3). Die Prüfung liest höchstens 1 Byte, mit Mindestrate. | Wer ein Gerät in der Hand hält, das tröpfelt, würde sonst die Boardzeile und — bei Reihenfolge Körper nach Anwendung — das ganze Register halten; Muss nach der Schwelle („Programm nicht mehr bedienbar“) |
| E2 | `DELETE …/anwendungen/{xx}` mit nicht registriertem Kürzel | **400 `bindung.anwendung-unbekannt`** wie `PUT` (nicht stilles 204, nicht `anwendung.unbekannt`) | ein Weg, eine Regel; Tippfehler fallen auf; kein Orakel (Register ist für alle Angemeldeten lesbar); 404 wäre mit „Board unbekannt“ verwechselbar |
| E3 | Reihenfolge `anwendung.kuerzel-ungueltig` (400, Form) gegen 404 Board | **Form zuerst**, vor jeder Abfrage (A00130, ADR-0083 Entscheidung 3, wie Klassenschlüssel) | die Form ist unabhängig vom Board und verrät nichts über Boards |
| E4 | Superadmin löst Bindungen auf **archivierten** Boards | **nein**: 404 wie jeder; Meldung des Registers nennt „zurückholen oder löschen“ | ein Weg mit Recht auf archivierten Boards wäre ein zweites Sichtbarkeitsmodell; PO #78 (2) und ADR „Nicht gelöst“; Sollte-Hinweis an die Oberfläche |
| E5 | Zusatzfelder des 409 | **genau** `boards` und `archiviert` (ganze Zahlen ≥ 0, mindestens eine > 0), über `Zusatzfelder` und Fehlerformprüfung A00121 | Form der Fehlerform ADR-0073; keine Liste, kein Name (E1/E6) |
| E6 | Weckruf-Rahmen | wie I0077: `id, art, board, zeit` — **ohne** `anwendungId`; Sicht lädt das Board neu | ADR-0083 Entscheidung 7 („Rahmen ohne Inhalt“); keine Registerfläche im Strom |
| E7 | `Boardeinstellungszugang` ist erst auf `karte/77` | I0078 ruft den gemeinsamen Zugang (nicht eine Kopie); ist er beim Bau noch `Spaltenzugang`, ruft I0078 den. A00130-Zeile `{kuerzel}` unter `/api/boards/{slug}/anwendungen` ergänzt, wer zuletzt auf `main` kommt | Gleichlauf der Zugangsfolge (A5–A8 gelten für Spalten, Klassen, Anwendungen gleich) |
| E8 | Kürzel in `PUT` normalisieren (Großschreibung) | **nein**: `KD` ist 400 `anwendung.kuerzel-ungueltig` (Whitelist, kein Umschreiben) | A00130; eine Normalisierung öffnet zwei Pfade zu einer Anwendung (B3) |

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau; ergänzt ADR-0083 „Durchsetzung“ und A00135)

- `.AuchMitKey()` an einem der beiden Wege ⇒ A2/A4 · Zugangsprüfung im Interactor entfernt ⇒ A3 · Superadmin-Zweig im Zugang entfernt ⇒ A8
- Recht vor Board-Existenz ⇒ A5 · Archiv-/Löschzweig fehlt ⇒ A6 · Körper vor Recht gelesen ⇒ A7/A14 · Recht oder Boardzustand außerhalb der Sperre ⇒ A11/A12 · Körper unter Sperre ⇒ C3
- `DELETE …/xx` mit stillem 204 ⇒ B4 · Bindung als Kürzeltext ⇒ D8 · Auflösen über das **abgelöste** Kürzel ⇒ B5 · `LIKE`/Präfix-/Auffüllvergleich des Kürzels ⇒ B3 · Anwendung eines anderen Boards gelöst ⇒ B7
- Boardantwort mit `repository`/`klonAdresse`/`anwendungId` ⇒ D1/D2 · Feld `anwendungen` an Boardliste/Übersicht ⇒ D3 · neues Board erbt Bindungen ⇒ D7
- Zählen ohne archivierte Boards, mit gelöschten, vertauschte Zahlen ⇒ E4 · Herkunft nach Bindung geprüft ⇒ E3 · 547 ⇒ 500 ⇒ E9 · Entfernen löscht Bindungen nicht transaktional ⇒ E10 · Zahl an Nicht-Superadmin ⇒ A16
- Kopie ohne `Boardteile`-Eintrag ⇒ F2 · Kopie ohne Sperre der Anwendungen ⇒ F6/F7 · Kopie `BoardId` der Vorlage ⇒ F2
- Binder ohne Sperre der Anwendung ⇒ G4/G5 · `INSERT` ohne `WHERE NOT EXISTS` ⇒ G1 · Binder nimmt Anwendung vor Boardzeile ⇒ G13 · Auflösen und Sperren in getrennten Transaktionen ⇒ G8
- Name per `innerHTML`, Chip als `<a>` ⇒ H1/H2 · Weckruf mit Name/Kürzel/Id ⇒ I1 · Weckruf bei Unverändert ⇒ I2 · Weckruf vor dem Commit ⇒ I4 · Name im Protokoll ⇒ I8
