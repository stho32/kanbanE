---
id: A00136
name: Anwendungen-Reiter und Kopf der Oberfläche
code: wwwroot/einrichten-anwendungen
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
  - Dokumentation/Wireframes/D0008.dc.html
  - Dokumentation/Wireframes/D0007.dc.html
  - Dokumentation/Auftrag/Wireframes/BoardEinrichten.html
verwandt:
  - A00030
  - A00084
  - A00128
  - A00135
domaene: []
---

# Anwendungen-Reiter und Kopf der Oberfläche

## Verantwortung

Der Reiter „Anwendungen“ unter „Einrichten“ (D0008) lässt einen Administrator die Anwendungen seines Boards ankreuzen; der Kopf der Board-Sicht (D0007) nennt die gebundenen Anwendungen als Chips „kd: kanbanD“; offene Sichten laden bei jedem Bindungs-Weckruf das Board neu.

## Schnittstellen

- eingehend: Adresse des Reiters „Anwendungen“ in der Reiterleiste „Einrichten“ (`board-einrichten-navigation` in `index.html`, gemeinsam mit Allgemein, Spalten, Klassen, Termine u. a.), erreichbar für Administrator und Superadmin; Kopf der Board-Sicht für jeden, der das Board sieht
- ausgehend: `GET /api/anwendungen` (Register), `anwendungen` aus dem Boardlesen ([A00028](A00028-board-ansehen.md)), `PUT|DELETE …/anwendungen/{kuerzel}` ([A00135](A00135-board-anwendungen.md)); Weckruf `board.anwendung-*` aus dem Strom ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) lädt Sicht und Reiter nach
- Bedienung: Ankreuzfeld je Register-Eintrag (Kürzel in Festschrift, Name), ein Klick ein Aufruf mit `If-Match` auf dem `stand` (`anwendung-<id>`) aus dem Register, bei `409 anwendung.ausgetauscht` Register neu laden (ADR-0083, Nachtrag), Zustand aus der Antwort, kein optimistisches Umschalten; Anzeige als `textContent`, nie als Link ([X00013](Aspekte/X00013-darstellung-fremden-textes.md)); Chips im Kopf umbrechen auf 320 px, lange Namen gekürzt mit vollem `title`, die Hülle reserviert die Zielfläche des Umschalters

## Abhaengigkeiten

- [A00135](A00135-board-anwendungen.md), [A00128 Spalten-Seite](A00128-spalten-seite-der-oberflaeche.md) (gleiche Reiterleiste), [A00030](A00030-board-sicht-der-oberflaeche.md); Artboards D0008 „Einrichten · Anwendungen“ und D0007 „Kopf mit Chips“ (gestalter, zuerst)

## Entscheidungen

- [ADR-0083: Anwendungen binden](../ADRs/0083-anwendungen-binden-bindungstabelle-je-board-und-anwendung-ueber-die-id-ein-weg-je-bindung-nur-administrator-mit-sitzung-kopf-der-sicht-nennt-kuerzel-und-name-entfernen-zaehlt-aktive-und-archivierte-boards.md) — Akzeptiert, 2026-12-12 (Entscheidung 8)
