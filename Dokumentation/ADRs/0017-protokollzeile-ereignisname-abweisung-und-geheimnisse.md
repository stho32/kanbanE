# ADR-0017: Protokollzeile bauen — Ereignisname aus der Vorlage, eine Abweisungszeile an einer Stelle, Geheimnisse durch Bauart

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Karte #6)
**Kontext-Anforderung**: — (Vision Leitplanke 11; WBS I0006; konkretisiert [ADR-0006](0006-logging-mit-serilog.md))
**Erprobt durch**: Probe 2026-11-28 (Serilog 4.4.0, Wegwerfprojekt in der Ablage, danach gelöscht): eine Senke, die das erste Wort der Nachrichtenvorlage als `ereignis` nimmt, liefert für die 20 vorhandenen Zeilen (`start.bereit adresse={Adresse} …`, `einrichtung.abgewiesen grund={Grund}`) ohne Änderung an den Aufrufstellen den Namen `anfrage.abgewiesen`, `start.bereit`, `einrichtung.abgewiesen`; `LogContext`-Feld `anfrage` erscheint mit `Enrich.FromLogContext()`; eine Debug-Zeile mit dem Rumpfwort „Marke-XY“ wird bei Stufe Information gar nicht erzeugt.

## Kontext

ADR-0006 hat Serilog, den eigenen JSON-Formatierer und die Dateisenke entschieden. I0006 baut das. Drei Dinge hat ADR-0006 offen gelassen oder gegen den Bestand gesetzt:

