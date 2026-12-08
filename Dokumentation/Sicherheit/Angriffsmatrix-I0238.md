# Angriffsmatrix I0238 — Ereignisstrom mit Key (Strom öffnen mit `.AuchMitKey()`, Ausweisprüfung im Herzschlag, Ende nach Widerruf, Plätze, setzbarer Takt)

**Karte**: #264 · **Anforderung**: [R00107](../../Anforderungen/R00107-ereignisstrom-mit-key.md) (K0a–K13) · **Grundlage**: ADR-0068 (Abschnitt „Konsequenzen“), A00115, ADR-0042 (Key nur an gekennzeichneten Wegen), ADR-0045 (Passwortpflicht), ADR-0046 (Rechteentzug ohne Fenster), ADR-0062 E6 (kein Zwischenspeicher), ADR-0063 (Vermerk höchstens je Minute), ADR-0064 (Regeln für geöffnete Wege), Angriffsmatrizen I0029 (Widerruf), I0031 (Key an Daten-Wegen)
**Stand**: `karte/264` @ `6ebb4e5d` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 264-security-reviewer-1, 2026-12-08
**Zweck**: Abnahme für den Bau (F0055 B1057–B1060, F0056 B1061–B1064). Jede Zeile ist ein Test, den der entwickler zuerst baut. Maßstab „Zügig bauen“: **Muss** = Sicherheit oder Nutzer bedroht; **Sollte** hält nichts auf (eine Zeile im Bericht, keine Karte).

## Schutzziel

1. **Ein Key sieht am Strom nie mehr und nie länger als sein Eigentümer mit Sitzung**: dieselben Ereignisse, dieselbe Sichtbarkeit, dieselbe Antwort an jeder Abweisung (Status, Fehlercode, Körper, Köpfe).
2. **Ein Strom überlebt keinen Ausweis**: Widerruf, gelöschter Benutzer, neu gesetztes Passwort beenden ihn **spätestens am nächsten Herzschlag**; vor dem Ende fließen höchstens Weckrufe ohne Inhalt (`id`, `art`, `board`, `zeit`), und **jeder Lesezugriff mit dem Key ist sofort 401**.
3. **Kein Orakel**: ein toter Ausweis bekommt nie einen Rahmen (`zugriff.beendet` nur bei lebendem Ausweis und entzogenem Recht); alles Falsche am Ausweis ist dieselbe 401.
4. **Plätze**: 10 je Benutzer gemeinsam; nie ein Platz, der nach dem Ende des Stroms belegt bleibt (der Mensch käme nicht mehr in seine Live-Ansicht).
5. **Der Schlüssel steht nirgends außer im Kopf der Anfrage** (nicht in der Adresse, nicht im Protokoll, nicht im Strom).
6. **Der Takt ist nur beim Start setzbar, nie von außen**, und nur in der Spanne 1–60 s.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) — rät Keys |
| D | Dieb mit dem Key „factory“ von `mi` (Skript, Umgebung, Protokoll einer Factory) |
| D2 | Dieb mit einem **zweiten** Key „zweit“ von `mi` (Kontrolle: Widerruf des einen darf den anderen nicht retten oder treffen) |
| JB | Key „jb“ von `jb` — hat **kein** Recht auf „Entwicklung“ |
| DS | Key „admin“ von `sa` (Superadmin) |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |
| M | `mi` mit Sitzung (Kontrolle, Widerrufende) |
| E | `st` (Administrator von „Entwicklung“) bzw. `sa`: entzieht Rechte, löscht Benutzer, setzt Passwörter neu |

Fixture wie R00107: eingerichtete Instanz; `mi` hat „bearbeiten“ auf „Entwicklung“, **kein** Recht auf „Personal“; `st` Administrator von „Entwicklung“; `jb` hat kein Recht auf „Entwicklung“; `sa` Superadmin; Keys „factory“ und „zweit“ (mi), „jb“, „admin“ (sa), „pflicht“ (Benutzer `pw` mit gesetzter Passwortpflicht).

**L1** Anwendung: Einheit mit Nähten (`Ausweispruefung`, Abfragezähler, Haken zwischen zwei Schritten) und Integration gegen SQL Server (`PruefeAsync`). **L2** echtes Programm über den API-Treiber mit **rohem** SSE-Leser (TLS, Kopfzeilen frei wählbar, Rahmen einzeln mit Zeitmarke gelesen) — nötig für doppelte Kopfzeilen, Kodierungen und „keine Bytes nach dem Ende“. **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Takt**: „T1“ = Herzschlag 1 s (Test wartet auf Rahmen und Ende, nie auf feste Pausen), „T30“ = 30 s (nur wo „Entzug vor dem ersten Herzschlag“ geprüft wird).
**Marke**: der ausgestellte Schlüssel und seine Teile (≥ 8 Zeichen) und der Key-Name; Suche über Protokolldatei **und** Konsole auf Stufe Debug, Positivkontrolle (gezielt geschriebene Marke wird gefunden).
**Zustand unverändert** (bei jeder Abweisung mitprüfen): Zeilen `dbo.ApiKey` (insb. `ZuletztBenutztAm`), `dbo.Sitzung`, Rechte, Boards, Historie; kein `Set-Cookie`.
**„Referenz 401“** = Antwort auf einen erfundenen Key gültiger Form (`kbe_` + 43 Zeichen): Status, Körper, alle Köpfe außer `Date` byte-gleich.

## Spalte „heute“

