---
id: A00118
name: Board-Eintrag der Oberfläche
code: wwwroot/board-eintrag.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/board-wechsel.js
  - Source/KanbanE.Web/wwwroot/nummernkreise.js
  - Source/KanbanE.Web/wwwroot/personen-anmeldung.js
  - Source/KanbanE.Web/wwwroot/aufgabe-felder.js
verwandt:
  - A00054
  - A00053
  - A00109
  - A00112
domaene: []
---

# Board-Eintrag der Oberfläche

## Verantwortung

Der gemeinsame Anzeigebaustein für ein Board in einer Liste (Titel, bei Bedarf die Adresse als Nebenzeile) und die Regel, wann die Adresse erscheint. Seit I0083 dürfen zwei Boards denselben Titel tragen ([A00112](A00112-board-umbenennen.md)); die Adresse (Slug) ist dann das Einzige, was sie unterscheidet.

## Schnittstellen

- eingehend: eine Liste von `{ slug, titel }` (Antworten von `GET /api/boards`, Nummernkreisliste, Löschantwort `verwaisteBoards`, `boards` der Aufgabe) — alle liefern den Slug schon, kein Vertrag ändert sich
- ausgehend (rein, ohne DOM): `markiereGleichnamige(eintraege)` → je Eintrag `true`, wenn mindestens ein anderer Eintrag **derselben Liste** denselben Vergleichsschlüssel trägt
- ausgehend (DOM): `baue(eintrag, { mitAdresse })` → Titel in `bdi` (nur `textContent`), Adresse in `code` mit vorangestelltem, nur für Hilfstechnik sichtbarem „Adresse“; die Aufrufer bleiben Besitzer von Liste, `role`, `id`, Fokus und Auswahl

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)
- [A00101 Fremdtext](A00101-fremdtext.md): Titel bleibt Text, nie Markup

## Entscheidungen

Keine ADR (Modellnotiz): die Wahl ist eine Oberflächenregel ohne Schemaänderung, Vertragsänderung oder Rechtsfolge und billig rückbaubar. Wird die Gleichheit auf den Server verlegt (Variante C unten), wird daraus ADR-0070.

## Offene Fragen

- Nebenzeile **immer** oder **nur bei Gleichheit**: Empfehlung nur bei Gleichheit (Frage 1 an den product-owner).
- Aufgabenfenster und „Boards ohne Administrator“: im Umfang (Empfehlung ja, Frage 2).
- Zeilenhöhe im Umschalter-Popover bei zweizeiligen Einträgen (`5,5 × Zeile` Höchsthöhe): Artboard des gestalter.

## Notizen / Quellen

**Bestand der Listen (geprüft in `main` cd79a52b, `karte/85` für das Archiv):**

