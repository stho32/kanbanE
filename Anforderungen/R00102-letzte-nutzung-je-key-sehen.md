---
id: R00102
status: Erledigt
datum: 2026-12-08
---

# R00102: Letzte Nutzung je API-Key sehen — Minute und handelnde Person, über die API und auf der Seite „Eigene API-Keys“

## Beschreibung

Ein angemeldeter Benutzer sieht bei jedem seiner API-Keys, wann der Key zuletzt benutzt wurde (Datum und Minute) und als welche Person er dabei gehandelt hat; ein nie benutzter Key zeigt „nie“. So erkennt `mi` vergessene oder unerwartet aktive Keys und kann sie widerrufen. Die Angabe entsteht nebenbei bei jeder gelungenen Auflösung eines Keys, höchstens einmal je Key und Minute, und ein Fehler beim Vermerken lässt den Aufruf des Agenten nie scheitern. Sehen kann nur der Eigentümer mit Sitzung. Agenten lesen die Angabe über `GET /api/wer/keys`, Menschen auf der Seite „Eigene API-Keys“.

Nicht Teil: eine Folge von Nutzungen (Verlauf), Quelladresse, Rückwirken für vor der Einführung benutzte Keys, Wahl der handelnden Person über `X-KanbanE-Wer` (I0032 — bis dahin ist die Person immer die des Key-Benutzers), Löschfrist der Angabe (DSGVO-Frage, Sammelkarte „Ohne Mensch nicht lösbar“).

Zahlt ein auf: [Vision](R00000-vision.md) — Menschen und Agenten arbeiten an denselben Boards, Agenten handeln über einen Key ihres Benutzers (Zielbild 1); Leitplanke 6 (Mensch und Agent gleichberechtigt, API zuerst), 2 (Antwortzeiten: im Normalfall kein zusätzliches Schreiben) und 11 (Protokoll ohne Schlüssel und Inhalte). Kein Widerspruch zur Vision.

### Domänenbezug
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md) (Bestandteil „Zeitpunkt der letzten Benutzung“; `X-KanbanE-Wer` nennt die handelnde Person)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

„Eingerichtete Instanz“ heißt wie in R00034 und R00101: Superadmin `sa` und Ablageordner festgelegt; `mi` und `jb` sind Benutzer ohne Superadmin-Recht (über `POST /api/benutzer` angelegt). `mi` legt ihre Keys „factory“ und „sensor“ über `POST /api/wer/keys` an (R00034); `jb` hat den Key „agent“. Die Factory von `mi` ruft mit „factory“, „sensor“ ist angelegt, aber nie benutzt.

### US-1
**Sehen, wann ein Key zuletzt benutzt wurde**

Als `mi`, die mehrere Keys für ihre Automatisierungen angelegt hat, möchte ich bei jedem Key sehen, wann er zuletzt benutzt wurde und als wer er handelte, damit ich vergessene Keys erkenne und widerrufe.

**Szenario: Benutzter und nie benutzter Key**
- **Gegeben** die eingerichtete Instanz, `mi` mit Sitzung und den Keys „factory“ und „sensor“
- **Wenn** „factory“ am 08.12.2026 um 10:34:20 (Zeit der Instanz, Europe/Berlin) `GET /api/wer` ruft und `mi` danach ihre Keys liest
- **Dann** steht bei „factory“ „zuletzt benutzt 08.12.2026, 10:34“ und „handelte zuletzt als `mi`“
- **Und** bei „sensor“ steht „nie“

**Szenario: Widerrufener Key behält seinen Stand**
- **Gegeben** „factory“ wurde um 10:34 zuletzt benutzt und danach widerrufen (R00101)
- **Wenn** jemand um 10:50 mit „factory“ ruft und abgewiesen wird
- **Dann** nennt die Liste „factory“ weiter mit „zuletzt benutzt 10:34“ und „widerrufen am …“

### US-2
**Niemand sonst sieht meine Nutzung**

Als `mi` möchte ich, dass weder ein anderer Benutzer noch ein Key erfährt, wann meine Keys benutzt wurden, damit niemand das Arbeitsmuster meiner Agenten ausspäht.

**Szenario: Fremder Benutzer und Superadmin**
- **Gegeben** „factory“ von `mi` wurde benutzt
- **Wenn** `jb` und `sa` mit ihrer Sitzung ihre Keys lesen
- **Dann** nennt keine der beiden Listen einen Key von `mi` oder einen seiner Zeitpunkte

