# ADR-0058: Zustand in `GET /api/instanz` — Datenbank mit `SELECT 1` und 3 s, Ablage über `Ablagezustand`, ein gemeinsames Gedächtnis von 2 s mit einer Prüfung zugleich, immer 200, nur „ok“ oder „fehler“

**Status**: Akzeptiert
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #9, Lauf 9-architekt-1); Fragen an den PO unten mit Empfehlung
**Kontext-Anforderung**: — (WBS I0009, Leitplanke 11 „Gesundheit“; Folge-Kriterien aus #197 / ADR-0047)
**Erprobt durch**: — (Mechanik am Bau prüfbar: Unit mit Fakes und gestellter Uhr, Integration gegen echte tote Datenbank)
**Ergänzt**: ADR-0047 (Operation `Ablagezustand`, Schnitt zu I0009), ADR-0017 (Protokollzeilen)

## Kontext

`GET /api/instanz` ist anonym, steht in der Einrichtungssperre offen und wird von der Oberfläche bei jedem Seitenaufruf gerufen (`seite.js`, `anmeldung.js`: Adresse, `einrichtung`). Er soll zusätzlich den Zustand von Datenbank und Ablageordner nennen. Drei Kräfte:

1. **Wahrheit**: Heute liest der Weg die Datenbank nur, bis `Einrichtungsstand` „abgeschlossen“ gemerkt hat; danach berührt er sie nie wieder — ein „ok“ ohne Prüfung wäre gelogen.
2. **Anonymer Weg = Angriffsfläche**: Jede Prüfung pro Aufruf wird zum Hebel (Verbindungen, Threads, hängende Einhängung).
3. **Zustandsquelle ist festgelegt** (#197): `Ablagezustand` aus I0194 — keine zweite Prüfung; der Pfad erscheint nie.

**Bestand (Code)**: `Ablagezustand.LiesAsync(zeile)` prüft `erreichbar` bei jedem Aufruf (`Task.Run`, Frist 10 s, pro Aufruf ein neuer Arbeitsfaden, auch wenn der vorige am hängenden Dateisystem noch festsitzt) und merkt nur die Schreibprobe 60 s. Das ist für den Superadmin-Weg richtig, für den anonymen nicht. `SqlZugriff.MitVerbindungAsync` öffnet mit der Zeitgrenze der Verbindungszeichenfolge (Standard 15 s).

## Optionen

### Frage 1 — wie oft wird geprüft?

**A: bei jedem Aufruf** — Stärke: immer frisch, Tests trivial. Schwäche: ein Dauerabfrager erzeugt Last in Höhe seiner Rate: je Aufruf eine Datenbankverbindung und einen Arbeitsfaden; bei hängendem Dateisystem stauen sich Fäden (die bleiben nach der 10-s-Frist hängen).
**B: ein gemeinsames Gedächtnis (2 s) und eine Prüfung zugleich („single flight“). Gewählt.** Alle gleichzeitigen Aufrufe teilen eine laufende Prüfung; ihr Ergebnis gilt 2 s für beide Teile. Last auf Datenbank und Dateisystem ≤ 0,5 Prüfungen je Sekunde, unabhängig von der Rate der Anfrager (Leitplanke 12 nennt ~50 Anfragen/s Spitze). Schwäche: Zustandswechsel werden bis zu 2 s später gemeldet; Tests brauchen Warten auf den Zustand.
**C: Hintergrundprüfer** — Stärke: Aufruf liest nur Speicher. Schwäche: neuer Dauerläufer samt Start, Stopp, Protokoll (ADR-0047 verwarf ihn für den Ablagezustand: „es gibt keinen Hintergrundprüfer“); Tests brauchen die Uhr. Verworfen.

Die Dauer 2 s: kurz genug, dass ein Betreiber nach dem Entfernen des Ordners nach der nächsten Seitenaktualisierung den Fehler sieht; lang genug, dass 50 Anfragen/s auf eine Prüfung treffen. Das Gedächtnis sitzt **beim Verbraucher** (Topic Instanz), nicht in `Ablagezustand`: der Superadmin-Weg `GET /api/ablage` bleibt bei „erreichbar bei jedem Aufruf“.

### Frage 2 — wie wird die Datenbank geprüft?

**A: `SELECT 1` über eine eigene Verbindung (aus dem Pool) mit Zeitgrenze 3 s (Verbindungsaufbau und Befehl), Frist zusätzlich hart über `WaitAsync(3 s, TimeProvider)`. Gewählt.** Eine Verbindung wird geöffnet — nur das beweist, dass Anmeldung und Netz tragen, nicht nur ein offener Pool. Fehler jeder Art (`SqlException`, Zeitüberschreitung, Frist) → „fehler“; es wird **nur der Typ** protokolliert, nie der Ausnahmetext (kann Servername und Benutzer nennen).
**B: Lesen einer Tabelle** (z. B. `dbo.Ablage`) — beweist mehr (Schema da), aber Last und Sperren; die Kopplung an die Migration ist unnötig. Verworfen; ein fehlendes Schema scheitert ohnehin am Start.
**C: Zustand der Verbindungsgruppe des Pools lesen** — kein Beweis. Verworfen.

### Frage 3 — HTTP-Status bei Fehlerzustand

**A: 200 mit Zustandsfeldern. Gewählt.** Der Weg ist die Beschreibung der Instanz (Adresse, Version, Einrichtung); die Oberfläche liest ihn bei jedem Seitenaufruf und prüft `status === 200` — ein 503 würde bei einem **Ablageordner**-Ausfall Anmeldung und Seitenkopf mit abschalten, obwohl die Instanz ohne Dateien arbeitet. Das Kriterium nennt „die Antwort nennt … Fehler“. Monitoring liest das Feld; ein Betriebsschalter für Prüfer, die nur den Status kennen, ist Folge (Sollte, siehe unten).
**B: 503, sobald ein Teil „fehler“** — Stärke: übliche Lastenausgleicher-Semantik. Schwäche: bricht die Oberfläche, vermischt „Instanz gesund“ mit „Ablage gesund“; die Antwort müsste den Körper dennoch tragen.
**C: 200, nur bei Datenbankfehler 503** — Stärke: Datenbank tot heißt „nicht dienstbereit“. Schwäche: zwei Regeln; die Oberfläche kann bei toter Datenbank ohnehin nichts zeigen, aber `status !== 200` verschleiert die Adresse für die Fehlermeldung. Als Folge denkbar, wenn der Betrieb es braucht.

### Frage 4 — Antwortform

Additiv zur bestehenden `Instanzauskunft` (`adresse`, `version`, `einrichtung`):

```json
{ "adresse": "https://…", "version": "…", "einrichtung": "abgeschlossen",
  "datenbank": "ok", "ablage": "fehler" }
```

- `datenbank`: `ok` | `fehler`.
- `ablage`: `ok` (erreichbar **und** schreibbar) | `fehler` (nicht erreichbar, nicht schreibbar, nicht erlaubt, Zeitüberschreitung, oder die Datenbank ist tot und der Ordner damit unbekannt) | `offen` (noch kein Ordner festgelegt, nur vor Abschluss der Einrichtung; danach nie).
- `einrichtung`: bei toter Datenbank und nicht gemerktem Abschluss `unbekannt` (neuer Wert; `seite.js` behandelt alles außer `offen`/`ablage` als normal — am Bau durch den Browser-Test belegen).
- Kein Pfad, kein Ausnahmetext, keine Zeitpunkte, keine Dauer. `Cache-Control: no-store`.

„Schreibbar“ zählt zu „ok“, weil die Instanz mit einem schreibgeschützten Ordner keine Datei annehmen kann; das Feld nennt dennoch nur `ok`/`fehler` (der Unterschied steht für den Superadmin in `GET /api/ablage`).

### Entschieden ohne echte Wahl

- **Reihenfolge**: zuerst die Datenbank (gemeinsamer Lauf); bei „fehler“ werden Einrichtungsstand und Ablagezeile gar nicht erst gelesen (beide hängen an der Datenbank), `einrichtung` ist gemerkt oder `unbekannt`, `ablage` ist `fehler`.
- **Gesamtfrist 3 s**: der Aufruf wartet höchstens 3 s auf die gemeinsame Prüfung; läuft sie länger (hängendes Dateisystem, Frist des Ablagezustands 10 s), gilt der Teil als „fehler“. Die laufende Prüfung bleibt die eine, an die sich spätere Aufrufer hängen, bis sie endet — es startet keine zweite.
- **Protokoll nur bei Wechsel**: `datenbank.nicht-erreichbar ursache={Typ}` (Warnung, einmal) und `datenbank.wieder-erreichbar` (Information, einmal) — wie `ablage.nicht-erreichbar` / `ablage.wieder-erreichbar`, die `Ablagezustand` schon schreibt (Ablage-Id, nie Pfad). Ein Aufruf mit Fehlerzustand schreibt sonst nichts: eine Flut anonymer Aufrufe erzeugt keine Flut von Zeilen. Anfangszustand beim Start: „ok“ angenommen (der Start verweigert bei toter Datenbank, `Startcode.DatenbankNichtErreichbar`).
- **Keine Begrenzung je Anfrager**: die Last der Prüfung ist unabhängig von der Rate (Frage 1 B); die Antwort selbst ist billig.
- **Einrichtungssperre und Anmeldepflicht**: unverändert (`GET /api/instanz` bleibt anonym und in jedem Einrichtungsschritt offen).

## Entscheidung

**Gewählt: 1 B, 2 A, 3 A, Antwortform wie oben.**

### Bausteine (Topic Instanz, A00016)

- `Instanzgesundheit` (Operation mit Gedächtnis, ein Einstieg `LiesAsync(ct)` → `Gesundheit(Datenbank, Ablage)`; `TimeProvider`, `IDatenbankpruefung`, `Ablageordner`, `ILogger`).
- `IDatenbankpruefung` (Ressource, API-Klasse): `PruefeAsync(ct)` → `bool`; Fake im Test; echte Fassung `SELECT 1` mit auf 3 s gesetzter Verbindungszeit (`SqlConnectionStringBuilder.ConnectTimeout`) und `CommandTimeout` 3.
- `Ablageordner.GesundheitAsync(ct)` (Topic Ablage, keine Pfade nach außen): liest die aktuelle Zeile, ruft `Ablagezustand.LiesAsync` und liefert `Offen | Ok | Fehler`. Die einzige zweite Fassung des Zustands ist damit das Wort, nicht die Prüfung.
- `InstanzInteractor.Auskunft(einrichtung, gesundheit)`, `Instanzauskunft` um `Datenbank` und `Ablage` erweitert; `Einrichtungsstand` fängt die Datenbankausnahme nicht, die Instanzgesundheit fragt ihn erst nach „ok“.

### Auflage für `Ablagezustand` (I0194-Code, im Bau von I0009)

`UntersucheInnerhalbDerFristAsync` startet je Aufruf einen neuen `Task.Run`. Bei dauerhaft hängendem Dateisystem bleibt nach der 10-s-Frist jeder Faden hängen. Es darf je `AblageId` nur **eine** Untersuchung zugleich laufen (wie bei der Schreibprobe über `laeuftNoch`); solange sie läuft, gilt `erreichbar: false`. Ohne diese Auflage ist das Gedächtnis von 2 s zwar eine Grenze für die Rate, aber nicht für die Fadenzahl über Stunden.

### Test (Test zuerst, je einmal rot gewesen)

- **Unit `Instanzgesundheit`** (Fakes, gestellte Uhr): beides ok → ok/ok; Datenbank fehler → `ablage` fehler und `Ablageordner` nicht gefragt; 100 gleichzeitige Aufrufe → eine Prüfung (Zähler); nach 1,9 s keine neue, nach 2,1 s eine; hängende Prüfung → nach 3 s der gestellten Uhr „fehler“, ein weiterer Aufruf startet keine zweite; Wechsel schreibt genau eine Zeile je Richtung. **Erster Test**: „beide ok“.
- **Unit `InstanzInteractor`**: Namen der Zustände.
- **Integration** (`KanbanE.BL.IntegrationTests`): echte Datenbank → ok; Verbindungszeichenfolge auf einen freien Port und auf eine ausgeschaltete Datenbank → fehler in höchstens 3 s ohne Ausnahme nach außen; Positivkontrolle der Zeile `datenbank.nicht-erreichbar` mit Marke in der Protokolldatei, ohne Servername und Ausnahmetext.
- **Integration `Ablagezustand`**: zwei Aufrufe bei hängender Untersuchung → eine laufende (Zähler).
- **Akzeptanz** (API-Treiber, echtes Programm, eigene Datenbank): beide ok; Ablageordner gelöscht → `ablage: fehler`, `datenbank: ok`, 200, der Körper enthält den Pfad nicht (Positivkontrolle: derselbe Pfad steht in `GET /api/ablage` des Superadmins); Datenbank der Testinstanz ausgeschaltet (`ALTER DATABASE … SET OFFLINE WITH ROLLBACK IMMEDIATE`, nur die eigene) → `datenbank: fehler`, `ablage: fehler`, 200; Warten auf den Zustand bis höchstens 10 s in der Testsprache (keine feste Pause); Einrichtungsstand `offen`/`ablage` zeigt `ablage: offen`.
- **Browser** (ein Fall): bei `ablage: fehler` und `unbekannt` bleibt Anmeldeseite und Kopf unverändert benutzbar.

### Betrieb

- Start: keine neue Konfiguration; die Dauern (2 s, 3 s) sind Konstanten (kein Schalter ohne Anlass).
- Gesundheit: das Feld selbst; Fehlerpfad: die Zeilen `datenbank.nicht-erreichbar` und `ablage.nicht-erreichbar`; der Verbindungsfehler wird nie mit Text, nur mit Typ protokolliert.
- Fremde Teile sind ersetzbar im Test: `IDatenbankpruefung`, `IAblagedateisystem`, `TimeProvider`.

## Konsequenzen

**Positiv:** die Last des anonymen Weges ist nach oben begrenzt, ohne Schalter und ohne Hintergrundprozess; die Oberfläche bleibt benutzbar; `Ablagezustand` bleibt die einzige Prüfung; kein Pfad im anonymen Weg.
**Negativ / Inkauf:** Zustandswechsel kommen bis 2 s verspätet; ein Prüfer, der nur den Statuscode kennt, sieht auch bei Fehler 200; ein hängender Fremdteil verzögert den Aufruf bis zu 3 s; ein Anfrager sieht, dass Datenbank und Ablage ausgefallen sind (gewollt, nur Zustand).
**Folge (Sollte, nicht diese Karte):** ein Betriebsschalter `GET /api/instanz?streng=1` → 503 bei „fehler“, falls ein Lastenausgleicher ihn braucht (Frage an den PO unten).

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme |
|---|---|---|
| ein Dauerabfrager bei hängender Einhängung Fäden bindet | Fadenzahl steigt in Stunden | eine Untersuchung je Ablage zugleich (Auflage), Gedächtnis 2 s, Gesamtfrist 3 s |
| „ok“ ohne echte Prüfung nach Abschluss der Einrichtung | Datenbank aus, Antwort „ok“ | Akzeptanztest mit ausgeschalteter Testdatenbank |
| Fehlertext verrät Servername oder Pfad | Marke im Antwortkörper oder Protokoll | Körper nur `ok`/`fehler`/`offen`; Protokoll nur Typ; Positivkontrolle |
| 503 oder `unbekannt` bricht die Oberfläche | Seitenkopf bleibt leer | Browser-Test; 200 immer |
| Schreibprobe bei jedem Aufruf | `.probe`-Dateien | `Ablagezustand` merkt 60 s (Bestand), Zähler im Integrationstest |

## Fragen an den PO (mit Empfehlung)

1. Soll der Wert `offen` für `ablage` vor dem Abschluss der Einrichtung gemeldet werden? Empfehlung: ja, ein Neuaufbau ist kein Ausfall. Ohne Antwort gilt die Empfehlung.
2. Genügt 200 mit Zustandsfeld, oder braucht der Betrieb einen Prüfweg mit 503? Empfehlung: 200 jetzt, Schalter erst bei Bedarf.
3. Zählt ein schreibgeschützter, erreichbarer Ordner als „fehler“? Empfehlung: ja (Dateien können nicht abgelegt werden).

## Quellen / Bezuege

- WBS `Dokumentation/Planung/kanbane.md` I0009, I0013, I0194; Vision Leitplanken 11 und 12
- [ADR-0047](0047-ablageordner-aendern-neue-ablage-im-neuen-ordner-jede-datei-verweist-ueber-den-schluessel-auf-ihren-ordner-kein-umzug-durch-kanbane-nur-superadmin-mit-sitzung.md), [ADR-0017](0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md), [ADR-0036](0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md)
- [A00016 Instanz](../Architektur/A00016-instanz.md), [A00086 Ablageordner](../Architektur/A00086-ablageordner.md)
- Beleg im Code: `Source/KanbanE.Web/Start/Webanwendung.cs:139`, `Source/KanbanE.BL/Instanz/`, `Source/KanbanE.BL/Ablage/Ablagezustand.cs`, `Source/KanbanE.BL/Datenzugriff/SqlZugriff.cs`
