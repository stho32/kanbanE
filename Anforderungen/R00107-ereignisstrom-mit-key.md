---
id: R00107
status: Neu
datum: 2026-12-08
---

# R00107: Ereignisstrom mit Key — ein Agent erfährt Änderungen live mit den Rechten seines Benutzers, Widerruf beendet den Strom am Herzschlag

## Beschreibung

Ein Agent öffnet mit dem API-Key seines Benutzers den Ereignisstrom eines Boards und bekommt dieselben Ereignisse wie dessen Sitzung. Der offene Strom prüft bei jedem Herzschlag den Ausweis: ein widerrufener Key, ein gelöschter Benutzer oder ein neu gesetztes Passwort beenden ihn spätestens am nächsten Herzschlag ohne Schlussrahmen; ein Rechteentzug beendet ihn sofort mit `zugriff.beendet`. Das Öffnen zählt als Nutzung des Keys, der Herzschlag nicht. Für Ströme mit Sitzung ändert sich nichts.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „jede Änderung sofort in allen offenen Sichten“ für Menschen und Agenten, Leitplanke 6 „ein Agent darf nie mehr als sein Benutzer“.

### Domänenbezug
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

### US-1
**Der Strom prüft einen Key wie eine Sitzung (F0055)**

Als Benutzerin `mi`, die ihre Keys verwaltet, möchte ich, dass ein offener Strom bei jedem Herzschlag prüft, ob der Key noch gilt, damit ein Widerruf auch die einzige Verbindung beendet, die den Key überlebt.

**Szenario: Widerruf erkannt, ohne Vermerk**
- **Gegeben** der Key „factory“ von `mi`, zuletzt benutzt um 10:34
- **Wenn** die Ausweisprüfung des Stroms „factory“ dreimal prüft, danach `mi` „factory“ widerruft und die Prüfung erneut fragt
- **Dann** liefern die ersten drei Prüfungen `mi`, die vierte den Grund `key`
- **Und** „zuletzt benutzt“ steht weiter auf 10:34

**Szenario: Sitzungsströme unverändert**
- **Gegeben** die bestehenden Stromtests (Sitzung beendet, Passwortpflicht, Rechteentzug, Überlauf, Programmstopp)
- **Wenn** der Herzschlag über die neue Ausweisprüfung läuft
- **Dann** sind alle unverändert grün

### US-2
**Agent liest den Strom mit Key (F0056)**

Als Agent „factory“ der Software Factory, der mit dem Key von `mi` arbeitet, möchte ich den Ereignisstrom eines Boards öffnen, damit ich auf Änderungen reagiere, statt ständig nachzufragen.

**Szenario: dieselben Ereignisse wie die Sitzung**
- **Gegeben** `mi` darf „Entwicklung“ sehen, ihr Key „factory“ und ihre Sitzung haben je einen Strom auf „Entwicklung“ offen
- **Wenn** `st` den Info-Text von „Entwicklung“ setzt
- **Dann** bekommen beide Ströme genau ein `info.geaendert` mit derselben `id`, `art`, `board` und `zeit`

**Szenario: ohne Recht wie unbekannt**
- **Gegeben** der Key von `jb`, der „Entwicklung“ nicht sehen darf
- **Wenn** er `GET /api/ereignisse?board=entwicklung` öffnet
- **Dann** kommt 404 `board.nicht-gefunden`, byte-gleich zur Antwort für `board=gibt-es-nicht`

### US-3
**Widerruf beendet den Strom (F0056)**

Als Benutzerin `mi` möchte ich, dass ein widerrufener Key keinen Strom mehr offen hält, damit ein verlorener Key nach dem Widerruf nichts mehr erfährt.

**Szenario: Widerruf**
- **Gegeben** „factory“ hat einen Strom auf „Entwicklung“ offen, Herzschlag 1 s
- **Wenn** `mi` „factory“ mit ihrer Sitzung widerruft
- **Dann** endet der Strom am nächsten Herzschlag, ohne `zugriff.beendet`
- **Und** ein erneutes Öffnen mit „factory“ bekommt 401, byte-gleich zu einem erfundenen Key
- **Und** der Platz von `mi` ist wieder frei