**Szenario: Key liest die Liste**
- **Gegeben** `mi` mit „factory“
- **Wenn** mit dem Key „factory“ die Liste der Keys gelesen wird
- **Dann** weist kanbanE ab (Sitzung erforderlich), die Antwort nennt keinen Zeitpunkt

### US-3
**Der Vermerk bremst den Agenten nie**

Als Agent der Factory von `mi`, der mit „factory“ in schneller Folge ruft, möchte ich, dass meine Aufrufe gelingen, auch wenn die Nutzung gerade nicht vermerkt werden kann, damit eine Nebensache nie meine Arbeit aufhält.

**Szenario: Vermerken scheitert**
- **Gegeben** „factory“ und eine Datenbank, die das Vermerken der Nutzung mit einem Fehler beantwortet
- **Wenn** der Agent mit „factory“ `GET /api/wer` ruft
- **Dann** antwortet kanbanE 200 `mi`
- **Und** das Protokoll nennt eine Warnung `key.nutzung-nicht-vermerkt` mit der Kennung des Keys, ohne Name und Schlüssel

**Szenario: Viele Aufrufe in einer Minute**
- **Gegeben** „factory“ wurde um 10:34 zuletzt benutzt
- **Wenn** der Agent um 10:34 dreißigmal ruft
- **Dann** wird die Nutzung kein weiteres Mal geschrieben, und die Liste nennt weiter 10:34

### US-4
**Auf der Seite „Eigene API-Keys“ sehen**

Als `mi` möchte ich die letzte Nutzung in der Liste meiner Keys in meiner Ortszeit sehen, auch auf dem Telefon, damit ich ohne API nachsehen kann, welcher Key noch lebt.

**Szenario: Ortszeit des Browsers**
- **Gegeben** „factory“ wurde am 08.12.2026 um 09:34 UTC zuletzt als `mi` benutzt, „sensor“ nie
- **Wenn** `mi` die Seite „Eigene API-Keys“ in einem Browser mit Zeitzone Europe/Berlin öffnet
- **Dann** steht bei „factory“ unter „Zuletzt benutzt“ „08.12.2026, 10:34“ und unter „Handelte zuletzt als“ `mi`
- **Und** bei „sensor“ „nie“ und „–“

**Szenario: Schmaler Bildschirm**
- **Gegeben** dieselbe Liste
- **Wenn** die Seite 320 px breit ist
- **Dann** sind beide Angaben je Key lesbar, ohne waagerecht zu scrollen

## Funktionale Anforderungen

- `GET /api/wer/keys` nennt je Eintrag `zuletztBenutztAm` (ISO 8601 mit Versatz, auf die Minute abgeschnitten, `null` = nie) und `zuletztAls` (`{kuerzel, art}` der Person, `null` = nie); die API-Beschreibung nennt beide Felder. Kein neuer Weg, kein neues Recht.
- Vermerkt wird nur nach **gelungener** Auflösung eines Keys (Form richtig, Key bekannt, nicht widerrufen, Benutzer nicht gelöscht); ein Aufruf, den danach die Sitzungspflicht oder die Passwortpflicht mit 403 abweist, zählt als Nutzung. Abgewiesene Keys (401) ändern nichts.
- Genauigkeit ist die Minute: höchstens ein Schreiben je Key und Minute (bei wechselnder Person je Wechsel); der Wert wandert nie rückwärts (zurückgestellte Uhr, Wettlauf).
- „Handelte zuletzt als“ ist die Person der Handlung; bis I0032 ist sie immer die Person des Key-Benutzers. Verweis nur per `PersonId`, angezeigt mit dem aktuellen Kürzel und der Art.
- Ein Fehler oder eine Zeitüberschreitung beim Vermerken wird nie zum Fehler des Aufrufs: Warnung `key.nutzung-nicht-vermerkt` mit `keyId` und `grund`, nie Name, Schlüssel oder Hash. Ein Abbruch durch den Aufrufer bleibt ein Abbruch.
- Bestehende Keys zeigen nach der Einführung „nie“ (nicht erfasst, kein Rückwirken). Widerrufene Keys behalten ihren letzten Stand.
- Maske (F0045): Spalten „Zuletzt benutzt“ (Datum und Minute in der Zeitzone des Browsers, Form wie „Angelegt“; leer „nie“) und „Handelte zuletzt als“ (Kürzel mit Art, nur als Text; leer „–“), auch bei widerrufenen Zeilen. Wortlaute und Anordnung nach dem freigegebenen Artboard D0005, bis dahin die dieser Anforderung.

