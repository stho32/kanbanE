---
id: A00059
name: Release-Workflow
code: .github/workflows/release.yml
ebene: Komponente
eltern: A00058
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - .github/workflows/release.yml
verwandt:
  - A00060
  - A00061
domaene: []
blackbox: "Eine YAML-Datei, die drei Jobs (prüfen, bauen, veröffentlichen) verdrahtet; die Logik steckt in A00060 und A00061."
---

# Release-Workflow

## Verantwortung

Der Release-Workflow verdrahtet Prüfung, Bau und Veröffentlichung eines Tags in der Reihenfolge, in der ein Release erst nach zwei grünen Bauten entsteht.

## Schnittstellen

- eingehend: `push` eines Tags nach dem Muster `v[0-9]+.[0-9]+.[0-9]+`; `workflow_dispatch` mit der Eingabe `version` (Probelauf)
- ausgehend: Aufruf von `Auslieferung/veroeffentlichen.sh` je Plattform (A00060), Aufruf der Akzeptanztests mit `KANBANE_PROGRAMM` (A00061), `gh release create --verify-tag`
- Berechtigungen: `contents: read` für alle Jobs, `contents: write` nur für den Job `veroeffentlichen`

## Abhaengigkeiten

- [A00060 Veröffentlichungsskript](A00060-veroeffentlichungsskript.md) (geplant)
- [A00061 Auslieferungsprüfung](A00061-auslieferungspruefung.md) (geplant)
- Extern: GitHub Actions, `actions/checkout`, `actions/setup-dotnet`, `actions/upload-artifact`, `actions/download-artifact`, `gh`, ein SQL-Server-Dienst-Container im Linux-Job

## Entscheidungen

- [ADR-0023: Release ausliefern](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md) — Akzeptiert, 2026-11-30 (Entscheidungen 1 und 4)

## Offene Fragen

- Hat der Windows-Runner eine startbare SQL-Instanz? Im ersten Probelauf nachsehen.

## Notizen / Quellen

Jobs: `pruefen` (Tag-Form, Tag-liegt-auf-`main`, Bau mit `--warnaserror`, Einheitstests), `bauen` (Matrix, `fail-fast: false`), `veroeffentlichen` (nur bei Tag, `SHA256SUMS.txt`, ein `gh release create` mit allen Dateien). Nicht lokal prüfbar außer mit `actionlint`; Gegenprobe auf GitHub ist der Probelauf. Keine fremde Aktion, damit die Lieferkette bei GitHub bleibt.
