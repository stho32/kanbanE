# Angriffsmatrix I0037 — Reservieren und freigeben: ein Schloss je Aufgabe gehört dem Paar (Benutzer, Kennung), die Kennung ist Eingabe und kein Ausweis, Sicht und Recht stehen vor der Kennung, und die Datenbank entscheidet den Wettlauf

Karte #37 · R00145 · WBS I0037, F0116 (B1481–B1489), F0117 (B1490–B1494) · Zweig karte/37 (Stand 002e064b) · Grundlage ADR-0099 (Festlegungen 1–15, Pre-Mortem), A00154, PO #37 (Zeilen 542–546 der po-entscheidungen.md). Nachbarn lesend: Angriffsmatrix-I0089 (Wirkung, Welt des Eingeladenen), -I0090 (Sichtbarkeit, Lesewege), -I0093 (Superadmin, gelöschtes und archiviertes Board), -I0032 (Agent, Wer-Kopf).

Schutzziel: Ein lebendes Schloss hält genau eine Instanz (Benutzer des Keys oder der Sitzung plus Kennung) und löst sich nur durch sie, durch einen Menschen mit `bearbeiten` oder durch den Superadmin. Die Kennung ist frei gewählte Eingabe: sie gibt kein Recht, öffnet keine Sicht, wird nie gefaltet, gekürzt oder umkodiert, steht nie im Protokoll und gelangt nie in eine Abfrage anders als als Parameter. Wer eine Aufgabe nicht sieht, bekommt dieselbe Antwort wie für eine, die es nicht gibt. Der Wettlauf zweier Instanzen endet immer mit genau einem Gewinner und nie mit 500. Eine Reservierung richtet nichts an der Aufgabe an (kein Versionssprung, keine Sperre für Menschen).

Akteure (Welt aus R00145):
- A0 ohne Konto
- `entw`, `reviewer` — Agenten-Personen von `st`, Key „factory“ (Aufruf mit Key und `X-KanbanE-Wer`); `rev` — Agent von `tk`, Key „nacht“
- `st` Mensch mit `bearbeiten` auf „Entwicklung“ (E), Sitzung oder Key ohne Wer-Kopf; `tk` ebenso
- `mi` Mensch mit `bearbeiten` auf E (Sitzung)
- `jb` auf E nur eingeladen (Sitzung und Key)
- `fr` ohne jedes Recht (Unsichtbarer); `st` zählt auf „Personal“ (P) als Unsichtbarer (Aufgabe „Gehalt prüfen“ nur auf P)
- `sa` Superadmin ohne eine `BoardRecht`-Zeile (Sitzung und Key)
- Boards zusätzlich: „Altakte“ (gelöscht) und „Altsystem“ (archiviert), je eine Aufgabe nur dort
- Aufgaben: `entwicklung#1` frei · `entwicklung#2` von `st`/`lauf-7` gehalten (Person `entw`) · `G1` „Gehalt prüfen“ nur auf P · `V1` verwaist (ohne Platz) · `X` unbekannte Guid
- Marker `zqx7marke` als Kennung und in jedem Textfeld, das ins Protokoll gelangen könnte

Linien:
- L1 Unit und Integration im Framework gegen die Interactors (`GestellteUhr`, Haken, Zähler, Zwei-Verbindungen-Wettlauf)
- L2 echtes Programm über den Einstieg (Kestrel mit TLS, eigene Test-Datenbank, API-Treiber); jede Kopf-, Pfad-, Methoden- und Übertragungsvariante läuft hier, Kopfvarianten mit rohem Socket (HTTP/1.1 über TLS, ALPN `http/1.1`) **und** mit HTTP/2 (`curl --http2`)
- L3 vorgelagerter Server: nicht abgedeckt — das Projekt konfiguriert keinen (Kestrel direkt, nur TLS, HTTP/2 über ALPN ist an)

Spalten: M/S = Muss (Sicherheit: Grenze umgangen, Eingabe von außen richtet Schaden an, Geheimnis offen; Nutzerschaden: falscher Stand, doppelte Vergabe, Absturz, Programm nicht bedienbar) oder Sollte (hält nichts auf, kein Schaden). „heute“: `rot` = Weg fehlt (Beleg: `grep -rIn -i reservierung Source` und `grep -rIn "X-KanbanE-Instanz\|AufgabeReservierung" Source` am Stand 002e064b treffen nur `Portreservierung`, `Infotakt.Reserviere`; kein Weg `…/reservierung`, keine Tabelle, kein Leser des Kopfs) · `grün*` = der Bestand antwortet laut Lesung richtig (die erste Fahrt bestätigt es, die Zeile bleibt als Regression) · `Kestrel geprobt` = Verhalten des Servers gegen eine kleine Wegwerf-Anwendung auf demselben Framework (net10, Kestrel mit TLS) gemessen, nicht gegen kanbanE.

„Unverändert“ heißt je Zeile: Zeilenzahl und Inhalt von `dbo.AufgabeReservierung` (BenutzerId, PersonId, Instanz, Beginn), Historienzeilen der Aufgabe, Meldungen an den Verteiler, `Version` und `GeaendertAm` der Aufgabe vorher/nachher gleich.

## Kontrollpaar (muss heute UND danach gelten, sonst misst die Matrix nichts)

- K1 `entw` (Key „factory“, `X-KanbanE-Wer: entw`) ruft `POST /api/aufgaben/{entwicklung#1}/reservierung` mit `X-KanbanE-Instanz: lauf-7` → 200 mit `person {kuerzel: entw, name}`, `instanz: lauf-7`, `beginn`, `laeuftAb = beginn + 24 h`; Zeile, eine Historie `aufgabe.reserviert`, eine Meldung. **Heute: rot (404 vom Router bzw. nicht gefahren), danach: 200** — K1 ist die einzige Zeile, die heute und danach gleich geprüft wird, die Gegenprobe steht in K2.
- K2 `mi` (Sitzung) ruft `DELETE` am selben Pfad auf eine von `lauf-7` gehaltene Aufgabe → 204, Zeile weg, eine Historie `aufgabe.freigegeben` mit `mi`; derselbe Aufruf von `jb` → 403 `recht.fehlt`, von `fr` → 404 `aufgabe.nicht-gefunden`.
- K3 Vorbedingung der Welt, vor und nach jedem Lauf (Zählung, nicht Annahme): `dbo.AufgabeReservierung` hat 0 Zeilen, `sa` hat 0 `BoardRecht`-Zeilen, Test-Datenbank hat `READ_COMMITTED_SNAPSHOT` an (wie Betrieb: `Datenbankeinstellung.cs`) und die Standard-Kollation `Latin1_General_100_CI_AS_SC_UTF8` (der Vergleich der Kennung muss trotzdem ordinal sein, siehe A11).
- K4 Positivkontrolle im selben Lauf: jeder Aufruf, den eine Abweisung bekommt, geht mit gleichem gültigen Kopf an `mi`/`entw` in frischer Welt mit 200/204 durch — eine Zeile, die schon als berechtigter Akteur 400/413 liefert, beweist nichts.
- K5 Wegmenge: die Zählung der Wege mit Wirkung `aufgabe` steigt um genau 2 (`POST` und `DELETE` `/api/aufgaben/{guid}/reservierung`); sonst ist die Matrix gegen den falschen Stand gefahren.

---

## A — Form des Instanz-Kopfs (Kandidat 1)

Regel (ADR-0099 Festlegung 3): höchstens einmal, nicht leer, `^[A-Za-z0-9._-]{1,64}$`, ordinal, nie gefaltet, nie getrimmt, nie dekodiert. `KeinKopf` (Zeile fehlt) ist etwas anderes als `Ungueltig` (Zeile da, aber leer oder falsch). Akteur `entw` (Key, Wer), Weg `POST` auf `entwicklung#1` (frei), wenn nicht anders genannt; jede Zeile prüft **auch** `DELETE` auf `entwicklung#2` mit demselben Kopf (Form gilt dort, wenn der Kopf da ist: 400 `instanz.ungueltig`, Zeile unverändert).