## Nicht-funktionale Anforderungen

- Arbeit begrenzt: je Auflösung eines Keys genau eine Datenbankabfrage wie bisher; im Beharrungszustand (gleiche Minute) kein zusätzliches Schreiben; je Key und Minute höchstens ein Schreiben (Zähler, nicht Wanduhr). Das Vermerken hat eine eigene kurze Befehlszeitgrenze (Empfehlung ADR-0063: 2 s), geprüft am Mechanismus mit einem langsamen Fake, nicht mit einer Wanduhr im Gate.
- Kein Zwischenspeicher der Auflösung (ADR-0062 bleibt).
- Datenschutz: nur der letzte Wert ohne Sekunden, keine Folge, keine Quelladresse; gelesen nur vom Eigentümer.
- Protokoll: nie Name, Schlüssel oder Hash (Leitplanke 11).
- Darstellung: hell, dunkel, 320 px ohne waagerechtes Scrollen, Text 4,5:1; Art nicht nur über Farbe; Kürzel nur als Text (`textContent`).

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Speicher- und Auflösungsregeln als Integrationstest (gestellte Uhr, zählende Naht), Weg-Eigenes als Akzeptanztest über den API-Treiber, Browser nur für Browser-Eigenes (Zeitzone, Breite, Text) — die Liste der Keys ist kein Hot Path. Alle Kriterien sind heute rot: auf `karte/30` (0261b344) hat `dbo.ApiKey` keine Nutzungsspalte (Migrationen bis 0031), `Keyeintrag` kennt nur `Id, Name, AngelegtAm, WiderrufenAm`, und `wwwroot/api-keys.js` enthält kein „zuletzt“.

Fertig-Kriterium von I0030 im Wortlaut: „Gegeben ein Key, der um 10:34 zuletzt benutzt wurde, wenn `mi` seine Keys ansieht, dann steht bei diesem Key „zuletzt benutzt 10:34“ mit Datum, bei einem nie benutzten „nie“.“ — K1 prüft es über die API, K8 auf der Seite.

### Über die API (F0044)

