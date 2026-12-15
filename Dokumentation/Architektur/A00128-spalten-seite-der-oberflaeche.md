---
id: A00128
name: Spalten-Seite der Oberfläche
code: wwwroot/einrichten-spalten
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
  - Dokumentation/Wireframes/D0008.dc.html
verwandt:
  - A00030
  - A00084
  - A00112
  - A00124
  - A00127
domaene: []
---

# Spalten-Seite der Oberfläche

## Verantwortung

Die Seite „Einrichten · Spalten“ (D0008) zeigt die Spalten eines Boards in ihrer Reihenfolge und löst die vier Handlungen des Servers aus; offene Sichten desselben Boards laden bei jedem Spaltenweckruf die Spaltenstruktur nach.

## Schnittstellen

- eingehend: Adresse der Seite unter „Einrichten“ (Reiter „Spalten“ neben „Allgemein“, bisher deaktiviert), erreichbar für Administrator und Superadmin; „Spalten einrichten“ im Spaltenmenü ([A00124](A00124-spaltenkopf-menue.md), I0243) führt hierher
- ausgehend: `POST/PUT/DELETE …/spalten…` ([A00127](A00127-spalten-einrichten.md)); Liste und Zahl der Karten aus dem Boardlesen ([A00028](A00028-board-ansehen.md)); Weckruf `spalte.angelegt|umbenannt|geordnet|entfernt|eingestellt` aus dem Strom ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) lädt die Liste und die Sicht des Boards nach
- Bedienung: Griffe „nach oben/unten“ je Zeile, Alt+↑/↓ am Griff mit Ansage „<Name> an Stelle n von m“ (Muster der Teilaufgaben); „Umbenennen“ und „Spalte hinzufügen“ als Eingabe mit `textContent`-Anzeige ([X00013](Aspekte/X00013-darstellung-fremden-textes.md)); „Entfernen“ mit Rückfrage; die Seite nennt die Abschlussspalte und weist darauf hin, wenn ein Ordnen oder Anlegen sie wechselt; Meldungen zu `spalte.nicht-leer` (Zahl der Karten, auch archivierte), `spalte.name-vergeben`, `spalte.zu-viele`, `spalte.letzte`, `recht.fehlt` (Seite wird zur Meldung)

## Abhaengigkeiten

- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md), [A00127 Spalten einrichten](A00127-spalten-einrichten.md), [A00084 Strom-Anschluss der Oberfläche](A00084-strom-anschluss-der-oberflaeche.md); Artboard D0008 „Einrichten · Spalten“ (gestalter, zuerst)

## Entscheidungen

- [ADR-0078: Spalten einrichten](../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-11 (Entscheidung 9)
- [ADR-0103: Spalteneinstellungen](../ADRs/0103-spalteneinstellungen-fuenf-spalten-der-spaltentabelle-ein-teilweg-je-spalte-fehlendes-feld-bleibt-null-setzt-zurueck-farbe-aus-der-palette-eigentuemer-human-gelesen-mit-dem-boardlesen-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-15

## Offene Fragen

- Artboard „Einrichten · Spalten“ fehlt (Zustände: lädt, Liste, leere Spalte entfernbar, Spalte mit Karten, Umbenennen, Name vergeben, Obergrenze, Hinweis Abschluss, sendet, Fehler 403/404/409, Live-Änderung durch Weckruf, 360 px, hell und dunkel).
- Fragen 4 und 5 an den PO in ADR-0078 (Hinweis statt Sperre beim Abschluss; Namenslänge).
- Einstellungen je Spalte (I0076, [A00158](A00158-spalteneinstellungen.md), ADR-0103 Entscheidung 9): die Seite braucht fünf Felder je Spalte (WIP-Grenze, Notiz, Farbe aus 16 Namen, Eigentümer, Datums-Trenner) und `PATCH …/spalten/{id}/einstellungen`; Artboard D0008 `#spalten` ist dafür zu ergänzen (gestalter, zuerst).

## Notizen / Quellen

Kein eigener Zustand über den Stand des Servers hinaus; Reihenfolge, Namen und Zahl kommen aus dem Lesen, jede Antwort und jeder Weckruf löst ein Nachladen aus (jüngste Lesung gewinnt). Die Obergrenze steht nicht im Client (409 `spalte.zu-viele` ist die Antwort). Erster Test (Browser, Playwright-Muster der Boardseiten): Administrator öffnet „Einrichten · Spalten“ von „Entwicklung“, sieht „Zu erledigen“, „In Arbeit“, „Erledigt“ mit Zahl der Karten; Alt+↓ am Griff von „Zu erledigen“ → Liste und offene Board-Sicht in einem zweiten Tab zeigen die neue Folge ohne Neuladen; „Erledigt“ entfernen mit Karten → Meldung mit der Zahl, Zeile bleibt; Bearbeiter sieht keinen Reiter „Spalten“ und bekommt beim direkten Aufruf die Meldung „kein Recht“.
