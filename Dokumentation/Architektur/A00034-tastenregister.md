---
id: A00034
name: Tastenregister der Oberfläche
code: wwwroot/tasten
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
verwandt:
  - A00033
  - A00030
domaene: []
---

# Tastenregister der Oberfläche

## Verantwortung

Das Register hält die Tastenkürzel der Oberfläche an einem Ort, entscheidet an einer Stelle, wann ein Kürzel gilt, und kann sie je Ort auflisten.

## Schnittstellen

- eingehend: `registriere({ort, kombination, text, aktion})` von den Modulen der Oberfläche; `setzeOrt(ort)` vom Router ([A00030](A00030-board-sicht-der-oberflaeche.md)); `oeffneFenster(ort)` und `schliesseFenster()` von Fenstern, die über das Register laufen (heute [A00033](A00033-neue-aufgabe-dialog.md); der Aufrufer ruft `schliesseFenster` nur, wenn sein Fenster wirklich zu ist); `liste(ort)` für die Hilfe (`?`, D0018)
- ausgehend: ein `keydown`-Hörer am Dokument; reine Funktion `kombinationAus(ereignis)` → `"n"`, `"Strg+Enter"`, `"Umschalt+Strg+Enter"`

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)

## Entscheidungen

- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Folgen aus mehreren Tasten (`g b`) bringt D0018; das Register wird dann um einen Folgezustand erweitert, ohne die Einträge zu ändern.

## Notizen / Quellen

Schutzregeln, einmal: nichts auslösen, wenn der Fokus in einem Eingabefeld, einer Auswahl oder einem editierbaren Bereich liegt und die Kombination weder Strg noch Alt trägt; `event.repeat` ignorieren; bei offenem Fenster gelten nur die Einträge des Fensters; Meta zählt wie Strg. Die Grenze der Module: ein Modul ruft nie `addEventListener('keydown')` selbst.

Erster Test (Einheit, ohne Browser): `kombinationAus` für `{key:'Enter', ctrlKey:true}`, mit `shiftKey`, mit `metaKey`, `repeat`; ein Ereignis aus einem `<input>` löst `n` nicht aus, `Strg+Enter` im selben Feld schon; zwei Einträge mit derselben Kombination im selben Ort werden beim Registrieren abgewiesen.

Betrieb: keine Konfiguration; Fehlerpfad: eine Aktion, die wirft, wird mit Kürzel und Ort in die Konsole protokolliert, das Register bleibt aktiv.