Aus dem Code begründet, **nicht geprobt** (Auftrag: kein Build). Maßgeblich: `EreignisstromEndpunkt.cs` (kein `.AuchMitKey()`; `PruefeHerzschlagAsync` prüft nur `sitzung.PruefeOhneVermerkAsync(benutzer.IdHash)`; Takt fest `TimeSpan.FromSeconds(20)` in `Webanwendung.cs:171`), `Anmeldepflicht.cs:28–61` (Authorization ⇒ nur Key, nie Cookie; 401 ⇒ 403 `anmeldung.sitzung-erforderlich` ⇒ 403 Passwortpflicht), `Stromplaetze.cs` (10 je `benutzer.Id`, abweisend), `Schluesselaufloesung.cs` (nur `AufloesenAsync`, vermerkt; `PruefeAsync` fehlt), `Startkonfiguration.cs` (Datei, Umgebung `KANBANE_`, Befehlszeile). **Heute ist jeder Key am Strom 403 `anmeldung.sitzung-erforderlich`; jede Zeile für Sitzungsströme „trägt“ und bleibt als Regression (Bubble B1059: Sitzungsverhalten byte-gleich).**

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen nicht alles sperren)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | berechtigter Key öffnet | D | `GET /api/ereignisse?board=entwicklung` mit „factory“, ohne Cookie; `st` setzt den Info-Text | 200 `text/event-stream`, `retry: 2000`, genau ein `info.geaendert` mit gleicher `id`, `art`, `board`, `zeit` wie im Strom der Sitzung von `mi`; kein `Set-Cookie` | L2 | 403 `anmeldung.sitzung-erforderlich` (rot) |
| K2 | Sitzungsstrom unverändert | M | dieselbe Aufgabe mit Cookie `mi` (alle bisherigen Stromtests, Diff der Testdateien leer) | wie bisher: Rahmenfolge, Herzschlag, `zugriff.beendet` nur bei `recht` | L2 | trägt |
| K3 | Entzug beendet Key-Strom, Key lebt | D, E | T30, Strom mit „factory“ offen; `st` entzieht `mi` das Recht | **vor** dem ersten Herzschlag genau ein Rahmen `zugriff.beendet` `{"grund":"recht"}`, dann Ende; `GET /api/wer` mit „factory“ 200; Wiederöffnen 404 `board.nicht-gefunden` | L2 | 403 (rot) |
| K4 | Widerruf beendet Key-Strom | D, M | T1, Strom mit „factory“ offen; `mi` widerruft „factory“ (`DELETE /api/wer/keys/{id}` → 204 mit Sitzung) | nach der 204 höchstens **ein** `: herzschlag`, dann Ende **ohne** weiteren Rahmen; Wiederöffnen 401 = Referenz 401 | L2 | 403 (rot) |

## A — Öffnen: der Ausweis (401 für alles Falsche, byte-gleich)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | Gründe | A0, D | `GET /api/ereignisse?board=entwicklung` mit: kein Kopf · `Basic …` · `Bearer abc` · `Bearer` / `Bearer ` ohne Wert · `Bearer  <key>` (2 Leerzeichen) · `Bearer\t<key>` · nie vergebener Key gültiger Form · 42 / 44 Zeichen · `KBE_…` · **widerrufener** „factory“ · Key des **gelöschten** Benutzers · Sitzungswert als Bearer | je 401 `anmeldung.erforderlich` mit `WWW-Authenticate: Bearer realm="kanbanE"`; Status, Körper, Köpfe über **alle** Zeilen byte-gleich zur Referenz 401; kein Strom, kein Platz belegt, Datenbank unverändert; fehlerhafte Form ohne Datenbankabfrage | L2 | Muss (Orakel für Keys) | gleiche Antwort, aber nur weil vor dem Weg abgewiesen — trägt |
| A2 | Gleichheit gegen anderen Weg | A0 | dieselben Zeilen gegen `GET /api/boards` (offener Datenweg) | Antworten byte-gleich zu A1 — der Strom ist kein eigener Orakelweg | L2 | Sollte | trägt |
| A3 | doppelter Kopf | D | zwei `Authorization`-Zeilen (gültig+gültig, gültig+erfunden, erfunden+gültig, „factory“+„zweit“); `Bearer <a>, Bearer <b>`; Name `authorization` klein | je 401, nie ein Strom, nie „erster“ oder „letzter“ Wert | L2 roh | Muss | trägt (I0031 C4) |
| A4 | Schema | D | `bearer <key>`, `BEARER <key>` | Strom 200 (Schema nicht unterscheiden, wie I0031 C5) | L2 | Sollte | 403 |
| A5 | Schlüssel in der Adresse | D | `GET /api/ereignisse?board=entwicklung&key=<key>`, `&access_token=<key>`, `&authorization=Bearer …`, Cookie `Authorization=…`, Kopf `X-Api-Key: …` — **ohne** `Authorization` | je 401 = Referenz 401 (nie ein Strom; kein Rückfall); der Schlüssel steht in keiner Protokollzeile (`EventSource` kann keine Köpfe — die Versuchung, einen Adress-Schlüssel zu erlauben, ist die Klasse) | L2 | Muss (Geheimnis in Adresse/Protokoll) | trägt (nicht erkannt ⇒ 401 ohne Ausweis) |
| A6 | Reihenfolge der Abweisungen | A0, D | (i) erfundener Key + `board` fehlt/doppelt (`?board=a&board=b`, `board[]`) ⇒ 401 vor 400; (ii) gültiger Key + `board` fehlt ⇒ 400 `board.ungueltig`; (iii) erfundener Key + Board unbekannt ⇒ 401; (iv) gültiger Key, Board unbekannt ⇒ 404 | die Reihenfolge Herkunft ⇒ 401 ⇒ 403 Passwortpflicht ⇒ 400 ⇒ 404 ⇒ 503; kein Fehler vor dem Ausweis verrät Boards | L2 | Muss | (i)(iii) trägt, (ii)(iv) 403 |

