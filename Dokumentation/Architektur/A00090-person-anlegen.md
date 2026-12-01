---
id: A00090
name: Person anlegen
code: KanbanE.BL/Personen/PersonAnlegen
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Personen/
  - Source/KanbanE.Web/Personen/
verwandt:
  - A00052
  - A00051
  - A00003
  - A00094
  - A00095
domaene:
  - D00018
  - D00040
  - D00041
---

# Person anlegen

## Verantwortung

Die Integration `PersonAnlegen` legt auf Wunsch jedes angemeldeten Aufrufers eine Person ohne Benutzer an (Agent oder abgebildeter Mensch) und entscheidet Form der Angaben, Obergrenze und die Zuordnung einer Verletzung der Eindeutigkeit zu 409.

## Schnittstellen

- eingehend: `POST /api/personen` `{kuerzel, name, art: "human"|"agent"}` aus dem Host ([A00003](A00003-host-und-api.md)) → `201 {kuerzel, name, art}`; Reihenfolge 401, 415, 413, 400, 409, **kein 403** ([ADR-0041](../ADRs/0041-person-anlegen-eigener-weg-post-api-personen-fuer-jeden-angemeldeten-person-ohne-benutzer-fuer-agenten-und-abgebildete-menschen-kuerzel-eindeutig-ueber-die-person-obergrenze-1000.md))
- eingehend: `PersonAnlegen.AnlegenAsync(aufrufer, rohangaben, ct)` → `Angelegt | Ungueltig(code) | KuerzelVergeben | ZuViele`, keine Ausnahme über die Grenze
- ausgehend: `Kuerzelregel`, `Personenname` (rein; dieselbe Namensregel wie beim Benutzer), Abbildung `human`/`agent` ↔ `Personenart`
- ausgehend: `PersonenRepository` ([A00052](A00052-personen.md)) in einer eigenen Transaktion (Zählen mit `UPDLOCK, HOLDLOCK`, dann `LegeAnAsync`); Zeit über `TimeProvider`; kein Aufruf in `Benutzer`

## Abhaengigkeiten

- [A00052 Personen](A00052-personen.md)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- Anmeldepflicht des Hosts (401), `Jsonanfrage` (16 KiB, 413)

## Entscheidungen

- [ADR-0041: Person anlegen — eigener Weg, für jeden Angemeldeten, Person ohne Benutzer, Obergrenze 1000](../ADRs/0041-person-anlegen-eigener-weg-post-api-personen-fuer-jeden-angemeldeten-person-ohne-benutzer-fuer-agenten-und-abgebildete-menschen-kuerzel-eindeutig-ueber-die-person-obergrenze-1000.md) — Akzeptiert, 2026-12-01

## Offene Fragen

- Obergrenze 1000 Personen — Empfehlung ja (ADR-0041, Frage 1).
- Abnahme ohne Maske, Maske mit Artboard D0015 als eigene Bubble — Empfehlung ja (ADR-0041, Frage 2).
- Kürzel besetzen bleibt für jeden Angemeldeten möglich — Empfehlung ja (ADR-0041, Frage 3).

## Notizen / Quellen

Datenhoheit: nur das Topic `Personen` schreibt `dbo.Person`; zwei Einstiege (dieser und `Benutzer anlegen`), eine Kürzelregel, ein Repository. Eine Person ohne Zeile in `dbo.Benutzer` hat keinen Anmeldezugang; Leser verbinden mit `LEFT JOIN`. Erster Test (Einheit): `Personenart`-Abbildung (`human`, `agent` gültig; `Human`, `mensch`, leer, `bot` → `art.ungueltig`) und `Kuerzelregel` (`entw`, `a1b2c3d4` gültig; `Entwickler1`, `ENTW`, `en tw`, 9 Zeichen, leer, `ä` ungültig); danach `Personenname`. Integration gegen SQL Server: Anlegen Agent und Mensch ohne Benutzer, zweites Anlegen 409, `sa` und Kürzel eines Benutzers 409, Wettlauftest 20 Aufrufe je Kürzel und Obergrenze (999 vorhanden, 20 parallel → 1 Erfolg), Schlüsselnamen im Schematest. Akzeptanz (nach der zentralen Testhilfe „eingerichtete Instanz“ aus der Einrichtungssperre): Kriterium von I0133 mit einem Nicht-Superadmin, ohne Sitzung 401, Körper über 16 KiB 413 (Content-Length und chunked), Marke-im-Log-Test (nie der Name). Betrieb: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen `person.angelegt` / `person.anlegen-abgewiesen`. Die Karte öffnet eine weite Zugriffsgrenze (Prüfpunkte für den security-reviewer: Kürzel besetzen, Art nie änderbar, abgebildeter Mensch nie handelnd).
