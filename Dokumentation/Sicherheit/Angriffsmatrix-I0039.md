# Angriffsmatrix I0039 — Anlegen mit Schlüssel (F0118): der Schlüssel `key` an `POST /api/aufgaben` trifft nur Karten des Boards, das der Aufrufer bearbeiten darf, und entscheidet jeden Wettlauf zu genau einer Karte

Stand: Lauf 39-security-reviewer-1, 2026-12-14, Karte #39, Feature F0118 (R00146, B1495–B1502, ADR-0100, A00155), Stand 5d4db66f (Zweig `karte/39`).
Ziel im Projekt: `Dokumentation/Sicherheit/Angriffsmatrix-I0039.md` (der Director legt sie ab).
„heute“ ist geprobt gegen den Stand 5d4db66f: kurzlebige Instanz auf freiem Port, HTTPS direkt auf Kestrel, eigene Testdatenbank, Testkonten (eigener Build, Ziel `target-39-srev`); Instanz und Datenbank sind beendet und gelöscht.

## Schutzziel und Akteure

Schutzziel: (1) wer ein Board nicht sehen oder bearbeiten darf, erfährt über `key` nichts — weder ob der Schlüssel vergeben ist noch ob er ungültig ist (kein Orakel, ADR-0089); (2) ein Schlüssel gilt nur auf **seinem** Board, ein gleicher Wert auf einem anderen, auch unsichtbaren Board ändert keine Antwort; (3) gleiche Schlüssel ergeben, auch gleichzeitig und auch nach NFC/Trim, genau **eine** Karte und verbrauchen genau **eine** Nummer; (4) eine Wiederholung liest nur und schreibt nichts; (5) der Schlüsselwert steht nie im Protokoll.

Akteure (Testdaten dieser Probe, einzurichten über die API; Namen sind die der Probe):
- **A0** ohne Konto · ohne Ausweis, mit ungültigem oder widerrufenem Key
- **A1** `bea` Bearbeiter auf „entwicklung“ und „zweit“, **kein** Recht auf „personal“ · dieselbe Person über API-Key (`Authorization: Bearer kbe_…`), mit und ohne `X-KanbanE-Wer`
- **A1e** `ein` auf „entwicklung“ und „personal“ nur **eingeladen**
- **A2** `fre` ohne jedes Recht auf „personal“ (fremder Mandant) · `adm` Administrator von „personal“ (legt dort die Ausgangskarte mit `k4` an — erst nach dem Bau möglich, deshalb Spalte „danach“)
- **A3** Kontrolle: `bea` mit Bearbeitungsrecht auf dem Zielboard; Nachtragsrecht nur `adm`

Linien: **L1** Anwendung (Integrationstest gegen Interactor und SQL Server, Akzeptanztest über den API-Treiber) · **L2** echte Instanz über den Einstieg, HTTPS direkt auf Kestrel (HTTP/1.1 und, wo die Zeile es nennt, HTTP/2) · **L3** entfällt: das Projekt hat keinen vorgelagerten Proxy oder Webserver (`Server: Kestrel` ohne Zwischenstufe); Pfad-, Kopf- und Übertragungszeilen laufen daher in L2.

Kontrollpaar (muss heute **und** danach laufen, beweist dass die Proben messen):
- **K1** `bea`: `POST /api/aufgaben {"titel":"Login reparieren","board":"entwicklung"}` ohne `key` → **201** (heute 201, danach 201). Der Zustand nach K1: eine Aufgabe, ein Platz, ein Historieneintrag, Zähler +1.
- **K2** `bea`: `POST … {"titel":"A","board":"entwicklung","key":"k4"}` auf leerem Board → **201** (heute 201, danach 201). K2 ist die Erstanlage jeder Zeile, die „vorhandene Karte mit `k4`“ voraussetzt.
- **K3** wie K2 mit API-Key statt Sitzung → **201** (heute 201, danach 201).
- **K4** Gegenstück zu den Orakelzeilen: `bea` mit Bearbeitungsrecht auf „entwicklung“, Schlüssel `k4` ungültig geformt (`"   "`) → **400** `key.ungueltig` (heute: 201, weil `key` ignoriert wird; danach 400). Sie beweist, dass die Orakelzeilen A1–A4 nicht deshalb byte-gleich sind, weil die Formprüfung fehlt.

Messregeln: **Zähler** = Zahl der Zeilen in `dbo.Aufgabe`, `dbo.Platz`, `dbo.AufgabeSchluessel`, Historie (Ereignisse), Nummernzähler des Kreises, Zahl der Zuständigen-Zeilen, plus Zahl der Meldungen im Ereignisstrom; „unverändert“ heißt alle gleich vor und nach dem Aufruf. **Byte-gleich** = Status, Körper und alle Kopfzeilen außer `Date` gleich. Antworten, die eine GUID oder Nummer enthalten, werden vor dem Vergleich auf deren Platzhalter gebracht.

## Zeilen

Legende der Spalten: L1/L2 = erwartete Antwort und Zustand je Linie (gleich, wenn nur eine Zelle steht); **heute** = geprobt gegen 5d4db66f; **danach** = Zustand nach F0118; **Gewicht** = Muss/Sollte nach der Schwelle des Projekts (Muss nur, was die Sicherheit verletzt oder den Nutzer schädigt).

### A — Kein Orakel, Recht vor Schlüssel (D1)