**Szenario: gelöscht oder Passwort neu gesetzt**
- **Gegeben** „factory“ hat einen Strom offen, Herzschlag 1 s
- **Wenn** der Superadmin `mi` löscht (bzw. ihr Passwort neu setzt)
- **Dann** endet der Strom am nächsten Herzschlag ohne Schlussrahmen
- **Und** erneutes Öffnen bekommt 401 (bzw. 403 `passwort.wechsel-erforderlich`)

### US-4
**Rechteentzug beendet sofort (F0056)**

Als Administrator von „Entwicklung“ möchte ich, dass ein Entzug auch den Strom eines Agenten sofort beendet, damit niemand nach dem Entzug weiter Ereignisse des Boards bekommt.

**Szenario: Entzug**
- **Gegeben** „factory“ von `mi` hat einen Strom auf „Entwicklung“ offen, Herzschlag 30 s
- **Wenn** `st` `mi` das Recht auf „Entwicklung“ entzieht
- **Dann** endet der Strom vor dem ersten Herzschlag mit `zugriff.beendet` `{"grund":"recht"}`
- **Und** „factory“ gilt weiter: `GET /api/wer` mit „factory“ antwortet 200

### US-5
**Grenzen bleiben wie bei der Sitzung (F0056)**

Als Betreiber der Instanz möchte ich, dass Key-Ströme die Plätze ihres Benutzers teilen und im Protokoll erkennbar, aber ohne Geheimnis stehen, damit ein Agent den Server nicht flutet und ich jedes Ende zuordnen kann.

**Szenario: Plätze gemeinsam**
- **Gegeben** `mi` hat 9 Ströme mit Sitzung und 1 mit „factory“ offen (9 + 1 = 10)
- **Wenn** „factory“ einen elften öffnet
- **Dann** kommt 503 `strom.zu-viele` mit `Retry-After`

**Szenario: Protokoll**
- **Gegeben** „factory“ (Name „markenwort-264“) öffnet einen Strom und wird widerrufen
- **Wenn** man das Protokoll liest
- **Dann** stehen `strom.geoeffnet … zugang=key keyId=<GUID>` und `strom.beendet … grund=key`
- **Und** weder der Name noch der Key im Klartext stehen in einer Zeile `strom.*`

## Funktionale Anforderungen

- Der Ereignisstrom nimmt einen API-Key an (Zugangsgrenze `auch-key`); alle anderen Abweisungen bleiben in ihrer Reihenfolge (401, 403 Passwortpflicht, 400, 404, 503).
- Herzschlag und jedes Ereignis `recht.*` prüfen in der Reihenfolge Ausweis → Passwortpflicht → Sichtbarkeit; Sitzung und Key an einem Ort.
- Gründe ohne Schlussrahmen: `sitzung`, `key`, `passwortpflicht`; mit Schlussrahmen `zugriff.beendet`: nur `recht`.
- Die Prüfung eines Keys im Herzschlag vermerkt keine Nutzung und hält nichts zwischen.
- Das Öffnen mit Key vermerkt die Nutzung wie jeder andere Aufruf (höchstens einmal je Key und Minute, ADR-0063).
- Stromplätze: 10 je Benutzer, gemeinsam für Sitzung und alle Keys; der elfte bekommt 503, nichts wird verdrängt.
- Protokollzeilen `strom.geoeffnet` und `strom.beendet` nennen `zugang` und beim Key die `keyId`.

## Nicht-funktionale Anforderungen

- Sicherheit: Widerrufsfenster höchstens ein Herzschlag (Standard 20 s), in dem nur Weckrufe ohne Inhalt fließen; jeder andere Aufruf mit dem Key ist sofort 401. Ein Rechteentzug hat kein Fenster.
- Sicherheit: 401 über alle Gründe byte-gleich; kein Rückfall von einem ungültigen Key auf ein mitgesendetes Cookie.
- Last: je Herzschlag und Key-Strom genau eine Key-Abfrage (dieselbe Zahl wie bei der Sitzung), nichts je Weckruf; Lastprofil (20 Menschen, 30 Agenten, 2 Ströme je Agent): (20 + 60) Ströme × 2 Abfragen / 20 s = 8 Abfragen/s, davon 6 neu (Herleitung ADR-0068 Frage 4, Hypothese zur Stromzahl).
- Testbarkeit: der Herzschlagabstand ist beim Start setzbar (Standard 20 s), Tests warten auf Rahmen und Ende, nie auf feste Pausen.

