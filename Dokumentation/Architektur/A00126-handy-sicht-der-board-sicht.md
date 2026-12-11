---
id: A00126
name: Handy-Sicht der Board-Sicht
code: wwwroot/spalten-waehler.js
ebene: Komponente
eltern: A00030
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/board-sicht.css
  - Source/KanbanE.Web/wwwroot/board-sicht.js
  - Source/KanbanE.Web/wwwroot/karte-ziehen.js
  - Source/KanbanE.Web/wwwroot/anmeldung.css
  - Source/KanbanE.Web/wwwroot/board-anlegen.css
  - Source/KanbanE.AcceptanceTests/Testfaelle/Boards/KopfzeileSchmalImBrowserTests.cs
verwandt:
  - A00057
  - A00123
  - A00124
domaene: []
---

# Handy-Sicht der Board-Sicht

## Verantwortung

Unter 600 px Breite zeigt dieselbe Oberfläche je Bildschirm eine Spalte in einer einrastenden Reihe, bietet einen Spaltenwähler, hält die Kopfzeile in ihrem Breitenbudget und sichert mit einem Wächter, dass die Seite nicht quer scrollt und jedes Bedienziel mindestens 44 × 44 px misst; sie ist kein zweiter Modus und kennt keinen Serverteil.

## Schnittstellen

- eingehend (CSS, Schwelle `width < 600px`): `#bahnen` mit `scroll-snap-type:x mandatory`, `overscroll-behavior-x:contain`; `.bahn{flex:0 0 100%;scroll-snap-align:start}`; Schalter „zuklappen“ (I0060) und Streifen entfallen (`display:none`); Seite füllt die Resthöhe (`100dvh`), `.karten` bleibt der senkrechte Scrollbereich
- eingehend (Baustein): `kanbanE.spaltenWaehler.bindeSicht(bahnenDomElement, wählerDomElement, ansageDomElement)` → hält „aktive Spalte“ als Ableitung aus der Reihe (rastende Bahn nach `scrollend` mit Zeitgeber-Fallback); `waehle(spalteId)` scrollt (ohne `smooth` bei `prefers-reduced-motion`); `vorige()`, `naechste()`; Wählerknopf öffnet `menue.oeffne` ([A00123](A00123-menue-baustein.md)) mit je Spalte Name und Kartenzahl, Eintrag der aktiven Spalte mit `aktuell`
- Gestalt des Wählers: `div[role=group][aria-label="Spalten"]` aus „Vorige Spalte“, Wählerknopf (`aria-haspopup="menu"`, zugänglicher Name „In Arbeit, 2 von 4, 3 Karten“), „Nächste Spalte“; je Ziel ≥ 44 px, Pfeile am Ende `aria-disabled`; Ansage `role=status` bei Wechsel der aktiven Spalte, nicht bei Zwischenständen
- ausgehend: `karte-ziehen.js` setzt für die Dauer eines Zuges eine Klasse an `#bahnen` (`scroll-snap-type:none`) und nimmt sie am Zugende zurück; der Randscroll (`scrollLeft`) bleibt der Weg in andere Spalten ([A00057](A00057-karte-ziehen.md))
- Kopfzeile: Budget 320 px = Marke ≈ 80 + Umschalter ≥ 1 Ziel + n Kopfziele × 48; nur bei gemessenem Überlauf (B1165, nach Verdichten B1166) unter 600 px „Einrichten“ und „Rechte“ als Einträge des Kontomenüs (die Kopf-Links dann nur ab 600 px sichtbar, nie doppelt im Tab-Weg), sonst alles in der Kopfzeile; **weicht von PO #206 ab** (dort „Rechte“ und „Info“ sichtbar, kein Menü), PO-Entscheidung 2026-12-11 Z. 419; „Info“ bleibt im Kopf
- Wächter (Test, nicht Produktivcode): `HandySicht` im Treiber der Akzeptanztests — Seite, Allowlist quer scrollender Behälter (`#bahnen`, Fremdtext-Hüllen), nichts abgeschnitten (Ellipsis nur mit anderem Weg zum Volltext), Ziele ≥ 44 × 44 über alles Fokussierbare plus `:where`-Verzeichnis aus `kd-base.css`, Mittelpunkt trifft sich selbst, Erreichbarkeit je Spalte per Tipp, Pfeil und Tastatur; Mutanten je Regel