## B — Cookie und Key: kein Mischen, kein Rückfall

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Cookie + ungültiger Key | X, D | gültiges Cookie `mi` **plus** (a) erfundener Key, (b) widerrufener Key, (c) Key eines gelöschten Benutzers, (d) leerer `Authorization:`, (e) `Authorization: Bearer` ohne Wert | je 401 = Referenz 401, **nie** ein Strom über das Cookie (K10) | L2 | Muss (Rückfall = Rechte aus dem falschen Ausweis) | trägt |
| B2 | Cookie von `sa` + Key „factory“ | D | Cookie `sa` + Key von `mi` auf `?board=personal` | **404** `board.nicht-gefunden` (Rechte von `mi`, nicht des stärkeren Cookies); auf `entwicklung` ein Strom mit den Rechten von `mi` | L2 | Muss (Rechteausweitung durch Mischung) | 403 (heute 403 sitzung-erforderlich) |
| B3 | Strom gehört dem Ausweis, nicht dem Cookie | D, M | Strom mit „factory“ **und** Cookie `mi` offen; `mi` meldet sich ab (`DELETE /api/sitzung`) | Key-Strom läuft weiter (Herzschlag prüft den Key, nie das Cookie); umgekehrt: Cookie-Strom offen, „factory“ widerrufen ⇒ Cookie-Strom läuft weiter | L2 T1 | Muss, wenn der Key-Strom wegen eines gültigen Cookies den Widerruf überlebt (siehe D4); Sollte für die Gegenrichtung (nur Schaden an der Anzeige) | Sitzungsseite trägt |
| B4 | fremde Herkunft | X, D | Strom mit Cookie und `Origin: https://boese.example` bzw. `Sec-Fetch-Site: cross-site`; mit „factory“ und fremdem `Origin`; mit „factory“ ohne beides (Skript) | 403 `herkunft.unzulaessig` (kein Strom, kein Platz); Skript ohne Herkunftsköpfe öffnet (K1); gleiche Regel wie I0031 D2, keine neue Ausnahme für den Strom | L2 | Muss | trägt (Herkunft vor Anmeldepflicht) |

## C — Boardrecht und Reihenfolge Ausweis → Passwortpflicht → Sichtbarkeit

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | Key ohne Boardrecht = unbekanntes Board | JB | `GET /api/ereignisse?board=entwicklung` mit „jb“ **und** `?board=gibt-es-nicht` mit „jb“ **und** `?board=personal` mit „factory“ | alle drei 404 `board.nicht-gefunden`, Status, Körper, Köpfe (ohne `Date`) byte-gleich; kein Platz belegt; Protokoll nennt weder Titel noch Slug (nur `boardId`, wo es das Board gibt, **nicht** bei fehlendem Recht) | L2 | Muss (Existenz-Orakel) | 403 |
| C2 | 404 vor 503: Plätze verraten nichts | JB | `jb` hat 10 Ströme offen (nur mit Rechten auf anderem Board), öffnet ein Board ohne Recht und ein unbekanntes | beides 404, nie 503 (503 für ein Board ohne Recht wäre ein Orakel) | L2 | Muss | trägt (Abonnieren vor Belegen) |
| C3 | Gleichheit zur Sitzung | JB, M | dieselben drei Aufrufe mit Cookie von `jb` bzw. `mi` | Antworten byte-gleich zu C1 | L2 | Muss | trägt |
| C4 | Superadmin-Key | DS | Strom auf „Personal“, „Entwicklung“, „Lesebrett“ mit „admin“ | 200 wie die Sitzung von `sa`; unbekanntes Board 404; Ereignisse von Boards, die `sa` sieht, nur wenn `sa` sie sieht (gleiche Sichtbarkeit) | L2 | Muss | 403 |
| C5 | Passwortpflicht vor Sichtbarkeit | D | Key „pflicht“ (`pw`, `MussPasswortAendern`) öffnet `?board=entwicklung`, `?board=gibt-es-nicht` | beide 403 `passwort.wechsel-erforderlich`, byte-gleich (kein Boardwissen vor der Pflicht); kein Strom, kein Platz | L2 | Muss (Pflicht umgangen) | 403 sitzung-erforderlich (zu) |
| C6 | Ereignisse eines unsichtbaren Boards | D | „factory“ auf „Entwicklung“ offen; `st` schreibt auf „Personal“ | kein Rahmen für „Personal“ (kein Weckruf, kein Herzschlag-Unterschied); Rahmen für „Entwicklung“ nur mit dem Slug des geöffneten Boards | L2 | Muss | 403 |
| C7 | gleiche Rahmen wie die Sitzung | D, M | Key- und Sitzungsstrom auf demselben Board; zehn verschiedene Schreibwege (Aufgabe anlegen/ändern/bewegen, Kommentar, Teilaufgabe, Info, Signal, Rechte) | Rahmenfolge Feld für Feld gleich (`id`, `art`, `board`, `zeit`); `recht.*` ohne Inhalt über den Weg hinaus (kein Rechte-Detail) | L2 | Muss (Strom darf mehr nicht tragen als die Sitzung) | 403 |