- [x] **K1** Gegeben `mi` mit Sitzung und den Keys „factory“ und „sensor“, wenn „factory“ einmal `GET /api/wer` ruft und `mi` danach `GET /api/wer/keys` liest, dann nennt die Liste bei „factory“ `zuletztBenutztAm` mit der Minute des Aufrufs (Sekunden 0; nicht vor der Minute vor und nicht nach der Minute nach dem Aufruf) und `zuletztAls` `{kuerzel: "mi", art: <Art Mensch>}`, bei „sensor“ beide `null` (nie); die API-Beschreibung nennt beide Felder. (Akzeptanz, API-Treiber)
- [x] **K2** Gegeben „factory“ nie benutzt und die Uhr auf 08.12.2026 10:34:05, wenn „factory“ um 10:34:05, 10:34:40, 10:34:59 und 10:35:00 aufgelöst wird, dann wird genau zweimal geschrieben (drei Auflösungen in 10:34 → 1, eine in 10:35 → 1; vier Auflösungen, zwei Schreiben), jede Auflösung macht genau eine Abfrage (4), und der Wert ist 10:35:00; 20 gleichzeitige Auflösungen in der neuen Minute 10:36 ändern zusammen genau eine Zeile (Wert 10:36:00); steht die Uhr danach auf 10:20, wird nicht geschrieben und der Wert bleibt 10:36:00. Ein Mutant ohne die Bedingung im Schreiben macht die Probe rot. (Integration, gestellte Uhr `FakeTimeProvider` bzw. `GestellteUhr`, zählende Naht und SQL Server)
- [x] **K3** Gegeben „factory“ von `mi` und ein Vermerken, das mit einem Datenbankfehler bzw. mit Überschreiten seiner Befehlszeitgrenze scheitert, wenn „factory“ aufgelöst wird, dann ergibt die Auflösung `mi` (der Aufruf gelingt), das Protokoll nennt genau eine Warnung `key.nutzung-nicht-vermerkt` mit `keyId` und `grund`, ohne den Keynamen „Marke-Nutzung“, ohne Schlüssel und ohne Hash (Positivkontrolle: ein gezielt geschriebenes Markenwort wird gefunden); ein Abbruch durch den Aufrufer wird nicht als Warnung geschluckt, sondern weitergereicht. (Integration, Naht)
- [x] **K4** Gegeben „sensor“ von `mi` nie benutzt, wenn mit „sensor“ `GET /api/wer/keys` gesendet wird (403 `anmeldung.sitzung-erforderlich`), dann nennt die Liste von `mi` danach bei „sensor“ die Minute dieses Aufrufs; ebenso nennt die Liste von `jb` die Minute, nachdem sein nie benutzter Key „agent“ bei über die Testumgebung gesetzter Passwortpflicht `GET /api/personen` ruft (403 `passwort.wechsel-erforderlich`; `jb` liest seine Liste nach dem Passwortwechsel); ein Aufruf mit falscher Form, mit einem nie vergebenen Key oder mit einem widerrufenen Key (401) ändert keine Zeile. (Akzeptanz; die 401-Varianten zusätzlich als Integration mit zählender Naht: 0 Vermerke)
- [x] **K5** Gegeben „factory“ von `mi` wurde benutzt, wenn `jb` und `sa` mit ihrer Sitzung `GET /api/wer/keys` lesen und mit dem Key „factory“ `GET /api/wer/keys` gelesen wird, dann nennen die Listen von `jb` und `sa` keinen Key von `mi` und keinen seiner Zeitpunkte, und der Key bekommt 403 `anmeldung.sitzung-erforderlich` ohne Liste im Körper. Positivkontrolle: dieselbe Liste mit der Sitzung von `mi` nennt den Zeitpunkt. (Akzeptanz)
- [x] **K6** Gegeben „factory“ wurde zuletzt in Minute M benutzt und danach widerrufen (R00101), wenn mit „factory“ erneut gerufen wird (401), dann nennt die Liste „factory“ mit `widerrufenAm` und unverändert `zuletztBenutztAm` M und `zuletztAls` `mi`. Variante mit gestellter Uhr: Widerruf um 10:40, Aufruf um 10:50 → Wert bleibt 10:34. (Akzeptanz; Variante Integration)
- [x] **K7** Gegeben „factory“ hat zuletzt als die Person `mi` gehandelt, wenn das Kürzel dieser Person geändert wird (Testumgebung), dann nennt die Liste bei „factory“ das neue Kürzel — der Verweis läuft über die Person, nie über einen gespeicherten Text; vor der Migration angelegte Keys nennen nach der Migration `null` (nie). (Integration gegen SQL Server)

### Auf der Seite „Eigene API-Keys“ (F0045)

- [x] **K8** Gegeben `mi` auf der Seite „Eigene API-Keys“ mit „factory“ (zuletzt benutzt 2026-12-08T09:34:00Z als `mi`), „sensor“ (nie) und „alt“ (zuletzt benutzt 2026-12-01T15:02:00Z, widerrufen), wenn die Seite in einem Browser mit Zeitzone Europe/Berlin bzw. America/New_York geladen wird, dann steht bei „factory“ unter „Zuletzt benutzt“ „08.12.2026, 10:34“ (Berlin, UTC+1) bzw. „08.12.2026, 04:34“ (New York, UTC−5) und unter „Handelte zuletzt als“ `mi` mit Art (nicht nur über Farbe), bei „sensor“ „nie“ und „–“, bei „alt“ „01.12.2026, 16:02“ (Berlin) gedämpft wie die Zeile; hell, dunkel und 320 px ohne waagerechtes Scrollen, Text 4,5:1. Gegen das echte Programm: nach einem Aufruf mit „factory“ über den API-Treiber nennt die Seite die Minute dieses Aufrufs in der Zeitzone des Browsers. (Browser: Zeitzonen, Breite und Kontrast mit verzögertem Fake; ein Testfall gegen das echte Programm)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0063 und A00110 (Topic `Benutzer/Keys`, Eltern A00091):

