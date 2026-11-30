---
id: A00066
name: Lizenzprüfung
code: KanbanE.AcceptanceTests/Testfaelle/Lizenzen
ebene: Komponente
eltern: A00010
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testfaelle/Lizenzen/
  - Source/KanbanE.AcceptanceTests/Testsprache/Lizenzen/
verwandt:
  - A00064
  - A00061
  - A00013
domaene: []
blackbox: "Ein Testfall in Fachsprache mit seiner Testsprache; Treiber und Testumgebung kommen unverändert aus A00013 und A00014."
---

# Lizenzprüfung

## Verantwortung

Die Lizenzprüfung beweist mit Akzeptanztests gegen das gestartete Programm, dass die ausgelieferten Hinweise alles nennen, was im Programm steckt.

## Schnittstellen

- eingehend: `dotnet test Source/KanbanE.AcceptanceTests --filter TestCategory=Akzeptanz`; ein Teil zusätzlich mit `TestCategory=Auslieferung` ([A00061](A00061-auslieferungspruefung.md))
- ausgehend: `GET /LIZENZEN.md` ohne Cookie in den Zuständen Einrichtung offen, nach Einrichtung ohne Sitzung, mit Sitzung; Orakel `KanbanE.Web.deps.json` neben dem Programm, `wwwroot/fonts/`, `LICENSE`
- Prüfungen mit Orakel (nur `Akzeptanz`): jedes Paket (`type: package`) mit `Name Version` und Lizenztext in der Antwort; jede Schriftfamilie; OFL-Text und `LICENSE` wörtlich
- Prüfungen ohne Orakel (auch `Auslieferung`): 200, `Content-Type` mit `charset=utf-8`, die Antwort nennt „MIT License“, „SIL Open Font License“, „Apache License“ und enthält „Oberfläche“ als richtige Umlaute

## Abhaengigkeiten

- [A00064 Lizenzhinweise](A00064-lizenzhinweise.md)
- [A00010 Akzeptanztests](A00010-akzeptanztests.md)
- [A00013 Treiber](A00013-treiber.md) — Treiber der REST-API; Adressen und Statuscodes stehen nur dort

## Entscheidungen

- [ADR-0025: Lizenzhinweise mitliefern](../ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md) — Akzeptiert, 2026-11-30 (Entscheidung 4)

## Offene Fragen

- Keine.

## Notizen / Quellen

Allquantor („jedes Paket“, „jede Schrift“): über die ganze Menge, nicht an Beispielen. Mutanten: (a) ein Paket im Web-Projekt ohne Eintrag, (b) eine Schrift ohne Eintrag, (c) Antwort ohne `charset`, (d) kein `ContentTypeProvider`, (e) Datei hinter der Anmeldepflicht. Das Orakel fehlt im Einzeldatei-Programm; dort laufen nur die Prüfungen ohne Orakel.