## Akzeptanzkriterien

Fertig-Kriterium von I0238 (= F0056) im Wortlaut: „Gegeben der Key „factory“ von `mi`, die „Entwicklung“ sehen darf, wenn er `GET /api/ereignisse?board=entwicklung` öffnet, dann bekommt er die Ereignisse des Boards wie mit der Sitzung von `mi`; widerruft `mi` den Key, endet der offene Strom spätestens mit dem nächsten Herzschlag ohne Schlussrahmen und ein erneutes Öffnen bekommt 401; entzieht ein Administrator `mi` das Recht auf „Entwicklung“, endet der Strom sofort mit `zugriff.beendet`.“ — K1, K3 und K4 prüfen es.

Testebene in Klammern (Interactor/Integration, Akzeptanz = API-Treiber gegen das echte Programm, Einheit). Kein Browser-E2E: keine Oberfläche, kein Hot Path.

### Strom prüft Keys (F0055)

- [ ] **K0a** Gegeben „factory“ von `mi`, wenn die Ausweisprüfung „factory“ prüft, dann liefert sie `mi`; nach Widerruf von „factory“, nach Löschen von `mi` und für eine unbekannte Key-Kennung den Grund `key`; ein Widerruf zwischen zwei Prüfungen wirkt bei der zweiten (kein Zwischenspeicher); über drei Prüfungen wird die Nutzung 0-mal vermerkt (Zähler an der einzigen Vermerk-Stelle, Positivkontrolle: eine Auflösung beim Öffnen vermerkt einmal). Mutanten „Widerruf nicht geprüft“, „gelöschter Benutzer nicht geprüft“, „Zwischenspeicher“ → rot. (Integration gegen SQL Server und Einheit mit Nähten)
- [ ] **K0b** Gegeben die Stromtests vom Stand 431d3e0f, wenn der Herzschlag über die Ausweisprüfung läuft, dann sind alle unverändert grün (Diff der Stromtestdateien leer) und ein Sitzungsstrom liefert dieselbe Rahmenfolge (`retry: 2000`, Ereignisse, `: herzschlag`, `zugriff.beendet` nur bei `recht`). Mutant „Herzschlag prüft nur die Sitzung“ → K3 rot (ein Key-Strom endete schon am ersten Herzschlag mit Grund `sitzung`). (Akzeptanz)
- [ ] **K0c** Gegeben ein Start ohne Angabe, wenn ein Strom offen ist, dann kommt der erste `: herzschlag` nicht vor 15 s und spätestens nach 30 s (Spanne um 20 s); mit 1 s kommen drei Herzschläge, auf jeden gewartet; mit 30 s kommt in den ersten 10 s keiner; ein Wert außerhalb der erlaubten Spanne lässt den Start mit Meldung scheitern. Mutanten „zu groß“, „zu klein“, „ignoriert“ → rot. (Akzeptanz)

### Strom öffnet für Keys (F0056)

