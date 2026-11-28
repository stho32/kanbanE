---
id: A00026
name: Ereignisse
code: KanbanE.BL/Ereignisse
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Ereignisse/
verwandt:
  - A00024
  - A00015
domaene: []
---

# Ereignisse

## Verantwortung

Das Topic Ereignisse hält jedes Ereignis einer schreibenden Aktion in der Transaktion unveränderlich fest, bevor es nach dem Commit im Strom erscheint; die Historientabellen schreibt kein anderes Topic.

## Schnittstellen

- eingehend: `Anhaengen(tx, ereignis)` aus jeder schreibenden Integration (heute `Boards`, später `Aufgaben`, `Zeiten`, …); das Ereignis trägt `Art`, Bezug (Board, Aufgabe), `Zeitpunkt` (fachlich, bei Nachtrag früher), Benutzer und die Werte der Änderung
- ausgehend: `dbo.BoardEreignis` (mit I0049), später `dbo.AufgabeEreignis` und `dbo.Spaltenwechsel` über [A00005 Datenzugriff](A00005-datenzugriff.md); `SEQUENCE dbo.EreignisNr` als gemeinsame Ordnung
- ausgehend: `IEreignisverteiler.Melden(ereignis)` — von der Integration **nach** dem Commit gerufen; die Schnittstelle gehört hierher, die Umsetzung kommt mit I0070 in den Host ([A00003](A00003-host-und-api.md)), bis dahin ein Verteiler, der nichts tut
- Lesen für Verlauf und Berichte: `Verlauf` und `Wechsel` (I0043, I0113) mit dem Sichtbarkeitsfilter von [A00015 Rechte](A00015-rechte.md)

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)
- [A00015 Rechte](A00015-rechte.md) (geplant; für Sichtbarkeit beim Lesen)

## Entscheidungen

- [ADR-0014: Historie — anhängende Ereignistabellen neben dem Zustand](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) — Akzeptiert, 2026-11-28
- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0049; Spalten von `AufgabeEreignis` und `Spaltenwechsel` legt die erste Aufgabenkarte fest.

## Notizen / Quellen

Nur anhängend: `INSTEAD OF UPDATE, DELETE`-Trigger mit `THROW`, in der Migration als `EXEC(N'CREATE TRIGGER …')` (kein `GO`). Der Trigger fängt `TRUNCATE` nicht (Probe) — zweite Linie ist ein Anwendungs-Login ohne `db_owner` (Empfehlung an den Betrieb). Eine Bewegung ist eine Zeile in `Spaltenwechsel`, kein zweites Aufgabenereignis. Bezugs-Ids ohne Fremdschlüssel, damit Ereignisse gelöschte Boards und Aufgaben überleben. Zustand trägt Audit-Spalten, ist aber nicht Quelle der Berichte.

Erster Test: Integrationstest gegen SQL Server: `Anhaengen(board.angelegt)` in einer Transaktion → eine Zeile; dieselbe Transaktion zurückgerollt → keine; `UPDATE` und `DELETE` → Fehler 50001; aufzeichnender Verteiler sieht die Zeile bereits beim Aufruf. Ersetzte Provider: Uhr, Verteiler.
