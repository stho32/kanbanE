# Angriffsmatrix I0047 — Flut begrenzen (Takt je Key, Ströme je Benutzer mit Reserve)

Karte #47 I0047 · R00161 · F0137 (B1682–B1689), F0138 (B1690–B1693) · ADR-0115 · A00173 · Stand `karte/47` f92df0fe (Quelltext gleich `main` 8cd8d5f0; Gestaltung noch ungebaut) · security-reviewer, Lauf 47-security-reviewer-1, 2026-12-15.

Schutzziel: Ein Key in einer Schleife (A1) kostet die anderen Keys, den Menschen und den Server nichts mehr, sobald er über der Grenze liegt; die Grenze ist weder durch eine zweite Schreibweise, einen Nachbarn, die Reihenfolge der Abweisungen noch durch Wachstum zu umgehen oder gegen Fremde zu wenden; die Reserve nimmt dem Menschen den Live-Strom nie.
Akteure: A0 ohne Konto · A1 Benutzerin `mi` mit Agent-Keys A und B · A2 Benutzer `st` mit Key C (fremd) · A3 Superadmin-Key (Kontrolle, keine Ausnahme) · SI Sitzung von `mi` im Browser.
Linien: L1 Anwendung (Einheit/Integration, gestellte Uhr, Wegwerf-Host) · L2 echtes Programm über `https://127.0.0.1:<frei>` (Akzeptanz) · L3 entfällt (kein Proxy/Webserver vor kanbanE, Leitplanke 13; „nicht abgedeckt“).
Kontrollpaar (heute UND danach grün, beweist, dass die Proben messen): K-T `mi` ruft mit Key A bei Grenze 20 genau 20-mal in 300 ms → 20×200; Key B und die Sitzung sind danach ebenfalls 200. K-S `mi` öffnet 3 Sitzungsströme ohne Key-Ströme → 3×200.
Schwelle (Projekt): **Muss** = Zugriffsgrenze/Grenze umgangen, Eingabe von außen richtet Schaden an, Geheimnis offen, Datenverlust, Nutzer verliert die Bedienbarkeit; alles andere **Sollte**. Probe „heute“: am Bestand (kopie aus f92df0fe, Debug-Build, eigene Test-Datenbank, freier Port) geprobt; „begründet“ = aus dem Code gelesen, nicht geprobt.

## A. Taktgrenze je Key (F0137)