- [ ] **K1** Gegeben `mi` darf „Entwicklung“ sehen und hat mit „factory“ und mit ihrer Sitzung je einen Strom offen, wenn `st` den Info-Text setzt, dann bekommen beide Ströme genau ein `info.geaendert` mit gleicher `id`, `art`, `board`, `zeit`; ein Ereignis auf „Personal“ (für `mi` unsichtbar) erreicht keinen der beiden. (Akzeptanz)
- [ ] **K2** Gegeben die feste Abtastliste `FalscheMethode.Keys.cs`, wenn der Abtasttest läuft, dann sind genau 35 Wege `auch-key` (34 bisherige plus `GET /api/ereignisse`), die Endpunktliste nennt für den Strom `zugangsgrenze` `auch-key`, `openapi.json` `security` `[{Key: []}, {Sitzung: []}]`; alle Sitzungswege bleiben mit Key 403 `anmeldung.sitzung-erforderlich`. Mutant „Strom ohne `.AuchMitKey()`“ → rot. (Akzeptanz)
- [ ] **K3** Gegeben Herzschlag 1 s und „factory“ mit offenem Strom auf „Entwicklung“, wenn `mi` „factory“ mit ihrer Sitzung widerruft (`DELETE /api/wer/keys/{id}` → 204), dann folgt nach der Widerrufsantwort höchstens ein `: herzschlag` (der schon laufende Takt), danach endet der Strom ohne jeden weiteren Rahmen, insbesondere ohne `zugriff.beendet`; ein erneutes Öffnen mit „factory“ bekommt 401, Körper und Kopfzeilen (ohne `date`) byte-gleich zu einem erfundenen Key passender Form; danach öffnet `mi` mit Sitzung zehn Ströme (der Platz ist frei: 0 + 10 = 10). (Akzeptanz)
- [ ] **K4** Gegeben Herzschlag 30 s und „factory“ mit offenem Strom auf „Entwicklung“, wenn `st` (Administrator) `mi` das Recht entzieht, dann ist der nächste Rahmen `zugriff.beendet` `{"grund":"recht"}` vor jedem `: herzschlag`, danach Ende; `GET /api/wer` mit „factory“ antwortet 200; Wiederöffnen 404 `board.nicht-gefunden`. (Akzeptanz)
- [ ] **K5** Gegeben Herzschlag 1 s und „factory“ mit offenem Strom, wenn der Superadmin `mi` löscht, dann endet der Strom nach höchstens einem weiteren `: herzschlag` ohne Schlussrahmen und Wiederöffnen bekommt 401 byte-gleich zu K3. (Akzeptanz)
- [ ] **K6** Gegeben Herzschlag 1 s und „factory“ mit offenem Strom, wenn der Superadmin das Passwort von `mi` neu setzt, dann endet der Strom nach höchstens einem weiteren `: herzschlag` ohne Schlussrahmen, das Protokoll nennt `strom.beendet … grund=passwortpflicht`, und Wiederöffnen mit „factory“ bekommt 403 `passwort.wechsel-erforderlich` (der Key bleibt, ADR-0045). (Akzeptanz)
- [ ] **K7** Gegeben Herzschlag 30 s und „factory“ mit offenem Strom, wenn `mi` „factory“ widerruft und unmittelbar danach `st` ihr das Recht entzieht, dann bekommt der Strom **nie** `zugriff.beendet` (der Entzug löst die Prüfung aus, der Ausweis ist schon tot ⇒ Grund `key`) und endet; Gegenprobe ohne Widerruf ⇒ Rahmen kommt. Mutant „Recht vor Ausweis geprüft“ → rot. (Akzeptanz)
- [ ] **K8** Gegeben „factory“ nie benutzt, wenn „factory“ einen Strom öffnet und drei Herzschläge vergehen (Takt 1 s), dann steht `zuletztBenutztAm` auf der Minute des Öffnens; am Endpunkt mit Naht: das Öffnen vermerkt genau einmal, die drei Herzschläge 0-mal, je Herzschlag genau eine Key-Abfrage. Mutant „Herzschlag vermerkt“ → rot. (Integration am Endpunkt mit Naht; Akzeptanz für `zuletztBenutztAm`)
- [ ] **K9** Gegeben ohne Ausweis, mit falscher Form, mit erfundenem Key passender Form, mit widerrufenem Key und mit dem Key eines gelöschten Benutzers, wenn jeweils `GET /api/ereignisse?board=entwicklung` geöffnet wird, dann kommt je 401 `anmeldung.erforderlich` mit `WWW-Authenticate: Bearer realm="kanbanE"`, Körper und Kopfzeilen (ohne `date`) über alle fünf byte-gleich. (Akzeptanz)
- [ ] **K10** Gegeben das gültige Cookie von `mi` und ein widerrufener Key im selben Aufruf, wenn der Strom geöffnet wird, dann kommt 401 wie in K9 — kein Rückfall auf die Sitzung. (Akzeptanz)
- [ ] **K11** Gegeben der Key von `jb`, der „Entwicklung“ nicht sehen darf, wenn er den Strom von „Entwicklung“ öffnet, dann kommt 404 `board.nicht-gefunden`, Körper und Kopfzeilen (ohne `date`) byte-gleich zu `board=gibt-es-nicht`. (Akzeptanz)
- [ ] **K12** Gegeben `mi` mit 9 Strömen per Sitzung und 1 per „factory“ (9 + 1 = 10), wenn „factory“ oder die Sitzung einen elften öffnet, dann kommt 503 `strom.zu-viele` mit `Retry-After`; endet der Key-Strom durch Widerruf, öffnet die Sitzung danach wieder (9 + 1 = 10). (Akzeptanz)
- [ ] **K13** Gegeben „factory“ mit dem Namen „markenwort-264“, wenn er einen Strom öffnet und widerrufen wird, dann stehen `strom.geoeffnet … zugang=key keyId=<GUID von factory>` und `strom.beendet … zugang=key … grund=key`, ein Sitzungsstrom trägt `zugang=sitzung` ohne `keyId`; „markenwort-264“, der Klartext des Keys und `Authorization` stehen in keiner Zeile `strom.*` (Positivkontrolle: die GUID steht drin). (Akzeptanz)

