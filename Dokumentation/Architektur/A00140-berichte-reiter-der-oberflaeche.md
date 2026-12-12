---
id: A00140
name: Berichte-Reiter der Oberfläche
code: wwwroot/einrichten-berichte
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
  - A00139
domaene: []
---

# Berichte-Reiter der Oberfläche

## Verantwortung

Der Reiter „Berichte“ unter „Einrichten“ (D0008) lässt einen Administrator „Rechnen ab“ und „Erledigt heißt“ seines Boards setzen und zurücksetzen und nennt, was gilt (bei „Erledigt heißt“ ohne Wahl die Abschlussspalte mit Namen); offene Sichten laden bei jedem Weckruf `board.berichtsbasis-geaendert` neu.

## Schnittstellen

- eingehend: Adresse des Reiters neben „Allgemein“, „Spalten“, „Klassen“, „Anwendungen“ und „Termine“, erreichbar für Administrator und Superadmin
- ausgehend: `GET …/berichtsbasis`, `PUT …/rechnen-ab`, `PUT …/erledigt-heisst` ([A00139](A00139-board-berichtsbasis.md)); Spalten für die Auswahl aus dem Boardlesen ([A00028](A00028-board-ansehen.md)); Weckruf aus dem Strom ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) lädt nach
- Bedienung: Datumsfeld (`TT.MM.JJJJ`, Tastaturweg, leer = von Anfang an), Auswahl der aktiven Spalten in Reihenfolge, erste Option „Abschlussspalte (folgt der letzten Spalte)“; je Feld „Speichern“ und „Zurücksetzen“; Zustand nach jedem Senden aus der Antwort (nicht optimistisch); Hinweis bei einem Datum in der Zukunft; Spaltennamen nur über `textContent` ([X00013](Aspekte/X00013-darstellung-fremden-textes.md)); Datumsbereich und Format wie auf dem Server (Regel in zwei Sprachen, Grenzwerte beider Seiten proben)

## Abhaengigkeiten

- [A00139](A00139-board-berichtsbasis.md), [A00128 Spalten-Seite](A00128-spalten-seite-der-oberflaeche.md) (gleiche Leiste), [A00030](A00030-board-sicht-der-oberflaeche.md); Artboard D0008 „Einrichten · Berichte“ (gestalter, zuerst; Freigabe product-owner)

## Entscheidungen

- [ADR-0085: „Rechnen ab“ und „Erledigt heißt“](../ADRs/0085-rechnen-ab-und-erledigt-heisst-eine-zeile-je-board-zwei-wege-je-einstellung-verweis-per-spalten-id-mit-register-null-folgt-der-abschlussspalte-eine-lesestelle-fuer-alle-berichte.md) — Akzeptiert, 2026-12-12 (Entscheidung 8)

## Offene Fragen

- Der Reiter ist die Heimat der künftigen Fever-Einstellungen (I0081); ob der Berichtsfilter (I0137) hier oder in der Berichtsleiste liegt, entscheidet I0137.
- Der Hinweis der Spalten-Seite beim Wechsel der Abschlussspalte (A00128) soll sagen, ob „Erledigt heißt“ ihr folgt (Sollte).
