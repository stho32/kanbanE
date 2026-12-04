---
id: R00082
status: Erledigt
datum: 2026-12-03
ursprung: Bug-Report
ursprungslauf: R00006
---

# R00082: Behebung von „Fokus fällt nach ‚Board anlegen‘ und Wechsel aufs neue Board auf BODY“

## Beschreibung

Wer im Board-Umschalter ein [Board](../Dokumentation/Domaenenwissen/D00001-board.md) anlegt und das Popover während der Anfrage mit Tab verlässt, landet auf dem Eintrag „Rechte“ der Kopfzeile. Trifft danach die Antwort `201` ein, wechselt die Oberfläche aufs neue Board; dabei verschwindet „Rechte“ für die Dauer des Ladens, und der Fokus fällt auf `BODY`. Er kommt auch nach dem Laden nicht zurück. Tastatur- und Bildschirmleser-Nutzer verlieren damit ihren Platz: der nächste Tab beginnt am Seitenanfang.

Reproduktion (Abnahme-Probe aus Lauf 206-entwicklertester-2, wörtlich): „Auf „Entwicklung“ als `mi` oder Superadmin ein Board absenden, den echten POST kurz halten, mit Tab das Popover verlassen und die Antwort freigeben. Erwartet: sichtbarer Tastaturfokus nach Tab, **nie `BODY`**, auch nach Laden des neuen Boards. Beobachtet: zunächst `#rechte-link` mit 2‑px‑Ring, nach `POST /api/boards → 201` und geladener Boardsicht `BODY`. Ansage und Persistenz nach Reload stimmen. Die 409-Kontrolle behielt den Fokus.“ Heute 14/14 rot, auch ohne den Fix von #206.

Derselbe Weg im Code trifft jeden Boardwechsel über die Adresse (Browser-Zurück und -Vor), während der Fokus auf „Rechte“ oder „Info“ steht (begründet aus dem Code, nicht geprobt).

Zahlt ein auf: [Vision](R00000-vision.md) — Punkt 7 „vollständig per Tastatur, barrierefrei“.

### Domänenbezug

[Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)

## User Stories

### US-1
**Nach dem Anlegen weiterarbeiten, ohne den Platz zu verlieren**

Als Mitarbeiterin `mi`, die per Tastatur und Bildschirmleser arbeitet, möchte ich nach dem Anlegen eines Boards meinen Fokus an einer bekannten Stelle der Kopfzeile finden, auch wenn ich das Popover während des Sendens schon verlassen habe, damit ich ohne Suchen auf dem neuen Board weiterarbeite.

**Szenario: Popover während des Sendens mit Tab verlassen**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“ und sieht es, die Kopfzeile zeigt „Rechte“, die Antwort auf das Anlegen wird angehalten
- **Wenn** sie im Umschalter „Planung“ anlegt, mit Tab das Popover verlässt (der Fokus steht sichtbar auf „Rechte“) und die Antwort `201` eintrifft
- **Dann** nennt der Umschalter „Planung“, die Adresse ist `#/board/planung`, „Board „Planung“ angelegt.“ wird angesagt
- **Und** der Fokus liegt auf dem Board-Umschalter, sichtbar markiert, sofort nach der Antwort, während das neue Board lädt und nachdem es geladen ist — nie auf `BODY`

**Szenario: Fokus im Kontomenü bleibt (Kontrolle)**
- **Gegeben** wie oben, aber `mi` verlässt das Popover über den Kontoknopf, das Kontomenü ist offen
- **Wenn** die Antwort `201` eintrifft
- **Dann** bleibt der Fokus im Kontomenü, wie heute

### US-2
**Zurück auf ein anderes Board mit dem Fokus in der Kopfzeile**

Als Administratorin `mi` möchte ich mit Browser-Zurück auf das vorige Board wechseln können, während mein Fokus auf „Rechte“ oder „Info“ steht, ohne dass der Fokus verloren geht.