| Liste | Datei | Slug in der Antwort | heute |
|---|---|---|---|
| Umschalter-Popover „Zuletzt benutzt“ / „Suchtreffer“ (D0007) | `board-wechsel.js` `bildeOption` | ja (`Boardeintrag`/`Boardtreffer`) | nur Titel — **Lücke** |
| Nummernkreise: Boards eines Kreises | `nummernkreise.js` `baueBoards` | ja | Titel und Adresse immer, in einer Zeile — erfüllt |
| Nummernkreise: Trefferliste im Zuordnungsdialog | `nummernkreise.js` `zeigeTreffer` | ja | Titel und Adresse immer — erfüllt |
| Boards ohne Administrator (Löschen einer Person, Statuszeile) | `personen-anmeldung.js` `verwaistesBoardsatz`, `personen.js` | ja (`VerwaistesBoard`) | nur Titel im Satz — **Lücke** |
| Aufgabenfenster: „andere Boards“ der Aufgabe mit Spalte | `aufgabe-felder.js` (~Zeile 701) | ja (`board.slug`) | nur Titel — **Lücke** |
| Archivseite (`karte/85`, D0010-Folge) | `archiv.js` | ja | Titel und Adresse immer in zwei Zeilen — erfüllt, kein Handlungsbedarf |
| Kontomenü | `index.html` `#kontomenue` | — | enthält **keine** Boardliste (nur Passwort, Benutzer, Einstellungen, Keys, Anzeige, Abmelden) — nicht betroffen |
| Board duplizieren (#84) | `board-duplizieren.js` | — | ein einzelnes Vorlage-Board, keine Liste; die Meldung „schon ein Board unter der Adresse“ nennt die Adresse bereits |
| Ausgliedern-Ziel | `aufgabe-teilaufgaben.js` | — | kein Auswahlfeld: das Board kommt aus der Fensteradresse; keine Liste |
| Rechte, Allgemein, Kopfzeile | `board-rechte.js`, `board-allgemein.js`, `board-anlegen.js` | — | je ein einzelnes Board mit Adresse in der URL; keine Liste |

Bestand der Bausteine: **kein gemeinsamer Baustein**; jede Maske baut ihren Eintrag selbst (`textContent = titel`, `append(titel, " ", code(slug))`). Fünf Stellen, drei verschiedene Zeichnungen.

**Entscheidung 1 — wann die Adresse erscheint.** Varianten: (A) immer wie Archiv und Nummernkreise — einfach, stabil beim Nachladen; Schwäche: im Umschalter halbiert die zweite Zeile die Zahl der sichtbaren Zeilen (D0007: 5,5 Zeilen) und stört den schnellen Wechsel. (B) nur bei Gleichheit innerhalb der sichtbaren Liste, Client — entspricht Karte und Artboard D0008 („in derselben sichtbaren Liste“); Schwäche: der gleichnamige Zwilling kann auf einer nicht geladenen Seite stehen, dann fehlt die Nebenzeile, bis er geladen ist (die Zeile wächst beim Nachladen). (C) Server liefert ein Feld `titelDoppelt`; Schwäche: vier Antworten ändern sich, die Gleichheit hinge an der Sichtbarkeit je Anfrage (Auskunft über Unsichtbares, [ADR-0021](../ADRs/0021-board-wechseln-suche-ueber-sichtbare-boards-quelle-der-sichtbarkeit-und-combobox.md) Entscheidung 1), und liefe doch an Seitengrenzen auseinander. **Gewählt: B**; Nummernkreise und Archiv bleiben bei „immer“ (Verwaltungslisten, Adresse dort Teil der Identität). Frage 1 hält die Wahl dem PO offen.

**Entscheidung 2 — Gleichheit.** Vergleichsschlüssel = Titel nach `normalize("NFKC")`, Leerraumfolgen zu einem Leerzeichen, `toLocaleLowerCase("de")`. Grund: der Server vergleicht ordinal und getrimmt (`BoardUmbenennen`), lässt also „Bau“ und „bau“ als zwei Titel zu; für den Menschen sind sie verwechselbar. Falsch-Positiv kostet nur eine überflüssige Nebenzeile, Falsch-Negativ die Verwechslung — also großzügig vergleichen. Nicht abgedeckt: verwechselbare Schriftzeichen (Homoglyphen); die Adresse bleibt in der Suche (Titel oder Adresse) auffindbar.

**Gleichheit nur über sichtbare Listen.** Die Prüfung läuft im Client über genau die Einträge, die die Liste zeigt; ein unsichtbares Board kann nie eine Nebenzeile auslösen (kein Auskunftskanal). Nach „Weitere Boards“ wird die Markierung über die ganze geladene Liste neu gerechnet.

**Sortierung, Fokus, Tastatur.** Keine Änderung: die Reihenfolge kommt vom Server (Anfang, Titel, `Id`; „zuletzt“ nach Nutzung), die Nebenzeile ändert weder `id` noch `aria-activedescendant`, Pfeile und Enter. `scrolleOptionInDieListe` misst über `getBoundingClientRect` und trägt ungleich hohe Zeilen; nur die feste Höchsthöhe `5,5 × Zeile` ist neu zu prüfen.

**Zugänglichkeit.** Der Name einer Option ergibt sich aus ihrem Inhalt: „Bau, Adresse entwicklung“ (das Wort „Adresse“ als nur für Hilfstechnik sichtbarer Text in der Nebenzeile; kein `aria-label`, das den Inhalt überschreibt). Die Nebenzeile trägt nicht die Farbe als einziges Merkmal (Schrift kleiner, `code`, Kontrast 4,5:1 in beiden Themen). Die Liste kündigt die Zusätze nicht zusätzlich in der Statusregion an.

**Fremdtext.** Titel nur über `textContent` in `bdi`; die Adresse läuft zuvor durch dieselbe Slug-Prüfung wie bisher (`^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$`), sonst keine Nebenzeile.

**Live.** Keine neue Pflicht: die Listen werden beim Öffnen gelesen; ein Umbenennen durch Dritte ändert eine offene Liste erst beim nächsten Lesen (so schon heute).

Erster Test (Einheit, ohne Browser, `markiereGleichnamige` rein): `[{slug:"entwicklung",titel:"Bau"},{slug:"personal",titel:"bau "},{slug:"test",titel:"Test"}]` → `[true,true,false]`; ein Eintrag allein → `false`; leere Liste → leere Antwort. Danach Browser (Umschalter, verzögert antwortender Fake): zwei Boards „Bau“ → beide Optionen zeigen `entwicklung` bzw. `personal`; Reihenfolge, `aria-activedescendant` und Enter unverändert; Titel `<img src=x onerror=…>` erscheint als Text. Ersetzte Provider: Server-Fake, keine Uhr.

Betrieb: keine Konfiguration, kein Server, keine Migration; Fehlerpfad: ein Eintrag ohne gültigen Slug bekommt keine Nebenzeile, die Liste bleibt.
