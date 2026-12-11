---
id: A00134
name: Klassen-Reiter der Oberfläche
code: wwwroot/einrichten-klassen
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
  - Dokumentation/Wireframes/D0008.dc.html
  - Dokumentation/Wireframes/D0004.dc.html
verwandt:
  - A00030
  - A00084
  - A00128
  - A00133
domaene: []
---

# Klassen-Reiter der Oberfläche

## Verantwortung

Der Reiter „Klassen“ unter „Einrichten“ (D0008) lässt einen Administrator wählen, woher die Klassen seines Boards kommen, und pflegt die eigene Liste; offene Sichten laden bei jedem Klassenweckruf das Board neu.

## Schnittstellen

- eingehend: Adresse des Reiters neben „Allgemein“ und „Spalten“ (bisher deaktiviert), erreichbar für Administrator und Superadmin
- ausgehend: `PUT …/klassenquelle`, `POST|PUT|DELETE …/klassen…` ([A00133](A00133-boardklassen.md)); Liste und `klassenquelle` aus dem Boardlesen ([A00028](A00028-board-ansehen.md)); Weckruf `klassen.quelle-gesetzt | klasse.*` aus dem Strom ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) lädt Sicht und Reiter nach
- Bedienung: Optionsgruppe der Quelle; bei „Vorgabe“ Liste nur lesend; bei „eigene“ Anlegen, Ändern (Palette, freies Hex, Kontrastmeldung), Entfernen; Rückfrage mit Folge vor „Vorgabe“ und „Keine Klassen“ aus einer nicht leeren eigenen Liste; Anzeige fremden Textes mit `textContent` ([X00013](Aspekte/X00013-darstellung-fremden-textes.md)); keine Obergrenze im Client, Meldungen zu den 409 und `recht.fehlt`; Farbfelder und Liste wie im Abschnitt „Klassen-Vorgabe“ von D0004

## Abhaengigkeiten

- [A00133](A00133-boardklassen.md), [A00128 Spalten-Seite](A00128-spalten-seite-der-oberflaeche.md) (gleiche Reiterleiste), [A00030](A00030-board-sicht-der-oberflaeche.md); Artboard D0008 „Einrichten · Klassen“ (gestalter, zuerst)

## Entscheidungen

- [ADR-0082: Klassen des Boards](../ADRs/0082-klassen-des-boards-eigene-liste-als-kopie-der-vorgabe-wahltabelle-und-zeilentabelle-beim-klassen-topic-wege-je-handlung-nur-administrator-mit-sitzung-wirksam-ist-eine-lesestelle-obergrenzen-50-je-board-und-1000-schluessel.md) — Akzeptiert, 2026-12-11 (Entscheidung 9)
