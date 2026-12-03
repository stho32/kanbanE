---
id: A00094
name: Personen lesen
code: KanbanE.BL/Personen/PersonenLesen
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Personen/
  - Source/KanbanE.Web/Personen/
verwandt:
  - A00102
  - A00052
  - A00090
  - A00095
  - A00003
domaene:
  - D00018
  - D00040
  - D00041
---

# Personen lesen

## Verantwortung

Die Integrationen `PersonenLesen` und `Personensuche` geben jedem angemeldeten Aufrufer das Verzeichnis der Personen heraus (Liste seitenweise, Suche für die Auswahl) und entscheiden Form der Abfrage, Grenzen und Antwortfelder; sie schreiben nichts.

## Schnittstellen

- eingehend: `GET /api/personen?q=&art=&seite=&proSeite=` → `PersonenLesen.AusfuehrenAsync(form, ct)` → `Gelesen(seite) | Ungueltig(grund)`; 200 `{eintraege: [{kuerzel, name, art, mitBenutzer}], seite, proSeite, gesamt}`, 400 `lesen.suche-ungueltig | lesen.art-ungueltig | lesen.seite-ungueltig | lesen.pro-seite-ungueltig`; Reihenfolge 401, 400, **kein 403** ([ADR-0044](../ADRs/0044-personen-im-browser-liste-und-suche-fuer-jeden-angemeldeten-als-zwei-wege-im-topic-personen-maske-plus-person-auf-der-seite-personen.md))
- eingehend: `GET /api/personen-suche?q=` → `Personensuche.AusfuehrenAsync(q, ct)` → `Treffer(treffer, mehr) | Ungueltig`; 200 `{treffer: [{kuerzel, name, art, mitBenutzer}], mehr}` (`mitBenutzer` additiv seit ADR-0044, Berichtigung 2026-12-05; nie Anmeldename), höchstens 20, `q` Pflicht (1–64), nie "alle"; Sitzung oder Key
- ausgehend: `PersonenRepository` ([A00052](A00052-personen.md)): Lesefrage seitenweise mit Zählung, Lesefrage der Suche (`TOP 21`), je eine Abfrage; Merkmal `mitBenutzer` in beiden über `LEFT JOIN dbo.Benutzer` (Suche: ein Index-Seek je Treffer über `UQ_Benutzer_Person`) (nur Lesen, mit `GeloeschtAm IS NULL` ab I0021)
- ausgehend: `Kuerzelregel` und Suchtextregel (rein; LIKE-Zeichen maskieren)

## Abhaengigkeiten

- [A00052 Personen](A00052-personen.md), [A00005 Datenzugriff](A00005-datenzugriff.md); Anmeldepflicht des Hosts (401)
- kein Aufruf in `Benutzer`; `Benutzerverwaltung` ([A00092](A00092-benutzerverwaltung.md), Zweig `karte/188`) ruft diese Wege nicht

## Entscheidungen

- [ADR-0053: Leseform der Abfrageparameter — neutrales Topic `Abfragen`, Suchtext nach der Einzeilerregel, Zahlen ohne führende Null, Zyklenprobe transitiv](../ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md) — Akzeptiert, 2026-12-03
- [ADR-0044: Personen im Browser](../ADRs/0044-personen-im-browser-liste-und-suche-fuer-jeden-angemeldeten-als-zwei-wege-im-topic-personen-maske-plus-person-auf-der-seite-personen.md) — Akzeptiert, 2026-12-01

## Offene Fragen

- Merkmal "mit Benutzer" in der Liste für jeden Angemeldeten — Empfehlung ja (ADR-0044, Frage 1).
- Name ohne Format- und Bidi-Zeichen — Empfehlung ja, als eigene Anforderung (ADR-0044, Frage 4).

## Notizen / Quellen

Datenhoheit: `dbo.Person` schreibt und liest allein das Topic `Personen`; `dbo.Benutzer` wird hier nur gelesen (ein Merkmal), nie geschrieben. Erweiterung: I0134 ergänzt `zustand` und den Parameter `zustand` und den Filter "nicht stillgelegt" in der Suche; I0135 bekommt einen **eigenen** Weg (Rechtefilter), nicht diesen. Erster Test (Einheit): Leseform (`q` getrimmt, 64/65 Einheiten, Steuerzeichen, `art` `human`/`agent` gültig, `Human`/leer ungültig, `seite` 0/-1/abc/1001 ungültig, `proSeite` 0/101 ungültig, Vorgaben 1 und 40) und Suchtextregel (leer ungültig, `%` maskiert); Integration gegen SQL Server: Bestand 45 Personen, `proSeite` 40 → 40 und 5, Suche `TOP 21` über 300 und 1000 Personen mit Zähler der gelesenen Zeilen, Person `suche` findet sich über `/api/personen-suche`; Akzeptanz: Nicht-Superadmin liest (200), ohne Sitzung 401, Felder genau, Markenwort nie im Protokoll.
