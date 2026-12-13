---
id: A00123
name: Menü-Baustein der Oberfläche
code: wwwroot/menue.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/aufgabe-signale.js
  - Source/KanbanE.Web/wwwroot/board-anlegen.js
verwandt:
  - A00030
  - A00034
  - A00124
  - A00148
domaene: []
---

# Menü-Baustein der Oberfläche

## Verantwortung

Der Baustein zeigt ein Menü aus Einträgen an einem Anker und führt es nach dem WAI-ARIA-Muster „Menüknopf“ mit Tastatur, Fokusrückgabe und Schließwegen; er kennt weder Rechte noch Fachlichkeit.

## Schnittstellen

- eingehend: `menue.oeffne({ anker, eintraege: [{ id, text, kuerzel?, grund?, aktion }], beiSchliessen })`, `menue.schliesse(mitFokus)`; Auslöser sind Knopf, Rechtsklick, Menütaste, Umschalt+F10 und Langdruck (die Auslöser bauen die Aufrufer)
- ausgehend: ruft `aktion()` des gewählten, nicht deaktivierten Eintrags **nach** dem Schließen; gibt den Fokus an den Anker zurück, wenn die Folge keinen eigenen nimmt
- Vertrag der Auslöser: `aria-haspopup="menu"`, `aria-expanded`, `aria-controls`; Liste `role="menu"`, Einträge `role="menuitem"`; ↓ ↑ zyklisch, Home/End, Enter/Leertaste, Escape (Fokus zurück an den Anker), Tab schließt ohne Fokusraub, Klick daneben schließt; deaktivierte Einträge bleiben fokussierbar (`aria-disabled`, Grund sichtbar und per `aria-describedby`); Ziele mindestens 44 px; höchstens Fensterbreite minus 16 px (360 px)
- ein Menü zugleich; ein zweites Öffnen schließt das erste

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)

## Entscheidungen

- [ADR-0075](../ADRs/0075-kontextmenue-des-spaltenkopfs-ein-menue-baustein-fuer-alle-menues-ausgeblendet-nach-recht-deaktiviert-nach-zustand-spalte-archivieren-als-ein-weg-mit-erwartungszahl-rueckgaengig-per-lauf-kennung.md) — Vorgeschlagen, 2026-12-11 (Entscheidung 1)

## Offene Fragen

- `kuerzel` je Eintrag steht im Vertrag, ist in `menue.js` noch nicht umgesetzt (sichtbares `<kbd>`, zugängliche Beschreibung); die Hauptnavigation ([A00148](A00148-hauptnavigation-der-oberflaeche.md), ADR-0093) braucht es als Erste.
- Umbau von `aufgabe-signale.js` und den Popovern auf den Baustein: bewusst nicht Teil von I0058; Karte für später, wenn ein Menü Fehler zeigt, die der Baustein schon behoben hat.
- Gestalt (Abstand, Schatten, Dunkel): Artboard D0007 des gestalter.

## Notizen / Quellen

**Ist**: kein gemeinsamer Baustein; `aufgabe-signale.js` hat den Tastaturvertrag eigens, das Popover des Umschalters ist eine Combobox mit eigenem Vertrag ([A00054](A00054-board-umschalter.md)). **Soll**: dieser Baustein, zuerst von A00124 benutzt, dann von I0057 (Karte) und I0131 (Zeile).

Erster Test (Browser mit Treiber in-process, ohne Server): Anker mit drei Einträgen, einer deaktiviert → Enter am Anker öffnet, Fokus auf dem ersten bedienbaren; ↓ ↓ springt zyklisch über den deaktivierten (der fokussierbar bleibt, Enter löst nichts aus); Escape schließt, Fokus am Anker; Tab schließt; bei 360 px liegt das Menü im Fenster. Ersetzte Provider: keine (reines DOM).

Betrieb: keine Konfiguration, kein Start; Fehlerpfad: eine Ausnahme in `aktion()` schließt das Menü bereits vor dem Aufruf, der Aufrufer meldet sie.
