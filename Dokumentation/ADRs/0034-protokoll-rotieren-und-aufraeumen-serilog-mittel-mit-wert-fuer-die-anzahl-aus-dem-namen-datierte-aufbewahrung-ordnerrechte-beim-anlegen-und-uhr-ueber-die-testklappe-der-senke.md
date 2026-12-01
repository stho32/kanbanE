# ADR-0034: Protokoll rotieren und aufräumen — Serilog-Mittel mit ausdrücklich abgeschalteter Anzahlgrenze, Aufbewahrung nach Datum im Namen, Ordnerrechte beim Anlegen, Uhr über die Testklappe der Senke

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanke 11; WBS I0007, Karte #7)
**Erprobt durch**: Probe 2026-12-01 (Ablage `gemeinsam/scratchpad/arch-7/probe`, Serilog 4.4.0 + Serilog.Sinks.File 7.0.0, .NET 10): Aufräumen nach Namensdatum, Standardwert der Anzahlgrenze, Verhalten fremder Dateien, Dateirechte, gestellte Uhr (Ergebnisse unten)
**Ergänzt**: ADR-0006 (Festlegung „Datei“), ADR-0017 (Verweis auf I0007)

## Kontext

I0007 verlangt: erreicht eine Datei 50 MB oder endet ihr Tag, beginnt eine neue; Dateien älter als 30 Tage sind nach dem nächsten Wechsel weg, jüngere bleiben. Heute baut `Protokollaufbau.Baue` nur `rollingInterval: Day`. Das ist der Bestand, den die Reviews zu #62, #184 und #4 melden, und der Hinweis aus dem Security-Review von #6 trifft zu: ohne Angaben gilt die Serilog-Grenze von 1 GiB je Datei, bei Überschreitung wird die Datei **stillschweigend nicht weiter beschrieben**; Rechte folgen der umask (Dateien 664, Ordner 775).

ADR-0006 hat die Mittel schon genannt (`fileSizeLimitBytes`, `rollOnFileSizeLimit`, `retainedFileCountLimit: 60`, `retainedFileTimeLimit: 30 Tage`). Die Probe zeigt, dass eine der vier Angaben dem Kriterium widerspricht.

Probe-Befund:
- Standard von `retainedFileCountLimit` ist **31**. Wer sie nicht setzt, löscht bei Teilen je Tag auch junge Dateien. Auch `60` aus ADR-0006 löscht junge Dateien, sobald mehr als zwei Teile je Tag anfallen (Kriterium „jüngere bleiben“ verletzt).
- `retainedFileTimeLimit` rechnet aus dem **Datum im Dateinamen**, nicht aus der Schreibzeit: an 2026-12-01 14:34 sind `…20261101` (30 Tage), `…20261031`, `…_001`-Teile und alles Ältere gelöscht, `…20261102` (29 Tage) und jünger bleiben, auch wenn ihre Schreibzeit jung ist.
- Das Aufräumen läuft, wenn die Senke eine Datei öffnet (Start und jeder Wechsel nach Tag oder Größe), nicht fortlaufend.
- Fremde Dateien bleiben: `fremd.json`, `kanbanE-x.json`, `kanbanE-20200101.json.bak`, `andere-20200101.json` blieben stehen; die Senke löscht nur Namen der Form `kanbanE-<yyyyMMdd>[_<nnn>].json`.
- Größenwechsel erzeugt `kanbanE-<yyyyMMdd>_001.json`, `_002`, …; nach Neustart am selben Tag geht es an der nächsten Nummer weiter.
- Die Uhr der Senke ist `Serilog.Sinks.File.Clock` (nicht öffentlich) mit der Methode `SetTestDateTimeNow(DateTime)`; das Feld ist `[ThreadStatic]`. Gestellt in einem Aufruf: 23:59 und 00:00:01 des nächsten Tages ergaben zwei Tagesdateien und löschten die älteren.

## Optionen

### Option A: Serilog-Mittel, Anzahlgrenze abgeschaltet, Zeitgrenze 30 Tage
`rollingInterval: Day`, `fileSizeLimitBytes: 50_000_000`, `rollOnFileSizeLimit: true`, `retainedFileCountLimit: null`, `retainedFileTimeLimit: 30 Tage`.
- Vorteile: kein eigener Code für Rotation und Löschen; löscht nur eigene Namen; deckt das Kriterium wörtlich; erprobt.
- Nachteile: keine Obergrenze für die Gesamtgröße (30 Tage × beliebig viele 50-MB-Teile); Uhr nur über die interne Klasse der Senke zu stellen.

### Option B: Option A mit Anzahlgrenze als Plattenschutz (z. B. 600)
- Vorteile: harte Obergrenze (30 GB).
- Nachteile: eine Zahl ohne Anlass im Kriterium; bei Erreichen verschwinden **junge** Dateien (Verstoß gegen „jüngere bleiben“); wer die Platte schützen will, tut es mit der Stufe `Information`, nicht mit stiller Löschung.

### Option C: Rotation von Serilog, Aufräumen selbst (eigene Klasse, beim Start und nach jedem Wechsel)
- Vorteile: Uhr und Zeitpunkt in eigener Hand, Test ohne Reflexion.
- Nachteile: ein zweiter Ort, der Dateinamen und ihre Muster kennt (Serilog-Muster und eigener Ausdruck müssen übereinstimmen); Wechsel nach Größe meldet Serilog nicht nach außen — der Zeitpunkt „nach dem nächsten Wechsel“ ginge nur über einen Hook (`FileLifecycleHooks`) oder wäre nur „beim Start“.

