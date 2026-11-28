---
id: A00015
name: Rechte
code: KanbanE.Kern/Rechte
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Kern/Rechte/
verwandt: []
domaene: []
---

# Rechte

## Verantwortung

Die Komponente Rechte entscheidet an genau einer Stelle, ob ein Benutzer oder Agent ein Board sehen oder ändern darf.

## Schnittstellen

- eingehend: `Darf(benutzer, board, recht)`, `SichtbareBoards(benutzer)`, `Zusatzregeln(agent)` aus den Integrationen des Kerns
- eingehend: Benutzer, Person aus `X-KanbanE-Wer` und Key von der Systemgrenze ([A00003](A00003-host-und-api.md))
- ausgehend: Sichtbarkeitsfilter für Abfragen an [A00005 Datenzugriff](A00005-datenzugriff.md); Rechteauskunft für `GET /api/wer` und die Oberfläche
- ausgehend: Ereignisse des Verteilers werden mit derselben Prüfung gefiltert ([ADR-0007](../ADRs/0007-rechtepruefung-und-ereignisstrom.md))

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Anmeldeform und Sitzung sind noch nicht entschieden (I0014), siehe [X00003](Aspekte/X00003-authentifizierung-und-sitzung.md).

## Notizen / Quellen

Rechte: eingeladen (sehen), bearbeiten, Administrator, Superadmin; Key erbt die Rechte seines Benutzers; Agenten zusätzlich WIP-Grenze, Menschen-Spalten, gesperrte Board-Einstellungen, `X-KanbanE-Wer` nur auf eigene Person. Reihenfolge der Abweisungen: 401 vor 403 vor 409. Durchsetzung als Makro-Regel: Architekturtest (kein SQL außerhalb des Datenzugriffs), Test je Route mit Board-Bezug auf den Sichtbarkeitshelfer, Review-Punkt bei neuen Routen.