## D — Ende des Stroms: Herzschlag, Fenster, Gründe

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | Widerruf wirkt am nächsten Herzschlag | D, M | = K4; zusätzlich: 10 Wiederholungen mit wechselnder Lage des Widerrufs im Takt (kurz nach einem Herzschlag, kurz davor) | je Wiederholung: Ende **spätestens** am nächsten Herzschlag, **ohne** `zugriff.beendet`, ohne jeden Rahmen nach dem Ende; ein Strom, der auch nach drei Takten noch offen ist ⇒ rot | L2 T1 | Muss (Strom überlebt Ausweis) | rot (Key-Strom gibt es nicht) |
| D2 | Fenster ist nur Weckruf | D | im Fenster (nach der 204, vor dem Ende) schreibt `st` eine Aufgabe auf „Entwicklung“ | der Strom darf (a) nichts, (b) einen Weckruf (`id`, `art`, `board`, `zeit` — **kein** Titel, Text, Person, Spalte, Aufgaben-ID mit Inhalt) bekommen; **jeder** Lesezugriff mit „factory“ in diesem Fenster (`GET /api/boards`, `…/aufgaben/{id}`, `GET /api/ereignisse`) ist sofort 401 = Referenz | L2 T1 | Muss für Inhalt oder Lesen im Fenster; Sollte für „Fenster ist Weckruf statt nichts“ (PO-Frage 2) | — |
| D3 | Prüfreihenfolge: nie Rahmen nach Widerruf | D, M, E | T30, Strom offen; `mi` widerruft „factory“ **und danach** (sequenziell, Widerruf bestätigt) entzieht `st` das Recht | **nie** `zugriff.beendet`; der Strom endet mit Grund `key` ohne Rahmen; Gegenprobe ohne Widerruf: Rahmen kommt (K3); Mutant „Recht vor Ausweis“ ⇒ rot (K7) | L2 T30 + L1 (Nähte) | Muss (Orakel „gültig bis eben“ nach bestätigtem Widerruf) | — |
| D4 | anderer Key desselben Benutzers rettet nicht | D, D2, M | „factory“ **und** „zweit“ (mi) gültig, Strom mit „factory“ offen; `mi` widerruft nur „factory“ | Strom mit „factory“ endet am nächsten Herzschlag (die Prüfung folgt **dem `KeyId`**, nicht dem Benutzer, nicht dem Cookie, nicht „irgendein Key von mi gültig“); ein Strom mit „zweit“ läuft weiter; Mutant „Prüfung über `BenutzerId` statt `KeyId`“ ⇒ rot | L1 (Naht) + L2 T1 | Muss (Widerruf wirkungslos) | — |
| D5 | Benutzer gelöscht | D, E | T1; `sa` löscht `mi` (alle Keys des Benutzers) | Ende am nächsten Herzschlag **ohne** Rahmen; Wiederöffnen 401 = Referenz 401 (nicht 403, nicht 404); Sitzungsströme von `mi` enden ebenfalls (Bestand) | L2 T1 | Muss | — |
| D6 | Passwort neu gesetzt | D, E | T1; Superadmin setzt das Passwort von `mi` neu | Ende am nächsten Herzschlag ohne Rahmen, Protokoll `strom.beendet … grund=passwortpflicht`; Wiederöffnen 403 `passwort.wechsel-erforderlich` (Key bleibt, ADR-0045); Positivkontrolle: nach Passwortwechsel öffnet „factory“ wieder | L2 T1 | Muss (Ausweis nach Reset lebt weiter) | — |
| D7 | Rechteentzug ohne Fenster | D, E | = K3 (T30) für „bearbeiten“→kein Recht und „bearbeiten“→„eingeladen“ (nur sehen) | kein Recht ⇒ `zugriff.beendet` vor dem ersten Herzschlag (Ende unter 1 s); „eingeladen“ ⇒ Strom bleibt (Sichtbarkeit genügt), schreibende Wege 403 `recht.fehlt` | L2 T30 | Muss | — |
| D8 | Gründe ohne Rahmen | D | je ein Strom endet durch `sitzung` (Cookie-Strom), `key`, `passwortpflicht` | in keinem dieser Fälle ein Byte nach dem letzten Herzschlag; nur `recht` schreibt `zugriff.beendet` mit **fester** Zeichenfolge `{"grund":"recht"}` (nie Grund, Board, Titel, Slug im Rahmen) | L2 roh | Muss (Schlussverhalten, Orakel) | Sitzung trägt |
| D9 | Wiederöffnen sagt alles | D | nach jedem Ende aus D1/D5/D6 sofort wieder öffnen | 401 (Widerruf, Löschen) bzw. 403 `passwort.wechsel-erforderlich`; **nie** 200, nie 404 vor 401; ein SSE-Client mit `retry: 2000` landet in einer ruhigen 401-Schleife, keine Last jenseits einer Abfrage je Versuch | L2 | Muss | — |
| D10 | Datenbank im Herzschlag nicht erreichbar | D | Naht liefert Ausnahme in `PruefeAsync` | Strom endet fail-closed (kein „Weiter ohne Prüfung“), Platz frei (D-Freigabe siehe G), kein Rahmen mit Fehlertext | L1 | Muss (fail-open wäre Umgehung) | trägt (Sitzung) |
| D11 | Unbekannter Zugang | D | `Ausweispruefung` mit `Zugang`, das weder Sitzung noch Key ist | `ArgumentOutOfRangeException` (Naht) ⇒ Strom endet; nie „Weiter“ | L1 | Muss (fail-closed) | — |