**Szenario: Zurück mit dem Fokus auf „Rechte“**
- **Gegeben** `mi` hat erst „Entwicklung“, dann „Planung“ geöffnet, ist Administratorin von beiden und hat den Fokus per Tab auf „Rechte“ gesetzt
- **Wenn** sie Browser-Zurück wählt
- **Dann** zeigt die Oberfläche „Entwicklung“, und der Fokus liegt auf dem Board-Umschalter, nie auf `BODY`

## Ursachenanalyse

### Root Cause
- `Source/KanbanE.Web/wwwroot/board-anlegen.js:150-155` und `:188-199`: Nach `201` bei geschlossenem Popover ruft `zeigeAngelegt(board, false)` `schliessePopover(false)` — der Fokus bleibt bewusst „wo der Nutzer ihn hingesetzt hat“ (Artboard D0007, Fokusnotiz: „beim Verlassen … bleibt der Fokus am erreichten Ziel“), hier auf `#rechte-link`.
- `Source/KanbanE.Web/wwwroot/board-sicht.js:90` (`kanbanE.infoBereich.schliesse()` blendet „Info“ aus, `info-bereich.js:43-47`) und `:267` → `zeigeLaden()` → `zeigeZustand("laedt")`, Zeile 784: `rechteLinkDomElement.hidden = true`. Das ausgeblendete Element verliert den Fokus, der Browser setzt ihn auf `BODY`.
- `board-sicht.js:278-283` `merkeFokusInDerSicht()` fängt nur einen Fokus im Board-Bereich (`bereichDomElement`) auf, nicht in der Kopfzeile; `sollFokussieren` (`:285-290`) holt ihn deshalb nach dem Laden nicht zurück (`:345-347`).
- Ausgeschlossen: Rückschritt der Kopfzeile aus #206 (der Verlust tritt auch ohne den CSS-Fix auf), das Senden selbst (#223, R00080: Fokus **während** des Sendens), Fehlerausgänge (409 behält den Fokus im Feld).

### Betroffene Komponenten
- Board-Sicht (`board-sicht.js`, Wechsel des Boards), Info-Bereich (`info-bereich.js`, Ausblenden des Knopfs), Umschalter (`board-anlegen.js`, Ausgang „angelegt“)
- Browser-Tests zu R00006 (`BoardAnlegenImBrowserTests`, Treiber `Boardumschalter`)

## Lösungsvorschlag

### Langfristige Lösung
Option B (Empfehlung): Die Board-Sicht gibt beim Wechsel des Boards den Fokus selbst weiter. Steht er auf einem Element der Kopfzeile, das der Wechsel ausblendet („Rechte“, „Info“), legt sie ihn **vor** dem Ausblenden auf den Board-Umschalter (ohne Scrollen). Steht er anderswo (Kontoknopf, Kontomenü, Popover, Board-Bereich), gilt das heutige Verhalten. Ein Ort für alle Wechselwege: Anlegen, Browser-Zurück und -Vor, Adresse von Hand.

Das Fokusziel „Board-Umschalter“ ist die Empfehlung des planers und wartet auf die Entscheidung des product-owner (siehe „Offene Fragen“); bis dahin gilt sie. Ein anderes Ziel ändert nur den einen Ort und die Erwartung im Test.

### Alternative Ansätze
- Option A, lokaler Fix in `board-anlegen.js` (`zeigeAngelegt` holt den Fokus an den Umschalter, wenn er in der Kopfzeile stand): verworfen, Browser-Zurück und -Vor blieben kaputt, und die Regel stünde am falschen Ort.
- Option C, allgemeiner Fokuswächter (fällt der Fokus irgendwo auf `BODY`, setzt ein Beobachter ihn zurück): verworfen, er verdeckt Fehler, statt sie zu beheben, und fängt auch den bewussten Klick ins Leere ab.

## Test-Strategie

### Unit Test zur Bug-Reproduktion
Kein Unit-Test: Fokus und Ausblenden sind Browser-Eigenes. Reproduktion als Browser-Test mit angehaltener Antwort (Vorbild `SendeUndVerlasseDasPopoverAsync`), heute rot.

