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
  - A00148
  - A00149
domaene: []
---

# Tastenregister der Oberfläche

## Verantwortung

Das Register hält die Tastenkürzel der Oberfläche an einem Ort, entscheidet an einer Stelle, wann ein Kürzel gilt, und kann sie je Ort auflisten.

## Schnittstellen

- eingehend: `registriere({ort, kombination, text, aktion})` von den Modulen der Oberfläche; `setzeOrt(ort)` vom Router ([A00030](A00030-board-sicht-der-oberflaeche.md)); `oeffneFenster(ort)` und `schliesseFenster()` von Fenstern, die über das Register laufen (heute [A00033](A00033-neue-aufgabe-dialog.md); der Aufrufer ruft `schliesseFenster` nur, wenn sein Fenster wirklich zu ist); `liste(ort)` für Navigation und Wächter; `geltende()` für die Kürzelhilfe ([A00149](A00149-kuerzelhilfe-der-oberflaeche.md), Soll)
- ausgehend: ein `keydown`-Hörer am Dokument; reine Funktion `kombinationAus(ereignis)` → `"n"`, `"Strg+Enter"`, `"Umschalt+Strg+Enter"`

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)

## Entscheidungen

- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0093: Hauptnavigation und Seitenkürzel](../ADRs/0093-hauptnavigation-und-seitenkuerzel-seiten-melden-ihr-ziel-selbst-an-nur-gebautes-und-erlaubtes-wird-angeboten-menue-mehr-und-g-folgen-aus-einer-liste-folgezustand-und-seitenweiter-ort-im-tastenregister-rechte-nur-als-anzeige.md) — Akzeptiert, 2026-12-14 (Folge und Ort `*`)
- [ADR-0094: Kürzelhilfe](../ADRs/0094-kuerzelhilfe-eigener-baustein-liest-die-liste-des-tastenregisters-fensterstapel-und-hilfe-in-jedem-register-fenster-zugang-auch-ohne-taste-fensterkuerzel-melden-die-abschnitte-an.md) — Akzeptiert, 2026-12-14 (Fensterstapel, `geltende()`, `auchImFenster`, Ortstitel)
- [ADR-0096: Tastenkürzel ein- und ausschalten](../ADRs/0096-tastenkuerzel-ein-und-ausschalten-spalte-je-benutzer-wirkung-im-register-aus-der-kombination-abgeleitet-patch-mit-mehreren-typisierten-feldern-schalter-in-anzeige-und-kuerzelhilfe.md) — Akzeptiert, 2026-12-14 (Soll: Zeichenkürzel und Schalter, siehe Notizen)

## Offene Fragen

- Keine neue; Frage 1 und 2 der ADR-0096 (Hilfe bei „aus“, Fokus beim Öffnen) gehen an den product-owner, nicht blockierend.
- ~~Folgen aus mehreren Tasten (`g b`) bringt D0018~~ — entschieden in [ADR-0093](../ADRs/0093-hauptnavigation-und-seitenkuerzel-seiten-melden-ihr-ziel-selbst-an-nur-gebautes-und-erlaubtes-wird-angeboten-menue-mehr-und-g-folgen-aus-einer-liste-folgezustand-und-seitenweiter-ort-im-tastenregister-rechte-nur-als-anzeige.md): Folgezustand und Ort `*` (Soll, siehe Notizen); die Einträge ändern sich nicht.

## Notizen / Quellen

**Soll (I0161, ADR-0093)**: (a) Ort `"*"` — Einträge gelten an jedem Seitenort, nie bei offenem Fenster oder fremdem Menü; `liste(ort)` hängt sie an, wenn `ort` der geltende Seitenort ist. (b) Folge — `kombination` mit Leerzeichen (`"g p"`), Folgezustand 1500 ms, die zweite Taste löst aus oder verwirft; reine Umschalttasten verwerfen nicht, `Escape` verwirft ohne `preventDefault`; die Schutzregeln gelten für beide Tasten. `registriere` weist ab: gleiche Kombination in `*` und im Seitenort, Einzeltaste als Präfix einer Folge, Folge länger als zwei Tasten. Einzige Nutzerin der Folgen ist [A00148](A00148-hauptnavigation-der-oberflaeche.md).

**Soll (I0162, ADR-0094)**: (a) Fensterstapel statt Einzelwert — `oeffneFenster(ort, titel?)` legt auf, `schliesseFenster(ort)` nimmt genau diesen Ort heraus, geltend ist der oberste; die Aufrufer ändern sich nicht. (b) Eintragsflag `auchImFenster` (nur `?`): gilt zusätzlich bei offenem Register-Fenster, nie bei fremdem Menü oder Dialog. (c) `geltende()` → `null` bei fremdem Fenster, sonst `{ ort, titel, eintraege }` mit Gruppen `hier` und `ueberall`, nach `angeboten()` gefiltert; `setzeOrt(ort, titel?)` nimmt den Anzeigenamen vom Modul des Orts. `liste(ort)` bleibt unverändert.

**Soll (I0254, ADR-0096)**: (a) `registriere` leitet je Eintrag einmal `zeichen` ab: ein Teil der `kombination` ohne `Strg+`/`Alt+`/Meta mit genau einem Zeichen als Taste (`b`, `?`, `g` in `g p`); benannte Tasten (`Escape`, `Enter`, `Pfeil…`, `Home`) und Strg-Kombinationen sind keine Zeichenkürzel; ein unbekannter Modifikator wird abgewiesen. (b) `setzeZeichenkuerzel(an)` (Vorgabe an, gesetzt von `vorlieben.js`) — bei „aus“ verwirft `verarbeiteTaste` jeden Eintrag mit `zeichen` **vor** dem Folgenstart (`g` startet keine Folge, keine Marke), `findeEintrag` ebenso; Umlegen verwirft eine laufende Folge. (c) `geltende()` liefert je Zeile `ausgeschaltet` (Zeichenkürzel bei „aus“); `liste(ort)` bleibt. (d) `registrierte()` nur für den Abtasttest. Grenze bleibt: kein Modul hängt `keydown` ans Dokument; Aspekt [X00016](Aspekte/X00016-ein-zeichen-kuerzel.md).

Schutzregeln, einmal: nichts auslösen, wenn der Fokus in einem Eingabefeld, einer Auswahl oder einem editierbaren Bereich liegt und die Kombination weder Strg noch Alt trägt; `event.repeat` ignorieren; bei offenem Fenster gelten nur die Einträge des Fensters; Meta zählt wie Strg. Die Grenze der Module: ein Modul ruft nie `addEventListener('keydown')` selbst.

Erster Test (Einheit, ohne Browser): `kombinationAus` für `{key:'Enter', ctrlKey:true}`, mit `shiftKey`, mit `metaKey`, `repeat`; ein Ereignis aus einem `<input>` löst `n` nicht aus, `Strg+Enter` im selben Feld schon; zwei Einträge mit derselben Kombination im selben Ort werden beim Registrieren abgewiesen.

Betrieb: keine Konfiguration; Fehlerpfad: eine Aktion, die wirft, wird mit Kürzel und Ort in die Konsole protokolliert, das Register bleibt aktiv.
