---
id: A00095
name: Personen-Maske der Oberfläche
code: wwwroot/personen
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/personen.js
  - Source/KanbanE.Web/wwwroot/personen.css
  - Source/KanbanE.Web/wwwroot/index.html
verwandt:
  - A00094
  - A00090
  - A00093
domaene:
  - D00018
---

# Personen-Maske der Oberfläche

## Verantwortung

Die Seite `#/personen` zeigt jedem Angemeldeten das Verzeichnis der Personen (Filter Alle, Menschen, Agenten; Suche; Seiten) und bietet "+ Person" zum Anlegen; sie enthält keine Fachregel, nur Aufrufe von `GET /api/personen` ([A00094](A00094-personen-lesen.md)) und `POST /api/personen` ([A00090](A00090-person-anlegen.md)). Die Zeitleiste (I0135) und das Stilllegen (I0134) kommen später auf dieselbe Seite.

## Schnittstellen

- eingehend: Route `#/personen` aus dem Eintrag "Personen" im Kontomenü (bis I0161 ihn ins Menü "Mehr" verlegt); Seite, Filter und Suchtext in der Adresse (Empfehlung an den PO)
- ausgehend: `GET /api/personen`, `POST /api/personen`; jedes 401 führt zur Anmeldeseite (ADR-0012)
- Zustände je Ansicht: lädt, leer (nur Filter/Suche ohne Treffer), Ladefehler, Liste; je Dialog: bereit, sendet, Feldfehler, 409 vergeben, 409 zu viele, fehlgeschlagen, erledigt (Vorlage Artboard D0015, Freigabe PO vor dem Bau)

## Abhaengigkeiten

- [A00094 Personen lesen](A00094-personen-lesen.md), [A00090 Person anlegen](A00090-person-anlegen.md), [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md), Tastenregister ([A00034](A00034-tastenregister.md))
- gemeinsame Hilfen (Seitenwähler, Dialograhmen, Fehlerabbildung, Fokus) mit der Benutzer-Maske [A00093](A00093-benutzer-maske-der-oberflaeche.md) aus einer Datei, die der zuerst Bauende anlegt

## Entscheidungen

- [ADR-0044](../ADRs/0044-personen-im-browser-liste-und-suche-fuer-jeden-angemeldeten-als-zwei-wege-im-topic-personen-maske-plus-person-auf-der-seite-personen.md) — Akzeptiert, 2026-12-01 (Abschnitt Oberfläche)

## Offene Fragen

- Eintrag im Kontomenü bis I0161 — Empfehlung ja (ADR-0044, Frage 2). Adresse mit Filter und Suchtext — Empfehlung ja (Frage 3).

## Notizen / Quellen

Fremder Text (Name, Kürzel) nur als Text (X00013). Art im Dialog als Auswahl "Mensch (ohne Anmeldung)" / "Agent" (`human`/`agent`). Fehlercodes werden auf Feldmeldungen abgebildet (`kuerzel.ungueltig`, `name.ungueltig`, `art.ungueltig`, `anfrage.ungueltig`, `person.kuerzel-vergeben` mit Satz "auch Kürzel von Benutzern und stillgelegten Personen bleiben vergeben", `person.zu-viele`); "Kürzel nicht änderbar" steht vor dem Absenden am Feld; Doppelklick auf "Anlegen" sendet einmal. Nach Erfolg Liste neu laden, Statuszeile "Person ‚Name‘ (kürzel) angelegt", Fokus auf "+ Person". Browserprobe nur für Browser-Eigenes.

Avatar (Karte #230): der Anfangsbuchstabe ist das erste sichtbare Zeichen des Namens, nicht das erste nach JavaScript-`trim()` (das kennt U+115F, U+1160, U+3164, U+FFA0, U+2800 nicht). Die Regel „sichtbar“ ruft `personen.js` (`anfangsbuchstabe`) aus der kleinen Client-Datei `fremdtext.js` (Soll, `kanbanE.fremdtext.ersterSichtbarer`), die die Füllzeichenliste einmal im Client hält und `Zeichenklasse.IstSichtbar` ([A00101](A00101-fremdtext.md)) spiegelt; ein Architekturtest in `KanbanE.BL.Tests` hält beide Listen gleich.