- Migration: `Source/KanbanE.BL/Migrationen/0033_api_key_letzte_nutzung.sql` (Nummer zum Bauzeitpunkt prüfen: höchste auf `main` und allen `karte/*` plus eins; `karte/25` belegt 0032).
- Topic `Benutzer/Keys`: `ApiKeyRepository.cs` (`LiesIdentitaet` und `LiesListe` um die Spalten, `VermerkeNutzungAsync`), `Schluesselaufloesung.cs` (`TimeProvider`, Naht `merkeNutzung`, Warnung), `Keybenutzer.cs`, `Keyeintrag.cs`.
- Host: `Source/KanbanE.Web/Benutzer/Keyendpunkt.cs` (zwei Felder, Beschreibung).
- Oberfläche: `Source/KanbanE.Web/wwwroot/api-keys.js` (+ `.css`).
- Tests: `Source/KanbanE.BL.Tests/Benutzer/` (Auflösung mit Naht und `GestellteUhr`), `Source/KanbanE.BL.IntegrationTests/Benutzer/Keys/` (Migration, Vermerken, Liste), `Source/KanbanE.AcceptanceTests/Testfaelle/Keys/` und `Testsprache/Keys/EigeneKeys.cs`, `EigeneApiKeysImBrowserTests.cs`.
- Wireframe: [D0005](../Dokumentation/Wireframes/D0005.dc.html) — Spalten „Zuletzt benutzt“ und „Handelte zuletzt als“ fehlen noch (gestalter, Freigabe product-owner), vor dem Bau von F0045; Vorlage `Dokumentation/Auftrag/Wireframes/ApiKeys.html`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0044: B0998–B1002, F0045: B1003–B1004); welche Bubbles es beim Bauen werden, entscheidet der entwickler. **Bau erst nach dem Merge von `karte/29`** (I0029 ändert dieselben Dateien); F0044 ist ohne Artboard baubar.

1. **Über die API** (F0044)
   - 1.1 Migration 0033 (B0998)
   - 1.2 Nutzung vermerken im Speicher (B0999) und Liste nennt Nutzung und Person (B1001) — parallel nach 1.1
   - 1.3 Auflösung liest die Nutzung mit und vermerkt sie (B1000; Naht macht sie vor B0999 testbar, die Zeile braucht 1.1)
   - 1.4 Testfälle K1, K4, K5, K6 (B1002)
2. **Maske** (F0045, nach dem freigegebenen Artboard)
   - 2.1 Spalten (B1003, gegen den Fake auch vor F0044 baubar)
   - 2.2 Testfall K8 gegen das echte Programm (B1004, nach F0044)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Auflösung in `Schluesselaufloesung.AufloesenAsync` (nach dem Entscheid über Widerruf und Löschung, vor `AngemeldeterBenutzer`); `GET /api/wer/keys`; Migration 0033.

- `ApiKeyRepository.VermerkeNutzungAsync(Guid keyId, DateTimeOffset minute, int personId, CancellationToken ct)` (Operation, wirft) — bedingtes `UPDATE` nach ADR-0063, liefert die Zahl der geänderten Zeilen.
- `Schluesselaufloesung` (Integration, fängt Fehler des Vermerkens und protokolliert) — Konstruktor zusätzlich mit `TimeProvider` und Naht `Func<Guid, DateTimeOffset, int, CancellationToken, Task>`.

### Änderungen an bestehenden Klassen

- `Keybenutzer`: `ZuletztBenutztAm`, `ZuletztAlsPersonId`.
- `Keyeintrag`: `ZuletztBenutztAm` (`DateTimeOffset?`), `ZuletztAls` (Kürzel, Art; nullbar).
- `ApiKeyRepository.LiesIdentitaet`/`LiesListe`: Spalten, `LEFT JOIN dbo.Person` für die Liste.
- `Keyendpunkt`: Felder `zuletztBenutztAm`, `zuletztAls`; Beschreibung.
- `api-keys.js`: zwei Zellen je Zeile, Formatierung wie „Angelegt“.

## Tests

Nach Skill `test-pyramide`: Einheitstest der Auflösung mit zählender Naht und gestellter Uhr (Minute gleich/älter/leer, Person abweichend, abgewiesene Keys, Fehler und Abbruch der Naht); Integration gegen SQL Server für Migration (CHECK, FK, Bestand `NULL`), Vermerken (Bedingung, Wettlauf mit 20 Aufrufen, nie rückwärts) und Liste (LEFT JOIN, Kürzel geändert, widerrufen); Akzeptanz über den API-Treiber für K1, K4, K5, K6; Browser mit verzögertem Fake (Zeitzonen, 320 px, hell, dunkel) und ein Testfall gegen das echte Programm für K8.

## Abhängigkeiten