| # | Variante / Klasse | Akteur | Anfrage | L1 | L2 | heute (geprobt) | danach | M/S | Bubble · Mutant (muss rot) |
|---|---|---|---|---|---|---|---|---|---|
| T0 | Kontrolle: 20 in 300 ms | A1 | 20× `GET /api/wer` mit Key A | 200×20 | 200×20 | 200×200 in 1,6 s | 200×20 | — | B1685 |
| T1 | 21. Aufruf | A1 | 21× in 300 ms | 503 | 503 `{"fehler":"anfrage.zu-viele"}`, `Retry-After: 1`, `Cache-Control: no-store` | **rot**: 200 an allen 200 | 503 | Muss | B1682/1685 · Grenze+1, Grenze−1 |
| T2 | Fensterkante (gleitend) | A1 | 20 Aufrufe bei t=0…190 ms, 21. bei 200 ms; bei t=999 ms; bei t=1000 ms 2 Aufrufe | 503; 503; 1× 200, dann 503 (19+1) | wie L1 mit Zeitmaß ≥ 1 s Abstand zur Wanduhr-Toleranz (nur Kontrolle, nicht im Gate) | begründet (keine Grenze) | wie links | Muss | B1682 · festes Fenster (2N-Kante), Token-Bucket, `>=` statt `>` |
| T3 | Kanteneffekt 2N | A1 | 20 bei t=900 ms, danach 20 bei t=1000…1100 ms | zweite Welle 503, frei erst ab t=1900 ms | — | begründet | wie links | Muss | B1682 · festes Fenster |
| T4 | Kein Strafkasten | A1 | 20 bei t=0, 1000 weitere bis t=900, dann bei t=1000 | 1000×503; bei t=1000 wieder 20 frei | — | begründet | wie links | Muss | B1682 · „abgewiesene tragen ein“ |
| T5 | Schreibweisen desselben Keys | A1 | Grenze 3; je Aufruf in einer Sekunde: `Bearer K`, `bearer K`, `BEARER K`, `Bearer K␠` (Leerzeichen am Ende), dann Wiederholung | 4. = 503 | 4. = 503 | geprobt: alle vier lösen zu 200 auf (Kestrel schneidet Randleerraum ab; Schema ohne Groß/Klein) → **zählt heute nichts** | 503 am 4. | Muss | B1685/1686 · Schlüssel = Kopftext statt `KeyId` |
| T6 | Formen, die nicht zum Key auflösen | A0/A1 | `Bearer␠␠K`, `Bearer<TAB>K`, `K` ohne Schema, `Basic K`, `Bearer ` leer, zwei `Authorization`-Köpfe, Nullbyte | 401 | 401 (Nullbyte: 400 vom Server) | geprobt: 401 (400 beim Nullbyte) | immer 401, nie 503, nichts im Zähler | Muss | B1685 · Takt vor der Auflösung |
| T7 | Ungültiger Key über N | A0 | 30× `Bearer kbe_<43 beliebig>` in 1 s; dazu 30× mit Sitzungs-Cookie + ungültigem Key | 401×30 | 401×30; Zähler enthält 0 Einträge | geprobt: 401×30; Sitzung+ungültiger Key = 401 | gleich | Muss | B1685/1686 · Zählung vor Auflösung (Orakel + Wachstum) |
| T8 | Sitzung ungezählt | SI | 40× `GET /api/wer` mit Cookie | 200×40 | 200×40 | geprobt 200×40 | gleich (PO #47 (1)) | Muss | B1685 · „Sitzung zählt“ |
| T9 | Reihenfolge: 21. Aufruf verrät nichts | A1 | Key bei Grenze; 21. mit (a) `X-KanbanE-Wer: xx`, (b) `Wer: XX!`, (c) Müllkörper `{muell` an `POST /api/boards`, (d) sitzungspflichtigem Weg (`GET /api/benutzer`), (e) unbekanntem Weg, (f) Board ohne Sicht | 503 | 503, Handler lief nicht, 0 Körperbyte gelesen, Wer-Kopf nicht aufgelöst | **rot**: (a) 403 `wer.unbekannt`, (b) 400 `wer.ungueltig`, (c) 403, (d) 403 `anmeldung.sitzung-erforderlich`, (e) 404 `weg.unbekannt` (jeweils geprobt) | 503 in allen sechs | Muss | B1685/1686 · Takt nach Zulassung |
| T10 | Byte-Gleichheit (kein Orakel) | A1, A2, A3 | Key A (`mi`), Key C (`st`), Superadmin-Key je am Limit; je ohne Kopf, mit gültigem und mit ungültigem Wer-Kopf | alle Antworten gleich (Status, Köpfe außer `Date`, Körperbytes) | gleich | begründet | gleich; kein Zähler, keine Grenze, keine `keyId`, `Retry-After` fest 1 (nie Rest) | Muss | B1686 · Körper mit Zähler/`keyId`; `Retry-After` = Restzeit |
| T11 | Nachbar und Fremder | A1, A2 | Key A am Limit; in derselben Sekunde Key B (gleicher Benutzer), Key C (fremd), Sitzung `mi` | B, C, SI = 200 | 200 | begründet (kein Limit) | 200 | Muss | B1682/1686 · Schlüssel = `BenutzerId` |
| T12 | Superadmin ohne Ausnahme | A3 | Grenze 3, Superadmin-Key 4× | 503 am 4. | 503 | **rot** (kein Limit) | 503 | Muss | B1686 · Ausnahme für Superadmin |
| T13 | Allquantor: jeder Weg, jede Methode | A1 | Routentabelle `/api/endpunkte` (heute 122 Wege: 58 „auch-key“, 56 „sitzung“, 8 „anonym“) × gültiger Key: je ein Aufruf bei Grenze 0 freier Plätze; dazu `HEAD`, `OPTIONS`, `/API/…` (Groß), unbekannter Weg, `DELETE /api/sitzung` (anonym mit Prüfung des Kopfes) | je Aufruf genau **eine** Prüfung der Taktgrenze (Zähler), danach 503 | 503 an allen Key-fähigen und allen sitzungspflichtigen Wegen; anonyme Wege ohne Kopf: nie | begründet (heute keine Zählung); geprobt: `HEAD`→405, `OPTIONS`→405, unbekannter Weg→404, `/API/WER`→200, `DELETE /api/sitzung`+Key→403 — alle laufen heute durch die Ausweisauflösung | gleich | Muss | B1687 · „nach Zulassung“, „nur `GET`“, „nur auch-key-Wege“ |
| T14 | Anonyme Wege mit gültigem Key | A1 | 100× `GET /api/instanz` mit gültigem Key | 200×100 (Entscheidung E1) | 200×100 | geprobt: 200, Kopf wird dort nicht ausgewertet | gleich (nicht gezählt) | Sollte (Restrisiko, siehe R3) | B1687 |
| T15 | Prüfen-dann-Handeln am letzten Platz | A1 | 19 angenommen, Haken zwischen Entscheiden und Eintragen, zweiter Aufruf | genau 1 von 2 angenommen; 20 Threads um den letzten Platz: genau 1 | — | begründet (kein Zähler) | gleich | Muss | B1682 · Sperre gelöst; Entscheiden und Eintragen in zwei Sperren |
| T16 | Wachstum: viele Keys | A1 | 100 000 gültige Schlüsselkennungen je 1 Anfrage bei t=0; bei t=30 s ein Aufruf; bei t=60 s ein Aufruf | Einträge: nach t=30 s noch 100 000 (kein Lauf), nach t=60 s genau 1 | — | begründet | gleich | Muss | B1683 · Aufräumen je Anfrage / nie / gar nicht |
| T17 | Wachstum: je Key | A1 | 1000 abgewiesene Aufrufe auf Key A | Warteschlange je Key ≤ N (20) | — | begründet | gleich | Muss | B1682/1683 · abgewiesene tragen ein |
| T18 | Aufräumen löscht Aktives nicht | A1 | Key mit 20 Zeitstempeln in der letzten Sekunde, Aufräumlauf fällt dazwischen, 21. Aufruf | 503 (Zähler überlebt den Lauf) | — | begründet | gleich | Muss | B1683 · „Lauf leert alles“ = Grenze wird je Minute neu geschenkt |
| T19 | Uhr springt | Betreiber/NTP | Wanduhr 1 h zurück, dann 1 h vor; Zähler nach dem Sprung | Key ist nach höchstens 1 s Monotonzeit wieder frei; kein Eintrag überlebt | — | begründet: `Fehlversuchsbremse` nutzt `GetUtcNow` (Wanduhr), `Infotakt` nutzt `GetTimestamp` (monoton) | monotone Uhr (E2) | Sollte | B1682 · `GetUtcNow` statt `GetTimestamp` |
| T20 | Langsamer/großer Körper am 21. Aufruf | A1 | `POST` mit `Content-Length: 50000000` bzw. `chunked`, 1 Byte alle 2 s, Key am Limit | 503 sofort, 0 Körperbyte gelesen | 503 in < 1 s, Verbindung nach < 5 s zu | geprobt für den gleichen Frühweg (403 vor dem Körper an `POST /api/benutzer`): Antwort 0,6 s, Verbindung zu nach 0,6 s | gleich | Sollte (Bau liegt vor dem Körper per Entwurf; T9c deckt die Mutante) | B1686 |
| T21 | Nutzungsvermerk bei Abweisung | A1 | 1000× abgewiesen in 1 Minute | Vermerke ≤ 1 + Parallelität, Zeitpunkt vermerkt | — | begründet: `Keynutzung.ZuletztBenutztAm` kommt je Aufruf frisch aus der Datenbank | gleich | Sollte | B1686 · Vermerk je Anfrage |
| T22 | Protokoll: Leck und Zeilen | A1 | Flut 100 Aufrufe über Limit; Key-Text im Protokoll suchen | 0 Treffer; Zeilen `anfrage.abgewiesen status=503 grund=anfrage.zu-viele` mit `keyId` = Zahl der 503 | — | **rot** (Feld `keyId` fehlt in `anfrage.abgewiesen`; `kbe_` im Protokoll: 0 Treffer geprobt) | gleich | Muss (Leck) / Sollte (Feld) | B1686 · Key-Text/Kopf in der Zeile |

## B. Ströme je Benutzer mit Reserve (F0138)

| # | Variante / Klasse | Akteur | Anfrage | L1 | L2 | heute (geprobt) | danach | M/S | Bubble · Mutant |
|---|---|---|---|---|---|---|---|---|---|
| S0 | Kontrolle: 3 Sitzungsströme ohne Key | SI | 3× `GET /api/ereignisse?board=…` mit Cookie | 200×3 | 200×3 | grün | grün | — | B1692 |
| S1 | 8. Key-Strom | A1 | 7 Key-Ströme (A und B gemischt) offen, 8. | 503 `{"fehler":"strom.zu-viele"}`, `Retry-After: 2` | gleich | **rot**: 10 Key-Ströme offen, erst der 11. ist 503 | 8. = 503 | Muss | B1690/1692 · Reserve 0 |
| S2 | Reserve für die Sitzung | A1+SI | 7 Key-Ströme offen, dann 3 Sitzungsströme; 4. Sitzungsstrom und 11. Key-Strom | 3×200; 4. und 11. = 503 gleich | gleich | **rot**: nach 10 Key-Strömen ist der 1. Sitzungsstrom 503 (der Agent nimmt dem Menschen den Live-Strom) | 3 offen | Muss | B1690 · Reserve nur „7 gesamt“ |
| S3 | Sitzung ohne Keys bis 10 | SI | 10 Sitzungsströme ohne Key-Ströme, 11. | 10×200, 11. 503 | gleich | geprobt (gleiches Verhalten gesamt 10) | gleich | Sollte | B1690 · Sitzung auf 3 gedeckelt |
| S4 | Freiwerden ohne Drift | A1 | 7 Key + 3 Sitzung offen; ein Key-Strom schließt; zwei Key-Ströme öffnen | erster 200, zweiter 503 | gleich | begründet | gleich | Muss | B1690/1692 · `Gib` bucht falschen Zugang |
| S5 | Key mit Wer-Kopf bleibt Key | A1 | Key A + `X-KanbanE-Wer: sa` (eigene Person) | zählt als Key-Strom | gleich | geprobt: öffnet (200); Zähler unterscheidet heute nicht | Key-Platz | Muss | B1690/1692 · Zugang aus Wer-Kopf |
| S6 | Abbruch gibt frei | A1 | 100 Key-Ströme öffnen und client-seitig abbrechen; danach 7 öffnen | 7×200 | 7×200 | geprobt (gleiche Form, 10×200 danach) | gleich | Muss | B1692 · `Gib` nicht im `finally` |
| S7 | Prüfen-dann-Handeln | A1+SI | 6 Key + 3 Sitzung offen, Haken zwischen Entscheiden und Eintragen: zwei Key-Aufrufe um Platz 7 Key, zwei Sitzungsaufrufe um Platz 10 | je genau 1 | — | begründet (Sperre vorhanden) | gleich | Muss | B1690 · Sperre gelöst |
| S8 | Benutzer getrennt | A1, A2 | `st` hält 10 Key-Ströme; `mi` öffnet Strom | 200 | 200 | geprobt 200 | gleich | Muss | B1690 · gemeinsamer Zähler |
| S9 | Superadmin ohne Ausnahme | A3 | 10 Key-Ströme des Superadmins, 11. | 503 | 503 | geprobt: 11. = 503 | 8. = 503 (Key-Grenze) | Muss | B1690 |
| S10 | Kein zweiter Weg zu den Plätzen | — | Architekturtest: nur `EreignisstromEndpunkt` ruft `Stromplaetze` | grün | — | begründet | grün | Sollte | B1692 |
| S11 | Reihenfolge am Strom | A1 | Key am Takt-Limit; Strom-Aufruf mit unsichtbarem Board bei vollen Plätzen | 503 `anfrage.zu-viele` (Takt zuerst); mit Takt frei: 404 vor 503 `strom.zu-viele` (Sicht vor Platz; heutige Reihenfolge, kein neues Orakel) | gleich | geprobt Reihenfolge Sicht → Platz am Bestand | gleich | Sollte | B1692 |
| S12 | Konfiguration wirkt | A1 | `benutzer-stroeme=3`, `benutzer-key-stroeme=2`: 3. Key-Strom; Sitzung; weiterer | 503; 200; 503 | gleich | begründet | wie links | Muss | B1691/1693 |
| S13 | Protokoll am Strom | A1 | Abweisung am Strom | Zeile mit `grund=strom.zu-viele zugang=key|sitzung offen=<Zahl>`, kein Key-Text | gleich | **rot**: `strom.abgewiesen` ohne `zugang` | gleich | Sollte | B1692 |
| S14 | Widerruf/Abmeldung beendet den Strom und gibt den Platz frei | A1/SI | Key widerrufen, offener Strom; Sitzung abgemeldet, offener Sitzungsstrom | Platz des **richtigen** Zugangs frei | — | begründet (Herzschlag, ADR-0068) | gleich | Muss | B1692 · `Gib` mit anderem Zugang |

## C. Einstellungen (B1684, B1691)

| # | Variante | Eingabe | erwartet (danach) | heute (geprobt am Muster `herzschlag`) | M/S | Mutant |
|---|---|---|---|---|---|---|
| E1 | Standard + Startzeile | keine der drei Schlüssel | 20/10/7; Zeile `flut.grenzen key_anfragen_je_sekunde=20 benutzer_stroeme=10 benutzer_key_stroeme=7` | keine Zeile (rot, nur Wert) | Muss | „fest“ |
| E2 | gültig, Spanne | `key-anfragen-je-sekunde` = `1`, `1000`, `"20"`, `"020"`; `benutzer-stroeme` = `1`, `100`; `benutzer-key-stroeme` = `1`, Gesamt | Start | `"5"`, `"007"` gültig | Muss | zu klein / zu groß |
| E3 | ungültig, Start verweigert, Exit-Code Konfiguration, Schlüssel genannt | `""`, `0`, `-1`, `20.5`, `1e1`, `true`, `[20]`, `1001`, `101`, `2147483648`, `" 20"`, `"+20"`, `"٢٠"` | verweigert | `""`, `5.0`, `1e1`, `true`: verweigert (grün); doppelter JSON-Schlüssel: Datei ungültig | Muss | „ignoriert“, „fest“, „zu groß“, „zu klein“ |
| E4 | `null` und Tippfehler im Schlüsselnamen | `"key-anfragen-je-sekunde": null`; `"key-anfragen-je-sekund": 3` | Standard greift, **Startzeile zeigt 20** (Entscheidung E3) | `null` → Standard, Tippfehler → still ignoriert, Start OK | Sollte | — |
| E5 | Kopplung | `benutzer-stroeme=5`, Key-Wert nicht gesetzt (Standard 7); Datei 7 + Umgebung `KANBANE_benutzer-stroeme=5`; Kommandozeile `--benutzer-key-stroeme=11` | Start verweigert, beide Schlüssel genannt, kein stiller Wert 5 | Quellen Datei, Umgebung `KANBANE_`, Kommandozeile gelesen (`Startkonfiguration.cs`, Reihenfolge Datei < Umgebung < Kommandozeile) — Kopplung muss am zusammengesetzten Wert hängen | Muss | Prüfung je Quelle |
| E6 | Grenze 1 | `key-anfragen-je-sekunde=1` | 2. Aufruf in 1 s = 503 | — | Sollte | — |

## D. Bekannte Restrisiken (PO #47 (1)–(3), ADR-0115 a–c, keine Muss; Probe nur zur Beschreibung, kein Gate)

| # | Restrisiko | Wirkung (geprobt/begründet) | Kennzahl in B1689 (Sollte) |
|---|---|---|---|
| R1 | Flut ungültiger Keys (ADR-0115 a, PO (3)) | je Anfrage SHA-256 + eine Indexlesung, 401; heute und danach ungebremst (geprobt 30×401) | p95 von Key B bei 1000 ungültigen/s mit und ohne (zweite Zeile der Messreihe) |
| R2 | Flotte überhitzter Keys (b, PO (2)) | 20 Keys × 20/s = 400/s eines Benutzers | Zahl der 503 je Key |
| R3 | Sitzungen und anonyme Wege ungezählt (c, PO (1)); gültiger Key auf anonymen Wegen (`/api/instanz`, `/api/endpunkte` 17,7 KB, `/api/openapi.json`) wird nicht gezählt (geprobt) | die Flut weicht auf anonyme Wege aus; ohne Konto erreichbar, kein neuer Weg | `GET /api/endpunkte` unter 1000/s |
| R4 | Reserve 7/3 schützt einen Menschen nur bis 3 Tabs | 4. Board im Browser = 503 `strom.zu-viele` | — |
| R5 | Der Takt begrenzt die Arbeit **nach** dem Ausweis, nicht den Ausweis | jeder abgewiesene Aufruf kostet Hash + 1 Datenbanklesung + 2 Protokollzeilen (`key.ausgewiesen` 261 B, `anfrage.abgewiesen` 359 B, gemessen) ≈ 0,6 MB/s bei 1000/s; Protokoll ohne Mengengrenze (`retainedFileCountLimit: null`, 30 Tage Zeit) → bis I0008 verdichtet, füllt ein Key-Inhaber (mit Konto) die Platte | MB/s und Plattenstand in der Messreihe nennen |

## Entscheidungen (mit Empfehlung; Empfehlung ist unten als gewählt geführt)

1. **E1 Anonyme Wege mit gültigem Key im Kopf zählen?** Empfehlung **nein** (Zählung gilt nach Auflösung des Ausweises; anonyme Wege lösen den Kopf nicht auf, ausgenommen `DELETE /api/sitzung`). Folge R3, bekannt.
2. **E2 Uhr der Taktgrenze**: ADR-0115 Festlegung 1 nennt `GetTimestamp`/`GetElapsedTime` (monoton, wie `Infotakt`); R00161 sagt nur „monotone Uhr des Hauses (`TimeProvider`)“, und `GetUtcNow` ist keine. Empfehlung: die Anforderung folgt dem ADR; T19 macht die Wahl prüfbar (Sollte).
3. **E3 `null` und unbekannter Schlüsselname bei den drei Einstellungen**: Standard greift (Muster der Startkonfiguration), die Startzeile `flut.grenzen` ist die Kontrolle; kein „aus“-Wert entsteht. Nur Sollte.
4. **E4 Beschreibung**: das Kriterium „kein Weg nur mit Sitzung führt 503 `anfrage.zu-viele`“ widerspricht dem Verhalten (T9d: sitzungspflichtiger Weg mit Key am Limit = 503). Empfehlung: einmal im Block `ausweis` von `/api/endpunkte` und in der OpenAPI-Beschreibung nennen, nicht an 56 Wegen (Größenbudget: Kurzform heute 17 712 B von 24 576 B, #66 verbraucht ebenfalls). Sollte.
5. **E5 Merge mit #66**: nach beiden Merges T1, T9, T13 und S11 einmal erneut fahren (Takt zuerst; `lesen.ueberlastet`/`lesen.filter-zu-teuer` aus B1681 laufen erst im Handler, zählen als angenommene Anfrage; beide ändern die Beschreibung — Größe neu messen). `Anmeldepflicht.cs` ändert #66 laut Stand c70b3826 nicht (nicht belegt, nur gelesen).
6. **E6 Protokollflut der abgewiesenen** (R5): I0047 verdichtet nicht (ADR); Empfehlung: Messreihe nennt die Zeilen je Sekunde; keine Karte.

## Nicht abgedeckt

- L3 Proxy/Webserver: keiner konfiguriert (Leitplanke 13, LAN).
- Mehrere Instanzen/Neustart: Zähler im Speicher, Neustart setzt zurück (ADR-0115), eine Instanz.
- HTTP/2-Mehrfachanfragen auf einer Verbindung: zählen wie einzelne Anfragen (eine Prüfung je Anfrage, T13).
- Ereignisse/Strom-Inhalt, Rechte der Wege: Gegenstand anderer Karten.