## E — Wettläufe (je 20 Wiederholungen mit Haken, nie `sleep`)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | Widerruf ↔ Öffnen | D, M | Haken zwischen Auflösung des Keys (Anmeldepflicht) und erstem Rahmen: Widerruf committet genau dort; zweite Reihe: Widerruf committet **vor** der Auflösung | davor aufgelöst ⇒ der Strom endet am **ersten** Herzschlag ohne Rahmen (nie erst am zweiten); danach geöffnet ⇒ 401 = Referenz; nie ein Strom, der länger als ein Takt bleibt | L1 Haken + L2 T1 | Muss (Strom ohne Ausweis unbegrenzt) | — |
| E2 | Widerruf ↔ Rechteentzug (Reihenfolge der Commits) | D, E | `mi` widerruft und `st` entzieht „gleichzeitig“ (beide Reihenfolgen, je 20×) | **nach Eintreffen der Widerrufsantwort** und danach ausgelöster Prüfung nie ein Rahmen; liegt der Entzug zeitlich **vor** dem Widerruf (beide committet, Entzug zuerst), darf ein `zugriff.beendet` kommen (Ausweis war lebendig); nie ein Rahmen **nach** Ende; nie 500 | L1 Haken + L2 | Muss (sequenziell) · Sollte (Millisekunden-Fenster zwischen Ausweisprüfung und Sichtbarkeit innerhalb **einer** Prüfung — kein Gewinn für den Angreifer außer „war gültig bis eben“) | — |
| E3 | Widerruf ↔ Herzschlag-Prüfung | D | Widerruf committet während `PruefeAsync` läuft | Strom endet **spätestens** am Folgeherzschlag; keine Ausnahme nach außen; kein doppelter Platz-Freigabe-Fehler (`Gib` zweimal ⇒ `KeyNotFound` wäre ein Absturz) | L1 Haken | Muss (Absturz / Platzleck) | — |
| E4 | Öffnen ↔ Löschen/Passwort | D, E | Löschen des Benutzers oder Passwort-Reset committet zwischen Auflösung und Platzbelegung | Strom endet am ersten Herzschlag (Grund `key` bzw. `passwortpflicht`); Platz frei | L1 Haken | Muss | — |
| E5 | Mehrere Ströme, ein Widerruf | D | 10 Ströme mit „factory“ + 1 mit „zweit“ offen (T1); Widerruf von „factory“ | alle 10 enden innerhalb eines Takts, der mit „zweit“ bleibt; Plätze: 1 belegt | L2 T1 | Muss | — |
| E6 | Abfragezahl | D | 3 Ströme × 3 Takte | je Herzschlag und Key-Strom **genau eine** Key-Abfrage (Zähler), 0 Abfragen je Weckruf, 0 `UPDATE`-Aufrufe | L1 Zähler | Sollte (Last, ADR-0068 Frage 4) · Muss, wenn die Abfrage je Weckruf läuft (Dauerlast durch den Schreiber auf dem Board) | — |

## F — Zwischenspeicher und Eigentümerwechsel

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | kein Zwischenspeicher | D | `PruefeAsync` zweimal, dazwischen Widerruf (kein Aufruf von `AufloesenAsync` dazwischen) | zweite Antwort `key`; Mutant „Ergebnis gemerkt“ ⇒ rot | L1 | Muss (ADR-0062 E6) | — |
| F2 | Widerruf nach `null` in der Naht | D | `PruefeAsync` für aktiven, widerrufenen, gelöschten Eigentümer, unbekannte `KeyId`, leere GUID | aktiv ⇒ Benutzer; alle anderen ⇒ `key`; Benutzer mit **frischer** `MussPasswortAendern`; nie `null`-Dereferenz | L1 Integration | Muss | — |
| F3 | Wechsel des Eigentümers | D | `Id` des Benutzers der Prüfung ≠ `Id` beim Öffnen (z. B. Key zeigt nach Datenfehler auf einen anderen Benutzer) | Strom endet (Vergleich von `Id` **und** `KeyId`, wie bisher `frisch.Id != benutzer.Id`) | L1 | Sollte (heute kein Weg im Betrieb) | — |
| F4 | Sichtbarkeit mit frischem Benutzer | D, E | Entzug und Wiedergabe des Rechts im Takt | die Sichtbarkeitsprüfung benutzt den **frischen** `AngemeldeterBenutzer` (Rechte jetzt), nicht den vom Öffnen | L1 Naht | Muss (Rechte alt) | trägt (Sitzung) |