- Abhängig von: R00034 (I0028 API-Key anlegen, grün); R00101 (I0029 API-Key widerrufen, auf `karte/29` — **Merge vor dem Bau**, gleiche Dateien und K6).
- Blockiert: I0032 Als Agent handeln (übernimmt das Vermerken der Person aus dem Wer-Kopf; nur der Aufrufer der Naht ändert sich).

## Offene Fragen

Bis zur Antwort gilt jeweils die Empfehlung (WBS „Offene Fragen“, ADR-0063).

- **product-owner** (1): „Handelte zuletzt als“ jetzt mitführen, bis I0032 mit der Person des Key-Benutzers? Empfehlung: ja.
- **product-owner** (2): Nur auf die Minute und höchstens ein Schreiben je Key und Minute? Empfehlung: ja.
- **product-owner** (3): Text „nie“ (Kriterium) statt „noch nie“ (Vorlage)? Empfehlung: „nie“.
- **product-owner** (4): Aufbewahrung lebt mit der Zeile, Löschfrist als DSGVO-Frage auf die Sammelkarte? Empfehlung: ja.
- **product-owner** (mit dem Artboard): Anordnung und Wortlaute der beiden Spalten auf 320 px.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute sieht `mi` in der Liste nur Name und Anlagedatum ihrer Keys; ob „sensor“ seit Wochen still liegt oder „factory“ gerade von einem unbekannten Ort benutzt wird, erfährt sie nicht — vergessene Keys bleiben gültig, weil niemand weiß, dass man sie widerrufen könnte. Wenn die Auflösung, die die Keyzeile ohnehin bei jedem Aufruf liest, den Zeitpunkt mitliest und nur beim Minutenwechsel ein bedingtes Schreiben absetzt, dann entsteht die Angabe ohne Zusatzlast im Normalfall und ohne Risiko für den Aufruf. Die Liste zeigt sie dem Eigentümer neben dem Widerruf, sodass „nie“ oder ein alter Zeitpunkt direkt zur Handlung (R00101) führt. Der Hebel liegt in der Auflösung, weil sie der einzige Ort ist, durch den jede Nutzung geht; ein Protokoll rotiert und gehört nicht zur Anwendung.

## Missing-Docs

- Glossar: „letzte Nutzung“ steht in D00019 nur als Bestandteil, „Person der Handlung“ (handelnde Person) als eigener Eintrag fehlt; Vorschlag an den fachspezialist.

## Notizen

**Verworfene Alternativen** (ADR-0063): Schreiben bei jeder Auflösung (`UPDATE … OUTPUT`: 50 Schreiben/s, Schreibfehler = Auflösungsfehler); Merkliste im Prozess und Warteschlange (Zustand, Verlust beim Beenden); Ableitung aus dem Protokoll (rotiert); Sekunde mit 60-s-Drosselung (mehr Verhaltensdaten, Anzeige ungenau ohne Hinweis); Zeitzone der Instanz (bricht mit „Angelegt“); Spalte „Handelte zuletzt als“ erst mit I0032 (Vergangenheit fehlt für immer); Kürzel als Text (Kürzel änderbar, Hausregel Verweis per Primärschlüssel).

**Schnitt:** zwei Slices nach Schnittstellen wie R00101 und R00034 — F0044 liefert den ganzen Wert für Agenten und ist ohne Artboard baubar; F0045 braucht F0044 (Felder der Liste) und das Artboard. Ein Schnitt „erst Zeitpunkt, dann Person“ wurde verworfen: die Person kommt im selben Schreiben und braucht dieselbe Migration, getrennt entstünde nur eine zweite Migration ohne eigenen Nutzen.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** Minutenwechsel genau um :00 aufgenommen (K2, 10:35:00); zurückgestellte Uhr aufgenommen (K2); 403 nach gelungener Auflösung beider Arten aufgenommen (K4); widerrufener, nie vergebener und falsch geformter Key aufgenommen (K4); Superadmin als Fremder aufgenommen (K5); geändertes Kürzel aufgenommen (K7); Bestand vor der Migration aufgenommen (K7); Zeitzone westlich von UTC mit Datumsgrenze — 09:34Z bleibt in New York am selben Tag, eine Datumsgrenze (z. B. 03:00Z → 07.12., 22:00) verworfen als Kriterium, weil die Formatierung dieselbe wie bei „Angelegt“ ist; Datenbank nicht erreichbar bleibt Bestand (die Auflösung scheitert vor dem Vermerken), kein neues Kriterium.