### Option D: Eigene Tagesumschaltung mit Uhr (eigene Senke, Serilog nur für die Größe)
- Vorteile: die Uhr ist eine Funktion, Test ohne Reflexion.
- Nachteile: die Aufbewahrung von Serilog erkennt dann keine Tage mehr (Muster ohne Datum), also auch Option C obendrauf; der meiste Code, genau der risikoreiche Teil, den ADR-0006 verworfen hat (Option B dort).

## Entscheidung

**Gewählt: Option A.** Verworfen: B (löscht junge Dateien still, Zahl ohne Anlass), C und D (zweiter Besitzer der Dateinamen und mehr eigener Code für einen Test-Komfort).

Festlegungen:

1. **Parameter** (ersetzt die Zeile „Datei“ in ADR-0006): `rollingInterval: Day`, `fileSizeLimitBytes: 50_000_000`, `rollOnFileSizeLimit: true`, `retainedFileCountLimit: null` (**ausdrücklich**, der Standard ist 31), `retainedFileTimeLimit: 30 Tage`. Die Zahl `60` aus ADR-0006 entfällt.
2. **Dateinamen**: `kanbanE-<yyyyMMdd>.json`, bei Größenwechsel `kanbanE-<yyyyMMdd>_<nnn>.json` (`nnn` ab 001). Aufgeräumt wird nur, was diesem Muster folgt; fremde Dateien im Ordner (auch `*.json`) bleiben. Das Muster erkennt die Senke selbst — kein eigener Ausdruck im Code.
3. **Auslegung „älter als 30 Tage“**: maßgeblich ist das Datum im Namen. Gelöscht wird eine Datei, deren Namensdatum um 30 Tage oder mehr vor dem Tag des Wechsels liegt (Datum ≤ heute − 30); Datum heute − 29 und jünger bleibt. Die Schreibzeit zählt nie. Die Kriterien der Abnahme prüfen genau diese Kante (−29 bleibt, −31 weg).
4. **Zeitpunkt**: beim Öffnen einer Datei durch die Senke — Start des Programms, Tageswechsel (bei der ersten Zeile des neuen Tages), Größenwechsel. Ein Programm, das über Mitternacht nichts protokolliert, räumt erst bei der nächsten Zeile auf; das deckt „nach dem nächsten Wechsel“. Kein eigener Zeitgeber.
5. **Größe**: 50 MB sind 50 000 000 Byte (dezimal). Die Grenze gilt je Datei einer Tagesreihe; die Gesamtgröße ist nicht begrenzt (Option B verworfen) — Schutz vor einer vollen Platte ist Sache der Stufe `Information` und der Überwachung, nicht einer stillen Löschung.
6. **Rechte**: Die Dateirechte setzt weiter die umask; sie werden **nicht** nachträglich geändert. Legt das Programm den Log-Ordner selbst an (`Protokollordner.Sicherstellen`), dann unter Linux mit `UnixFileMode` 750 (Besitzer alles, Gruppe lesen und betreten, andere nichts) statt 775; ein vorhandener Ordner bleibt, wie er ist. Dadurch erreichen „andere“ auch 664-Dateien nicht. Unter Windows entfällt die Angabe (Rechte erbt der Ordner).
7. **Gleichzeitige Instanzen**: unverändert Betriebsregel aus ADR-0006 (ein Log-Ordner je Instanz).
8. **Prüfbarkeit**: Die Grenze 50 MB ist im Test nicht schreibbar; `Protokollaufbau.Baue` bekommt deshalb eine interne Überladung, die die Dateigrenze in Byte nimmt (Produktivaufruf reicht die Konstante). Die Uhr stellt ein Testhelfer über die Reflexion auf `Serilog.Sinks.File.Clock.SetTestDateTimeNow` (nicht öffentlich, `[ThreadStatic]`, daher auch bei parallelen Fixtures sicher, wenn die Zeilen im selben Thread geschrieben werden — die Senke ist synchron); gibt es Typ oder Methode nicht mehr, **bricht der Helfer laut mit klarer Meldung** (Paketanhebung fällt auf). Das Aufräumen braucht keine Uhr: Dateien mit Namensdatum relativ zu heute anlegen reicht (Probe).

## Konsequenzen

**Positiv:**
- Das Kriterium wird mit zwei Zeilen Konfiguration erfüllt, kein eigener Löschcode; die 1-GiB-Stille ist weg.
- Löschen betrifft nur eigene Namen; die Kante der Aufbewahrung ist festgelegt und testbar.

**Negativ / Inkauf zu nehmen:**
- Keine Obergrenze für die Gesamtgröße: bei Stufe `Debug` und hohem Verkehr kann der Ordner groß werden (30 Tage ungekürzt).
- Der Test mit gestellter Uhr hängt an einer nicht öffentlichen Klasse von Serilog.Sinks.File 7.0.0; er ist die einzige Stelle (ein Helfer), und er scheitert laut statt still.
- Ein bereits mit 775 angelegter Ordner bleibt offen für „andere“; wir ändern fremde Betriebsentscheidungen nicht.
- Dateien mit 664 für die Gruppe lesbar: gewollt (Betrieb liest Protokolle), Inhalte sind nach Leitplanke 11 frei von Geheimnissen.

## Quellen / Bezuege

- Vision Leitplanke 11; WBS I0007; Karte #7 samt Hinweis aus dem Security-Review von #6; Reviews #62, #184, #4 (kein Rotieren bei 50 MB, Altdateien bleiben)
- Probe: `gemeinsam/scratchpad/arch-7/probe/Program.cs` (Software-Factory-Ablage; Wegwerf)
- Verwandt: [ADR-0006](0006-logging-mit-serilog.md), [ADR-0017](0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md), Aspekt [X00001](../Architektur/Aspekte/X00001-logging-und-diagnose.md), Baustein [A00036](../Architektur/A00036-protokollzeile.md)
