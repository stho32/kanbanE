---
id: A00027
name: Herkunft
code: KanbanE.BL/Benutzer/Herkunft
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Aktiv
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Herkunft/
verwandt:
  - A00022
  - A00021
domaene: []
---

# Herkunft

## Verantwortung

Die Herkunftsregel entscheidet rein aus Methode, Schema, Host, `Origin` und `Sec-Fetch-Site`, ob eine schreibende Anfrage aus dem eigenen Ursprung kommt.

## Schnittstellen

- eingehend: `Herkunftsregel.IstZulaessig(methode, schema, host, origin, secFetchSite)` aus der Middleware `Herkunftspruefung` im Host ([A00022](A00022-einrichtungssperre-und-sitzung-im-host.md))
- ausgehend: nichts — keine Datenbank, keine Uhr, kein Zustand

## Abhaengigkeiten

- Keine.

## Entscheidungen

- [ADR-0012: Anmelden und Abmelden](../ADRs/0012-anmelden-und-abmelden.md) — Akzeptiert, 2026-11-28 (Abschnitt „Herkunftsprüfung“: jede schreibende Anfrage ohne Key; ein eigener Baustein ist hier eine Zeile dieser Entscheidung, keine eigene ADR)

## Offene Fragen

- Der Ordner liegt noch unter `Benutzer/Herkunft/` und hat daher den Code-Pfad von A00021; Umzug nach `KanbanE.BL/Herkunft/` (Namespace, Testspiegel unter `BL.Tests/Herkunft/`) ist als Vorschlag im Bericht der Karte #14 genannt. Bis dahin steht `code` auf dem heutigen Pfad.

## Notizen / Quellen

Warum ein eigener Baustein und kein Teil von [A00021 Benutzer](A00021-benutzer.md): die Regel kennt weder Benutzer noch Sitzung noch Passwort; sie gilt für jede schreibende Anfrage ohne Key, auch Einrichtung und Anmeldung, und künftig für Wege wie Schlüssel (I0028), die mit Benutzern nichts teilen. A00021 besitzt Benutzer, Passwörter und Sitzungen — eine Erweiterung um Anfrage-Herkunft hätte ein verbindendes „und“ in der Verantwortung gebracht. Der Baustein ist ein Ein-Funktions-Topic ohne eigene Integration (reine Operation); der Aufrufer ist die Middleware des Hosts, deshalb gilt der Zähltest „ein Einstiegspunkt je Topic“ hier als Ausnahme einer reinen Regel und wird nicht zur Integration aufgeblasen. Durchsetzung: `HerkunftsregelTests` (Unit, Tabelle der Fälle) und `AnmeldenUndAbmeldenTests` („Anmeldung mit fremdem Origin → 403 ohne `Set-Cookie`“).