### Bestandstests, die sich ändern (vorher benannt)

- `FalscheMethode.Keys.cs`: Positivkontrolle 34 → 35 und Liste um `GET /api/ereignisse` (K2). Alle übrigen Stromtests bleiben unverändert (K0b).

## Betroffene Verzeichnisstruktur

Prüfung in `Source/KanbanE.BL/Benutzer/` (`Ausweispruefung`) und `Source/KanbanE.BL/Benutzer/Keys/` (`Schluesselaufloesung`, `ApiKeyRepository`); Adapter in `Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs` und Start in `Source/KanbanE.Web/Start/`; Tests in `Source/KanbanE.BL.IntegrationTests/Benutzer/`, `Source/KanbanE.BL.Tests` (Einheit), `Source/KanbanE.AcceptanceTests/Testfaelle/Keys/` und `Testsprache/Keys/`.

## Technische Überlegungen

### Ablauf

Pflichtreihenfolge (ADR-0068, Pre-Mortem ADR-0064): erst die Prüfung, dann ruft der Endpunkt sie mit unverändertem Sitzungsverhalten, zuletzt `.AuchMitKey()`.

1. **F0055 Strom prüft Keys**
   - 1.1 `Schluesselaufloesung.PruefeAsync(keyId)` — B1057
   - 1.2 `Ausweispruefung.PruefeOhneVermerkAsync(benutzer)` — B1058
   - 1.3 Endpunkt ruft nur noch `Ausweispruefung` (Herzschlag und `recht.*`), Reihenfolge Ausweis → Passwortpflicht → Sichtbarkeit — B1059
   - 1.4 Herzschlagabstand beim Start setzbar — B1060
2. **F0056 Strom öffnet für Keys**
   - 2.1 `.AuchMitKey()`, Abtastliste — B1061
   - 2.2 Protokoll mit `zugang` und `keyId` — B1062 (parallel zu 2.1)
   - 2.3 Testfälle „Key-Strom endet“ — B1063
   - 2.4 Testfälle „Key-Strom öffnen, Gleichheit, Plätze“ — B1064

