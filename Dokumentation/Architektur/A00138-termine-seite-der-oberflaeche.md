---
id: A00138
name: Termine-Seite der Oberfläche
code: wwwroot/einrichten-termine
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
  - Dokumentation/Wireframes/D0008.dc.html
  - Dokumentation/Auftrag/Wireframes/BoardEinrichten.html
  - Dokumentation/Auftrag/Wireframes/Bericht.html
verwandt:
  - A00030
  - A00084
  - A00128
  - A00137
domaene: []
---

# Termine-Seite der Oberfläche

## Verantwortung

Die Seite „Termine“ unter „Einrichten“ (D0008) lässt einen Administrator die Termine seines Boards anlegen, ändern und entfernen und zeigt die Linie vorab; die Tabelle `termin-linie.js` (Wort → Strichmuster und Breite) ist der eine Ort, den später „Wie lange noch“ (I0145) für das Zeichnen teilt; offene Sichten laden bei jedem Termin-Weckruf neu.

## Schnittstellen

- eingehend: Adresse der Seite neben „Allgemein“, „Spalten“, „Klassen“ und „Anwendungen“, erreichbar für Administrator und Superadmin
- ausgehend: `GET|POST /api/boards/{slug}/termine`, `PUT|DELETE …/termine/{id}` ([A00137](A00137-board-termine.md)); Weckruf `board.termin-*` aus dem Strom ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) lädt die Liste nach
- Bedienung: Liste nach Datum (Name als Text, Datum `TT.MM.JJJJ`, Farbfeld mit Farbname, Linienprobe, Stärkewort), Formular (Name, Datum, Farbe aus 16 Namen, Linie, Stärke, Vorschau), Zustand nach jedem Senden aus der Antwort (nicht optimistisch), `termin.veraltet` lädt neu und sagt es; Name nur über `textContent` ([X00013](Aspekte/X00013-darstellung-fremden-textes.md)); die Farbe wird nie als freier Wert gesetzt, sondern als Token über den Palettennamen; Farbe nie als einziges Unterscheidungsmerkmal (Farbname, Linienart)

## Abhaengigkeiten

- [A00137](A00137-board-termine.md), [A00128 Spalten-Seite](A00128-spalten-seite-der-oberflaeche.md) (gleiche Leiste), [A00030](A00030-board-sicht-der-oberflaeche.md); Artboard D0008 „Einrichten · Termine“ (gestalter, zuerst; Freigabe product-owner)

## Entscheidungen

- [ADR-0084: Termine des Boards](../ADRs/0084-termine-des-boards-tabelle-je-termin-mit-id-ein-weg-je-handlung-nur-administrator-mit-sitzung-eigener-lese-weg-farbe-aus-der-palette-obergrenze-20-version-gegen-verlorene-aenderung.md) — Akzeptiert, 2026-12-12 (Entscheidung 8)

## Offene Fragen

- Das Diagramm „Wie lange noch“ (D0016, I0143/I0145) hat noch kein Artboard und keine Seite; die Linientabelle muss vor ihm stehen oder mit ihm entstehen — I0145 liest sie, definiert sie nicht neu.