### Code-Extraktion für isoliertes Testing
Keine; die Regel ist eine Fallunterscheidung am Wechselort der Board-Sicht.

### Regressionstests
- Kreuzprodukt `Wenn_das_Popover_waehrend_der_Anfrage_verlassen_wird_…` (40 Fälle): für `(Angelegt, Tab, mi|superadmin)` erwartet es heute „Fokus **nicht** am Umschalter“ (`PruefeFokusNichtZurueckgeholtAsync`); diese Erwartung wird auf „Fokus am Umschalter, nie `BODY`“ umgestellt. Alle übrigen Fälle bleiben unverändert grün, insbesondere `(Angelegt, Kontoknopf, …)` (Fokus bleibt im Kontomenü) und `(…, Escape, …)` (Umschalter wie bisher).
- Kontrollpaar mit 2 s verzögertem Lesen des neuen Boards (`VerzoegereLesenUmAsync`): Messpunkt während des Ladens.
- Bestehende Tests zu R00013 (Wählen im Umschalter: Fokus auf dem Boardtitel) und R00072 bleiben grün.

## Akzeptanzkriterien
- [x] Der Reproduktionstest ist ohne Fix rot und mit Fix grün — Beleg: `BoardAnlegenImBrowserTests` messen in `85b7c299` statt des erwarteten Umschalters `BODY` an allen drei Messpunkten; nach dem Fix sind beide Rollen grün.
- [x] Der ursprüngliche Fehler tritt im Szenario von US-1 nicht mehr auf — Beleg: `Wenn_das_neue_Board_zwei_Sekunden_laedt_dann_bleibt_der_Fokus_ab_dem_Wechsel_sichtbar`, beide Rollen einschließlich Neuladen grün.
- [x] Keine neuen Fehler: alle Tests aller Ebenen grün — Beleg im beauftragten schlanken Worktree-Gate: Warnungsbuild, 1774 Unit-, 105 ausgewählte Akzeptanz- und 34 Testauswahl-Tests grün (226-entwickler-1); die breite Auswahl folgt im Merge-Gate.
- [x] Gegeben `mi` bzw. der Superadmin auf „Entwicklung“ legt „Planung“ an, die Antwort ist angehalten, und der Fokus wurde mit Tab aus dem Popover auf „Rechte“ gesetzt, wenn die Antwort `201` freigegeben wird, dann liegt der Fokus sofort danach, während das neue Board 2 s lädt und nachdem es geladen ist, auf dem Board-Umschalter (per Tastatur sichtbar markiert), an keinem Messpunkt auf `BODY`; Umschalter, Adresse und Ansage nennen „Planung“. (Browser-E2E: Fokus und Tastatur; Abtastung 2 Rollen × 3 Messpunkte = 6 Prüfungen; heute rot nach dem Laden, geprobt in 206-entwicklertester-2, die beiden früheren Messpunkte begründet aus dem Code) — Beleg: beide Varianten von `Wenn_das_neue_Board_zwei_Sekunden_laedt_…`; verspätete Fokusübergabe wird am ersten Messpunkt rot.
- [x] Gegeben derselbe Ablauf, aber das Popover wird über den Kontoknopf, durch Klick daneben oder mit Esc verlassen, wenn die Antwort `201` eintrifft, dann gilt das heutige Verhalten: Fokus im Kontomenü, kein zurückgeholter Fokus nach dem Klick, Fokus am Umschalter nach Esc. (Browser-E2E, im bestehenden Kreuzprodukt) — Beleg: `Wenn_das_Popover_waehrend_der_Anfrage_verlassen_wird_…` 40/40 grün, davon 38 unveränderte Fälle.
- [x] Gegeben `mi` hat erst „Entwicklung“, dann „Planung“ geöffnet, ist Administratorin beider Boards und hat den Fokus per Tab auf „Rechte“ bzw. auf „Info“ gesetzt, wenn sie Browser-Zurück wählt, dann zeigt die Oberfläche „Entwicklung“, und der Fokus liegt auf dem Board-Umschalter, nie auf `BODY`; mit dem Fokus auf dem Kontoknopf bleibt er dort. (Browser-E2E; heute rot für „Rechte“ und „Info“, begründet aus dem Code) — Beleg: `Wenn_mi_im_Boardverlauf_zurueck_und_vor_geht_dann_bleibt_der_Fokus_im_Kopf` (3/3 grün, je Zurück und Vor).