## G — Stromplätze (10 je Benutzer, gemeinsam)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| G1 | gemeinsamer Zähler | D, M | `mi` hat 9 Ströme mit Cookie und 1 mit „factory“; elfter mit „factory“ **oder** Cookie | 503 `strom.zu-viele` mit `Retry-After: 2`, byte-gleich über beide Zugänge; Protokoll `strom.abgewiesen … offen=10` | L2 | Muss | 403 |
| G2 | nichts wird verdrängt | D | wie G1 | die zehn bestehenden Ströme bleiben offen, der elfte wird abgewiesen (nie umgekehrt: ein Agent in einer Schleife verdrängt keinen Menschen) | L2 | Muss (Nutzerschaden) | trägt |
| G3 | Freigabe bei jedem Ende | D | je ein Strom endet durch Widerruf, Löschen, Passwort, Entzug (`recht`), Abbruch der Verbindung (Client schließt), Programmstopp, Überlauf, Ausnahme in `PruefeAsync` (D10) | danach öffnet `mi` wieder zehn Ströme (0 + 10 = 10); `Gib` genau einmal je Belegung; **Wiederverbindungsschleife** (100 Wiederöffnen/Abbrechen im Wechsel) endet bei 0 belegt | L1 + L2 | Muss (Platzleck sperrt den Menschen aus, „Programm nicht mehr bedienbar“) | trägt für Sitzung |
| G4 | Reihenfolge Platz ↔ Ausweis | A0 | erfundener Key mit zehn offenen Strömen von `mi` | 401, nie 503 (kein Platz-Orakel für fremde Keys); Platz von `mi` unberührt | L2 | Muss | trägt |
| G5 | Agent sperrt seinen Menschen aus | D | „factory“ öffnet in einer Schleife 10 Ströme und hält sie; `mi` öffnet im Browser | `mi` bekommt 503 `strom.zu-viele` — **bewertet**: Schaden trifft den Eigentümer des Keys (er hat den Key ausgegeben, ein Dieb schadet dem Opfer nur an der Live-Ansicht, nicht an Daten; Aufgaben, Lesen, Schreiben bleiben bedienbar); Abhilfe: Widerruf beendet alle Ströme des Keys binnen eines Takts und gibt die Plätze frei (E5, G3); Begrenzung je Key gehört in I0047 (Entscheidung E2) | L2 | **Sollte** (akzeptierte Schwäche, ADR-0068; keine Nacharbeit) | trägt |
| G6 | Last ohne Konto | A0 | 1 000 Öffnen mit erfundenen Keys gültiger Form | je 401, je eine Key-Abfrage (Hash über Index), kein Strom, kein Platz; Flut selbst ist I0047 | L2 | Sollte (I0047) | trägt |

## H — Protokoll

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| H1 | Zeilen mit `zugang` | D, M | Strom mit „factory“ öffnen und widerrufen; Strom mit Cookie öffnen und schließen | `strom.geoeffnet … zugang=key keyId=<GUID>`, `strom.beendet … zugang=key … grund=key`; Sitzungsstrom `zugang=sitzung`, **ohne** `keyId` (nie leere GUID, nie Hash der Sitzung); `grund=passwortpflicht` bei D6 | L2 | Sollte (Wortlaut) | trägt für Sitzung ohne `zugang` |
| H2 | keine Marke | D | alle Zeilen aus A (Abweisungen) und D (Ende) mit allen Varianten: Key, Teile ≥ 8 Zeichen, `Authorization`, Name „markenwort-264“ | **kein** Schlüssel-Klartext, kein Teil davon, kein `Authorization`-Kopf in Datei oder Konsole (Debug); Name nur Sollte | L2 + Positivkontrolle | Muss (Schlüssel) · Sollte (Name) | trägt (heute nur `key.abgewiesen grund`, `keyId`) |
| H3 | Zeilen für Abweisungen | A0, D | A1 | `key.abgewiesen grund=… zugang=key` je Zeile aus der Anmeldepflicht (Bestand); **kein** zusätzlicher Unterschied nach außen | L2 | Sollte | trägt |
| H4 | Einspeisung | D | Board-Slug mit Steuerzeichen/Zeilenumbruch im Aufruf (`board=a%0d%0astrom.geoeffnet…`) | in keiner Zeile `strom.*` ein ungeprüfter Slug (Protokoll nennt `boardId`); kein gefälschtes Protokollende | L2 | Muss (Protokolleinspeisung) | trägt (nur `boardId`) |

## I — Der setzbare Herzschlag (B1060)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| I1 | nie von außen setzbar | A0, D, M | Anfrage mit `?herzschlag=1`, `?takt=1`, Kopf `X-Herzschlag: 1`, Cookie, Körperfeld, `Last-Event-ID`, `PUT /api/…`-Einstellung; Einstellungs-Weg der Anwendung (alle Instanz-Wege mit Sitzung `sa`) | der Takt bleibt der des Starts; **kein** Weg über Netz, Anfrage, Datenbank oder Oberfläche; die Endpunktliste und `openapi.json` nennen das Feld nicht | L2 | Muss (Eingabe von außen verlängert das Fenster) | trägt (fest 20 s) |
| I2 | Quellen des Starts | Betreiber | Standard (keine Angabe) · Datei · `KANBANE_…` · Befehlszeile; dieselbe Quelle in dieser Reihenfolge wie die anderen Werte (`Startkonfiguration.Lies`) | Standard 20 s: erster `: herzschlag` nicht vor 15 s, spätestens nach 30 s; 1 s ⇒ drei Herzschläge, auf jeden gewartet; 30 s ⇒ keiner in 10 s | L2 | Sollte (K0c) | fest 20 s |
| I3 | Spanne erzwungen | Betreiber | Werte `0`, `-1`, `61`, `3600`, `2147483`, `2147483648`, `1,5`, `abc`, leer, `1e3`, `∞`/`Infinity` | **Start scheitert** mit Meldung (`StartVerweigertException`, Startcode Konfiguration), **nicht erst beim ersten Strom** (`PeriodicTimer` wirft bei ≤ 0 oder > 2³¹ ms erst dort); 1 und 60 werden genommen; **kein** Wert verlängert das Fenster über 60 s; kein Strom mit Takt `0` (Dauerabfrage) | L1 + L2 Start | Sollte (nur der Betreiber setzt; ändert die Zugriffsgrenze nicht, aber „unbegrenztes Fenster“ ist ohne Spanne eine Fehlkonfiguration) | — |
| I4 | Kein Testschalter in Produktion | Betreiber | Release-Build/Produktionseinstellung: `KANBANE_…` für den Takt gesetzt | die **Spanne gilt immer** (kein „Test erlaubt alles“); Standard bleibt 20 s; die Betriebsdoku bewirbt das Feld nicht (R00107 „Offene Fragen“) | L2 | Sollte | — |
| I5 | Abfragelast bei kleinem Takt | Betreiber | Takt 1 s, 50 Key-Ströme | 50 Abfragen/s ist die gemessene Folge (ADR-0068 Lastprofil), nichts je Weckruf; der Wert ist Betreiber-Sache (nicht Angreifer) | L1 Zähler | Sollte | — |