1. **Ereignisname.** ADR-0006 verlangt `{Ereignis}` als ersten Platzhalter; die 20 gebauten Zeilen (aus #1, #2, #14) schreiben den Namen als Text der Vorlage (`"anmeldung.abgewiesen grund={Grund}"`).
2. **Wo die Abweisung protokolliert wird.** Heute meldet jede abweisende Stelle (Herkunftsprüfung, Einrichtung, Sitzung) selbst oder gar nicht; die 401 der Anmeldepflicht schreibt keine Zeile. I0006 verlangt sie, I0008 braucht dieselbe Stelle für 503.
3. **Geheimnisse.** „Ohne Marke-XY, ohne den Key“ muss für jede künftige Zeile gelten, nicht nur für diese.

Der Rumpf einer abgewiesenen Anfrage wird auf dem 401-Weg nie gelesen (die Anmeldepflicht entscheidet vor jedem Endpunkt), es entsteht **kein neuer Weg, der einen Anfragekörper liest** — keine neue Byte-Grenze; die Grenze 16 KiB der `Jsonanfrage` bleibt für Einrichtung und Sitzung.

## Optionen

### Entscheidung 1: Woher kommt `ereignis`?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | erstes Wort der Nachrichtenvorlage (bis zum Leerzeichen) | alle 20 Zeilen unverändert; der Name steht lesbar im Code, ist grep-bar | Konvention hängt am Text; ein Vorlagenanfang ohne Namen (`"Fehler bei …"`) liefert einen falschen Namen |
| B | `{Ereignis}` als erster Platzhalter (ADR-0006 wörtlich) | Name ist ein Feld, kein Textmuster | 20 Aufrufstellen umschreiben; der Name steht als Argument, nicht in der Vorlage — schwerer zu lesen und zu suchen |
| C | eigene Hülle `Protokoll.Ereignis("x").Mit(…)` | Namen als Konstanten, Schreibfehler vom Compiler | neuer Eigenbau über Serilog, 20 Aufrufstellen, Zweitweg neben `Log.*` |

Gegenprobe zu A: ein Abtasttest über die Zeilen aus einem Lauf, der jedes `ereignis` gegen `^[a-z]+(\.[a-z-]+)+$` prüft (ein Satzanfang fällt durch). Die Senke schreibt die Rest-Vorlage als `nachricht`.

**Gewählt: A.** Es ersetzt die Konvention „erster Platzhalter“ aus ADR-0006 durch „erstes Wort der Vorlage“; der Rest von ADR-0006 gilt.

### Entscheidung 2: Wo entsteht die Abweisungszeile?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | eine Middleware ganz außen: setzt `anfrage` in den `LogContext`, ruft weiter, schreibt danach bei Status ≥ 400 mit einem gemerkten `grund` die Zeile `anfrage.abgewiesen status grund methode pfad` | eine Stelle für 401, 403, 409, 413, später 503 (I0008); die Kennung steht in jeder Zeile der Anfrage | abweisende Stellen müssen `grund` mitgeben; ohne ihn fehlt die Zeile still |
| B | jede abweisende Stelle schreibt selbst (Bestand) | kein Zwischenstück | n Stellen, n Formen, I0008 müsste sie alle anfassen; vergessene Stelle fällt nicht auf |
| C | ASP.NET-Anfrageprotokoll (`UseSerilogRequestLogging` oder `HttpLogging`) | fertig | schreibt Pfad und Zeiten für jede Anfrage, nicht die Ursache; `HttpLogging` kann Kopf und Rumpf aufnehmen — genau das, was nie ins Protokoll darf; zweite Abhängigkeit |

Gegenprobe zu A: Abtasttest über alle Wege (wie der Anonymitäts-Abtasttest): jede Antwort ≥ 400 aus den Abweisern erzeugt genau eine Zeile `anfrage.abgewiesen` mit `grund` ≠ leer; Positivkontrolle: der Test sieht für die 401 der Anmeldepflicht genau eine.

**Gewählt: A.** Die Abweisung meldet `grund` über `Abweisung.Merke(kontext, "anmeldung.erforderlich")`; sinnvoll ist der Fehlercode der Antwort (`Fehlerantwort`) als Wert. Bestehende Zeilen `*.abgewiesen grund=…` der Endpunkte (400) bleiben und tragen dank der Middleware ebenfalls `anfrage`.

### Entscheidung 3: Wie bleiben Marke und Key aus dem Protokoll?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | durch Bauart: Protokollzeilen tragen nur feste Felder (Status, Grund, Methode, Pfad, Kennungen); Rumpf, Kopf, Passwort werden nie als Argument übergeben; Probe mit Suche nach Marke und Key | nichts zu filtern, keine Lücke durch ein vergessenes Muster; Leitplanke 11 wörtlich | hängt an Disziplin je neuer Zeile; die Probe fängt nur, was sie sucht |
| B | Schwärzen in der Senke (Namensliste `passwort`, `key`, `authorization`) | fängt Fehler an einer Aufrufstelle | Marke im Rumpf hat keinen Namen — Schwärzen nach Wert geht nicht; falsche Sicherheit |
| C | Zulassungsliste der Feldnamen in der Senke (unbekannte Felder fallen weg) | schützt auch künftige Zeilen | jedes neue Feld verlangt Pflege der Liste; das Fehlen zeigt sich erst im Betrieb als fehlendes Feld |

Gegenprobe zu A: der Gate-Test des Auftrags (401-Anfrage mit „Marke-XY“ im Rumpf und Key im Kopf; Konsole **und** Datei durchsuchen) plus Positivkontrolle (die Zeile `anfrage.abgewiesen` ist da, sonst prüft die Suche eine leere Datei) und ein Mutant (eine Zeile, die den Kopf `Authorization` protokolliert, muss den Test rot machen).

**Gewählt: A**, ergänzt um die Regel aus dem Haus-Gelernten: Eingaben stehen im Protokoll nur als Länge oder Kennung, nie im Wortlaut; Ausnahmen werden nur mit Typ gemeldet (wie `Fehlerprotokoll`).

## Entscheidung

Gewählt: **1 A, 2 A, 3 A.**

- Senke und Formatierer in `KanbanE.Web/Protokoll/` (A00036), die Middleware ganz außen in der Kette, vor `Fehlerprotokoll` (A00037).
- `Program.cs` baut den Logger zweimal: zuerst nur Konsole (Information) für die Zeilen vor der Konfiguration, dann nach dem Lesen der Konfiguration mit Konsole und Datei, Stufe aus `log-stufe`, Ordner aus `log-ordner`. Der Log-Ordner wird beim Start angelegt und auf Schreibbarkeit geprüft (ADR-0004: Verstoß Exit 2).
- Datei und Zeilenform nach ADR-0006 (`<log-ordner>/kanbanE-<yyyyMMdd>.json`, UTF-8, eine Zeile je Eintrag; Rotation und Aufbewahrung sind I0007: hier nur `rollingInterval: Day`, die Größen- und Altersgrenzen setzt I0007, festgelegt in ADR-0034).
- Feldnamen in der Zeile klein (`status`, `grund`, `anfrage`); die Senke macht aus `Grund` → `grund`.
- Pakete in `KanbanE.Web.csproj` (nicht `Source/KanbanE.Host`, wie ADR-0006 nannte): `Serilog.Sinks.File` 7.0.0 kommt dazu; kein `Serilog.AspNetCore`, kein `HttpLogging`.

Bewusst in Kauf genommen: Ereignisname hängt am Anfang der Vorlage; Geheimnisfreiheit hängt an Bauart und Probe, nicht an einem Filter.

## Konsequenzen

**Positiv:** keine Umschreibung des Bestands; eine Stelle für alle Abweisungen (I0008 setzt darauf auf); Kennung in jeder Zeile der Anfrage.

**Negativ:** `grund` ist Pflicht für Abweiser (Abtasttest deckt); der Logger wird zweimal gebaut (kurzlebiger Start-Logger); `Debug`-Zeilen mit Inhalten sind verboten — Debug heißt mehr Ereignisse, nicht mehr Inhalte.

**Festlegungen für Test und Betrieb:** erster Test (Treiber, Interactor-Ebene entfällt — Adapter): Instanz auf freiem Port starten, 401-Anfrage mit Rumpf „Marke-XY“ und Kopf `Authorization` senden, Konsolenausgabe und Datei lesen; Stufe Debug: Debug-Zeile erscheint, Stufe Information: nicht. Betrieb: Log-Ordner nicht anlegbar → Exit 2 mit Schlüssel `log-ordner`; zwei Instanzen im selben Ordner sind verboten (ADR-0006).

## Quellen / Bezuege

- Vision Leitplanke 11; WBS I0006–I0008; [ADR-0004](0004-konfiguration.md), [ADR-0006](0006-logging-mit-serilog.md), [ADR-0012](0012-anmelden-und-abmelden.md)
- Bestand: `Source/KanbanE.Web/Program.cs`, `Fehlerprotokoll.cs`, `Anmeldung/Anmeldepflicht.cs`
- Aspekt [X00001 Logging und Diagnose](../Architektur/Aspekte/X00001-logging-und-diagnose.md)