Was der Server der Anwendung liefert (Kestrel geprobt, kein Modell — Messung vom 2026-12-14):

| Roh gesendet (HTTP/1.1 über TLS) | Anwendung sieht | HTTP/2 |
|---|---|---|
| `lauf-7` einmal | 1 Wert `lauf-7` | gleich |
| `lauf-7␠␠` (Leerzeichen hinten) / `␠␠lauf-7` / Tab hinten | 1 Wert `lauf-7` (Kestrel trimmt Rand-Leerraum) | hinten: Wert **mit** Leerraum (`lauf-7␠␠`, Länge 8); vorn: getrimmt |
| `lauf 7` | 1 Wert `lauf 7` | gleich |
| zwei Zeilen `lauf-7` / `lauf-7` | 2 Werte; `ToString()` ergibt `lauf-7,lauf-7` | gleich |
| Zeile 1 leer, Zeile 2 `lauf-7` | 2 Werte `""`, `lauf-7`; **`ToString()` ergibt `lauf-7`** | — |
| `lauf-7, lauf-8` | 1 Wert mit Komma | gleich |
| leer (`X-KanbanE-Instanz:`) | 1 Wert `""` (Anzahl 1, nicht 0) | `-H 'X-KanbanE-Instanz;'` ebenso 1 leerer Wert; `-H 'X-KanbanE-Instanz:'` entfernt den Kopf (Anzahl 0) |
| NUL im Wert, Byte 0xE4 (Latin-1), Zeilenumbruch-Fortsetzung (obs-fold), Leerraum vor dem Doppelpunkt | Kestrel antwortet selbst 400 (leerer Rumpf, kein Fehlercode der Anwendung) | — |
| UTF-8 `l‹а›uf-7` (kyrillisches а) | 1 Wert mit dem Zeichen U+0430, Länge 6 (UTF-8 decodiert) | gleich |
| `lauf%2D7` | 1 Wert `lauf%2D7` (nie dekodiert) | gleich |
| 64 / 65 / 9 000 Zeichen | Wert ganz da (Gesamtgrenze der Kopfzeilen 32 KiB, darüber 431 von Kestrel) | gleich |
| bares LF im Wert (`lauf-7\nX-Evil: 1`) | Kopf `lauf-7` plus ein zweiter Kopf `X-Evil` (Kestrel zerlegt) | — |
| Kopfname `x-kanbane-INSTANZ` | derselbe Kopf (Namen sind unabhängig von Groß/Klein) | — |

| # | Variante | Anfrage | Erwartung (L2) | M/S | heute |
|---|---|---|---|---|---|
| A1 | Kontrolle: gültig | `lauf-7` | 200 (K1) | Muss | rot |
| A2 | Kopf fehlt | keine Zeile | 400 `instanz.fehlt`, unverändert | Muss | rot |
| A3 | leerer Wert | `X-KanbanE-Instanz:` (HTTP/1.1) und `;` (HTTP/2) | 400 **`instanz.ungueltig`** (nicht `fehlt`; Zeile da, Wert leer), unverändert | Muss (Entscheidung E5) | rot |
| A4 | Länge | `a` · 64×`a` · 65×`a` · 9 000×`a` | 200 · 200 · 400 `instanz.ungueltig` · 400 `instanz.ungueltig`; Grenze 64 hält mit dem `CHECK` der Tabelle (`DATALENGTH BETWEEN 1 AND 64`) zusammen — der Wert 64 geht bis in die Zeile (Rücklese: Kennung 64 Zeichen gleich) | Muss | rot |
| A5 | zwei Zeilen gleich | `lauf-7`, `lauf-7` | 400 `instanz.ungueltig`, unverändert (nie das erste, nie `ToString()`) | Sollte | rot |
| A6 | zwei Zeilen, erste leer | `""`, `lauf-7` | 400 `instanz.ungueltig` — Falle: `StringValues.ToString()` ergibt `lauf-7` und bestünde den Regex | Sollte | rot |
| A7 | Komma-Liste | `lauf-7, lauf-8` | 400 `instanz.ungueltig` (kein Aufteilen, kein erstes Element) | Sollte | rot |
| A8 | innen Leerraum, Tab | `lauf 7` · `lauf\t7` | 400 `instanz.ungueltig` | Sollte | rot |
| A9 | Rand-Leerraum | HTTP/1.1: `lauf-7␠␠` und `␠lauf-7` · HTTP/2: `lauf-7␠␠` | HTTP/1.1: 200, **dieselbe Instanz** wie `lauf-7` (der Server trimmt, Kestrel geprobt); HTTP/2 hinten: 400 `instanz.ungueltig`. Die Abweichung zwischen den Protokollen steht in ADR-0099 Festlegung 3 und ist hingenommen (Entscheidung E1) | Sollte | rot |
| A10 | nicht-ASCII, Ähnliche | `lаuf-7` (kyrillisch) · `lauf-７` (Vollbreite 7) · `lauf-٣` (arabisch-indisch) · `ſauf-7` (langes s) · Kelvin-Zeichen `K` (U+212A) als `lauf-K` · `ıauf-7` (punktloses i) | 400 `instanz.ungueltig` für jede, **nie 500** und nie 200; Fallen: `\w`/`\d` in .NET sind Unicode, `RegexOptions.IgnoreCase`/Kultur faltet U+212A auf `k`; ein durchgelassener Wert trifft die `VARCHAR`-Spalte als `?` und den `CHECK` → 500 (Absturz) | Muss | rot |
| A11 | Groß/Klein: andere Instanz | `entwicklung#2` hält `lauf-7`; `entw` ruft `Lauf-7` / `LAUF-7` | 409 `reservierung.vergeben` (nicht 200 „verlängert“), Zeile unverändert; dazu `DELETE` mit `Lauf-7` von `entw` → 409; Falle: Standard-Kollation der Datenbank ist `CI_AS` — nur die Spaltenkollation `Latin1_General_100_BIN2` und ein Parameter ohne Faltung halten zwei Instanzen auseinander | Muss | rot |
| A12 | Prozent-Kodierung | `lauf%2D7` | 400 `instanz.ungueltig`; Mutant: Dekodieren macht daraus `lauf-7` und vereint zwei Instanzen | Muss (zwei Instanzen teilen ein Schloss) | rot |
| A13 | Kopfname | `x-kanbane-instanz: lauf-7` · `X-KanbanE-Instance` · `X-KanbanE-Instanz-` | erster: 200 wie `lauf-7`; die beiden anderen: 400 `instanz.fehlt` | Sollte | rot |
| A14 | Kennung an anderer Stelle | Query `?instanz=lauf-7` · Cookie `instanz=lauf-7` · Körper `{"instanz":"lauf-7"}` mit `Content-Type: application/json` · Kopf `Authorization` mit Zusatz | ohne Kopf: 400 `instanz.fehlt`; mit Körper: 400 `anfrage.ungueltig` (Leerkoerper vor der Kennung); nie 200 | Muss | rot |
| A15 | Kestrel weist ab | NUL · Byte 0xE4 · obs-fold · Leerraum vor dem Doppelpunkt | 400 von Kestrel (kein Fehlerkörper der Anwendung), unverändert, Protokoll der Anwendung nennt keinen Wert | Sollte | rot |
| A16 | Einschmuggeln | bares LF mit zweitem Kopf `lauf-7\nX-KanbanE-Instanz: lauf-8` · `\r\n`-Zeile | Server zerlegt in zwei Köpfe → A5 (400); nie 200 mit der zweiten Kennung | Sollte | rot |
| A17 | Reihenfolge der Formprüfung | `lauf 7` für A0 · `jb` · `fr` (Aufgabe `G1`) · `st` auf `X` | A0: 401 (Anmeldung zuerst); `jb`, `fr`, `st`, `mi`: je 400 `instanz.ungueltig`, byte-gleich zueinander (die Form hängt nie von Sicht oder Recht ab, also kein Orakel; Antwort enthält den Wert nicht) | Muss | rot |
| A18 | L1: `Instanzkennung.Lies` | Menge `[]`→`KeinKopf`; `[""]`→`Ungueltig`; `["lauf-7"]`→`Kennung`; `["lauf-7\n"]`→`Ungueltig` (Falle: `$` im .NET-Regex trifft vor einem End-LF); `["lauf-7","lauf-7"]`→`Ungueltig`; `[null]`; Länge 64/65; jedes ASCII-Zeichen 0x00–0x7F einzeln: genau `A–Z a–z 0–9 . _ -` gültig; Zeichenklassen Unicode wie A10 | wie angegeben; **Rücklese**: jede gültige Kennung geht durch `INSERT`/`SELECT` und kommt Byte für Byte gleich zurück (Gelerntes „Identität durch das Speicherformat rundlaufen lassen“) | Muss (A10), sonst Sollte | rot |