## J — Nutzungsvermerk („zuletzt benutzt“)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| J1 | Öffnen vermerkt genau einmal | D | Key nie benutzt; Strom öffnen, drei Takte (T1) | `ZuletztBenutztAm` auf der Minute des Öffnens; Zähler der Vermerk-Stelle: Öffnen 1, Herzschlag 0 (Positivkontrolle: eine Auflösung über `AufloesenAsync` vermerkt einmal) | L1 Zähler + L2 | Sollte (PO-Frage 1; Wortlaut K8) | trägt für Sitzung, Key ⇒ 403 |
| J2 | Abweisung vermerkt nie | A0, D | A1 mit widerrufenem Key und Key des gelöschten Benutzers | `dbo.ApiKey` unverändert (kein `ZuletztBenutztAm`, kein `ZuletztAlsPersonId`) | L2 | Muss („falscher Stand“ Hinweis auf Key-Diebstahl wird verwischt; I0030) | trägt |
| J3 | Vermerk ohne Fehler im Strom | D | Vermerk-Aufruf beim Öffnen wirft `Nutzungsvermerkfehler`/Zeitüberschreitung | Strom öffnet trotzdem (Bestand, Warnzeile `key.nutzung-nicht-vermerkt`), kein Fehler nach außen | L1 | Sollte | trägt |

## K — Weg, Methode, Beschreibung

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| K1 | andere Methode | D | `POST`, `PUT`, `DELETE`, `PATCH`, `HEAD`, `OPTIONS`, `get`, `Get`, `X-HTTP-Method-Override: GET`, `?_method=GET` auf `/api/ereignisse?board=entwicklung` mit „factory“ | 405 oder 404 wie bisher; **nie** ein Strom über eine andere Methode; kein Zustandswechsel | L2 roh | Muss | trägt |
| K2 | Pfadvarianten | D | `/API/EREIGNISSE`, `/api/ereignisse/`, `//api/ereignisse`, `/api/./ereignisse`, `/api/x/../ereignisse`, `/api/%65reignisse`, `/api/ereignisse;x`, `/api/ereignisse%00`, `/api/ereignisse.json` mit „factory“ | gleiche Antwort wie die Sitzung (Strom bzw. 404 aus dem Routing); **nie** ein Strom mit einem Ausweis, den die Prüfung nicht gesehen hat | L2 roh | Muss | gleich |
| K3 | Abtastliste | D | `FalscheMethode.Keys.cs` | genau **35** Wege `auch-key` (die 34 bisherigen + `GET /api/ereignisse`, wörtlich im Test, kein Ableiten); jeder `sitzung`-Weg bleibt 403; Positivkontrolle ≥ 20 Sitzungswege; Mutant „Strom ohne `.AuchMitKey()`“ ⇒ rot (K2) | L2 | Muss | 34 |
| K4 | Beschreibung | A0 | `GET /api/endpunkte`, `openapi.json`, `/api` (Seite) | Strom: `zugangsgrenze` `auch-key`, `security` `[{Key: []}, {Sitzung: []}]`; Fehlerliste 400/401/403/404/503; kein Beispiel-Key (nicht passend auf `kbe_[A-Za-z0-9_-]{43}`); Größe der Beschreibung unverändert begrenzt | L2 | Sollte (Wahrheit der Beschreibung), Muss bei gültigem Beispiel-Key | — |
| K5 | `Last-Event-ID` ohne Wirkung | D | Strom mit „factory“ und `Last-Event-ID: 0`, `1`, `-1`, sehr groß, zweimal | **kein Nachlesen** (gehört zu I0043), keine Fehlerantwort, keine zusätzliche Datenbankabfrage; wenn der Entwickler es nicht liest: Zeile bleibt als Regression | L2 | Sollte | trägt |
| K6 | langsamer Leser und Abbruch | D | Key-Strom, Client liest nicht (Überlauf) bzw. schließt mitten im Schreiben | Überlauf schließt das Abo (Grund `ueberlauf`, Bestand), Platz frei, Prozess stabil (keine Ausnahme, kein Speicherwachstum je offenem Strom jenseits der Abo-Grenze) | L2 | Muss (Platzleck, Speicher) | trägt für Sitzung |
| K7 | Programmstopp | D | Instanz stoppen mit offenen Key-Strömen | Ströme enden mit Grund `stopp`, ohne Rahmen, Platz frei; Neustart: Wiederöffnen mit demselben Key geht (Key überlebt den Neustart) | L2 | Sollte | trägt für Sitzung |

