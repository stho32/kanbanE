---
id: A00125
name: Spaltenlage der Oberfläche
code: wwwroot/spaltenlage.js
ebene: Komponente
eltern: A00030
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/board-sicht.js
  - Source/KanbanE.Web/wwwroot/info-lage.js
  - Source/KanbanE.Web/wwwroot/karte-ziehen.js
verwandt:
  - A00057
  - A00082
  - A00107
  - A00124
domaene: []
---

# Spaltenlage der Oberfläche

## Verantwortung

Der Baustein merkt je Gerät und Board, welche Spalten der Betrachter zugeklappt hat, und die Board-Sicht zeichnet eine zugeklappte Spalte als Streifen mit gedrehtem Namen und der Zahl der Karten; es ist Betrachterzustand, kein Fachereignis und nichts, was der Server kennt.

## Schnittstellen

- eingehend (Sicht): `kanbanE.spaltenlage.lade(slug, spaltenIds)` → Menge der zugeklappten Spalten-Ids (nur Ids, die das Board zeigt); `setze(slug, spalteId, zu)` → schreibt; beide ohne Ausnahme über die Grenze
- Speicher: `localStorage["kanbanE.spalten." + slug]` = `{ "zu": [Spalten-Id, …] }`; Länge ≤ 2048 vor `JSON.parse`, höchstens 100 Ids, ganze positive Zahlen; Müll, gesperrter oder voller Speicher → alle offen; `storage`-Ereignis anderer Tabs zeichnet nach (Sollte)
- ausgehend (Sicht): `baueBahn` baut je Id aus der Menge den Streifen — `section.bahn[data-spalte]` mit `h2` und einem `<button>` (`aria-expanded="false"`, Name „Spalte „Name“, n Karten“, Breite `var(--kd-ziel)`, `writing-mode: vertical-rl`), ohne Kartenliste, ohne „+“ und Menü; aufgeklappt trägt der Kopf denselben Schalter mit `aria-expanded="true"`; Fokus bleibt nach dem Umschalten am Schalter derselben Spalte (`merkeFokusInDerBahn`/`stelleFokusWiederHer`)
- Live und Ziehen: Lesungen laufen unverändert (Zahl im Streifen aktuell, keine Ansage); `listeAmPunkt` liefert für den Streifen `null` — kein Ablageziel; eine Karte in zugeklappter Spalte (Adresse, Anlage) setzt den Fokus auf den Schalter, die Spalte klappt nie von selbst auf

## Abhaengigkeiten

- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md), [A00057 Karte ziehen](A00057-karte-ziehen.md) (Streifen ist kein Ziel), [A00124 Spaltenkopf-Menü](A00124-spaltenkopf-menue.md) (kein Eintrag dort, Eingeladene sehen kein Menü)
- Gestalt: Artboard D0007 „Spalte zugeklappt“ (gestalter), Handy-Layout I0073

## Entscheidungen

- [ADR-0076](../ADRs/0076-spalte-zusammenklappen-betrachterzustand-je-geraet-und-board-nach-spalten-id-im-browserspeicher-hinter-einer-zugriffsstelle-ein-schalter-im-spaltenkopf-der-streifen-ist-der-aufklapper-kein-ablageziel.md) — Akzeptiert, 2026-12-11

## Offene Fragen

- Drei Fragen an den PO mit Empfehlung in ADR-0076 (je Gerät, Streifen als Ablageziel, Aufklappen bei neuer Karte).
- Gestalt von Streifen, Schalter und Handy-Darstellung: Artboard des gestalter, bevor gebaut wird.

## Notizen / Quellen

**Ist** (`main` f6ba751d): Spaltenkopf mit Name, Zahl, „+“ und Menüknopf, kein Zuklappen; Betrachterzustand je Gerät nur als `kanbanE.info.<slug>` (`info-lage.js`) und `kanbanE.teilaufgaben.ausgeblendet`. **Soll**: Baustein `spaltenlage.js` nach dem Muster `info-lage.js`; keine Migration, kein Server-Weg, keine Angriffsmatrix.

Erster Test (Browser-Einheit): leerer, kaputter, zu langer Speicher, Nicht-Zahlen, fremde Id, 101 Einträge → alle offen; Schreiben und Lesen rundum; zwei Boards getrennt. Zweiter (Browser, Akzeptanz): „Erledigt“ mit 7 Karten zuklappen → Streifen mit „7“ und `aria-expanded=false`, Neuladen → zu, Aufklappen → 7 Karten, Fokus am Schalter. Mutanten: Schlüssel ohne Slug (zweites Board teilt die Lage) → rot; Name statt Id (Umbenennen verliert) → rot.

Betrieb: keine Konfiguration, kein Start, keine Gesundheitsprüfung; Fehlerpfad Speicher gesperrt → Lage gilt nur für die offene Sicht, kein Hinweis.
