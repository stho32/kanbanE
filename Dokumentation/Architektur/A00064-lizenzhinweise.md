---
id: A00064
name: Lizenzhinweise
code: KanbanE.Web/wwwroot/LIZENZEN.md
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/LIZENZEN.md
  - Source/KanbanE.Web/wwwroot/index.html
  - Source/KanbanE.Web/Start/Webanwendung.cs
verwandt:
  - A00065
  - A00066
  - A00058
domaene: []
blackbox: "Eine erzeugte Markdown-Datei als eingebettete Ressource, zwei Zeilen Inhaltstyp im Host und ein Link in der Fußzeile; nichts davon ist weiter zu zerlegen."
---

# Lizenzhinweise

## Verantwortung

Die Lizenzhinweise legen in der ausgelieferten Anwendung die Lizenz jedes enthaltenen Teils mit vollem Text offen, ohne Anmeldung.

## Schnittstellen

- eingehend: `GET /LIZENZEN.md` ohne Cookie, in jedem Zustand der Einrichtung; Antwort 200, `Content-Type: text/plain; charset=utf-8` (`.md` und `.txt` über einen `ContentTypeProvider` der `StaticFileOptions`); `/fonts/LICENSE-OFL.txt` ebenso
- eingehend: ein Link „Lizenzen“ in einer Fußzeile von `index.html` (neuer Tab), sichtbar auf Einrichtung, Anmeldung und Board
- ausgehend: nichts — die Datei ist ein Erzeugnis von [A00065 Lizenzgenerator](A00065-lizenzgenerator.md) und wird wie jede Datei von `wwwroot/` eingebettet ([A00006](A00006-eingebettete-oberflaeche.md))
- ausgehend (nach I0011): eine Kopie als `LIZENZEN.md` im Paket neben `LICENSE` ([A00060](A00060-veroeffentlichungsskript.md))

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md) — Ablage und Auslieferung
- [A00065 Lizenzgenerator](A00065-lizenzgenerator.md) — erzeugt die Datei (geplant)
- [A00066 Lizenzprüfung](A00066-lizenzpruefung.md) — prüft Vollständigkeit und Antwort (geplant)

## Entscheidungen

- [ADR-0025: Lizenzhinweise mitliefern](../ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Reichen die wörtlich wiedergegebenen Microsoft-Bedingungen der SNI-Bibliothek? — Frage an den Betreiber, siehe ADR-0025.
- Aussehen und Stellung der Fußzeile — Frage an den gestalter, bevor gebaut wird.

## Notizen / Quellen

Die Datei bleibt `wwwroot/LIZENZEN.md`, wird aber nicht mehr von Hand geschrieben. Aufbau: Kopf mit `LICENSE`, Schriften, übernommene Gestaltung, Pakete (Name, Version, Ausdruck, Urheber), Lizenztexte (je Text einmal ganz), Laufzeit (`THIRD-PARTY-NOTICES.TXT` beider Laufzeitpakete, beide Plattformen). Die Liste ist eine Obermenge über Windows und Linux. Heute (ce363de) antwortet `/LIZENZEN.md` mit `text/markdown` ohne Zeichensatz; Chrome und Firefox zeigen deshalb zerstörte Umlaute. Die Notiz der WBS, die Datei liefere die Startseite, ist durch die Probe widerlegt.