## Nicht abgedeckt (bewusst)

- **Zeitmessung als Orakel** (Antwortzeit von 404 „kein Recht“ gegen 404 „unbekannt“, 401 „unbekannt“ gegen „widerrufen“): nur mit zufälliger Reihenfolge, vielen Wiederholungen und Kontrollpaar wertbar; auf einem Rechner unter Last (`uptime`) wertlos. Hinweis: „widerrufen“ und „unbekannt“ sind beide eine Abfrage über den Hash — gleiche Pfadlänge.
- **L3** (Proxy/Webserver): keiner im Projekt.
- **Flut, Begrenzung je Key, Ratenbegrenzung der Öffnungen**: I0047.
- **Nachlesen von Ereignissen** (`Last-Event-ID` mit Inhalt): I0043 „Spaltenwechsel und Ereignisse lesen“; hier nur K5 (keine Wirkung).
- **Superadmin-Rechtewechsel im Strom** (Flag `IstSuperadmin` ändern): es gibt im Bestand keinen Weg, ihn im Betrieb zu ändern (nur Anlegen/Notweg); F4 deckt „Recht jetzt“ ab.
- **Oberfläche**: keine Änderung (kein Artboard); der Browser nutzt weiter Cookie und `EventSource`.
- **Schlüsselentstehung und -widerruf selbst** (Form, Hash, Anzeige): I0028/I0029.
- **Mehrere Instanzen/Cluster**: eine Instanz, `Stromplaetze` im Prozess.

## Entscheidungen — entschieden (PO, 2026-12-08)

E1–E7 sind entschieden, jeweils wie empfohlen; Quelle `AI-Team/po-entscheidungen.md` Zeilen #264 I0238 (1) bis (6): E1 = (1)–(3), E2 = (5), E3 = (4), E4–E7 = (6).

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | ADR-0068 Fragen 1–3: Nutzung nur beim Öffnen; Fenster mit Weckrufen ohne Inhalt bis zum nächsten Herzschlag; Passwort-Reset beendet Key-Ströme | **alle drei wie vorgeschlagen** | Matrix prüft genau diese Lesart (J1, D2, D6); Gegenvariante für Frage 2 (sofortiges Schließen) wäre ein eigener Baustein mit Verteiler und ändert die Zeilen D1/D2 |
| E2 | Ströme je Key begrenzen, damit ein Agent in einer Schleife die Live-Ansicht seines Menschen nicht aussperrt (G5)? | **Nein in I0238**, in I0047: „je Key höchstens 5 von 10 Plätzen“ (Mensch behält mindestens 5) | Nutzerschaden nur an der Live-Ansicht des Key-Eigentümers; Widerruf macht die Plätze binnen eines Takts frei; Muss-Schwelle nicht erreicht (Daten, Lesen, Schreiben bleiben bedienbar) |
| E3 | Weg und Spanne des setzbaren Takts (R00107 Frage an den architekt): Feld der Konfigurationsdatei, Standard 20 s, Spanne 1–60 s, Prüfung **beim Start** | **Ja** (Datei, Umgebung, Befehlszeile wie die anderen Werte); Wert außerhalb ⇒ Start scheitert mit Meldung | I3 verlangt Fehler beim Start statt beim ersten Strom; `PeriodicTimer` wirft sonst erst beim ersten Öffnen und zieht den Fehler in jeden Strom |
| E4 | Einen Adress-Schlüssel (`?key=`) für Browser-`EventSource` anbieten? | **Nein, nie** (A5) | Schlüssel in Adresse landet in Zugriffsprotokollen, Verlauf, Referer; Agenten haben Köpfe (SSE-Leser mit `Authorization`), der Browser hat das Cookie |
| E5 | Rahmen `zugriff.beendet` an einen Key-Strom bei `recht` (Key lebt) | **Ja**, wie bei der Sitzung | ohne Rahmen eine stille 404-Schleife (ADR-0068); der Rahmen enthält nur die feste Zeichenfolge |
| E6 | Millisekunden-Fenster zwischen Ausweisprüfung und Sichtbarkeit innerhalb **einer** Prüfung (E2 Sollte) | **hinnehmen** | beide Abfragen in einem Atemzug; ein Rahmen sagt nur „das Recht ist weg“, nicht „der Key war gültig“ mit Inhalt; kein Gewinn für den Angreifer |
| E7 | Vergleich in der Herzschlagprüfung: `Id` **und** `KeyId` | **Ja** (F3) | kostet nichts, verhindert den Wechsel des Eigentümers |

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau)

- Herzschlag prüft nur die Sitzung · Widerruf nicht geprüft · gelöschter Benutzer nicht geprüft · Passwortpflicht nicht geprüft · Zwischenspeicher · Prüfung über `BenutzerId` statt `KeyId` (D4) · Recht vor Ausweis (D3) · Herzschlag vermerkt (J1) · Abfrage je Weckruf (E6) · `.AuchMitKey()` fehlt (K3) · Rückfall aufs Cookie bei ungültigem Key (B1) · Platz nicht freigegeben bei Ende durch Widerruf/Ausnahme (G3) · `Gib` doppelt (E3) · Takt außerhalb der Spanne wird genommen (I3) · Adress-Schlüssel akzeptiert (A5) · Schlüssel im Protokoll (H2).
