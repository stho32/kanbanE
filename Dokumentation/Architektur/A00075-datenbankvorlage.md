---
id: A00075
name: Datenbankvorlage
code: ""
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testumgebung/
  - Source/KanbanE.BL.IntegrationTests/Testhilfen/
verwandt:
  - A00074
  - A00018
domaene: []
blackbox: "Entwurf für den Fall, dass die Migrationen die Anlegezeit über die Schwelle der ADR-0028 heben; heute nicht gebaut."
---

# Datenbankvorlage

## Verantwortung

Die Datenbankvorlage hält das einmal migrierte Schema als Sicherung bereit, aus der jeder Test seine Datenbank wiederherstellt.

## Schnittstellen

- eingehend: `[SetUpFixture]` je Testprojekt (Namensraum-Wurzel, vor dem ersten Test, ADR-0027) baut die Vorlage: Datenbank `kanbanE_Test_vorlage_<lauf>` anlegen, `MigrationenEinspielen`, `BACKUP … WITH COPY_ONLY` nach `InstanceDefaultBackupPath`, Vorlagen-Datenbank löschen; `OneTimeTearDown` löscht die Sicherung
- ausgehend: `AnlegenMigriertAsync()` → `RESTORE DATABASE … WITH MOVE` in `InstanceDefaultDataPath`; je Test eine Kopie, nie geteilt
- Wächter: Vorlagen-Journal = eingebettete Migrationen (Nummer, Name, Prüfsumme), Schemavergleich Kopie gegen echten Weg

## Abhaengigkeiten

- [A00074 Testdatenbank](A00074-testdatenbank.md)
- [A00018 Migrationen](A00018-migrationen.md)
- Extern: SQL Server `BACKUP`/`RESTORE` (Pfade gelten im Server-Dateisystem, auch im Dienst-Container der CI)

## Entscheidungen

- [ADR-0028: Testdatenbank — Pool vor dem Löschen leeren, Vorlage per Restore erst ab Schwelle, echter Weg für Migrationen und Start, Aufräumen je Lauf](../ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md) — Akzeptiert, 2026-11-30 (Entscheidungen 2–6)

## Offene Fragen

- Soll die Vorlage trotz des Messergebnisses (Restore 652 ms gegen 628 ms) jetzt gebaut werden? Empfehlung: nein, erst ab Schwelle (ADR-0028, Frage 1).

## Notizen / Quellen

Nicht gebaut, solange `anlegen + Migrationen` unter 1,2 s liegt (heute 0,63 s). Der Entwurf steht in der ADR, damit der Bau bei Erreichen der Schwelle nur noch Handwerk ist.
