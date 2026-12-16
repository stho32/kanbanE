---
id: A00181
name: Verlauf-Ansicht der Oberfläche
code: KanbanE.Web/wwwroot/aufgabe-verlauf.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/aufgabe-verlauf.js
  - Source/KanbanE.Web/wwwroot/aufgabe-ansichten.js
verwandt:
  - A00083
  - A00084
  - A00100
  - A00180
domaene: []
---

# Verlauf-Ansicht der Oberfläche

## Verantwortung

Die Ansicht „Verlauf“ des Aufgabenfensters stellt die Spur einer Aufgabe als Liste dar, neueste zuerst, und lädt ältere Seiten auf Wunsch nach.

## Schnittstellen

- eingehend: `kanbanE.aufgabenfenster.ansicht({name: "verlauf", titel: "Verlauf", zeige})` beim Rahmen ([A00100](A00100-aufgabenfenster-der-oberflaeche.md)); ersetzt den Platzhalter `meldeLeereAnsichtAn("verlauf", …)` in `aufgabe-ansichten.js`; Reihenfolge der Ansichten und ihre Namen bestimmt `ansichten` der Leseantwort ([A00098](A00098-aufgabe-lesen.md)), Verlauf bleibt zuletzt
- ausgehend: `GET /api/aufgaben/<guid>/verlauf` ([A00180](A00180-aufgabe-verlauf.md)) beim Öffnen der Ansicht (`limit` Vorgabe, erste Seite), „Ältere laden“ mit `nach=<weiter>`; jede Lesung gehört zur Kennung der Aufgabe (spätere Antwort einer früheren Aufgabe zeichnet nichts)
- ausgehend: `Strom.beiEreignis("aufgabe.geaendert" | "aufgabe.bewegt" | "aufgabe.angelegt", …)` an [A00084](A00084-strom-anschluss-der-oberflaeche.md), nur für die offene Aufgabe und nur solange die Ansicht gewählt ist; auf eine Meldung wird die erste Seite neu gelesen, mehrere Meldungen während einer Lesung zu einer (wie das Fenster, ADR-0067); nachgeladene ältere Seiten werden verworfen
- ausgehend: Anzeige jedes Namens und Textes (Titel alt und neu, Labels, Teilaufgabentext, Verweis, Person, Instanz, Spalte, Board) nur als `textContent`; keine Renderer-Ausgabe, kein `innerHTML` ([X00013](Aspekte/X00013-darstellung-fremden-textes.md))
- Darstellung (Soll, Artboard D0011 „Verlauf“ nach Freigabe): eine geordnete Liste, je Eintrag Zeit (Ortszeit, deutsches Format, Leitplanke 5), Person („über Key von …“ nur, wenn `ueber` gesetzt), ein Satz je Art aus einer Tabelle Art → Satz (unbekannte Art: neutraler Satz mit dem Namen der Art), bei Umbenennen alt → neu, bei „nachgetragen“ der Zusatz „nachgetragen von <Person> am <Schreibzeit>“; Zustände: lädt, leer, Fehler mit „Erneut versuchen“, „Ältere laden“ (Taste, Fokus bleibt, Ansage über eine Statusregion), lange Texte umbrochen, 360 px, hell und dunkel; kein Eintrag nennt ein Board, das die Antwort nicht nannte

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md) (Eltern), [A00100 Aufgabenfenster](A00100-aufgabenfenster-der-oberflaeche.md) (Rahmen), [A00180 Aufgabe Verlauf](A00180-aufgabe-verlauf.md) (Weg), [A00084 Strom-Anschluss](A00084-strom-anschluss-der-oberflaeche.md), [X00013](Aspekte/X00013-darstellung-fremden-textes.md)

## Entscheidungen

- [ADR-0121: Verlauf der Karte](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) — Vorgeschlagen, 2026-12-16 (Festlegung 10 Live, Frage 4 Wortlaute)

## Offene Fragen

- Gestaltung und Wortlaute („Noch keine Einträge.“, „Ältere laden“, die Sätze je Art, „nachgetragen von … am …“) kommen mit dem Artboard D0011 „Verlauf“ des gestalter und der Freigabe des product-owner; bis dahin gilt Material 3 „Liste“ im Rahmen der Ansichten. Der bisherige Platzhaltersatz „Der Verlauf wird noch nicht angezeigt.“ entfällt mit dieser Karte (PO #100 Zeile 149).

## Notizen / Quellen

**Ist**: nur der Platzhalter. **Soll**: ein Modul `aufgabe-verlauf.js` mit eigener Datei für Stil; nichts außer dem Weg und dem Strom als Quellen.

Erster Test (Browser, verzögert antwortender Fake für `fetch`, ohne Datenbank-Echt für die Darstellung; danach ein Test gegen das echte Programm): Fenster öffnen, Reiter „Verlauf“ → genau ein `GET /api/aufgaben/<guid>/verlauf`, vier Einträge, der erste ist der jüngste, der Eintrag „umbenannt“ zeigt alt und neu als Text, ein Titel mit `<img src=x onerror=…>` erscheint als Text (kein Element); „Ältere laden“ bei `weiter` ≠ `null` hängt die nächste Seite an und lässt den Fokus am Knopf; zwei schnelle Wechsel #1 → #2 mit später Antwort von #1 → die Liste zeigt #2; Strommeldung `aufgabe.bewegt` der offenen Aufgabe → genau eine erneute Lesung der ersten Seite. Ersetzte Provider: `fetch`, `EventSource`. Browser-E2E nur für die Darstellung und die Tastatur (Fokus, Statusregion), die Regeln der Liste laufen als Integrationstest gegen A00180.

Betrieb: keine Konfiguration; Fehlerpfad 5xx und Netz → Meldung in der Ansicht, Kopf und andere Ansichten bleiben bedienbar (PO #100, Fehler einer Ansicht).
