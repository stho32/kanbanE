---
id: A00183
name: Aufgabenliste-Seite der Oberfläche
code: wwwroot/aufgabenliste.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Dokumentation/Auftrag/Wireframes/Aufgabenliste.html
verwandt:
  - A00148
  - A00149
  - A00151
  - A00098
  - A00101
  - A00132
domaene: []
---

# Aufgabenliste-Seite der Oberfläche

## Verantwortung

Die Seite zeigt einer angemeldeten Person die Aufgaben, die sie sehen darf, als filterbare, seitenweise Liste (Dialog D0014) mit den Reitern „Alle“, „Ohne Board“ und (mit I0111) „Archiv“, und öffnet die Aufgabe einer Zeile als Fenster; sie schreibt selbst nichts.

## Schnittstellen

- eingehend: Adresse `#/aufgaben` mit Reiter und Filtern als Teil der Adresse (`#/aufgaben?reiter=ohne-board&klasse=bug`; der Cursor steht nie darin); Ziel „Aufgaben“, Kürzel `g a`, im Menü „Mehr“ nur für Personen, die mindestens ein Board sehen oder Superadmin sind — angemeldet im **eigenen** Modul über `navigation.registriereZiel` ([A00148](A00148-hauptnavigation-der-oberflaeche.md), Zeile im Wächter B1419); Kürzel der Liste (Pfeile, `a`, `c`) in der Kürzelhilfe ([A00149](A00149-kuerzelhilfe-der-oberflaeche.md))
- ausgehend: `GET /api/aufgaben` ([A00151](A00151-aufgabenliste-lesen.md)): Reiter „Alle“ = ohne `archiv`, „Ohne Board“ = `ohneboard=ja`, „Archiv“ = `archiv=ja`; Filter `board`, `klasse`, `signal`, `zustaendige`, `label` aus der Filterleiste (Werte aus den bestehenden Lesewegen: Boards, `GET /api/klassen`, `GET /api/signale`, Personensuche; `label` als Textfeld); `gesamt=ja` einmal je Filterstand, Reiterzahlen nach der ersten Zeichnung mit je einem Aufruf `limit=1&gesamt=ja`; „Weiter“ mit `nach` aus `weiter`, „Zurück“ aus dem Keller der Cursor im Browser
- ausgehend: Aufgabenfenster ([A00098](A00098-aufgabe-lesen.md), `aufgabe-fenster.js`) unter `#/aufgaben/aufgabe/<guid>` über der Liste, für jede Zeile (eine Adresse, auch mit Boards); 404 → „Aufgabe nicht gefunden“ (derselbe Text für unbekannt und nicht sichtbar)
- Zeile: Nummer (`nummer.anzeige`, der Nummernkreis, nicht ein Board der Zeile; ohne Nummer „–“), Titel, „Boards · Spalte“ (nur sichtbare, mehrere durch Komma, ohne Board „ohne Board“; das heißt: kein nicht gelöschtes Board in `boards`, auch für eine Aufgabe, deren Boards alle gelöscht sind — ADR-0123, Nachtrag 2026-12-16), Klasse, Zuständige, Labels, Fällig; Text nur über `textContent` ([A00101](A00101-fremdtext.md)); Auswahlleiste und Zeilenmenü der Vorlage gehören I0129 bis I0131 (Anmeldepunkt `registriereZeilenaktion`, jetzt leer)
- Zustände: lädt, Liste, leer („Keine Aufgaben“; im Reiter „Ohne Board“ „Keine Aufgabe ohne Board“), Filter ohne Treffer, letzte Seite (kein „Weiter“), Fehler 5xx und Netz mit „Erneut versuchen“, 401 → Anmeldeseite, unter 600 px Karten statt Tabelle

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md), [A00151 Aufgabenliste lesen](A00151-aufgabenliste-lesen.md) (Server), [A00148 Hauptnavigation](A00148-hauptnavigation-der-oberflaeche.md), [A00098 Aufgabe lesen](A00098-aufgabe-lesen.md) (Fenster), [A00101 Fremdtext](A00101-fremdtext.md)

## Entscheidungen

- [ADR-0123: Aufgabenliste der Oberfläche](../ADRs/0123-aufgabenliste-der-oberflaeche-ein-weg-mit-reitern-als-filter-eigene-aufgaben-ohne-board-ueber-einen-zweiten-zweig-der-seitenabfrage-zahl-nur-auf-wunsch-rechtsgetrieben-reihenfolge-der-anlage-bleibt.md) — Akzeptiert, 2026-12-16 (Entscheidungen 5 bis 8)

## Offene Fragen

- Artboard fehlt: ein Artboard D0014 gibt es nicht (nur die Vorlage `Dokumentation/Auftrag/Wireframes/Aufgabenliste.html`, eine Ansicht). gestalter zeichnet D0014 (Seite mit Reitern, Filterleiste, Zeile mit mehreren Boards, Zeile ohne Nummer und ohne Board, leer, lädt, Fehler, Filter ohne Treffer, letzte Seite, Reiter „Archiv“ markiert als „kommt mit I0111“, 360 px, hell/dunkel, „Aufgabe nicht gefunden“ über der Liste; ohne die Spalte „Geändert“, ohne Auswahlleiste); Freigabe product-owner. Bis dahin sind die Wortlaute Vorschläge.
- Fragen 1 bis 3 der ADR-0123 sind beantwortet (PO #128 (1) bis (3), 2026-12-16); Kürzel in I0128: Pfeile und Enter, `a` und `c` mit I0131 (PO #128).

## Notizen / Quellen

Erster Test (Browser, verzögert antwortender Fake): `mi` (sieht „Entwicklung“, „Plattform“, „Buchhaltung“, hat eine Aufgabe ohne Board) öffnet `#/aufgaben` → Zeilen in der Anlagefolge, eine Aufgabe auf zwei Boards steht einmal mit beiden Boards, `entwicklung#12` und `NUM-1234` stehen vor dem Titel; „Weiter“ holt mit `nach`, „Zurück“ zeigt die erste Seite ohne neuen Aufruf; Reiter „Ohne Board“ → genau die eine Zeile mit „–“ und „ohne Board“; Klick → `#/aufgaben/aufgabe/<guid>`, Neuladen zeigt dasselbe; die Adresse einer Aufgabe ohne Board von `jb` → „Aufgabe nicht gefunden“; `g a` aus dem Board öffnet die Seite. Ersetzte Provider: Server (Fake mit einstellbarer Verzögerung).

Betrieb: keine Konfiguration; Fehlerpfade wie oben. Die Seite ist kein Hot Path; Browser-Tests nur für Tastatur (`g a`, Pfeile), Adresse und Fenster, alles Übrige als Integrationstest gegen den Interactor (A00151).