| # | Variante | Akteur | Anfrage | Erwartung (L1 = L2) | heute | danach | Gewicht |
|---|---|---|---|---|---|---|---|
| A1 | ohne Sicht, Schlüssel vergeben / frei / ungültig / fehlt | A2 `fre` | `POST` auf „personal“ mit `key` = `k4` (vorhanden), `frei`, `"   "`, ohne `key` | alle vier **404** `board.nicht-gefunden`, **byte-gleich**; Zähler unverändert | 404, byte-gleich (geprobt für `k4`, `frei`, `"   "`, fehlt, `42`) — Regression, bleibt drin | wie heute | **Muss** |
| A2 | ohne Sicht, `key` falschen Typs | A2 | `key: 42`, `true`, `["k4"]`, `{}` auf „personal“ | **400** `key.ungueltig` aus der Tür **oder** 404 byte-gleich; beides ist kein Orakel, weil die Antwort nie vom Board abhängt. **Festlegung E2** | 404 (`key` ignoriert, Recht entscheidet) | Tür 400 für alle Fremden **und** Berechtigten gleich | Sollte |
| A3 | nur eingeladen | A1e | `POST` auf „personal“ mit `k4`, ohne `key`, `"   "`, `frei` | alle **403** `recht.fehlt`, **byte-gleich** | 403, byte-gleich (geprobt `k4`, fehlt, `"   "`) | wie heute | **Muss** |
| A4 | Boardname falsch | A1 | `board: "gibtsnicht"` mit und ohne `key` `k4` | **404** byte-gleich zu A1 (unbekanntes Board = unsichtbares Board) | nicht geprobt, Weg ändert sich nicht | wie heute | Muss |
| A5 | Archiviertes oder gelöschtes Board | A1 | `PUT …/archivierung` bzw. `DELETE /api/boards/entwicklung` durch `adm`, dann `POST` mit `k4` und ohne `key` | **404** byte-gleich; kein Treffer auf die Karte des Boards | nicht geprobt | **404** | Muss |
| A6 | API-Key-Weg ohne Sicht | A2 über Key | wie A1 mit `Authorization: Bearer kbe_…` | wie A1, byte-gleich zur Sitzung | 404 | gleich | Muss |
| A7 | `X-KanbanE-Wer`: Handelnder ohne Recht | A1 über Key | Key von `bea`, `X-KanbanE-Wer` = Kürzel einer Person ohne Recht auf „entwicklung“, `key: "k4"` vorhanden | 404/403 wie ohne `key`, **byte-gleich**; Recht des Handelnden entscheidet, nicht das des Keys | nicht geprobt | wie ohne `key` | **Muss** |
| A8 | Passwortpflicht | A1 | Sitzung mit offenem Passwortwechsel, `key: "k4"` und ohne `key` | **403** `passwort.wechsel-erforderlich`, byte-gleich | 403, byte-gleich (geprobt) | wie heute | Muss |
| A9 | ohne Ausweis, falscher oder widerrufener Key | A0 | `POST` mit `key: "k4"` | **401** `anmeldung.erforderlich`, byte-gleich zu ohne `key`; Körper wird nie gelesen | 401 (geprobt: ohne Ausweis, falscher Key) | wie heute | Muss |
| A10 | Recht vor Wert: ungültiger Schlüssel ohne Bearbeitungsrecht | A1e / A2 | `key: "   "` auf „personal“ / als Eingeladener auf „entwicklung“ | **404** bzw. **403**, **nicht** 400 `key.ungueltig` (Formurteil erst nach dem Recht, auch nach dem Nachtragsrecht) | 404/403 | wie heute | **Muss** |
| A11 | Nachtragsrecht vor Treffer | A1 (Bearbeiter, nicht Administrator) | Treffer-Aufruf (`k4` vorhanden) mit `zeitpunkt` in der Vergangenheit | **403** `zeitpunkt.recht-fehlt`, nicht 200; Karte unverändert | nicht geprobt (kein Treffer möglich) | 403 | Muss |
| A12 | Zukunft/zu früh bei Treffer | A3 `adm` | Treffer-Aufruf mit `zeitpunkt` in der Zukunft | **400** `zeitpunkt.zukunft`, nicht 200 (Form und Recht gelten weiter, ADR-0100 Nr. 3.2) | — | 400. Folge: eine Wiederholung mit demselben `zeitpunkt` kann nach Ablauf der Frist `zeitpunkt.zu-frueh` werden — **Festlegung E6** | Sollte |
| A13 | Treffer verrät nichts über Karten **anderer** Boards | A1 | Treffer-Antwort der Karte auf „entwicklung“ | Antwort 200 nennt nur Felder, die `GET` der Karte jedem mit Sicht auf „entwicklung“ nennt; **kein** Feld einer zweiten Platzierung auf einem unsichtbaren Board | — | wie `Aufgabenantwort` | **Muss** |

Zeitmessung ist **nicht** Teil der Matrix: ein Treffer ist schneller als eine Anlage, aber nur für den, der Bearbeitungsrecht hat und die Karte ohnehin sieht; vor dem Recht gibt es keinen Zweig auf `key` (Beleg: die Probe A1/A3 ist byte-gleich; Zeitreihe nur bei Bedarf, ≥ 200 zufällig gemischte Aufrufe mit Kontrolle).

### B — Schlüssel gehört dem Board (D2)

