# ADR-0006: Logging mit Serilog, eigenen JSON-Zeilen und Dateirotation

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanke 11; WBS I0006, I0007, I0008)
**Erprobt durch**: Probe 2026-11-28 (Ablage `~/.cache/software-factory/kanbanE/target-1-arch/probe-serilog`): Serilog 4.4.0 + Sinks.Console 6.1.1 + Sinks.File 7.0.0 auf .NET 10; Rotation nach Tag **und** Größe (`fileSizeLimitBytes` 4096, `rollOnFileSizeLimit`) erzeugt `_001`, `_002`; `retainedFileCountLimit` greift; jede Zeile ist gültiges JSON mit `zeit` samt Versatz (`+01:00`); LogContext-Felder erscheinen **nur mit `Enrich.FromLogContext()`** (ohne sie fehlten `anfrage` und `person` — genau die Felder, die Leitplanke 11 verlangt).

## Kontext

Konsole und Protokolldateien in einem Log-Ordner aus der Konfiguration, eine JSON-Zeile je Eintrag mit Zeitpunkt samt Versatz, Stufe, Ereignis, Kennung der Anfrage, handelnder Person und Benutzer des Keys; Rotation täglich und ab 50 MB, 30 Tage Aufbewahrung, Standardstufe Information, Debug über die Konfiguration; nie Passwörter, API-Keys oder Inhalte (Leitplanke 11). Jede Anfrage braucht eine Korrelation (Kennung), abgewiesene Anfragen nur die Ursache (I0006), Fluten werden zu einer Episode zusammengefasst und lange Transaktionen mit Dauer gemeldet (I0008).

## Optionen

### Option A: Serilog mit eigenem JSON-Formatierer und Dateisenke
Serilog als Kern (Stufen, Enrichment, LogContext, Senken), Rotation und Aufbewahrung aus `Serilog.Sinks.File`; die Zeilenform schreibt ein eigener `ITextFormatter` (etwa 50 Zeilen) mit den Hausfeldern.

- Vorteile: Rotation nach Tag und Größe, Aufbewahrung nach Anzahl **und** Zeit sind fertig und erprobt; die Feldnamen sind Haus-Sache (`zeit`, `stufe`, `ereignis`, kein `@t`/`@mt`); keine zweite Formatbibliothek nötig; Kontextfelder je Anfrage über `LogContext`.
- Nachteile: eine Abhängigkeit und ein eigener Formatierer; `RenderMessage()` zitiert Zeichenkettenargumente in `nachricht` (kosmetisch, nicht maschinell gelesen).

### Option B: `Microsoft.Extensions.Logging` mit eigenem Dateischreiber
- Vorteile: keine Fremdbibliothek; ein Weg mit ASP.NET Core.
- Nachteile: Rotation nach Tag und Größe, Aufbewahrung und Nebenläufigkeit der Datei sind genau der teure Teil und müssten selbst gebaut und getestet werden; das ist mehr eigener Code als der Formatierer in A.

### Option C: NLog
- Vorteile: Rotation und Aufbewahrung ebenso fertig, ausgereift.
- Nachteile: gleiche Klasse Abhängigkeit wie A, aber weiter weg vom Haus (kein Vorbild in den Vorlagen); die Zeilenform müsste ebenfalls eigen sein.

### Option D: Nur Konsole, Dateien einem Sammler überlassen
- Vorteile: nichts zu rotieren.
- Nachteile: Leitplanke 11 verlangt Dateien im Log-Ordner; im LAN gibt es keinen Sammler.

## Entscheidung

**Gewählt: Option A.**

Serilog liefert genau das Risikoreiche fertig (Rotation, Aufbewahrung, Nebenläufigkeit) und überlässt mir die Zeilenform, die das Haus vorschreibt. Der eigene Formatierer ist klein, in der Probe gelaufen und macht die Feldnamen prüfbar — das ist billiger als ein eigener Dateischreiber (B) und näher am Haus als NLog (C).

Bewusst in Kauf genommen: eine Fremdbibliothek mit eigener Version; der Formatierer ist eigener Code, der bei Formatänderungen gepflegt werden muss.

