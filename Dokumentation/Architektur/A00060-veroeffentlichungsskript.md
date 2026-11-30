---
id: A00060
name: Veröffentlichungsskript
code: Auslieferung/veroeffentlichen.sh
ebene: Komponente
eltern: A00058
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Auslieferung/veroeffentlichen.sh
  - Auslieferung/kanbanE.beispiel.json
  - Auslieferung/LIESMICH.md
verwandt:
  - A00016
  - A00017
domaene: []
blackbox: "Ein Skript, das einen Tag prüft und `dotnet publish` mit festen Schaltern aufruft; die Entscheidungen stehen in ADR-0023."
---

# Veröffentlichungsskript

## Verantwortung

Das Veröffentlichungsskript macht aus einem Tag und einer Plattform das fertige Paket, auf dem Runner und auf dem Entwicklungsrechner gleich.

## Schnittstellen

- eingehend: `Auslieferung/veroeffentlichen.sh <rid> <tag> <ziel>` mit `rid` `win-x64` oder `linux-x64`; ein Tag, der nicht `^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$` trifft, beendet das Skript mit Fehler, bevor etwas gebaut wird
- ausgehend: `dotnet publish Source/KanbanE.Web -c Release -r <rid> --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=<x.y.z>` (kein Trimmen, keine Kompression); in `<ziel>` der Ordner `kanbanE-<x.y.z>-<rid>/` mit `kanbanE` bzw. `kanbanE.exe`, `kanbanE.beispiel.json`, `LIESMICH.md`, `LICENSE` und das Archiv (`tar.gz` unter Linux; unter Windows bildet der Workflow die `zip` mit `Compress-Archive`)

## Abhaengigkeiten

- [A00002 kanbanE-Programm](A00002-kanbane-programm.md) — was gebaut wird
- [A00017 Konfiguration](A00017-konfiguration.md) — die Beispielkonfiguration muss dem Schema des `KonfigurationLeser` folgen
- Extern: .NET-SDK 10, `bash` (auf Windows-Runnern Git Bash)

## Entscheidungen

- [ADR-0023: Release ausliefern](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md) — Akzeptiert, 2026-11-30 (Entscheidungen 2, 3 und 5)

## Offene Fragen

- Keine.

## Notizen / Quellen

Die Probe-Veröffentlichung dieses Befehls lief unter Linux in 7 s (warmer Cache). Das Paket enthält nie `.pdb`, `web.config` oder `*.staticwebassets.endpoints.json`. `LIESMICH.md` nennt Voraussetzungen (Linux: `libicu` Pflicht, OpenSSL; Windows: SmartScreen-Hinweis ohne Signatur; `DOTNET_BUNDLE_EXTRACT_BASE_DIR` bei gesperrtem Temp-Ordner), den Start von Hand, das Vertrauen des Stammzertifikats und dass kanbanE kein Dienst ist.
