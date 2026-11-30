---
id: A00065
name: Lizenzgenerator
code: KanbanE.Tools lizenzen
ebene: Komponente
eltern: A00020
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Tools/
  - Source/KanbanE.Tools/Lizenztexte/
verwandt:
  - A00064
domaene: []
blackbox: "Ein Unterbefehl des Werkzeugs, der Dateien liest und eine Markdown-Datei schreibt; Standardtexte liegen als Dateien daneben."
---

# Lizenzgenerator

## Verantwortung

Der Lizenzgenerator erzeugt die Datei `wwwroot/LIZENZEN.md` aus den Paketen der Programmbeschreibung, den Schriften, `LICENSE` sowie den Standardtexten, damit sie nie von Hand entsteht.

## Schnittstellen

- eingehend: `dotnet run --project Source/KanbanE.Tools -- lizenzen` schreibt die Datei; `lizenzen --pruefen` erzeugt in den Speicher und endet mit Ausgang 1, wenn die Datei abweicht (für den Menschen und den Release-Lauf, nicht fürs Gate)
- ausgehend: `Source/KanbanE.Web/wwwroot/LIZENZEN.md`
- eingehend (Dateien): `KanbanE.Web.deps.json` (Pakete), NuGet-Zwischenspeicher (`.nuspec`, `LICENSE*`, `NOTICE*`, `THIRD-PARTY-NOTICES.TXT`, Laufzeitpakete aus einer Wiederherstellung je `win-x64` und `linux-x64` mit eigenem `RestoreOutputPath`), `wwwroot/fonts/`, `LICENSE`, `Lizenztexte/` (MIT-Vorlage, Apache-2.0, die übrigen Standardtexte)
- Abbruch mit Paketnamen bei unbekanntem Lizenzausdruck oder fehlendem Text; nichts wird aus dem Netz geholt, außer was `dotnet restore` beschafft

## Abhaengigkeiten

- [A00064 Lizenzhinweise](A00064-lizenzhinweise.md) — das Erzeugnis
- Extern: .NET SDK (`dotnet restore`), NuGet-Zwischenspeicher

## Entscheidungen

- [ADR-0025: Lizenzhinweise mitliefern](../ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md) — Akzeptiert, 2026-11-30 (Entscheidungen 3 und 5)

## Offene Fragen

- Ob `RestoreOutputPath` die `obj`-Ordner des Web-Projekts unberührt lässt, ist nicht erprobt — der entwickler prüft es.

## Notizen / Quellen

Gehört nach `KanbanE.Tools` und nicht in BL oder Web, weil beide ausgeliefert werden. Der Container Werkzeuge ([A00020](A00020-werkzeuge.md)) war bisher nur ein Weiterreicher an Playwright; mit diesem Befehl hat er zwei Aufgaben. Vorbild: kanbanD ADR-0045 (Generator und Test gegen das Veralten).