| # | Variante | Akteur | Anfrage | Erwartung | heute | danach | Gewicht |
|---|---|---|---|---|---|---|---|
| B1 | Zweites, sichtbares Board | A1 | `k4` liegt auf „entwicklung“; `POST` mit `k4` auf „zweit“ | **201**, neue GUID, Nummer des Kreises „zweit“; Karte auf „entwicklung“ unverändert | 201 (jedes Mal 201) | 201 | **Muss** |
| B2 | Schlüssel auf **unsichtbarem** Board | A1 | `k4` liegt nur auf „personal“ (A1 hat dort kein Recht); `POST` mit `k4` auf „entwicklung“ | **201**, Antwort **gleich** der mit freiem Schlüssel (außer GUID/Nummer/Zeit); Karte auf „personal“ unverändert | 201 | 201 | **Muss** |
| B3 | Karte auf zwei Boards, Schlüssel nur am unsichtbaren Platz | A1 | Karte X liegt auf „entwicklung“ und „personal“; Schlüssel `k4` hängt an `(personal, X)`; `POST` `k4` auf „entwicklung“ | **201**, **neue** Karte; X wird nicht getroffen (Schlüssel hängt am Platz, nicht an der Aufgabe, ADR-0100 Entscheidung 1 B). Aufbau per direktem Einfügen in die Testdatenbank | — | 201 | **Muss** |
| B4 | Board per Slug in anderer Schreibweise | A1 | `board: "Entwicklung"`, `"ENTWICKLUNG"`, `"entwicklung "` mit `k4` | gleiche Antwort wie `board: "entwicklung"` **oder** 404 wie heute bei dieser Schreibweise; es darf nie zwei Schlüsselräume für **ein** Board geben (Schlüssel hängt an `BoardId`, nicht am Slug-Text) | nicht geprobt | Verhalten der Boardsuche unverändert | Muss |
| B5 | Treffer nennt `key` in Speicherform | A1 | ` k4 ` trifft Karte mit `k4` | 200 mit `key: "k4"` | — | 200 | Sollte |
| B6 | Wiederholung nach Bewegen | A1 | Karte mit `k4` wurde von Mensch von „Zu erledigen“ nach „In Arbeit“ gezogen; `POST` mit `k4` | **200**, Spalte „In Arbeit“; Zähler unverändert; Fremdschlüssel auf `Platz` bleibt gültig (`UPDATE SpalteId` ist erlaubt) | — | 200 | Muss |
| B7 | Boardlöschung (weich) mit Schlüssel | A3 | `DELETE /api/boards/entwicklung`, dann Anlage auf „entwicklung“ mit `k4`; zweiter Lauf gleichzeitig Anlage und Löschung | **404**; kein 500 durch `547`, keine Waise (`PlatzRepository` löscht nichts, Löschung ist `LoeschungSetzen`) | nicht geprobt | 404; **Beleg im Bau**: `BoardLoeschen` führt kein `DELETE dbo.Platz` aus (gelesen, `Boards/Loeschung/BoardLoeschen.cs`) | Muss |

### C — Wettlauf (D3)

| # | Variante | Akteur | Anfrage | Erwartung | heute | danach | Gewicht |
|---|---|---|---|---|---|---|---|
| C1 | 20 gleichzeitig, gleicher Schlüssel | A3 | 20 × `POST` `k4`, Zähler = 41, ein Kreis „entwicklung“ | genau eine **201**, 19 × **200**, alle **dieselbe GUID und Nummer 42**; keine 500, kein 409; eine Zeile `AufgabeSchluessel`, eine Aufgabe, ein Platz, **ein** Historieneintrag `aufgabe.angelegt`; Zähler danach 42, die nächste Anlage ohne Schlüssel bekommt **43** | **20 × 201 mit 20 verschiedenen GUIDs** (geprobt, `key: "wett"`): Dubletten | wie Erwartung | **Muss** (Dublette = falscher Stand) |
| C2 | Zwei Werte, die erst nach Normalisierung gleich sind | A3 | je 10 gleichzeitig: `k4` und ` k4 `; ebenso `ä` (U+00E4) und `a`+U+0308; `k4` und `k4`+U+3164 am Rand | jeweils genau 1 × 201, 19 × 200, **eine** Karte. Die Kriterien erzwingt eine echte Datenbank: Vorabfrage **und** Einfügen nehmen dieselbe Speicherform | 20 × 201 | wie Erwartung | **Muss** |
| C3 | Zwei Schlüssel gemischt | A3 | 10 × `a` und 10 × `b` gleichzeitig | 1 × 201 und 9 × 200 je Schlüssel, zwei Karten, **zwei lückenlose Nummern** (42, 43), keine 500, kein Deadlock (1205) | — | wie Erwartung | Muss |
| C4 | Gleicher Wert auf zwei Boards gleichzeitig | A1 | 10 × `k4` auf „entwicklung“ und 10 × `k4` auf „zweit“ | je Board eine Karte (je 1 × 201, 9 × 200), Schlüsselräume getrennt | — | wie Erwartung | Muss |
| C5 | Schlüsselanlage gegen Anlage ohne Schlüssel | A3 | 10 × `k4` und 10 × ohne `key` | 1 + 10 Karten, Nummern **lückenlos** und verschieden, keine 500 | — | wie Erwartung | Muss |
| C6 | Deterministisch: Verlierer überholt (Haken `NachDerSchluesselsuche`) | A3 (L1) | erste Anlage hält nach der Suche; die zweite speichert zuerst; erste läuft weiter | die erste antwortet **200** mit **GUID und Nummer der zweiten**; ihr Rollback nimmt Aufgabe, Platz, Ereignis **und** Nummer zurück; Zähler +1 gesamt; die nächste Anlage bekommt Gewinner + 1 | — | wie Erwartung | **Muss** |
| C7 | Verlierer: Gewinner wurde dazwischen vom Board genommen | A3 (L1, Fehlerinjektion) | Haken löscht Platz und Schlüssel des Gewinners | **genau eine** Wiederholung des Anlegeweges, danach 500 mit Zeile (Schleife = Mutant) | — | wie ADR-0100 Nr. 3.4 | Sollte (nur über Injektion) |
| C8 | Abweichende Inhalte im Wettlauf | A3 | 20 × `k4`, jeder Aufruf mit **anderem** Titel, Spalte, Zuständigen | alle 200-Antworten zeigen **einen** gespeicherten Stand (Titel, Spalte und Zuständige **des Gewinners**, nicht gemischt) | — | wie Erwartung | Muss |
| C9 | Wettlauf gegen `PATCH`/Bewegen derselben Karte | A1 | Wiederholungen laufen, während ein Mensch Titel ändert | 200-Antwort ist ein **konsistenter** Stand (kein halber); keine 500 | — | wie Erwartung | Sollte |
| C10 | Nummer des Verlierers | A3 | nach C1 und C6 `SELECT Zähler` | Zähler = Gewinner; **eine** Nummer verbraucht; Lücken bei `PlatzOben`/Ereignisnummer erlaubt, bei der Kartennummer **nie** | — | wie Erwartung | **Muss** (falscher Stand des Zählers) |
| C11 | Schlüsselwert = Name einer Beschränkung | A3 | gleichzeitig 5 × `PK_AufgabeSchluessel`, 5 × `UQ_AufgabeSchluessel_Karte` (je als Schlüssel) | 1 × 201 + 4 × 200 je Wert. Der Fang erkennt den Namen nur im Teil „Violation of PRIMARY KEY constraint ‘…’“ (nicht per `Message.Contains` über den Wert hinweg: `SqlEindeutigkeit.NenntSchluessel` prüft heute `fehler.Message.Contains(name)`, und die Meldung enthält den Schlüsselwert) | — | wie Erwartung | **Muss** (Fang darf durch den Wert nicht verwirrt werden) |
| C12 | Wettlauf gegen Boardlöschung | A3 | 20 × `k4` gleichzeitig mit `DELETE /api/boards/entwicklung` | nur 201/200/404, keine 500; kein Eintrag in `AufgabeSchluessel` ohne Platz (Fremdschlüssel hält) | — | wie Erwartung | Muss |

