# ADR-0003: Oberfläche eingebettet, nur REST und Ereignisstrom

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanken 1, 3 und 4; WBS I0001, I0070)
**Erprobt durch**: —

## Kontext

Die Oberfläche ist JavaScript aus `~/Projekte/kanbanD/web/` (2,4 MB, 45 Dateien, mit Schriften und `LIZENZEN.md`), wird übernommen und umgebaut; sie spricht nur über REST-API und Ereignisstrom, genau wie die Agenten (Leitplanke 3). Sie ist **in das Programm eingebettet** (Leitplanke 1), `GET /` liefert sie (WBS I0001). Blazor ist durch den Betreiber ausgeschlossen (Auftrag zu I0001). Live-Änderungen erreichen alle offenen Sichten in unter 1 s (Leitplanke 12).

## Optionen

### Option A: Eingebettete Dateien als Ressourcen, ausgeliefert über einen Dateianbieter
`<EmbeddedResource Include="wwwroot/**" />` mit `GenerateEmbeddedFilesManifest`, ausgeliefert über `ManifestEmbeddedFileProvider` und `UseStaticFiles` (plus Rückfall auf `index.html`); API und Ereignisstrom als Minimal-API-Endpunkte unter `/api/`.

- Vorteile: ein Artefakt, keine losen Dateien neben dem Programm; Pfade bleiben erhalten; die Oberfläche ist im Repository normale Dateien (lesbar, prüfbar); deckt Leitplanke 1 wörtlich.
- Nachteile: zusätzliches Paket `Microsoft.Extensions.FileProviders.Embedded`; Dateien müssen nach Änderung neu gebaut werden (kein Live-Edit); ETag/Cache muss selbst gesetzt werden.

### Option B: Dateien beim Bau ins Ausgabeverzeichnis kopieren
`<Content CopyToOutputDirectory="PreserveNewest" />`, `UseStaticFiles` auf `wwwroot/`.

- Vorteile: kein Zusatzpaket, Änderungen an der Oberfläche wirken ohne Neubau (nützlich in der Entwicklung).
- Nachteile: die Oberfläche liegt als loser Ordner neben dem Programm und kann auseinanderlaufen (Teilkopie, fremde Datei); „eingebettet" ist das nicht.

### Option C: SPA mit eigenem Bau (Vite, Svelte o. ä.)
- Vorteile: moderne Werkzeuge, Komponenten, Typprüfung.
- Nachteile: Node-Werkzeugkette im Bau; die vorhandene Oberfläche wäre neu zu schreiben statt umzubauen; widerspricht Leitplanke 4 (Übernahme).

### Option D: Blazor Server
- Vorteile: C# statt JavaScript, kein getrennter API-Weg für die Oberfläche.
- Nachteile: Betreiber-Entscheidung dagegen; die Oberfläche spräche nicht mehr denselben Weg wie Agenten — Rechte, Regeln und Historie hätten zwei Wege (Leitplanke 3).

## Entscheidung

**Gewählt: Option A.**

Das Programm muss ohne Beiwerk startbar sein (Demo-Kopie unter `~/Projekte/Demos/kanbanE/programm/`, Release als selbstständiges Programm in I0011); eingebettete Ressourcen liefern genau das. Der Rückfall auf `index.html` trägt die Adressen der Oberfläche (`#/board/<slug>/…`), weil alles nach `#` den Server nie erreicht.

Bewusst in Kauf genommen: Zusatzpaket für den Manifest-Dateianbieter; jede Änderung an der Oberfläche braucht einen Neubau; Zwischenspeicherung muss der Entwickler setzen (sonst liefert der Browser alte Dateien).

## Konsequenzen

**Positiv:**
- Ein Artefakt enthält Programm und Oberfläche; `dotnet publish` erzeugt einen Ordner ohne `wwwroot`.
- Die Oberfläche ist im Repository normale Datei — Review, Prüfsumme und Lizenzhinweis sind möglich.

**Negativ / Inkauf zu nehmen:**
- Umbau der kanbanD-Oberfläche heißt: Dateien ins Projekt kopieren und dort ändern; kein Zurückspielen in den Vorgänger.

**Festlegungen, die dazugehören:**
- Ablage: `Source/KanbanE.Host/wwwroot/` (HTML, CSS, JS, `fonts/`, `LIZENZEN.md`); `index.html` ist der Einstieg.
- Auslieferung: `ManifestEmbeddedFileProvider(typeof(Program).Assembly)`; unbekannte Pfade ohne `/api/` liefern `index.html` (200); `/api/…` wird nie von Dateien bedient.
- Zwischenspeicher: `index.html` mit `Cache-Control: no-cache`, übrige Dateien mit `ETag` aus dem Inhalt und `Cache-Control: public, max-age=…` — endgültige Werte legt der Entwickler fest, solange ein Neubau im Browser sicher ankommt.
- Schnittstelle: REST unter `/api/`, Live-Ereignisse als Server-Sent-Events unter `GET /api/ereignisse` (Richtung in [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md)). Die Oberfläche kennt keinen anderen Weg; kein Server-Rendern von Teilen.
- Übernahme: Dateien aus `~/Projekte/kanbanD/web/` dürfen kopiert und geändert werden; die Lizenz (MIT) und `LIZENZEN.md` gehen mit (Leitplanke 4/14, F39).
- Kein Browser-Öffnen beim Start (Leitplanke 1): kein `Process.Start`, kein `launchBrowser`.

## Quellen / Bezuege

- Vision Leitplanken 1, 3, 4, 12, 14; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Oberfläche, Live-Ereignisse); WBS I0001, I0070, I0165
- `~/Projekte/kanbanD/web/` (Vorlage, nur lesen)
- Verwandt: [ADR-0001](0001-solution-schnitt-und-test-framework.md) (Host), [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md) (Ereignisstrom)