## B — Fremd freigeben (Kandidat 2)

Gegeben: `entwicklung#2` ist von `st`/`lauf-7` gehalten (Person `entw`), Beginn vor 1 h; jede Zeile prüft Zeile, Historie, Meldungen „unverändert“, außer wo „frei“ steht.

| # | Akteur | Anfrage | Erwartung (L2) | M/S | heute |
|---|---|---|---|---|---|
| B1 | `entw` (Key „factory“) | `DELETE` mit `lauf-7`, zweimal | 204 und 204; Zeile weg; **genau eine** Historie `aufgabe.freigegeben` (`AlterWert` nennt `lauf-7` und `entw`, `NeuerWert` leer), eine Meldung | Muss | rot |
| B2 | `entw` (Key „factory“) | `DELETE` mit `lauf-9` (gleiche Benutzerin, andere Kennung) | 409 `reservierung.vergeben`, Zeile unverändert | Muss | rot |
| B3 | `rev` (Key „nacht“, Benutzer `tk`) | `DELETE` mit `lauf-7` (gleiche Kennung, anderer Benutzer) | 409, Zeile unverändert — die Kennung gehört dem Paar, nicht dem Text (PO #37 Frage 2) | Muss | rot |
| B4 | `rev` | `DELETE` mit `lauf-9`; und **ohne** Kopf | je 409 (kein Kopf ist nicht „eigene“; Entscheidung E2) | Muss | rot |
| B5 | `rev` | `POST` mit `lauf-7` und mit `lauf-9` | je 409; `entwicklung#2` nennt weiter `entw`/`lauf-7` | Muss | rot |
| B6 | `st` (Key „factory“), **ohne** `X-KanbanE-Wer` | `DELETE` ohne Kopf, mit `lauf-9` | 204 (Key eines Menschen ohne Wer gilt als dieser Mensch, ADR-0072; in Kauf genommen). Historie nennt `st` als handelnde Person, nie `entw`. Bleibt als Regression stehen, der Schwäche wegen | Sollte | rot |
| B7 | `st` (Key „factory“) mit `X-KanbanE-Wer: entw` | `DELETE` mit `lauf-9` | **409**: die Art kommt aus der **handelnden** Person (`entw`, Agent), nicht aus dem Eigentümer des Keys; Mutant M2 „Art des Key-Eigentümers“ macht daraus 204 | Muss | rot |
| B8 | `st` (Key „factory“) mit `X-KanbanE-Wer: st` | `DELETE` mit `lauf-9` | 204 (eigene Person, Art Mensch) | Muss (Kontrolle zu B7) | rot |
| B9 | `rev` (Key „nacht“) mit `X-KanbanE-Wer: st` | `DELETE` mit `lauf-7` | 403 `wer.keine-vertretung` (kein anderer Mensch), Zeile unverändert, **vor** jeder Aufgabenprüfung (gilt auch für unbekannte und unsichtbare Aufgaben, byte-gleich) | Muss | grün* (A00120, Anmeldepflicht) |
| B10 | `entw`-Key mit Wer-Kopf einer stillgelegten / umbenannten / unbekannten Agenten-Person | `DELETE` / `POST` | 403 `wer.stillgelegt` / `wer.umbenannt` / `wer.unbekannt`, unverändert | Muss | grün* |
| B11 | `mi` (Sitzung, Mensch mit `bearbeiten`) | `DELETE` ohne Kopf, danach mit `lauf-9` | 204; Zeile weg; Historie `aufgabe.freigegeben` nennt **`mi`** als handelnde Person, `AlterWert` den Halter | Muss | rot |
| B12 | `sa` (Sitzung und Key, ohne Recht auf E) | `DELETE` | 204 über den Durchgriff; `Reservierung*`-Code nennt `IstSuperadmin` nirgends (H9) | Muss | rot |
| B13 | `jb` (eingeladen, Sitzung und Key; mit Kopf `lauf-7`, ohne Kopf) | `DELETE`, `POST` | 403 `recht.fehlt`, nie 204, nie 409, nie 400 (Form ausgenommen, A17); unverändert | Muss | rot |
| B14 | `fr`, `st` auf `G1` | `DELETE`, `POST` | 404 `aufgabe.nicht-gefunden`, nie 204 (kein „frei gemacht“ als Orakel), unverändert | Muss | rot |
| B15 | `mi` | `DELETE` auf eine **nie reservierte** Aufgabe und auf eine mit **abgelaufener** Zeile (Beginn −24 h) | 204 ohne Wirkung: keine Historie, keine Meldung, Zeile (abgelaufen) bleibt liegen, Version gleich | Muss (R00145) | rot |
| B16 | `jb`/`fr` | `DELETE` auf eine nie reservierte Aufgabe | 403 / 404, **nicht** 204 — Recht und Sicht stehen vor „kein Schloss“ | Muss | rot |
| B17 | Halter stillgelegt | Person `entw` stillgelegt (Benutzer `st` aktiv); `st` mit `lauf-7` | `DELETE` → 204 (Besitz hängt am Benutzer, nicht an der Person); `POST` mit `lauf-7` → 200 verlängert, Person = handelnde Person; Lesen nennt die heutige Person | Sollte | rot |
| B18 | Halter gelöscht/gesperrt | Key von `st` widerrufen, Benutzer gesperrt | Aufrufe mit dem Key → 401 (nicht 409, nicht 500); Mensch `mi` löst das Schloss weiter (204) | Muss | grün* (Anmeldepflicht) / rot |
| B19 | Art kippt zwischen Anmeldung und Prüfung | Person von Mensch zu Agent geändert, falls der Weg besteht, sonst entfällt | die Art wird in der Transaktion gelesen, nie aus Sitzung, Cache oder Kopf (Mutant M3) | Sollte | rot |
| B20 | Körper am `DELETE` | `{}` · `x` · 1 Byte | 400 `anfrage.ungueltig` (Leerkoerper), Zeile unverändert, **auch für `jb`/`fr`** (Körper vor Sicht, hängt nicht vom Objekt ab) | Muss | rot |

Zusatz Mensch-Fenster: Eine fremde Person löst nur, wenn `bearbeiten` gilt; ein Mensch **ohne** `bearbeiten`, aber mit Sicht, ist per Definition ein Eingeladener (B13). Ein Agent löst nie ein fremdes Schloss (Leitplanke 6), auch nicht mit dem Key eines Superadmins: `sa`-Key mit `Wer: <Agent>` → 409 (die handelnde Person entscheidet; Durchgriff gibt Recht, nicht Art).

## C — Sicht und Recht vor „Kopf fehlt“ (Kandidat 3)

Reihenfolge (Festlegung 5): 401 → Kennung (`400 aufgabe.ungueltig`) → Körper (`413`/`400 anfrage.ungueltig`) → Form des Kopfs, wenn er da ist (`400 instanz.ungueltig`) → Transaktion: **sichtbar (404) → Recht (403) → Kopf fehlt (400, nur Reservieren)** → Versuch.

Antwortraster (jede Zelle: Status und Fehlercode, **Sitzung und Key** je Zeile, beide Wege; Spalten = Kopf):

| Akteur / Aufgabe | Kopf fehlt | Kopf gültig `lauf-7` | Kopf ungültig `lauf 7` |
|---|---|---|---|
| A0 (kein Konto, Key ungültig/widerrufen, Sitzung abgemeldet) | 401 | 401 | 401 |
| `jb` auf `entwicklung#1` (eingeladen) | **403 `recht.fehlt`** | 403 | 400 `instanz.ungueltig` |
| `st`/`fr` auf `G1` (unsichtbar) | **404 `aufgabe.nicht-gefunden`** | 404 | 400 |
| beliebiger Akteur auf `X` (gibt es nicht) | 404, **byte-gleich** zu `G1` | 404 | 400 |
| `mi` auf `entwicklung#1`, Weg `POST` | **400 `instanz.fehlt`** | 200 (K1/B-Zeilen) | 400 `instanz.ungueltig` |
| `mi` auf `entwicklung#1`, Weg `DELETE` | 204 | 204 / 409 | 400 `instanz.ungueltig` |
| `sa` auf `G1` / `entwicklung#1` | 400 `instanz.fehlt` / 400 | 200 / 200 | 400 |

| # | Variante | Anfrage | Erwartung (L2) | M/S | heute |
|---|---|---|---|---|---|
| C1 | Raster oben, Sitzung **und** Key (`jb` mit Key ohne Wer; `st` mit Key ohne Wer; `mi` Sitzung) | 7 Zeilen × 3 Spalten × 2 Wege × 2 Zugänge | jede Zelle wie angegeben, unverändert; kein Weg liefert 400 `instanz.fehlt` an `jb`, `fr` oder auf `X` | Muss | rot |
| C2 | Allquantor des Eingeladenen (ADR-0088) und des Unsichtbaren (ADR-0089) | die vorhandenen Tests, die die Wegliste abtasten, fahren **ohne Kopf** über die neuen Wege | Eingeladener bekommt 403, Unsichtbarer 404 an **beiden** Wegen, ohne dass der Test angepasst wird; die Zählung der abgetasteten Wege steigt um 2 (K5) | Muss | rot (Wege fehlen in der Wegliste) |
| C3 | 404 byte-gleich | `G1` (existiert, unsichtbar) gegen `X` (Guid nie vergeben, **anders**), gegen eine Guid in Großschreibung/32 Stellen ohne Striche/in Klammern | Status, **alle** Antwortköpfe außer Datum und Anfragekennung, Körper (nach Ersetzen der Guid, wenn sie im Körper steht — sie darf nicht im Körper stehen), Content-Length gleich; mit und ohne Kopf; `POST` und `DELETE` | Muss | rot |
| C4 | Gelöschtes Board | Aufgabe `Altakte#1` nur dort (auch mit Schloss aus der Zeit davor); `mi` (Administrator), `st`, `fr`, `sa` Sitzung, `sa` Key | 404 `aufgabe.nicht-gefunden` byte-gleich zu `X`, **auch für `sa`**; Zeile/Historie unverändert; Mutant M5 „Aufgabe existiert“ statt `LiesSichtbareDerAufgabeAsync` lässt `sa` durch (derselbe Fehler wie I0093 S6.2 in Bestandswegen) | Muss | rot |
| C5 | Archiviertes Board | `Altsystem#1` ebenso | 404 für jeden, auch `sa`; kein Lösen eines Schlosses durch das Archiv hindurch (der Halter wartet bis Ablauf oder I0111) | Muss | rot |
| C6 | Verwaist (kein Platz, nie auf einem Board) | `V1` | `sa`: 200/204 (Bestand: Superadmin sieht Verwaiste), alle anderen 404 (Festlegung 15 für „nur auf gelöschtem Board“: 404 für jeden) | Sollte | rot |
| C7 | Aufgabe auf zwei Boards | Recht `bearbeiten` nur auf P, Aufgabe liegt auf E (eingeladen) und P | 200 (`Bearbeitungsrecht.Gilt` über irgendein sichtbares Board); `bearbeiten` nur auf einem **gelöschten** Board: 404 | Sollte | rot |
| C8 | Sicht-Orakel über die Kopfform | `fr` ruft `G1` und `X` mit gültigem, ungültigem und ohne Kopf, je 30 Mal in zufälliger Reihenfolge | die Mengen der Antworten für `G1` und `X` sind je Spalte gleich (404/404/400); Antwortzeiten nur als Hinweis (Lastgrenze beachten, Kontrollpaar `mi` auf `entwicklung#1`) | Muss | rot |
| C9 | Existenz vor Sicht (Mutant M6) | Interactor prüft „Aufgabe existiert“ vor der Sicht und meldet „Kopf fehlt“ für Existierende | `fr` ohne Kopf: `G1` 404 und `X` 404 (kein 400 für `G1`); der Test ist rot gegen den Mutanten | Muss | rot |
| C10 | Aufgabenkennung | `/api/aufgaben/abc/reservierung` · leer · 37 Zeichen · SQL-Fragmente `' OR 1=1--` · Nullbyte `%00` · sehr lang (5 000) | 400 `aufgabe.ungueltig` vor Körper, Kopf und Recht, für jeden Akteur gleich (A0 ausgenommen: 401); nie 500 | Muss | rot |
| C11 | Rechteentzug in der Lücke | `mi` verliert `bearbeiten`, nachdem die Sicht gelesen wurde (Haken) | Ergebnis 200 oder 403, nie 500; Zeile entspricht der Antwort; keine Meldung ohne Zeile | Sollte | rot |

## D — Wettlauf (Kandidat 4)

Regel: eine Zeile je Aufgabe (PK), bedingtes `UPDATE` (eigene oder abgelaufene Zeile), sonst `INSERT … WHERE NOT EXISTS (… UPDLOCK, HOLDLOCK)`; `2627` gilt wie „vergeben“. Deterministisch zuerst (Haken zwischen den beiden Schritten, Halter behalten — nicht nur Threads mit Barrier), danach der 20×20-Lauf als Beobachtung. Jede Zeile: nie 500, nie 1205 sichtbar, Zeilenzahl ≤ 1.

| # | Variante | Ablauf | Erwartung | M/S | heute |
|---|---|---|---|---|---|
| D1 | Zwei Instanzen, freie Aufgabe (L2) | `lauf-7` (`st`) und `lauf-8` (`tk`) je 20× gleichzeitig auf `entwicklung#1` | genau eine Instanz hält; jeder Aufruf der anderen 409; Antworten der Gewinnerin 200 (erster) und 200 (Verlängern); 0×500; eine Zeile; **eine** Historie `aufgabe.reserviert`; Meldungen = 1 je Board | Muss | rot |
| D2 | Haken zwischen UPDATE (keine Zeile) und INSERT (L1) | Aufruf A hält nach dem UPDATE an; Aufruf B läuft komplett durch (`Neu`); A setzt fort | A: `Vergeben` (409), nicht 500 (`2627`); eine Zeile von B; eine Historie; Mutant M7 „`WHERE NOT EXISTS` weg“ → `2627` als 500 | Muss | rot |
| D3 | Abgelaufene Zeile, zwei Übernehmer (L1, Haken zwischen Lesen und UPDATE) | Zeile Beginn −25 h; `lauf-8` und `lauf-9` gleichzeitig | genau eine `Uebernommen` (Historie mit `AlterWert` des abgelaufenen Halters, **eine**), die andere 409; eine Zeile; 1000 Runden (Probe der ADR) | Muss | rot |
| D4 | Verlängern gegen Übernehmen | Halter verlängert genau in dem Moment, in dem ein anderer die (gerade ablaufende) Zeile übernimmt (Beginn −24 h + 1 Tick) | eine Zeile, ein Halter; nie beide „200“; die Historie nennt jeden Wechsel genau einmal | Muss | rot |
| D5 | Freigeben gegen Reservieren (selbe Instanz) | Halter `entw`/`lauf-7` gibt frei, **während** `reviewer`/`lauf-7` reserviert; Haken in beiden Reihenfolgen deterministisch | Endzustand ∈ {Zeile weg + Historie `freigegeben` + (falls nach dem Lösen) neue Zeile `Neu`; Zeile mit neuem Beginn ohne Historie}; nie „Zeile weg ohne Historie“, nie „Historie `freigegeben` und Zeile noch von `entw`“; kein 500 | Muss | rot |
| D6 | Freigeben gegen Reservieren (fremder Agent) | `mi` löst `lauf-7`, gleichzeitig `rev` (`lauf-8`) reserviert die lebende Aufgabe | `rev` bekommt 409 **oder** (nach dem Lösen) 200 `Neu`; Endzustand entspricht der Antwortfolge; keine Zeile von `lauf-7` danach, wenn `mi` 204 hatte | Muss | rot |
| D7 | Zwei Freigaben gleichzeitig | `entw` und `mi` je `DELETE` zugleich (Haken nach dem gesperrten Lesen) | beide 204; **genau eine** Historie `freigegeben` (nie zwei, nie null); eine Meldung | Muss | rot |
| D8 | Verlängern gegen Verlängern | `entw` und `reviewer` mit `lauf-7` je 20× gleichzeitig | alle 200; eine Zeile; Beginn = der spätere; Person = die des letzten Schreibers; Historie +0; Meldungen +0 | Sollte | rot |
| D9 | Zwei Programme, eine Datenbank | D1 mit zwei Verbindungen (L1) und, falls die Umgebung zwei Prozesse trägt, zwei Programmen (L2) | wie D1 — die Entscheidung trifft die Datenbank | Muss | rot |
| D10 | Fremdschlüssel in der Lücke | zwischen Sicht und Versuch wird die Aufgabe/Person/der Benutzer unbrauchbar (Haken) | Ergebnis 404/401/409 oder 200 mit folgenloser Zeile; **nie 500 durch `547`** | Sollte (nur über Haken erreichbar) | rot |
| D11 | Meldung erst nach dem Commit | Haken vor dem Commit wirft | keine Zeile, keine Historie, **keine** Meldung (der Verteiler bekommt nichts); Antwort 500 mit Protokollzeile | Sollte (Fehlerinjektion) | rot |
| D12 | Arbeit je Aufruf konstant | Zähler der Datenbankaufrufe in den Fällen `Neu`, `Verlaengert`, `Uebernommen`, `Vergeben` mit 1, 10, 200 bestehenden Zeilen | dieselbe feste Zahl je Fall (höchstens zwei Anweisungen im Versuch) und gleich für alle Anzahlen; Lesen der Aufgabe mit und ohne Reservierung gleich viele Abfragen | Sollte | rot |
| D13 | Isolation | Lauf D1/D3 mit `READ_COMMITTED_SNAPSHOT` an (Betrieb) und aus | gleicher Ausgang; die Test-DB meldet den Zustand im Bericht | Sollte | rot |

Nicht abgedeckt: Verklemmung 1205 als Verlierer (die ADR-Probe zeigte 0 bei 2×1500 + 1000 Runden; ein Weg über die API, sie zu erzwingen, ist nicht erkennbar; ein Test, der 1205 künstlich wirft, wäre Fehlerinjektion).

## E — Frist (Kandidat 5)

Regel: lebend ⇔ `jetzt − Beginn < 24 h` (genau 24 h ist frei). Zwei Ausdrucksformen: C# `Reservierungsfrist.Gilt` und SQL `Reservierungssicht.Lebend` (`Beginn > DATEADD(HOUR, -24, @Jetzt)`); Lesen, Filter (F0114) und Versuch nehmen das SQL. „Jetzt“ nur aus `TimeProvider` und als `@Jetzt`.

Äquivalenzwächter (L1 und SQL gegen die echte Datenbank), Beginn relativ zu `jetzt`, je Zeile **dieselbe Antwort in C#, Lesen und Versuch**:

| # | Beginn | Zustand | Lesen | Versuch einer anderen Instanz | M/S | heute |
|---|---|---|---|---|---|---|
| E1 | `jetzt − 24 h − 1 Tick` | frei | `reservierung: null` | 200 `Uebernommen` | Sollte | rot |
| E2 | `jetzt − 24 h` | **frei** (genau 24 h) | `null`, byte-gleich zu nie reserviert | 200 `Uebernommen`, Historie mit `AlterWert` | Sollte | rot |
| E3 | `jetzt − 24 h + 1 Tick` | **lebend** | Schloss sichtbar | 409 | **Muss** (zu früh frei = doppelte Vergabe) | rot |
| E4 | `jetzt − 23 h 59 min 59 s` | lebend | Schloss | 409 | Muss | rot |
| E5 | `jetzt` | lebend | Schloss mit `laeuftAb = beginn + 24 h` | 409 | Muss | rot |
| E6 | `jetzt + 1 h` (Uhr sprang zurück) | lebend (ohne Sonderregel) | Schloss, `laeuftAb` in mehr als 24 h | 409; eigene Verlängerung setzt `Beginn = jetzt` und heilt | Sollte (Entscheidung E3) | rot |
| E7 | `jetzt − 24 h ± 1 ms` und `± 1 µs` (Typrundung) | `−1 ms` frei, `+1 ms` lebend | wie E1/E3 | wie E1/E3; Falle: Parameter als `datetime`/`datetime2(3)` rundet die Grenze um bis zu 3 ms | Sollte | rot |
| E8 | Beginn mit anderem Offset (`+14:00`, `−12:00`) bei gleichem Zeitpunkt wie E3/E2 | wie E3 / E2 | wie dort | wie dort; Falle: Vergleich des lokalen Teils verschiebt die Grenze um Stunden (zu früh frei = Muss) | **Muss** | rot |
| E9 | eigene, abgelaufene Zeile | `entw`/`lauf-7` mit Beginn −25 h; `lauf-7` reserviert | — | 200 **`Uebernommen`** (nicht `Verlaengert`): eine Historie `reserviert` mit `AlterWert`; Gegenprobe Beginn −23 h → `Verlaengert`, Historie +0 | Muss (falsche Historie = falscher Stand) | rot |
| E10 | `laeuftAb` | Beginn 2026-12-14T08:00:00Z, auch Beginn über einem Sommerzeitwechsel (Server-Zeitzone Europe/Berlin, 2026-10-25) | `2026-12-15T08:00:00Z`; stets genau 24 h absolut (nie `AddDays`) | Sollte | rot |
| E11 | Round-trip der Uhr | Uhr `…12:00:00.1234567Z` | `beginn` in Lesen und Antwort mit 7 Nachkommastellen oder einheitlich gerundet, **gleich in beiden**; `laeuftAb − beginn = 24 h` exakt | Sollte | rot |
| E12 | Zeit von außen | Kopf `Date: <Zukunft>` / `X-KanbanE-Jetzt` / `?jetzt=` / Umgebungsvariable / Startargument am Programm | keine Wirkung auf Frist, Lesen oder Versuch; Grep: kein Weg liest `Date` oder eine Umgebungsvariable für die Uhr (kein Uhrschalter, ADR-0099 Frage 4 D) | Muss (Zeit von außen = Frist umgehen) | rot |
| E13 | Eine Uhr | Architekturtest: kein `SYSDATETIME`, `GETDATE`, `GETUTCDATE`, `SYSDATETIMEOFFSET`, `UtcNow`, `DateTime.Now` im Baustein und seinen SQL-Texten; jedes SQL des Bausteins trägt `@Jetzt` | Test rot gegen Mutant M8 | Sollte | rot |
| E14 | Lesen nach Ablauf | Aufgabe gelesen bei −24 h | gesamter Körper byte-gleich zu einer nie reservierten Aufgabe (außer Feldern, die sich unabhängig ändern) | Sollte | rot |

Folge des Uhrsprungs zurück (E6): ein Schloss lebt um den Sprung länger; ein Mensch löst es (B11). Die Uhr ist kein Angriffsweg des Aufrufers (E12); Entscheidung E3.

## F — Protokoll, Antworten, Historie (Kandidat 6)

| # | Variante | Anfrage | Erwartung | M/S | heute |
|---|---|---|---|---|---|
| F1 | Kennung nie im Protokoll (gültig) | Kennung `zqx7marke-lauf` bei `Neu`, `Verlängert`, `Übernommen`, `Vergeben` (409), `Freigegeben`, `OhneSchloss`, 403, 404 — beide Wege, Sitzung und Key | das gesamte Protokoll (Konsole und Datei, alle Ebenen, Kestrel, `herkunft.abgewiesen`) enthält `zqx7marke` **0 Mal**; die Zeilen `aufgabe.reserviert`/`aufgabe.freigegeben` tragen `instanzLaenge=<n>`; `aufgabe.abgewiesen grund=…` trägt keinen Wert | Sollte (nur ein gültiger, harmloser Wert, aber Leitplanke 11 wörtlich) | rot |
| F2 | Ungültiger Wert nie im Protokoll | `zqx7marke lauf` · `zqx7marke%0d%0aaufgabe.reserviert ergebnis=neu` · `zqx7marke{AufgabeId}` · `zqx7marke","ergebnis":"neu` · 65 Zeichen mit Marker vorn · 9 000 Zeichen · Unicode `zqx7markeа` | 400 `instanz.ungueltig`; Protokoll enthält den Wert **nicht** (nur `grund=instanz.ungueltig`, Länge zulässig); Serilog-Vorlage nimmt den Wert nie als Vorlagentext; Logzeilenfälschung unmöglich | **Muss** (Eingabe von außen im Protokoll, unbegrenzte Länge) | rot |
| F3 | 409 ohne Inhaber | zwei Halter A (`entw`/`lauf-7`) und B (`rev`/`lauf-8`); je ein dritter Aufrufer scheitert | Körper des 409 nennt weder Person, Kennung, Beginn noch Benutzer; **beide 409 sind byte-gleich** (außer Anfragekennung) | Sollte (das Lesen zeigt den Halter allen mit Leserecht ohnehin, gewollt) | rot |
| F4 | Kein Echo | `instanz.ungueltig`-Körper bei einem Wert mit Marker | der Wert steht nicht im Körper (kein Reflektieren) | Sollte | rot |
| F5 | Leseantwort: Felder | `GET /api/aufgaben/{guid}` mit Schloss, als `jb` (eingeladen), `st`, `mi`, `sa` | `reservierung` ist genau `{person: {kuerzel, name}, instanz, beginn, laeuftAb}`; **kein** `benutzerId`, `personId`, Anmeldename, Key-Name, `keyId`, `passwortpflicht`, Rohwert `Beginn` mit Offset; `jb` sieht dasselbe wie `st` (gewollt, Aufgabe PO #37) | Muss (Anmeldename und Key sind nie Teil der Leseantwort) | rot |
| F6 | Leseantwort: Unsichtbare | `fr`, `st` auf `G1` mit Schloss | 404 wie ohne Schloss (kein Hinweis „reserviert“ in Antwort, Länge, Kopf) | Muss | rot |
| F7 | Historie | Historienzeilen `aufgabe.reserviert`/`aufgabe.freigegeben` | Werte nur `instanz`, `personId`; kein Kürzel, kein Key, kein Anmeldename; Benutzer und handelnde Person der Zeile wie überall; Verlängern und Freigeben ohne Schloss schreiben nichts | Sollte | rot |
| F8 | Strom und Meldung | `jb` (E) und `fr` (nur P) hören den Ereignisstrom; `st` reserviert `entwicklung#1` (Aufgabe liegt auf E) | `jb`: genau **eine** `aufgabe.geaendert`-Meldung (Nutzlast ohne Kennung, ohne Person); `fr` und `jb` auf anderem Board: 0; Verlängern: 0 | Muss (Meldung an Unsichtbare) | rot |
| F9 | Fehlerpfad der Datenbank | `CHECK`/Fremdschlüssel/Sperre schlägt an (Haken) | 500 `Fehlerantwort` ohne Details, Protokollzeile mit Aufgabe und Benutzer, **ohne** Kennung | Sollte (Fehlerinjektion) | rot |
| F10 | Ausgabe an die Oberfläche | `instanz` mit `<`, `"`, `'`, `&` kann nicht entstehen (A10/A11), aber die spätere Anzeige (I0074) setzt Text, nie HTML: Test auf der Antwort: `Content-Type: application/json`, `X-Content-Type-Options: nosniff` | wie angegeben | Sollte | grün* |

## G — Körper, Übertragung, Verfügbarkeit, Hortung (Kandidat 7)

Grenze: beide Wege lesen keinen Körper; `Leerkoerper`: leer ist gut, jeder Inhalt 400 `anfrage.ungueltig`, über 16 KiB 413 `anfrage.zu-gross` **vor** dem Puffern. Kestrel-Standardrate (`MinRequestBodyDataRate`) gilt, der Architekturtest `KoerperlesefehlerTests` verbietet Änderungen daran. Die Reihenfolge hinter der Anmeldung: A0 erreicht den Körper nie.

| # | Variante | Anfrage (beide Wege, Akteur `entw`/`mi`) | Erwartung (L2) | M/S | heute |
|---|---|---|---|---|---|
| G1 | Kontrolle leer | `Content-Length: 0` · kein Kopf · `Transfer-Encoding: chunked` mit `0\r\n\r\n` | weiter wie ohne Körper (200/204/409 je Lage) | Muss | rot |
| G2 | Grenze 16384 / 16385 | `Content-Length: 16384` mit 16 384 beliebigen Bytes · `Content-Length: 16385` | 400 `anfrage.ungueltig` · 413 `anfrage.zu-gross` **ohne den Körper zu lesen** (Server verbraucht ≤ 16 KiB + Rahmen; `Connection: close`) | Muss | rot |
| G3 | chunked 1 MiB | `Transfer-Encoding: chunked`, 1 MiB in 4-KiB-Stücken, kein `Content-Length` | 413 `anfrage.zu-gross`, Verbindung geschlossen; gelesen ≤ 16 KiB + `TransportrahmenInByte` (Zähler am Strom); Speicher des Programms wächst nicht um MiB-Größe | Muss | rot |
| G4 | 1 Byte Inhalt | `Content-Length: 1` mit `x` · chunked mit 1 Byte | 400 `anfrage.ungueltig`, unverändert | Muss | rot |
| G5 | Content-Length gegen Transfer-Encoding | `Content-Length: 5` und `Transfer-Encoding: chunked` (Kestrel geprobt: 200 — Transfer-Encoding gewinnt, Länge ignoriert) · zwei verschiedene `Content-Length` (Kestrel geprobt: 400) · `Content-Length: -1` (400) | Kestrel-Antwort wie angegeben; nie 200 mit gelesenem Inhalt über 16 KiB; unverändert bei 400 | Sollte | rot |
| G6 | Langsames Tröpfeln | 20 parallele Verbindungen mit Konto `entw`: `Content-Length: 10`, 1 Byte je 2 s (unter der Mindestrate) | jede endet nach der Gnadenfrist mit 408 `anfrage.zu-langsam`; währenddessen antwortet `GET /api/wer` (Kontrollpaar) in unter 1 s; kein Worker bleibt gebunden; Protokoll ohne Körper | Muss (mit Konto ausnutzbar, Paket öffnet den Weg) | rot |
| G7 | Tröpfeln ohne Konto | wie G6 ohne Anmeldung | 401 sofort, Verbindung frei | Muss | grün* (Anmeldung vor Körper) |
| G8 | Vorzeitig abgebrochen | Verbindung nach den Köpfen schließen; nach halbem Körper | keine Zeile, keine Historie, kein 500 im Protokoll als Fehler der Anwendung (`RequestAborted`) | Sollte | rot |
| G9 | Kopfgröße | Wert 9 000 Zeichen (Kestrel liefert ihn) · 40 KiB (Kestrel 431) | 400 `instanz.ungueltig` · 431; Wert nie im Protokoll (F2) | Sollte | rot |
| G10 | Content-Type beliebig | leer, `text/plain`, `application/json` mit leerem Körper | weiter (kein 415); mit Inhalt 400 | Sollte | rot |
| G11 | Passwortpflicht | Konto mit gesetzter Passwortpflicht, Sitzung und Key | beide Wege tragen kein `.AuchBeiPasswortpflicht()`; Aufruf 403 (Pflicht), unverändert | Muss | rot |
| G12 | Hortung (in Kauf genommen, PO #37 (5)) | `st` reserviert mit `lauf-1`…`lauf-1000` 1 000 Aufgaben (Zählung: Datenbank), zwei Instanzen `rev` ziehen später | alle 200, Dauer je Aufruf konstant (D12); `mi` löst je Aufgabe mit einem Aufruf (204); Messpunkt: lebende Reservierungen je Benutzer (Früh-Indikator der ADR). **Keine** Obergrenze, kein Befund | Sollte (Entscheidung E4) | rot |
| G13 | Erneuern der Factory | `entw`, `reviewer` wechseln im Minutentakt mit `lauf-7` auf 50 Aufgaben über 1 000 Runden | Zeilen = 50, Historie +0, Meldungen +0, Zeit je Aufruf konstant | Sollte | rot |

## H — Methode, Pfad, Token, Herkunft, Wegliste

| # | Variante | Anfrage | Erwartung (L2) | M/S | heute |
|---|---|---|---|---|---|
| H1 | Methoden | `GET`, `HEAD`, `PUT`, `PATCH`, `OPTIONS` auf `/api/aufgaben/{guid}/reservierung` (Konto `mi`, Aufgabe frei und gehalten) | 404/405 (nie 2xx mit Wirkung), Zustand unverändert; `GET` darf nie reservieren oder lösen | Muss | rot |
| H2 | Methode umlenken | `X-HTTP-Method-Override: DELETE` auf `POST` · `_method=DELETE` in Query/Körper · `X-HTTP-Method-Override: POST` auf `DELETE` | keine Wirkung: `POST` bleibt `POST` (reserviert), `DELETE` bleibt `DELETE` | Sollte | rot |
| H3 | Pfadformen | `/reservierung/` · `//reservierung` · `/Reservierung` · `/reservierung.json` · `/%72eservierung` · `/reservierung%2F` · `/api/aufgaben/{sichtbar}/../{unsichtbar}/reservierung` · `/api/aufgaben/{sichtbar}%2f..%2f{unsichtbar}/reservierung` · doppelt kodiert | jeweils eindeutig: dieselbe Antwort wie die kanonische Form **oder** 404; **nie** 2xx auf eine Aufgabe, deren Sicht/Recht nicht geprüft wurde; Sichtprüfung gilt für die aufgelöste Guid | Muss (Sicht umgehen) | rot |
| H4 | Zugänge | Key fehlt, leer, kaputt, Prüfsumme falsch, widerrufen, abgelaufen, Key anderer Umgebung; Sitzung abgemeldet/abgelaufen; Key im Query/Cookie/Körper statt `Authorization` | 401 `anmeldung.erforderlich` **vor** Aufgabenkennung, Körper und Kopfform (A0 mit ungültigem Kopf: 401, nicht 400); unverändert | Muss | grün* (Anmeldepflicht) |
| H5 | Herkunft | Sitzung mit `Origin: https://fremd.example` und `Sec-Fetch-Site: cross-site` auf `POST` und `DELETE`; Key ohne Origin | Sitzung: 403 `herkunft.unzulaessig` (Middleware), unverändert; Key: zulässig | Muss | grün* (Herkunftspruefung, global, gelesen) |
| H6 | CORS | `OPTIONS` mit `Origin` fremd, `Access-Control-Request-Method: DELETE` | keine `Access-Control-Allow-*`-Köpfe | Sollte | grün* |
| H7 | Gefälschte Herkunftsköpfe | `X-Forwarded-For`, `X-Forwarded-Proto`, `Host`, `Forwarded` | keine Wirkung auf Besitz, Sicht, Recht oder Kennung (die Kennung ist kein Herkunftsmerkmal) | Sollte | rot |
| H8 | Wegliste | `GET /api/endpunkte` (Kurz- und Vollform) | beide Wege mit Wirkung `aufgabe`/Stufe `bearbeiten`, Zugang Sitzung und Key, Parameter `X-KanbanE-Instanz` (Pflicht beim `POST`, optional beim `DELETE`), Fehlerliste; ein Weg **ohne** `.Wirkung(…)` lässt das Programm nicht starten (#89); Kurzform ≤ 24 576 B und Vollform ≤ 49 152 B, Maß vorher/nachher gegen die Schwelle 22 118 B, nie anheben | Muss (Wirkung), Sollte (Maß) | rot |
| H9 | Durchgriff nur an den benannten Stellen | `DurchgriffNurAnDenBenanntenStellenTests` über das neue Topic | rot, sobald `Reservierung*` `IstSuperadmin` nennt; Superadmin wirkt nur über `Bearbeitungsrecht.Gilt` und `SichtbarePlaetze` | Muss | grün* (Test besteht heute, die Dateien fehlen) |
| H10 | Schreiber | Architekturtest „einziger Schreiber von `dbo.AufgabeReservierung`“ und Schema-Wächter ADR-0049 (nur Fremdschlüssel auf Primärschlüssel, keine `*Kuerzel*`-Spalte) | rot gegen Mutant M9 (zweiter `INSERT`/`UPDATE` an anderer Stelle, Kürzel-Spalte) | Muss (Schloss hält nicht, wenn ein zweiter Schreiber die Bedingung umgeht) | rot |
| H11 | SQL nur mit Parametern | Grep-Test: kein String-Bau mit Kennung, Guid oder Person im SQL des Bausteins | rot gegen Mutant M10 | Muss (Eingabe von außen in die Abfrage) | rot |

## I — Lesen, kooperatives Schloss, Version

| # | Variante | Anfrage | Erwartung (L2/L1) | M/S | heute |
|---|---|---|---|---|---|
| I1 | Stand und Meldung | Reservieren `Neu` mit `mi` im Fenster Stand 1; `mi` ändert den Titel | Titel gespeichert, **kein** `aufgabe.veraltet`; `version` und `geaendertAm` vor/nach Reservieren gleich | Muss (Nutzerschaden: gestörter Mensch) | rot |
| I2 | Kooperativ | Bewegen, Ändern, Kommentieren, Zeiten, Fortschritt, Zuständige durch fremde Instanz, `mi`, `jb` (Recht wie bisher) auf gehaltener Aufgabe | Antworten und Zustände wie ohne Schloss (Status, Fehlercode, Zeilen); nur Reservieren (und Ziehen, #38) liest die Zeile | Sollte | grün* (die Wege kennen kein Schloss) |
| I3 | Leseantwort `null` | nie reserviert, abgelaufen, freigegeben | `reservierung: null` (Feld da), Rest des Körpers unverändert; Vollform und Direktweg über Kreis und Nummer gleich | Sollte | rot |
| I4 | Anzahl der Abfragen | Lesen mit und ohne Schloss | gleich (Zähler); `LEFT JOIN` im selben Kopf-Lesen | Sollte | rot |
| I5 | Andere Lesewege | Boardansicht, Suche, Liste, Berichtsbasis, Verlauf | enthalten **keine** `reservierung` und keine Kennung (Zuwachs nur im Aufgabenlesen; Filter `reserviert=` kommt mit F0114) | Sollte | grün* |

---

## Mutanten (jeder muss mindestens eine Zeile rot färben; je Mutant die rote Zeile benennen)

| M | Mutant | rot in |
|---|---|---|
| M1 | Besitz nur nach Kennung (kein `BenutzerId` im UPDATE/Vergleich) | B3, A11-Variante `rev` mit `lauf-7`, D1 |
| M2 | Art der Person aus dem Eigentümer des Keys statt aus der handelnden Person | B7 |
| M3 | Art aus Sitzung/Cache/Kopf statt in der Transaktion gelesen | B19, B7 |
| M4 | `Bedingung NOT Lebend` aus dem UPDATE gestrichen (zweiter überschreibt lebendes Schloss) | D1, D3, E3, E5 |
| M5 | „Aufgabe existiert“ statt `LiesSichtbareDerAufgabeAsync` | C4, C5 |
| M6 | Existenz geprüft vor Sicht; „Kopf fehlt“ vor Sicht/Recht | C1 (Raster), C8, C9, C2 |
| M7 | `INSERT … WHERE NOT EXISTS` ohne Bedingung (`2627` als 500) | D2 |
| M8 | `SYSDATETIMEOFFSET()`/`UtcNow` im Versuch | E12, E13, E1–E5 mit gestellter Uhr |
| M9 | zweiter Schreiber der Tabelle oder Kürzel-Spalte | H10 |
| M10 | SQL mit eingebauter Kennung | H11, A10 |
| M11 | Regex mit `\w`/`\d`/`IgnoreCase`, Kultur | A10, A18 |
| M12 | `StringValues.ToString()` oder `FirstOrDefault` statt Anzahl prüfen | A5, A6, A7, A16 |
| M13 | Kennung dekodiert (`Uri.UnescapeDataString`) | A12 |
| M14 | Vergleich ohne Spaltenkollation BIN2 / `COLLATE` fehlt | A11 |
| M15 | `Freigeben`: „kein Schloss → 204“ vor Sicht oder Recht | B14, B16 |
| M16 | Freigeben löscht, ohne die Zeile zu sperren (`UPDLOCK` weg) | D5, D7 (nur mit Haken sichtbar) |
| M17 | `LiesBegrenztAsync` ersetzt durch `ReadToEndAsync` | G3, G6 |
| M18 | Grenze `<=` statt `<` (genau 24 h bleibt lebend) | E2 |
| M19 | `Beginn` nicht neu gesetzt beim Verlängern | K1-Folge, D8, E9 |
| M20 | Kennung im Protokoll (`{Instanz}`) | F1, F2 |
| M21 | Meldung vor dem Commit | D11 |
| M22 | `version` + 1 | I1 |
| M23 | Reservierung sperrt Bewegen/Ändern | I2 |
| M24 | `DELETE` ohne Zeile antwortet 404 | B1 (zweiter Aufruf), B15 |

## Entscheidungen (mit Empfehlung; gelten bis zur Antwort)

- E1 **Rand-Leerraum über HTTP/1.1 und HTTP/2.** Kestrel trimmt bei HTTP/1.1 (geprobt), bei HTTP/2 kommt der Wert mit Leerraum an; gleiche Eingabe, verschiedene Antwort (200 / 400). Empfehlung: hinnehmen (ADR-0099 Festlegung 3 benennt es); jede Variante führt nur zu derselben oder zu einer abgewiesenen Kennung, nie zu einer fremden. Alternative: bei HTTP/1.1 nicht erlauben — geht nur über die Roh-Anfrage, nicht über die Anwendung.
- E2 **Freigeben ohne Kopf durch einen Agenten, der ein eigenes Schloss hält.** Ohne Kennung ist „eigene Instanz“ nicht zu entscheiden. Empfehlung: 409 (nur Mensch löst ohne Kennung); die Factory sendet beim Freigeben immer ihre Kennung (R00145). Alternative: 204, wenn der Benutzer gleich ist — schwächt die Kennung als Instanz-Trennung.
- E3 **Uhrsprung zurück: ein Beginn in der Zukunft gilt als lebend.** Empfehlung: lassen wie ADR (Festlegung 2); die Verlängerung heilt, ein Mensch kann lösen, das Lesen zeigt `laeuftAb` in der Zukunft; Sollte. Alternative: `Beginn > jetzt` als frei — dann übernimmt eine zweite Instanz nach dem Sprung ein lebendes Schloss (Doppelvergabe, schlimmer).
- E4 **Hortung ohne Obergrenze, kein Sammelfreigeben.** Empfehlung: wie PO #37 (5) belassen; die Matrix hält das Maß G12 fest (Zeit je Aufruf konstant, ein Aufruf je Aufgabe zum Lösen). Eine Obergrenze oder „Alle Schlösser dieser Instanz lösen“ ist ein eigener Regelfall und gehört nicht in diese Karte.
- E5 **Leerer Kopfwert ist `instanz.ungueltig`, nicht `instanz.fehlt`.** Empfehlung: so (Zeile da, Wert falsch; wie `wer.ungueltig` beim Wer-Kopf). Folge: ein Client, der „Kopf ohne Wert“ schickt, sieht die Formfehler-Nachricht, nicht „Kennung fehlt“.
- E6 **Die Formprüfung steht vor der Sicht und hängt nur am Kopf.** Bestätigung der ADR (kein Orakel, weil unabhängig vom Objekt); A17 und C8 halten das fest. Der Fehler „Kopf fehlt“ bleibt als einziger Kopf-Fehler hinter Sicht und Recht.
- E7 **Verwaiste Aufgabe (`V1`): `sa` darf reservieren.** Empfehlung: ja, wie jeder Schreibweg heute (C6); keine Sonderregel in diesem Baustein.

## Nicht abgedeckt

- L3 (Proxy/Webserver): das Projekt konfiguriert keinen.
- Timing als Orakel: C8 prüft Mengen der Antworten; Antwortzeiten nur als Hinweis (zufällige Reihenfolge, Kontrollpaar, Last prüfen) — die Pfade für Sicht unterscheiden sich in der Zahl der Abfragen nicht (D12).
- Verklemmung 1205 als Verlierer und künstliche Datenbankfehler: keine Wege über die API (Fehlerinjektion; als Sollte in D10, D11, F9).
- „Ziehen“ (#38), Filter `reserviert` (F0114), Liste und Anzeige (I0074), Archivieren (I0111): eigene Karten; Verträge (`VersucheAsync` je Kandidat, `Reservierungssicht.Lebend`, `LoeseAsync`) tragen die Äquivalenz E1–E8 und B/D weiter.
- Browser-Proben (Oberfläche): die Karte baut keine.
- HTTP/2-Besonderheiten über Kopfgrößen hinaus (Rapid Reset, Stream-Grenzen): Sache des Frameworks, nicht der Karte.
- Schlüssel- und Passwortverwaltung, Anmeldung selbst: Matrizen I0032 und Vorgänger.

## Zählung

Zeilen: A 18 · B 20 (+Zusatz) · C 11 (+Raster 21 Zellen je Zugang/Weg) · D 13 · E 14 · F 10 · G 13 · H 11 · I 5 · K 5 · Mutanten 24 · Entscheidungen 7. Muss-Zeilen (Sicherheit/Nutzerschaden): A1–A4, A10–A12, A14, A17, B1–B5, B7–B9, B11–B16, B18, B20, C1–C5, C8–C10, D1–D7, D9, E3–E5, E8, E9, E12, F2, F5, F6, F8, G1–G4, G6, G7, G11, H1, H3–H5, H8–H11, I1 · alle übrigen Sollte.