### D — Form und Unicode (D4)

Referenzregel: `key` geht durch dieselbe Funktion wie jedes Fremdtext-Einzeilerfeld (`Einzeiler.Pruefe`, NFC, Trim samt Füllzeichen, sichtbar, kein `Cc`/`Zl`/`Zp`/`Cf`), danach Länge 1–128 **Codepunkte der Speicherform**. Für jeden Wert der Liste gilt: Urteil über `key` = Urteil über `titel` (außer Länge). Der Entwickler nimmt `key` in die vorhandene Feldliste der Einzeilerprobe (`EinzeilerregelFelderTests`, `Einzeilerfelder.cs`) auf — dann ist die Parität bewiesen und nicht nur behauptet.

| # | Wert für `key` (JSON) | Erwartung (L1 = L2) | heute | danach | Gewicht |
|---|---|---|---|---|---|
| D1 | `"k4"` / `" k4 "` / `" k4ㅤ"` | trifft dieselbe Karte, `key: "k4"` in der Antwort (Rand: Leerzeichen, NBSP, U+3164, U+2800 getrimmt) | jedes Mal 201 | 200 nach der ersten Anlage | Muss |
| D2 | `"K4"` | **201**, neue Karte (Groß/Klein zählt) | 201 | 201 | Muss |
| D3 | `"ä"` (U+00E4) vorhanden, dann `"ä"` | 200, dieselbe GUID (NFC) | 201 | 200 | Muss |
| D4 | 128 Codepunkte (`"x"×128`) / 129 | 201 / **400** `key.ungueltig` | 201 / 201 | 201 / 400 | Muss |
| D5 | 128 Zeichen außerhalb der BMP (`😀`×128, 512 B Rohwert) | **201**; Körper bleibt unter 16 KiB; passt in `NVARCHAR(256)` (256 UTF-16-Einheiten) und `CK … DATALENGTH ≤ 512` | 201 | 201 | **Muss** (sonst 500 durch 2628) |
| D6 | NFC **vergrößert**: `"שּׁ"`×128 (NFC → 3 Codepunkte je Zeichen, 384) und `"̈́"` nach Träger | **400** `key.ungueltig`, weil die **Speicherform** gezählt wird; nie 500 durch „String or binary data would be truncated“ (SQL-Fehler 2628, Meldung nennt den Wert) | — | 400 | **Muss** |
| D7 | NFC **verkleinert**: `"ä"`×65 (130 Rohcodepunkte, 65 in Speicherform) | **201** (zählt die Speicherform) — **Festlegung E7** | — | 201 | Sollte |
| D8 | `""`, `"   "`, `"ㅤ"`, `"⠀"`, `" "` | **400** `key.ungueltig`, nichts angelegt | 201 | 400 | Muss |
| D9 | `"a\nb"`, `"a\rb"`, `"a\tb"`, `"a b"`, `"a\u0085b"`, `"a\u0000b"` | **400** `key.ungueltig` | 201 (`\u0000` geprobt: 201) | 400 | Muss |
| D10 | `"‮k4"`, `"k4‮"`, `"a‮b"`, `"⁦k"`, `"​k4"`, `"﻿k4"`, `"k4￾"` | **400** `key.ungueltig` (Cf/Nichtzeichen auch am Rand, **vor** dem Trim geprüft) | 201 (`‮` geprobt) | 400 | Muss |
| D11 | einzelnes Surrogat `"\ud800"` | **400** — aber `anfrage.ungueltig` aus der einen JSON-Tür, **nicht** `key.ungueltig` (geprobt: 400 `anfrage.ungueltig` heute und weiter). **R00146 nennt hier `key.ungueltig` — Festlegung E1** | 400 `anfrage.ungueltig` | 400 `anfrage.ungueltig` | Sollte (Wortlaut) |
| D12 | `key` als Zahl `42`, `true`, `["k"]`, `{"a":1}` | **400** `key.ungueltig` aus der Tür **vor** dem Recht (E2); Antwort hängt nie vom Board ab, `null` = fehlt | 201 (geprobt: Liste) | 400 | Muss |
| D13 | `key: null` | wie fehlend: ohne Schlüssel anlegen (**Festlegung E3**, wie `zustaendige: null`) | 201 | 201 | Sollte |
| D14 | `{"key":"a","key":"b"}` (doppelt) | **eine** Antwort: das **letzte** gilt (geprobt für `titel`: `d2`), Vorabfrage und Einfügen sehen denselben Wert; Treffer zeigt `b` | 201 (letzter gilt für andere Felder) | `b` | Muss |
| D15 | `{"Key":"k4"}`, `{"KEY":"k4"}`, `?key=k4` in der Adresse, Kopf `Idempotency-Key: k4`, Formular `key=k4` | Feldname groß/klein ist ein **anderer** Name (ignoriert, 201 ohne Schlüssel); Adresse und Kopf werden **nicht** gelesen; Formular → 415 `anfrage.kein-json` | 201/415 | 201/415 — **Festlegung E5** (kein Idempotency-Key-Kopf) | Sollte |
| D16 | Schlüssel mit SQL-Zeichen `k4'; DROP…`, `%`, `_`, `[a]`, `\` | **201**, wortgleich zurückgelesen, `LIKE`-Metazeichen ohne Wirkung; Parameter statt Text | — | 201 | Muss |
| D17 | Reihenfolge: `key` ungültig + Titel ungültig / Zuständige ungültig / ohne `board` | `titel.ungueltig` vor `zustaendige.ungueltig` vor `board.fehlt` vor `key.ungueltig` (Feldreihenfolge der Tür, **Festlegung E4**); keines davon vor dem Recht | titel/zuständige/board wie heute | wie ADR-0100 Nr. 2 | Sollte |
| D18 | `key` ohne `board` (gültiger Schlüssel) | **400** `board.fehlt` | 400 (geprobt) | 400 | Muss |
| D19 | Paritätsprobe SQL: Vergleich in der Spalte | `'K4'` neben `'k4'` am selben Board: beide da. `'k4'` und `'k4 '` kollidieren in SQL Server (Auffüllung, **geprobt** auf `NVARCHAR(256) … BIN2`: 2627); deshalb darf **kein** Wert mit `U+0020` am Ende gespeichert werden — der Trim macht es unmöglich, die Probe belegt den Rohinsert-Fall (Zeile I6) | — | I6 | Muss |

### E — Wiederholung mit abweichenden Feldern schreibt nichts (D5)

| # | Variante | Akteur | Anfrage | Erwartung | heute | danach | Gewicht |
|---|---|---|---|---|---|---|---|
| E1 | anderer Titel, andere Spalte, Zuständige | A3 | Karte „Login reparieren“, `k4`, „Offen“, ohne Zuständige; `POST` mit `k4`, „Anders“, „In Arbeit“, `["bea"]` | **200** mit „Login reparieren“, „Offen“, ohne Zuständige; **alle Zähler unverändert** (auch Zuständigen-Zeilen, Spaltenwechsel, Version der Karte) | 201, neue Karte | 200 | **Muss** (Schreiben bei Wiederholung = falscher Stand) |
| E2 | unbekanntes oder stillgelegtes Kürzel, Spalte eines anderen Boards, Spalte `99999` | A3 | Treffer-Aufruf mit `zustaendige: ["xy"]`; `spalte: 99999`; `spalte: <id von „zweit“>` | **200** mit dem gespeicherten Stand — der Inhalt der Wiederholung **gilt nicht** (ADR-0100 Entscheidung 3 A). Hinweis: der Ablauf prüft den Anlageort heute **vor** der Schlüsselsuche; die Spalte der Wiederholung darf kein 400 mehr auslösen (**Festlegung E8**). Kein Zähler ändert sich | 400 `spalte.ungueltig` / `zustaendige.unbekannt` | 200 | Sollte (Idempotenz, kein Schaden) |
| E3 | Karte inzwischen vom Menschen geändert | A3 | Titel per `PATCH` auf „Neu“, Zuständige gesetzt, Spalte gewechselt; dann Treffer-Aufruf | **200** mit dem aktuellen Stand | — | 200 | Muss |
| E4 | Karte in Abschlussspalte | A3 | Karte in „Erledigt“; Treffer-Aufruf mit Spalte „Zu erledigen“ | **200**, Karte liegt weiter in „Erledigt“, nichts geschrieben | — | 200 | Muss |
| E5 | Wiederholung ohne Kürzel-Aufloesung | A3 | Treffer-Aufruf mit 21 Kürzeln / Kürzel doppelt | Form der Tür gilt (zu viele: 400 `zustaendige.ungueltig`), sonst 200 | 400 | wie heute für Form | Sollte |
| E6 | kein Ereignis nach außen | A3 | Treffer-Aufruf bei offenem Ereignisstrom (`GET /api/strom`) | **keine** Meldung im Strom, kein Weckruf, kein Verlaufseintrag | — | keine | Muss |
| E7 | 200 trägt `key` in Speicherform und die aktuelle Nummer | A3 | Nummer der Karte wurde von Hand gesetzt (I0042) | 200 nennt die **aktuelle** Nummer | — | 200 | Sollte |
| E8 | Treffer, aber Board nicht mehr aktiv zwischen Rechteprüfung und Suche | A3 (L1, Haken) | Board wird nach der Rechteprüfung gelöscht | **404** `board.nicht-gefunden`, kein Treffer | — | 404 | Muss |

### F — Körper, Übertragung, Wege (Körpergrenze 16 KiB)

| # | Variante | Linie | Anfrage | Erwartung | heute | danach | Gewicht |
|---|---|---|---|---|---|---|---|
| F1 | genau 16 384 Byte Körper, `key` 128 Vierbytezeichen | L2 | `Content-Length: 16384` mit gültigem JSON | **201**/200, nichts abgeschnitten | 201 (geprobt, 128 × 😀 = 512 B Schlüssel; separater 16 384-B-Körper per `chunked` 201) | 201 | Muss |
| F2 | 16 385 Byte | L2 | `Content-Length: 16385`, `key` mit 16 340 × `x` | **413** `anfrage.zu-gross`, **unverändert**, Zähler unverändert, Protokoll `Warning` ohne Wert | 413 (geprobt) | 413 | **Muss** |
| F3 | `chunked` ohne Länge, > 16 KiB und = 16 KiB | L2 | `Transfer-Encoding: chunked`, 1000-Byte-Stücke | > 16 KiB: **413**; = 16 384: 201/200 | 413 / 201 (geprobt) | wie heute | Muss |
| F4 | `Content-Length` widersprüchlich: kleiner / größer als Körper; zwei Kopfzeilen `Content-Length`; `Transfer-Encoding` **und** `Content-Length` | L2 | Rohsocket | **400** oder Verbindung geschlossen (Kestrel); **kein** Teilkörper wird als `key` gelesen; nichts geschrieben; keine zweite Anfrage auf derselben Verbindung (Antwort-Verschmuggelung) | Bestand der Fehlerform-Proben (`Fehlerform.Kestrel`, `Koerpertransport`) | wie heute — `key` ändert den Weg nicht | Muss |
| F5 | langsames Tröpfeln des Körpers, `key` erst am Ende | L2 (HTTP/1.1 und HTTP/2) | 1 Byte alle 2 s, nach 16 KiB-Rate unter der Mindestrate | **408** nach Mindestrate; **nichts geschrieben**; Worker frei (parallele Anfrage wird beantwortet) | Bestand | wie heute | Muss (Verfügbarkeit ohne Konto: **Wichtig**, falls der Weg 408 verlöre) |
| F6 | Abbruch nach dem Feld `key`, vor dem Ende des Körpers | L2 | Verbindung zurücksetzen | nichts geschrieben, kein Schlüssel, `RequestAborted`: keine halbe Transaktion | — | nichts | Muss |
| F7 | `Content-Type` falsch/fehlend, `charset=latin1` | L2 | `text/plain`, `application/x-www-form-urlencoded`, ohne | **415** `anfrage.kein-json`, unabhängig von `key` und vom Recht | 415 (geprobt `text/plain`) | 415 | Muss |
| F8 | andere Methoden und Überschreibung | L2 | `PUT`, `GET`, `HEAD`, `OPTIONS` auf `/api/aufgaben` mit Körper `key`; `X-HTTP-Method-Override: POST` | **405** `methode.nicht-erlaubt` (heute `GET` 405 geprobt), Überschreibungs-Kopf wirkungslos; nichts geschrieben | 405 | 405 | Muss |
| F9 | Pfadvarianten | L2 | `/api/aufgaben/`, `//api/aufgaben`, `/API/AUFGABEN`, `/api/aufgaben%2F`, `/api/aufgaben/..%2faufgaben`, `/api/aufgaben;x=1` | wie der Bestand (404/405, `FalscheMethode.Pfade`); wo derselbe Weg antwortet, gelten **dieselben** Regeln; kein Pfad umgeht `key` oder das Recht | Bestand | wie heute | Muss |
| F10 | `Authorization` doppelt, Schema falsch, `Bearer` mit Sitzungscookie zugleich | L2 | `Authorization: Bearer a`, `Authorization: Bearer b` | **401** wie ohne `key`, oder ein klarer Vorrang wie im Bestand (`Ausweisangabe`); **nie** Nutzung eines anderen Ausweises als des geprüften | Bestand | wie heute | Muss |
| F11 | große Zahl Wiederholungen ohne Konto | L2 | 1 000 × `POST` ohne Ausweis | **401**, kein Datenbankzugriff, kein Speicherwachstum | Bestand | wie heute | Wichtig falls verletzt |
| F12 | Beschreibung der Wege | L1 | `GET /api/endpunkte?format=kurz|voll` | nennt `key`, 200 und `key.ungueltig`; Größen **≤ 24 576 B / ≤ 49 152 B**; heute **17 049 B / 41 550 B** (Spielraum 7 527 B bzw. 7 602 B); Schwelle Kurzform 22 118 B nicht überschritten | 17 049 / 41 550 (geprobt) | ≤ Grenzen | Sollte |