Die Bubbles sind **Vorplanung**; welche es am Ende werden, entscheidet der entwickler (WBS `Dokumentation/Planung/kanbane.md`, B1057–B1064).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Webanwendung` baut den `EreignisstromEndpunkt` (Herzschlagabstand, `Ausweispruefung` statt `Sitzung`); `EreignisstromEndpunkt.Bilde` trägt `.AuchMitKey()`.

- `Ausweispruefung` (Integration, BL Topic Benutzer, A00115) — beantwortet je Zugang, ob der Ausweis des Stromhalters noch gilt.
  - `Task<Ausweisstand> PruefeOhneVermerkAsync(AngemeldeterBenutzer benutzer, CancellationToken ct)`
- `Ausweisstand` (DTO, immutable; Name entscheidet der entwickler) — frischer `AngemeldeterBenutzer` oder Grund `sitzung` | `key`.
- `Schluesselaufloesung` (bestehend, Operation) — neu:
  - `Task<AngemeldeterBenutzer?> PruefeAsync(Guid keyId, CancellationToken ct)`

### Änderungen an bestehenden Klassen

- `ApiKeyRepository`: Abfrage über `KeyId` mit der Spaltenliste von `LiesIdentitaet`, kein Vermerk.
- `EreignisstromEndpunkt`: `PruefeHerzschlagAsync` über `Ausweispruefung`, Vergleich `Id` und `KeyId`; Protokollfelder `zugang`, `keyId`; `.AuchMitKey()`.
- `Webanwendung`: Herzschlagabstand aus dem Start statt fest 20 s.

## Tests

Nach Skill `test-pyramide`: Einheit für `Ausweispruefung` (Nähte, kein Datenbankzugriff); Integration gegen SQL Server für `PruefeAsync`; Akzeptanz mit dem API-Treiber gegen das echte Programm für K0b–K13 (SSE-Leser mit Kopfzeile `Authorization`, Muster `VergebenesPasswort.Strom.cs`). Kein Browser-E2E (keine Oberfläche, kein Hot Path). Zeitkriterien als Mechanismus (Zahl der Herzschlag-Rahmen vor dem Ende), nicht als Wanduhr-Assert.

## Abhängigkeiten

- Abhängig von: R00103 Mit API-Key aufrufen (I0031, grün), I0029 API-Key widerrufen (R00101, grün), R00102 Letzte Nutzung je Key sehen (I0030, grün).
- Blockiert: I0047 Flut begrenzen (Plätze je Key), I0043 Spaltenwechsel und Ereignisse lesen (nutzt den Key-Zugang zum Nachlesen) — fachlich, nicht technisch.

## Offene Fragen

An den product-owner (aus ADR-0068, bis zur Antwort gilt die Empfehlung):
- Zählt ein offener Strom als Nutzung? Empfehlung: nur das Öffnen, nie der Herzschlag (K8).
- Darf ein widerrufener Key bis zum nächsten Herzschlag Weckrufe ohne Inhalt bekommen? Empfehlung: ja (K3).
- Beendet ein neu gesetztes Passwort auch Key-Ströme? Empfehlung: ja (K6).

An den architekt:
- Weg des setzbaren Herzschlagabstands (K0c), ADR-0068 sagt „keine neue Konfiguration“. Empfehlung: Feld der Konfigurationsdatei, Standard 20 s, Spanne 1–60 s, nicht in der Betriebsdoku beworben.

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix des security-reviewer vor dem Bau (Ziele ADR-0068 „Konsequenzen“).

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Agenten der Software Factory sollen auf Änderungen eines Boards reagieren, kommen aber heute mit ihrem Key nicht an den Ereignisstrom (403) und müssten pollen. Öffnet der Strom für Keys, erfährt ein Agent jede Änderung im selben Moment wie ein Mensch (Zielbild 1). Ein offener Strom ist aber die einzige Verbindung, die einen Ausweis überlebt: ohne Prüfung im Herzschlag liefe ein widerrufener Key unbegrenzt weiter. Darum ist der Hebel nicht das Öffnen allein, sondern die Ausweisprüfung an dem Ort, an dem die Sitzung schon geprüft wird — erst sie bauen (F0055), dann öffnen (F0056) — so gilt „ein Agent darf nie mehr als sein Benutzer“ (Leitplanke 6) auch für die Dauer einer Verbindung.

## Missing-Docs

- SSE-Leser mit Kopfzeilen für Agenten (`EventSource` sendet keine `Authorization`): kurzer Hinweis in der API-Beschreibung wäre hilfreich, ist aber nicht Teil dieser Anforderung.

## Notizen

Umfang (Zählung der vorgeplanten Bubbles, Untergrenze 2 h je Bubble): F0055 4 Bubbles (2, 2, 2, 2-4) = 8–10 h; F0056 4 Bubbles (2, 2, 2-4, 2-4) = 8–12 h; zusammen 8 Bubbles, 16–22 h — Hypothese, nicht gemessen.

Verworfene Alternativen (ADR-0068): volle Auflösung je Herzschlag (braucht den Klartext, vermerkt je Takt); sofortiges Schließen über den Verteiler (Verteiler kennt keine Benutzer, ein Meldeweg je Ausweisweg); begrenzte Lebensdauer des Stroms (Widerruf wirkt minutenlang nicht). Ein Feature statt zwei verworfen: die Pflichtreihenfolge braucht einen prüfbaren Zwischenstand ohne geöffneten Key-Strom.