## Konsequenzen

**Positiv:**
- Eine Protokollzeile ist maschinell lesbar und nennt alles, was Leitplanke 11 verlangt.
- Rotation und Aufbewahrung sind erprobt, nicht behauptet.

**Negativ / Inkauf zu nehmen:**
- `Enrich.FromLogContext()` ist Pflicht — ohne sie fehlen die Kontextfelder still (in der Probe gesehen). Der Entwickler prüft das mit einem Test, nicht mit dem Auge.
- Die Dateisenke hält die Datei offen; zwei Instanzen im selben Log-Ordner würden sich stören (Betriebsregel: ein Log-Ordner je Instanz).

**Festlegungen, die dazugehören:**
- Pakete (`Source/KanbanE.Host`): `Serilog` 4.4.0, `Serilog.Sinks.Console` 6.1.1, `Serilog.Sinks.File` 7.0.0; kein `Serilog.Formatting.Compact`.
- Datei: `<log-ordner>/kanbanE-<yyyyMMdd>.json`, `rollingInterval: Day`, `fileSizeLimitBytes: 50_000_000`, `rollOnFileSizeLimit: true`, `retainedFileCountLimit: 60` (Obergrenze für den Tag mit vielen Teilen), `retainedFileTimeLimit: 30 Tage`. **Geändert durch [ADR-0034](0034-protokoll-rotieren-und-aufraeumen-serilog-mittel-mit-wert-fuer-die-anzahl-aus-dem-namen-datierte-aufbewahrung-ordnerrechte-beim-anlegen-und-uhr-ueber-die-testklappe-der-senke.md): `retainedFileCountLimit: null` (60 löscht junge Dateien).**
- Zeilenform (eine Zeile je Eintrag, UTF-8): `zeit` (ISO 8601 mit Versatz der Ortszeit), `stufe` (`Debug|Information|Warning|Error`), `ereignis` (stabiler Name, z. B. `anfrage.abgewiesen`, `migration.eingespielt`, `start.bereit`), `nachricht`, danach jedes weitere Feld flach (`anfrage`, `person`, `benutzer`, `pfad`, `methode`, `status`, `dauer_ms`, `grund`, `migration`), bei Ausnahme zusätzlich `ausnahme` (Text samt Aufrufspur).
- Konvention: Jede Protokollzeile beginnt mit `{Ereignis}` als erstem Platzhalter; die Senke schreibt dessen Wert nach `ereignis`. Feldnamen in Vorlagen klein (`{status}`, `{grund}`, `{anfrage}`).
- Kontext: eine Middleware setzt `anfrage` (aus `HttpContext.TraceIdentifier`) und nach der Auflösung `person` und `benutzer`; Kennungen werden nie aus dem Rumpf gefüllt (Leitplanke 11: keine Inhalte, keine Keys, keine Passwörter) — abgewiesene Anfragen nennen nur `status` und `grund`.
- Konsole: derselbe Formatierer (eine Form, ein Weg), Stufe wie Datei.
- Stufe aus `log-stufe`; `Debug` nur über die Konfiguration.
- I0008 baut darauf: Flutepisode als eine Zeile (`ereignis=flut`, `zahl`, `beginn`, `dauer_ms`), lange Transaktion als Zeile (`ereignis=transaktion.langsam`, `dauer_ms`, `pfad`), Schwelle aus der Konfiguration (Vorgabe 1000 ms).

## Quellen / Bezuege

- Vision Leitplanke 11; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Protokoll); WBS I0006–I0008
- `Dokumentation/Vorgaenger/kanband/offene-fragen.md`, F12, F13
- Probe: `~/.cache/software-factory/kanbanE/target-1-arch/probe-serilog/Program.cs` (Formatierer und Senkenkonfiguration, die der Entwickler als Vorlage nehmen kann)
- Verwandt: [ADR-0004](0004-konfiguration.md) (`log-ordner`, `log-stufe`), Aspekt [X00001 Logging und Diagnose](../Architektur/Aspekte/X00001-logging-und-diagnose.md)