### G — Unveränderlich, andere Wege (D6 nur vermerkt)

| # | Variante | Anfrage | Erwartung | heute | danach | Gewicht |
|---|---|---|---|---|---|---|
| G1 | Schlüssel nachträglich ändern | `PATCH /api/aufgaben/{id}` mit `{"key":"k5","version":n}` und `{"titel":"x","key":"k5","version":n}` | **400** `anfrage.ungueltig` (unbekanntes Feld), Karte unverändert; folgende Anlage mit `k4` trifft die Karte weiter, eine mit `k5` legt neu an. R00146 sagt „trifft weiter“: das ist der Zustand, nicht die Antwort des PATCH — **Festlegung E9** | 400 `anfrage.ungueltig` (geprobt) | 400 | Muss |
| G2 | Schlüssel löschen oder auf `null` setzen | `PATCH` mit `{"key":null}` | 400, Schlüssel bleibt | 400 | 400 | Muss |
| G3 | Karte kopieren / Board kopieren | `POST /api/boards/{slug}/kopien` | **keine** Karte und **kein Schlüssel** gelangen auf das neue Board (Board-Kopie nimmt keine Aufgaben mit, ADR-0100 Kontext) | — | keine | Muss (sonst fremder Schlüsselraum) |
| G4 | **D6** Wiederöffnen archivierter Karte mit schwächstem Recht | — | **nur vermerkt, kommt mit F0119 (Braucht I0111)**: Bearbeiter mit Anlegerecht öffnet über `key` eine archivierte Karte; 403 **nach** dem Treffer ohne Öffnen, wenn I0111 mehr verlangt (PO #39 (2)); bis I0111 antwortet eine archivierte Karte als offene mit 200 und **bleibt** archiviert | — | F0119 | Muss in F0119 |
| G5 | **D7** Filter `schluessel` (F0113, Vertrag ADR-0100 Nr. 5) | — | **nur vermerkt, kommt mit F0113**: der Filter ohne `board` verbindet `dbo.AufgabeSchluessel` über `BoardId` mit den **sichtbaren** Boards, nicht nur über die Sichtbarkeit der Aufgabe; Zeile B3 ist die Vorlage (Karte auf zwei Boards, Schlüssel am unsichtbaren Platz). Heute: `GET /api/aufgaben?schluessel=k4` antwortet **405** (der Weg `GET /api/aufgaben` fehlt noch, geprobt); der Vertrag steht in der WBS unter „Offene Fragen“ und muss mit `Braucht` auf F0118 nach dem Merge in die Notiz von F0113 | 405 | F0113 | Muss in F0113 |
| G6 | Löschen/Verlassen der Karte (I0112, Sammel-Anlegen I0096) | — | **nur vermerkt**: wer eine Platzzeile löscht, löscht den Schlüssel in derselben Transaktion; Architekturtest „jede Löschung von `dbo.Platz` nennt `dbo.AufgabeSchluessel`“; I0096 ruft dieselbe Operation je Eintrag in der gemeinsamen Transaktion (Wettlauf zwischen zwei Einträgen **desselben** Sammelaufrufs mit gleichem Schlüssel: Zeile C6 zweimal) | — | I0112, I0096 | Muss dort |

### H — Protokoll, Historie, Meldungen (D8)

Markenwort: ein Schlüssel wie `MARKENWORT-ZETA-4711` (nicht aus dem Wortschatz des Programms). Nach **jeder** Zeile unten durchsucht der Test alle Ausgabekanäle: Protokolldatei (alle Stufen, alle Properties, auch Serilog-Ausnahmetext), Standardausgabe, Ereignisstrom, Fehlerantworten.

| # | Variante | Erwartung | heute | danach | Gewicht |
|---|---|---|---|---|---|
| H1 | Anlage, Wiederholung, 20 gleichzeitige | Markenwort in **keiner** Protokollzeile; die Zeile `aufgabe.angelegt` nennt `schluesselLaenge=<n>`, `aufgabe.schluessel-getroffen` nennt Benutzer, Board, Aufgabe, `wiedergeoeffnet=nein` | 0 Treffer (geprobt: Schlüssel wird nicht gelesen) | 0 Treffer | **Muss** |
| H2 | Wettlauf-Verlierer (Fang von 2627) | die Zeile `aufgabe.schluessel-wettlauf` hängt **keine** Ausnahme an: die Meldung von SQL Server lautet `…The duplicate key value is (1, MARKENWORT-ZETA-4711).` (**geprobt**: die Meldung nennt den Wert) | — | 0 Treffer; kein `Log.…(ausnahme, …)` im Fang | **Muss** (Geheimnis im Protokoll, im **normalen** Betrieb erreichbar) |
| H3 | Abweisungen: `key.ungueltig`, `zustaendige.unbekannt` mit `key`, `anfrage.ungueltig`, 413, 415, 403, 404 | Zeile `aufgabe.abgewiesen … grund=…` ohne Schlüssel; Antwortkörper **echot den Wert nie** (`{"fehler":"key.ungueltig"}`) | wie heute | wie heute | Muss |
| H4 | 500-Pfad (andere Verletzung, Truncation 2628, Datenbankfehler) | Zeile `Error` mit Benutzer, Board, Ergebnis — **ohne** `SqlException.Message` (sie nennt den Wert: **geprobt** `Truncated value: 'xxx…'`) | — | Message nur gekürzt oder gar nicht | Sollte (nur über Injektion) |
| H5 | Historie und Antwort | der Eintrag der Anlage nennt den Schlüssel, lesbar für jeden mit Sicht auf das Board (so beschlossen, ADR-0100 Nr. 3.3); für A2 (ohne Sicht) **404**; Schlüssel gehören nicht in Geheimnisse — Text für die Beschreibung des Wegs: „Der Schlüssel ist für alle sichtbar, die das Board sehen“ | — | Hinweis in der Beschreibung | Sollte |
| H6 | Ereignisstrom | `aufgabe.angelegt` mit `key` erscheint nur für Abonnenten mit Sicht auf das Board; ein Fremder erhält **keine** Meldung (Probe mit zweitem Strom von A2) | — | keine Meldung für A2 | **Muss** |
| H7 | `Date`-freier Vergleich der Fehlerkörper | Fehlerkörper von A1–A3 tragen keine Anfragekennung, keinen Zeitstempel, keinen Boardnamen | `{"fehler":"…"}` (geprobt) | gleich | Muss |

### I — Datenbank als letzte Linie (Kriterium 3 der ADR; Rohinsert, ohne die Anwendung)

Aufbau: eigene Testdatenbank nach dem Einspielen der Migration 0049; Zeilen per `INSERT` am Code vorbei. Diese Zeilen sind die Versicherung, wenn der Code die Vorabfrage oder die Normalisierung vergisst.

| # | Rohinsert | Erwartung | heute | Gewicht |
|---|---|---|---|---|
| I1 | zweite Zeile `(Board 1, 'k4', Karte B)` neben `(1, 'k4', Karte A)` | **2627** `PK_AufgabeSchluessel` | — (Tabelle fehlt: `dbo.AufgabeSchluessel` nicht vorhanden, Migration 0049 fehlt auf `karte/39`) | Muss |
| I2 | zweiter Schlüssel für dieselbe Karte `(1, 'k5', Karte A)` | **2627** `UQ_AufgabeSchluessel_Karte` (andere Beschränkung, anderer Name) | — | Muss |
| I3 | Zeile ohne Platz `(2, 'k4', Karte A)` | **547** `FK_AufgabeSchluessel_Platz` | — | Muss |
| I4 | `DELETE dbo.Platz` für die Karte mit Schlüssel | **547** (kein Kaskade, fail-fast) | — | Muss |
| I5 | `'K4'` neben `'k4'` am selben Board | beide da (Kollation `Latin1_General_100_BIN2`); Gegenprobe `'ä'` NFC neben NFD: beide da — die **Anwendung** muss NFC machen | **geprobt** auf Probetabelle: `'K4'` neben `'k4'`: beide da | Muss |
| I6 | `'k4 '` (Leerzeichen am Ende) neben `'k4'` | **2627** (SQL Server füllt auf, **geprobt**: `The duplicate key value is (1, k4 )`) — beweist, dass die Normalisierung vor dem Einfügen laufen **muss**; NBSP am Ende ist dagegen ein anderer Wert (**geprobt**: beide da) | **geprobt** (Probetabelle) | Muss |
| I7 | 257 UTF-16-Einheiten | Fehler **2628** (Verbindung mit `ANSI_WARNINGS ON`); mit `SET ANSI_WARNINGS OFF` wird **still auf 256 abgeschnitten** (**geprobt**) → der Code darf die Länge nie der Spalte überlassen und die Verbindung nie umstellen. Probe: `grep -rn "ANSI_WARNINGS"` auf dem Stand des Baus leer | **geprobt** | Sollte (nur über Verbindungsumstellung) |
| I8 | `CK_AufgabeSchluessel_Laenge`: 1 Einheit (`DATALENGTH` 2 → ok), 0 Einheiten, 513 Byte | 0 Einheiten und > 512 Byte → **547** | — | Muss |
| I9 | Migration zweimal einspielen | idempotent, kein Fehler, kein Datenverlust, Schema gleich (`0049` prüft jeden Schritt zuerst) | — | Muss |
| I10 | Abfrage nur mit Parametern | `SucheAsync` und `FuegeEinAsync` benutzen Parameter `NVARCHAR(256)`, **kein** Text mit eingebettetem Wert; die Suche vergleicht binär (Spaltenkollation, nicht die der Datenbank) | — | Muss |

## Mutanten (jeder muss mindestens eine Zeile rot machen; sonst misst die Probe nicht)

| Mutant | rot in |
|---|---|
| M1 Suche **vor** der Rechteprüfung (Schlüssel wird vor `FindeSichtbaresAsync` gesucht oder `key.ungueltig` vor dem Recht) | A1, A3, A10 |
| M2 Fang entfernt (Verlierer bekommt 500 oder Dublette) | C1, C6 |
| M3 Fang fängt **jede** 2627 | C11, I2 |
| M4 Fang antwortet 409 statt 200 | C1, C6 |
| M5 Wiederholung ohne Grenze (Schleife statt genau einer) | C7 |
| M6 Vorabfrage auf Rohtext, Einfügen auf Speicherform (oder umgekehrt) | C2, D1, D3 |
| M7 Treffer schreibt (Version, Historie, Spaltenwechsel, Nummer, Meldung) | E1, E6 |
| M8 Schlüssel ohne `BoardId` im Suchprädikat oder in der Tabelle | B1, B2, B3 |
| M9 Länge vor NFC gezählt | D6, D7 |
| M10 Schlüssel im Protokoll / `Message` des Fangs in der Zeile | H1, H2 |
| M11 Nummer vor dem Schlüssel geholt | C1, C6, C10 |
| M12 `Einzeiler` ersetzt durch Trim | D8–D10 |
| M13 Treffer nach Kürzel-/Spaltenprüfung | E2 |
| M14 `key` im Ereignisstrom für Fremde | H6 |
| M15 `Schluesselregel` kennt `key: null` als Fehler / als Text `"null"` | D13 |

Jede Zeile mit Zähler braucht eine **Positivkontrolle** (Skill `test-ehrlichkeit`): der Test beweist erst, dass der Zähler **zählt** (K1/K2 verändern ihn), dann, dass die Wiederholung ihn nicht verändert.

## Entscheidungen offen (alle mit Empfehlung; keine hält den Bau auf)

| # | Frage | Empfehlung | Gewicht, wenn anders |
|---|---|---|---|
| E1 | R00146 nennt für das einzelne Surrogat `key.ungueltig`; die eine JSON-Tür antwortet **vor** jedem Feld mit `anfrage.ungueltig` (**geprobt**), auch für `titel` | Der Test erwartet `anfrage.ungueltig`; Kriterium in R00146 anpassen (Wortlaut, kein Schaden) | Sollte |
| E2 | `key` falschen Typs: 400 in der Tür vor dem Recht oder erst nach dem Recht? | In der Tür, wie `zustaendige`, `spalte`: die Antwort hängt nie vom Board ab, also kein Orakel; das Kriterium „byte-gleich mit **ungültigem** Schlüssel“ gilt für **Text** ungültiger Form, nicht für falschen Typ — in R00146 klarstellen | Sollte |
| E3 | `key: null` | wie fehlend (wie `zustaendige: null`) | Sollte |
| E4 | Reihenfolge der Formfehler bei mehreren falschen Feldern | Titel → Zuständige → `board.fehlt` → `key.ungueltig`; `key` ohne `board` ist `board.fehlt` (I0098 trägt `key.ungueltig` nach) | Sollte |
| E5 | `Idempotency-Key`-Kopf als zweiter Weg? | Nein: ein Name, ein Weg (`key`); in der Beschreibung ein Satz, dass der Kopf nicht gelesen wird, sonst erwartet ein Agent Idempotenz, die nicht eintritt | Sollte |
| E6 | `zeitpunkt` bei Treffer: Frist prüfen oder ignorieren? | Wie ADR-0100: Form und Recht gelten, **Frist zu früh** nach Ablauf kann 400 sein; für die Idempotenz nach Stunden Frist besser: Treffer vor Fristprüfung, Recht aber vorher (Nachtragsrecht bleibt Pflicht, A11). Erst mit dem Betreiber, wenn ein Sensor `zeitpunkt` sendet | Sollte |
| E7 | Länge in Codepunkten der **Speicherform** (nicht des Rohwerts) | Ja, wie jede Feldregel (`Einzeiler.IstLaenger`) | Sollte |
| E8 | Treffer vor Spaltenprüfung | Ja: eine Wiederholung nach Spaltenumbau, Stilllegung der Zuständigen oder Löschung der Spalte antwortet weiter 200, damit sie idempotent bleibt; ändert die Reihenfolge in `AufgabeAnlegen.SpeichereAsync` (Anlageort-Suche mit `spalteId` erst nach dem Treffer) | Sollte |
| E9 | `PATCH` mit `key` | bleibt 400 `anfrage.ungueltig` (unbekanntes Feld); R00146 (Kriterium „unveränderlich“) beschreibt den Zustand, nicht die Antwort | Sollte |

## Nicht abgedeckt

- **L3 Proxy/Webserver**: das Projekt konfiguriert keinen; Kestrel steht direkt davor.
- **Timing-Orakel** über Antwortzeiten: nicht gewertet (vor dem Recht gibt es keinen Zweig auf `key`; ein Treffer ist nur für den sichtbar, der die Karte ohnehin sieht). Zeitreihen mit ≥ 200 gemischten Aufrufen nur, falls A1/A3 je byte-ungleich wären.
- **Große Last** (Tausende gleichzeitige Anlagen): Teil von #174 / Lasttests auf Ansage; hier genügt C1 mit 20.
- **Sammel-Anlegen** (I0096), **Zurückholen** (I0111), **Filter** (I0035/F0113), **Platz löschen** (I0112): Verträge stehen in G4–G6, die Proben folgen mit den Karten.
- **Oberfläche**: der Dialog sendet keinen Schlüssel (ADR-0016 Entscheidung 6 C); keine Browserprobe nötig.
- **Datenschutz**: ein Sensor kann personenbezogene Daten als Schlüssel senden; sie stehen in der Historie. Fragen dazu gehören nicht in diese Matrix (Sammelkarte „Ohne Mensch nicht lösbar“, Hinweis H5).