## Abhaengigkeiten

- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md), [A00057 Karte ziehen](A00057-karte-ziehen.md), [A00123 Menü-Baustein](A00123-menue-baustein.md) (Erweiterung: Eintrag `aktuell`), [A00124 Spaltenkopf-Menü](A00124-spaltenkopf-menue.md) (Kopf der Bahn bleibt: Name, „+“, Menüknopf je ≥ 44 px)
- **I0050** (Board ansehen, grün); mit I0060 (A00125 Spaltenlage, `karte/60`): auf dem Handy wird die gespeicherte Lage weder gelesen noch geändert, Streifen entfallen
- Gestalt (Wähler, Boardtitel, Kopfzeile bei 320 und 360 px, Zustände): Artboard D0007 des gestalter, bevor gebaut wird

## Entscheidungen

- [ADR-0077](../ADRs/0077-board-auf-dem-handy-unter-600-px-eine-spalte-je-bildschirm-in-einer-einrastenden-reihe-mit-spaltenwaehler-dieselbe-oberflaeche-per-css-kopfzeile-nach-dem-budget-pruefung-als-allquantor-ueber-alle-bedienziele.md) — Akzeptiert, 2026-12-11; die fünf Fragen sind am 2026-12-11 nach Empfehlung entschieden (`AI-Team/po-entscheidungen.md` Z. 416–421): Lesart „quer“ = Seite, Wähler-Menü ◀ ▶, Spalte nicht merken, Kopfzeile bedingt, Kartenmenü-Knopf gehört zu I0057

## Offene Fragen

- Ursache der 360 px der Board-Kopfzeile bei 320 px: gerechnet ≈ 366 px für einen Board-Administrator (Marke, Umschalter, „Einrichten“, „Rechte“, „Info“, Konto), nicht gemessen — erste Probe des Baus.
- Randscroll mit `scroll-snap` auf Touch: Probe vor Vertrauen (ADR-0077 Entscheidung 4).
- Konflikt Lang-Druck: Kartenmenü (I0057, Wireframe) gegen Ziehen (I0062) — gehört I0057.

## Notizen / Quellen

**Ist** (`main` 0ecdf802): `.bahnen{overflow-x:auto}`, `.bahn{flex:0 0 272px}`, bei 320 px 1,2 Bahnen sichtbar, kein Wähler; Zielgrößen über `--kd-ziel` (48 px bei grobem Zeiger) und `:where(...)` in `kd-base.css`, Menü ≥ 44 px; Kopfzeile verdichtet (PO #206), Test `KopfzeileSchmalImBrowserTests` tastet Umschalter, Rechte, Info, Konto für drei Rollen ab, nicht „Einrichten“; kein Test über alle Ziele. **Soll**: Wähler, Reihe mit Einrasten, Budget, Wächter.

Erster Test (Browser, Touch, 320 und 360 px, hell und dunkel): Board mit vier Spalten (eine mit 60 Karten, Titel aus 200 Zeichen ohne Leerzeichen, Klasse, Signale), Rolle Administrator mit allen Kopfzielen. Erwartet: Seite scrollt nicht quer; kein Element scrollt quer außer `#bahnen`; jedes Ziel der aktiven Spalte, des Wählers und der Kopfzeile ≥ 44 × 44 px und trifft sich selbst; für jede Spalte nach Tipp auf Wählerknopf und Eintrag, nach ◀ ▶ und per Tastatur: Spalte aktiv, Kopf im Bild, Ansage. Heute rot (Kopfzeile des Administrators, Bahn 272 px). Mutanten: Ziel 40 px, Bahn `min-width:340px`, zusätzlicher Kopfeintrag, `overflow-x:auto` an Fremdelement, Überzug über „+“ → je rot. Ersetzt: nichts (reiner Browsertest gegen das echte Programm).

Betrieb: keine Konfiguration, kein Start, keine Gesundheitsprüfung; Fehlerpfad: kein `scrollend` oder gesperrte Reihe → Zeitgeber leitet die aktive Spalte aus `scrollLeft` ab, Wähler bleibt bedienbar; kein Speicher, kein Server.
