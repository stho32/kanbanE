---
id: A00148
name: Hauptnavigation der Oberfläche
code: wwwroot/navigation.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/index.html
  - Source/KanbanE.Web/wwwroot/tasten.js
  - Source/KanbanE.Web/wwwroot/menue.js
verwandt:
  - A00030
  - A00034
  - A00054
  - A00123
  - A00132
  - A00149
domaene: []
---

# Hauptnavigation der Oberfläche

## Verantwortung

Der Baustein hält die Liste der Ziele, die die Oberfläche anbietet, und baut daraus Kopfnavigation, Menü „Mehr“ und die g-Folgen; angeboten wird nur, was gebaut ist und dem Kontext erlaubt scheint.

## Schnittstellen

- eingehend: `registriereZiel({ id, text, kuerzel, hash | oeffne, rang, sichtbar(kontext) })` von den Modulen der Seiten (jede Seite meldet ihr Ziel selbst an; ein Ziel ohne gebaute Seite wird nie angemeldet); `setzeBoard({ slug, recht })` von der Board-Sicht ([A00030](A00030-board-sicht-der-oberflaeche.md)); `aktiviere()` und `sperre()` von der Anmeldung (Sitzung, Passwortpflicht, Abmeldung); `angebotene(kontext)` rein, für Menü und Tests (die Kürzelhilfe [A00149](A00149-kuerzelhilfe-der-oberflaeche.md) liest die Liste des Registers, nicht diese)
- ausgehend: Einträge im Tastenregister ([A00034](A00034-tastenregister.md), Ort `*`, Folgen wie `g p`); Menü über [A00123](A00123-menue-baustein.md); Kopfzeile in `index.html` (Board, Mehr ▾; unter 600 px ein Knopf „≡“)
- Anzeigeregel, kein Schutz: der Server antwortet 403/404 ([X00002](Aspekte/X00002-benutzerrechte.md)); die Navigation liest das Recht aus `board.recht` und `GET /api/wer`

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)
- [A00034 Tastenregister der Oberfläche](A00034-tastenregister.md)
- [A00123 Menü-Baustein der Oberfläche](A00123-menue-baustein.md)

## Entscheidungen

- [ADR-0093: Hauptnavigation und Seitenkürzel](../ADRs/0093-hauptnavigation-und-seitenkuerzel-seiten-melden-ihr-ziel-selbst-an-nur-gebautes-und-erlaubtes-wird-angeboten-menue-mehr-und-g-folgen-aus-einer-liste-folgezustand-und-seitenweiter-ort-im-tastenregister-rechte-nur-als-anzeige.md) — Akzeptiert, 2026-12-14

## Offene Fragen

- Zuschnitt des Fertig-Kriteriums von I0161: heute haben vier von dreizehn Zielen eine Seite (`b`, `g b`, `g p`, `g e`); Empfehlung: Mechanismus und gebaute Ziele jetzt, jede Seiten-Interaction bringt ihr Kürzel mit (Frage an product-owner und planer).
- Vorliebe „Tastenkürzel an/aus“ nach WCAG 2.1.4 (Level A) — Empfehlung: ja, eigene Interaction in D0018 (Frage an product-owner, nicht blockierend).
- Gestalt: Artboard D0018 „Hauptnavigation“ fehlt (Menü offen, „≡“ bei 360 px, Folgemarke); Wortlaute sind bis zur Freigabe Vorschläge.

## Notizen / Quellen

**Ist** (`main` 3e037113): Platzhalter `signale-hauptnavigation` mit drei `<span>`, nur auf der Seite der Instanzeinstellungen sichtbar; „Benutzer“ im Kontomenü und „Einrichten“ als Kopflink sind Behelfe, die dieser Baustein ins Menü „Mehr“ verlegt (genau ein Eintrag je Ziel). **Soll**: dieser Baustein.

Angebotene Ziele heute: `b` Board-Umschalter, `g b` Alle Boards (`#/boards`), `g p` Benutzer (`#/benutzer`), `g e` Einrichten (`#/board/<slug>/allgemein`, Administrator des bekannten Boards). Später mit ihren Seiten: `g a` Aufgaben (I0128), `g s` (I0138), `g z` (I0140), `g v` (I0141), `g d` (I0142), `g w` (I0143), `g f` (I0146), `g u` (I0148), `g o` Portfolio (I0154).

Barrierefreiheit: `aria-keyshortcuts` nur für Einzeltasten (`b`); ein Leerzeichen trennt dort Alternativen, `"g p"` wäre „g oder p“. Folgen stehen als sichtbares `<kbd>` und im zugänglichen Namen; der Folgezustand zeigt eine Marke ohne Live-Region.

Erster Test (Modul im Browser, ohne Programm, `Tastenprobe`): Einträge `g p` und `g b` im Ort `*`; `g`,`p` löst aus; `g`, 1600 ms, `p` nichts; `g`,`x`,`p` nichts; `g` im Eingabefeld nichts; bei offenem Menü nichts. Zweiter Test: `angebotene(kontext)` je Rolle gegen die Soll-Liste, jedes Ziel geöffnet.

Betrieb: keine Konfiguration, kein Start; Fehlerpfad: Konsole `navigation.ziel-fehlgeschlagen <id>`, das Ziel gilt als nicht angeboten. Keine Eingabe, kein neuer Weg: keine Angriffsmatrix nötig.
