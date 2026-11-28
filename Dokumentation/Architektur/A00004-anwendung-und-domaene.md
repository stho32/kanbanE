---
id: A00004
name: Anwendung und Domäne
code: KanbanE.Kern
ebene: Komponente
eltern: A00002
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Kern/
verwandt: []
domaene: []
---

# Anwendung und Domäne

## Verantwortung

Der Kern trägt je Interaction genau eine Integration, die Rechte prüft, die Fachregel anwendet, den Schreibweg in genau einer Transaktion abschließt.

## Schnittstellen

- eingehend: je Endpunkt ein Interactor — Anfrage rein, Ergebnis (`Result`) raus; keine Ausnahme über die Grenze
- ausgehend: Datenzugriff über [A00005 Datenzugriff](A00005-datenzugriff.md), Rechte über [A00015 Rechte](A00015-rechte.md), Zeit und Zufall über eigene Provider
- ausgehend: nach erfolgreichem Commit ein Ereignis an den Verteiler im Host ([ADR-0007](../ADRs/0007-rechtepruefung-und-ereignisstrom.md))

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00015 Rechte](A00015-rechte.md)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — Akzeptiert, 2026-11-28
- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28
- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0001; die erste Integration (`GET /api/instanz`) braucht keine Datenbank und keine Rechte.

## Notizen / Quellen

Innen Themenordner je Fachlichkeit (`Aufgabe/`, `Board/`, `Person/`, `Bericht/` …), keine Ordner `Models/`, `Helpers/`, `Common/` (Skill `csharp-stil`, Themenordner). IOSP: Interactor = Integration (Ablauf), darunter Operationen ohne Außenkontakt. Verantwortung der ersten Karte (I0001): Instanzauskunft (Adresse, Version) — damit der Walking Skeleton einen echten Weg durch alle Schichten hat.
