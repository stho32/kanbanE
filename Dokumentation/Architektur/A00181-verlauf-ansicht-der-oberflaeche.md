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
- Darstellung (Soll, Artboard D0011 „Verlauf“ nach Freigabe; Wortlaute bindend nach PO 2026-12-16, `AI-Team/po-entscheidungen.md` Zeilen 579–585): eine geordnete Liste („Verlauf“ als Name für Hilfstechnik, kein eigener Titel), je Eintrag Person (Kürzel und Name, stillgelegt gekennzeichnet; „<Person> · über Key von <Eigentümer>“ nur bei `ueber`), Zeit „TT.MM.JJJJ, HH:MM Uhr“ (Ortszeit, `<time>` mit Versatz, Leitplanke 5) und **der Satz der Art** aus einer Tabelle Art → Satz (Person nicht im Satz wiederholt; Titel ≤ 200 Zeichen mit „…“; leerer Wert „keine“; bei Änderungen „alt → neu“, Zugänglichkeitsname „von … zu …“); der Satz je Art laut PO-Zeile, darunter „Aufgabe angelegt.“, „Titel geändert: „<alt>“ → „<neu>““, „Beschreibung geändert (<n> Zeichen).“ bzw. „Beschreibung entfernt.“ (nie der Text), **„Auf einem anderen Board bewegt.“** für `aufgabe.bewegt-anonym` (ohne Board, Spalte, Richtung; kein Sondermerkmal außer dem Satz), „Teilaufgabe „<Text>“ als Aufgabe #<n> ausgegliedert.“ (die Nummer und der Verweis nur, wenn die Antwort `neueAufgabeId` trägt; sonst „Teilaufgabe „<Text>“ ausgegliedert.“), „Aus einer Teilaufgabe ausgegliedert.“, „Aufgabe archiviert.“, „Aus dem Archiv zurückgeholt.“, **unbekannte Art: „Aufgabe geändert.“ (nie der Name der Art)**; „nachgetragen“ als Marke neben dem fachlichen Zeitpunkt mit „Geschrieben am <TT.MM.JJJJ, HH:MM Uhr>“ (wie Kommentare; **nicht** „nachgetragen von <Person> am …“, die Person steht in der Zeile); Zustände: „Verlauf lädt …“, „Noch keine Einträge.“, Fehler „Der Verlauf konnte nicht geladen werden.“ mit „Erneut versuchen“ (`role="alert"`, nur im Bereich der Ansicht), „Ältere laden“ (nur bei `weiter`, Fokus bleibt am Knopf; Statusregion „Ältere Einträge laden …“, danach „<n> ältere Einträge geladen.“, bei 1 „1 älterer Eintrag geladen.“; Fehler „Ältere Einträge konnten nicht geladen werden.“ mit „Erneut versuchen“, die bisherigen Einträge bleiben), Livelesung ohne Ansage und ohne Fokusbewegung, lange Texte umbrochen, 360 px, hell und dunkel; kein Eintrag nennt ein Board, das die Antwort nicht nannte; Kommentare und Fortschritt erscheinen nicht (eigene Ansicht, ADR-0067)

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md) (Eltern), [A00100 Aufgabenfenster](A00100-aufgabenfenster-der-oberflaeche.md) (Rahmen), [A00180 Aufgabe Verlauf](A00180-aufgabe-verlauf.md) (Weg), [A00084 Strom-Anschluss](A00084-strom-anschluss-der-oberflaeche.md), [X00013](Aspekte/X00013-darstellung-fremden-textes.md)

## Entscheidungen

- [ADR-0121: Verlauf der Karte](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) — Akzeptiert, 2026-12-16 (Festlegung 10 Live; Wortlaute vom PO bindend, Frage 4)

## Offene Fragen

- Die Wortlaute sind entschieden (PO 2026-12-16); offen ist nur die Gestaltung: das Artboard D0011 „Verlauf“ des gestalter und die Freigabe des product-owner; bis dahin gilt Material 3 „Liste“ im Rahmen der Ansichten. Der bisherige Platzhaltersatz „Der Verlauf wird noch nicht angezeigt.“ entfällt mit dieser Karte (PO #100 Zeile 149).

## Notizen / Quellen

**Ist**: nur der Platzhalter. **Soll**: ein Modul `aufgabe-verlauf.js` mit eigener Datei für Stil; nichts außer dem Weg und dem Strom als Quellen.

Erster Test (Browser, verzögert antwortender Fake für `fetch`, ohne Datenbank-Echt für die Darstellung; danach ein Test gegen das echte Programm): Fenster öffnen, Reiter „Verlauf“ → genau ein `GET /api/aufgaben/<guid>/verlauf`, vier Einträge, der erste ist der jüngste, der Eintrag „umbenannt“ zeigt alt und neu als Text, ein Titel mit `<img src=x onerror=…>` erscheint als Text (kein Element); „Ältere laden“ bei `weiter` ≠ `null` hängt die nächste Seite an und lässt den Fokus am Knopf; zwei schnelle Wechsel #1 → #2 mit später Antwort von #1 → die Liste zeigt #2; Strommeldung `aufgabe.bewegt` der offenen Aufgabe → genau eine erneute Lesung der ersten Seite. Ersetzte Provider: `fetch`, `EventSource`. Browser-E2E nur für die Darstellung und die Tastatur (Fokus, Statusregion), die Regeln der Liste laufen als Integrationstest gegen A00180.

Betrieb: keine Konfiguration; Fehlerpfad 5xx und Netz → Meldung in der Ansicht, Kopf und andere Ansichten bleiben bedienbar (PO #100, Fehler einer Ansicht).
