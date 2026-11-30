---
id: A00058
name: Auslieferung
code: Auslieferung
ebene: Container
eltern: A00001
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - .github/workflows/release.yml
  - Auslieferung/
verwandt:
  - A00002
  - A00007
  - A00016
domaene: []
---

# Auslieferung

## Verantwortung

Die Auslieferung macht aus einem Tag auf `main` je ein selbstständiges Programm für Windows und für Linux samt Prüfsumme an einem GitHub-Release.

## Schnittstellen

- eingehend: ein Tag `v<major>.<minor>.<patch>` auf `main`, gesetzt vom Betreiber; zusätzlich ein Probelauf per `workflow_dispatch`, der kein Release erzeugt
- ausgehend: ein GitHub-Release mit `kanbanE-<version>-win-x64.zip`, `kanbanE-<version>-linux-x64.tar.gz` und `SHA256SUMS.txt`
- ausgehend: das Programm `KanbanE.Web` (A00002), gebaut mit `-p:Version=<version>`; es nennt diese Version in `GET /api/instanz` (A00016)

## Abhaengigkeiten

- [A00059 Release-Workflow](A00059-release-workflow.md) (geplant)
- [A00060 Veröffentlichungsskript](A00060-veroeffentlichungsskript.md) (geplant)
- [A00061 Auslieferungsprüfung](A00061-auslieferungspruefung.md) (geplant)
- [A00002 kanbanE-Programm](A00002-kanbane-programm.md) — das ausgelieferte Erzeugnis
- Extern: GitHub Actions (Runner `windows-latest`, `ubuntu-latest`), `gh`, `setup-dotnet`

## Entscheidungen

- [ADR-0023: Release ausliefern](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Ist das Repository öffentlich (bestimmt die Herkunftsbescheinigung)? Soll es eine Code-Signatur geben? — beides Fragen an den Betreiber, siehe ADR-0023.

## Notizen / Quellen

Ein Container, weil die Auslieferung ein eigenes Erzeugnis hat (die zwei Archive) und einen eigenen Ablauf, den nichts im laufenden Programm kennt; sie gehört nicht zur Solution. Die Version hat genau eine Quelle, den Tag; `Directory.Build.props` bleibt der Entwicklungsstand `0.1.0`. Belege: Proben unter `gemeinsam/scratchpad/arch-11/probe/` der Factory-Ablage (Einzeldatei Linux gestartet, `version "1.2.3"`; Trimmen und Invariant-Globalisierung rot) — Einzelheiten in ADR-0023, Abschnitt „Erprobt“.