## Implementierungshinweise
- Kein Artboard nötig: nur der Fokus ändert sich, kein Zustand, keine Darstellung.
- Der Wechsel im Fokus geschieht vor dem Ausblenden (`board-sicht.js:90` und vor `zeigeLaden()`), sonst ist er für einen Augenblick auf `BODY` und der erste Messpunkt bleibt rot.
- Zusammenspiel mit #223 (R00080, B0793 ändert `board-anlegen.js:137-140` und erwartet die R00006-Tests grün): wer als zweites auf `main` kommt, gleicht die Tab-Zahl im Treiber an (mit `aria-disabled` bleiben „Anlegen“ und „Abbrechen“ während des Sendens im Tab-Weg).

## Offene Fragen
- An den product-owner: Wohin geht der Fokus, wenn das Element mit dem Fokus beim Boardwechsel verschwindet? 1. Board-Umschalter (Empfehlung: dasselbe Ziel wie nach `201` bei offenem Popover und nach Esc laut freigegebenem Artboard D0007, PO #49; bleibt bei jedem Wechsel sichtbar; ein Tab weiter erreicht „Rechte“ wieder; nennt den Namen des neuen Boards). 2. Boardtitel der Board-Sicht (wie beim Wählen eines anderen Boards im Umschalter, R00013; aber erst nach dem Laden möglich, dazwischen fehlt ein Ziel, und der Sprung führt aus der Kopfzeile in den Inhalt). 3. Erste Spalte (verworfen empfohlen: das neue Board ist leer, das Ziel ist weit vom letzten Platz entfernt, keine Entsprechung im Bestand). Bis zur Antwort gilt 1.

## Warum löst diese Anforderung das Problem? (Pflicht)
Der Fokus fällt auf `BODY`, weil die Board-Sicht ein fokussiertes Kopfzeilen-Element ausblendet, ohne den Fokus weiterzugeben → die Board-Sicht legt ihn vor dem Ausblenden auf den Board-Umschalter, der bei jedem Wechsel sichtbar bleibt → nach `201` und nach Browser-Zurück steht der Fokus an einer bekannten Stelle, der nächste Tab führt wieder zu „Rechte“, und kein Messpunkt zeigt `BODY`. Der Hebel sitzt am einzigen Ort, an dem die Elemente verschwinden; damit sind alle Wechselwege auf einmal gedeckt.

## Notizen
- Priorität: Mittel (Barrierefreiheit, Tastaturweg; kein Datenverlust)
- Betroffene Nutzer/Systeme: Tastatur- und Bildschirmleser-Nutzer, die ein Board anlegen oder per Verlauf das Board wechseln, solange sie Administrator des Boards sind („Rechte“ sichtbar) oder auf „Info“ stehen
- Workaround: Tab vom Seitenanfang aus
- Herkunft: Befundkarte #226 aus Lauf 206-entwicklertester-2 (Muss); Weiche „falsch gebaut“: das freigegebene Artboard D0007 (Teil von R00006) legt nach `201` den Fokus auf den Umschalter und lässt ihn beim Verlassen „am erreichten Ziel“ — keines von beiden ist `BODY`.
- Abgrenzung: #223 (R00080) behandelt den Fokus **während** des Sendens in 18 Masken, darunter „Board anlegen“ (Weg 14), und „nach der Antwort, wo die Anforderung der Maske ihn hinlegt“; den Fall, dass das Ziel nach dem Erfolg mit dem Boardwechsel verschwindet, deckt sie nicht.
