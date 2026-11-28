---
application: kanbanE
wbs: Dokumentation/Planung/kanbane.md
betrieb: lokal
canvas:
seed: .claude/wireframes/kanbanE.html
art: mockup
richtung: Blaugrau, eckig, dicht — IBM Plex Sans/Mono, dunkle Kopfzeile, Zeile 28 px (kd-tokens.css aus dem Host)
stand: 2026-11-28
zurueckgeholt:
---

# Wireframes — kanbanE

## Richtung

Die Richtung ist das Design-System im Repository, kein eigener Entwurf: `kd-tokens.css` und
`kd-base.css` aus `Source/KanbanE.Web/wwwroot/` (Herkunft: kanbanD-Entwurf, ADR-0003 bettet die
Oberfläche ein), Schriften IBM Plex Sans/Mono aus dem Host. Blaugrau, eckig ohne Radius, dicht —
Kopfzeile 40 px dunkel, Zeile 28 px, Zielgröße `--kd-ziel`. Für die Einrichtung ist zusätzlich die
Vorlage `Dokumentation/Auftrag/Wireframes/ErsterStart.html` die Vorgabe, für das Anmelden
`Dokumentation/Auftrag/Wireframes/Anmelden.html`, Abschnitt „Anmelden“, für die Kopfzeile des Boards
`Board.html` und `BoardHandy.html`. Ein Richtungsvergleich entfällt.

## Entscheidungen

| Datum | Frage | Entscheidung | Grund |
|---|---|---|---|
| 2026-11-28 | Betriebsart | `lokal` | kein Canvas veröffentlicht; die Arbeitsdateien sind der einzige Ort |
| 2026-11-28 | Richtung | Tokens und Grundformen aus dem Host, Vorlagen `Dokumentation/Auftrag/Wireframes/*.html` | es gibt ein Design-System im Repository; `/wireframe` übernimmt es, statt neu zu entwerfen |
| 2026-11-28 | Artboard D0002 | ein Artboard, fünf Zustände als Abschnitte (`#zustand-leer`, `#zustand-zu-kurz`, `#zustand-ungleich`, `#zustand-bereits-festgelegt`, `#zustand-erledigt`), je hell, dunkel und 360 px | `/wireframe verfeinern`: Zustände eines Dialogs sind Zustände **innerhalb** desselben Artboards, kein zweites Artboard |
| 2026-11-28 | Artboard D0002 nach der ux-Vorprüfung | zehn Zustände (`#zustand-laedt`, `#zustand-ladefehler`, `#zustand-leer`, `#zustand-zu-kurz`, `#zustand-zu-lang`, `#zustand-ungleich`, `#zustand-sendet`, `#zustand-fehlgeschlagen`, `#zustand-bereits-festgelegt`, `#zustand-erledigt`), je hell, dunkel und 360 px; Schrittleiste und Chip je Zustand widerspruchsfrei; „Passwort anzeigen“ je Passwortfeld; Breiten 320–1280 px gemessen | sechs Muss-Befunde des `ux-reviewer` (M1–M6): widersprüchliche Aussagen, fehlende Zustände „lädt“, „sendet“, „Ladefehler“, „fehlgeschlagen“, kein Reflow-Nachweis |
| 2026-11-28 | 415, 5xx und Netzfehler | dieselbe Meldungsfläche wie 409 (`#zustand-fehlgeschlagen`: „Das Festlegen hat nicht geklappt. Bitte erneut versuchen.“), Eingaben bleiben, Knopf wieder aktiv | Director-Entscheidung 415/5xx; damit ist die offene Frage aus Lauf 1 geschlossen |
| 2026-11-28 | Schritt 2 im Artboard | sichtbar und inaktiv gezeichnet — ohne Pfad, ohne Prüfung, `disabled` und `aria-disabled` | I0013 (Ablageordner) ist nicht gebaut; keine erfundenen Daten |
| 2026-11-28 | Anmeldename | `readonly`-Feld mit `superadmin` und Hilfetext „fest vorgegeben“, kein anderer Eingabeweg | R00003: „Anmeldename `superadmin` (nicht änderbar)“ |
| 2026-11-28 | Feldrand | beim Token `--kd-line-strong` belassen und als Befund in die Artboard-Notiz | gemessen 2,10:1 hell / 1,90:1 dunkel — unter 3:1 (WCAG 1.4.11). Der Fehler steckt im Token-Sheet, nicht in dieser Seite; ein Sonderweg auf einer Seite wäre schlimmer als ein offener Befund |
| 2026-11-28 | Fokusring am Feld | `outline-offset:2px` (außen) statt `-1px` (innen wie `kd-base.css`) | nur so bleibt ein Fehlerrand im fokussierten Feld sichtbar |
| 2026-11-28 | Notweg-Hinweis der Vorlage (`kanbanE --superadmin-passwort`) | nicht übernommen | I0010 ist nicht gebaut |
| 2026-11-28 | Artboard D0003 | ein Artboard, neun Zustände als Abschnitte (`#zustand-laedt`, `#zustand-ladefehler`, `#zustand-leer`, `#zustand-sendet`, `#zustand-fehlgeschlagen`, `#zustand-nicht-geklappt`, `#zustand-angemeldet-kopfzeile`, `#zustand-abmelden-fehlgeschlagen`, `#zustand-abgemeldet`), je hell, dunkel und 360 px | `/wireframe verfeinern`: Zustände eines Dialogs sind Zustände **innerhalb** desselben Artboards, kein zweites Artboard |
| 2026-11-28 | Ort von „Abmelden“ | Kontomenü in der Kopfzeile jeder angemeldeten Seite (M3 Top App Bar, klein): Anmeldename und Kontoknopf, Menü mit „Abmelden“; im Artboard mit offenem Menü gezeichnet | R00005 „Offene Fragen“: „Abmelden“ steht in der Kopfzeile neben dem Anmeldenamen; die Vorlage zeigt es nur im Abschnitt I0017 — der Slice braucht einen Ort |
| 2026-11-28 | Zustand „abgemeldet“ | Anmeldeseite mit der Meldung „Abgemeldet.“ in `role="status"`, Felder leer, Fokus im Anmeldenamen | ohne Meldung wäre der Zustand von `#zustand-leer` nicht zu unterscheiden; R00005: die Sitzung ist auf dem Server beendet |
| 2026-11-28 | Ausgang des Abmeldens | neuer Zustand `#zustand-abmelden-fehlgeschlagen`: die Seite bleibt stehen, `mi` bleibt in der Kopfzeile, ein Streifen unter der Kopfzeile sagt in `role="alert"` „Abmelden hat nicht geklappt. Deine Sitzung ist möglicherweise noch aktiv.“ mit „Erneut versuchen“; erst eine 204-Antwort zeigt `#zustand-abgemeldet` | ux-Vorprüfung (Muss): ohne den Ausgang zeigte die Seite bei 5xx oder Verbindungsabbruch „Abgemeldet.“, während die Sitzung serverseitig weiterläuft — der Nächste am Rechner bekäme sie mit einem Neuladen |
| 2026-11-28 | Fokus beim ersten Anzeigen auf dem Telefon | gezeichnet in hell und dunkel, bei 360 px ohne Ring | bei `pointer:coarse` öffnet der Autofokus die Bildschirmtastatur und schiebt „Anmelden“ aus dem Bild (ux-Befund aus #12) |
| 2026-11-28 | Menü- und Kopfmaße | Kopfzeile 40 px, Menüeintrag 28 px (bei `pointer:coarse` 48 px), Menü mindestens 176 px breit | Material 3 nennt 64 dp Kopfhöhe und 48 dp je Eintrag; die Dichte aus A0001 und `kd-tokens.css` geht vor — Neuauslegung mit Fundstelle in der Notiz |
| 2026-11-28 | D0003 Anmelden — I0016 Eigenes Passwort ändern | [Kontomenü](D0003.dc.html#zustand-angemeldet-kopfzeile): „Passwort ändern“ vor „Abmelden“; eigene Seite `#/konto/passwort`, kein Overlay. Acht Zustände, je hell und dunkel bei 1120 und 360 px: [Eingabe](D0003.dc.html#passwort-eingabe), [sendet](D0003.dc.html#passwort-sendet), [bisheriges falsch](D0003.dc.html#passwort-bisheriges-falsch), [zu kurz](D0003.dc.html#passwort-zu-kurz), [zu lang](D0003.dc.html#passwort-zu-lang), [Wiederholung ungleich](D0003.dc.html#passwort-ungleich), [nicht geklappt](D0003.dc.html#passwort-nicht-geklappt), [geändert](D0003.dc.html#passwort-geaendert); [Notiz für den Bau](D0003.dc.html#notiz-passwort) | R00008 Eigenes Passwort ändern, ADR-0018 und PO-Entscheidung #16; gleiche Formularsprache und Tokens wie bei „Anmelden“, ohne Hinweis auf ein vergebenes Passwort |
| 2026-11-28 | Artboard D0007 | ein Artboard, sieben Zustände als Abschnitte (`#zustand-kein-board`, `#zustand-eingabe`, `#zustand-sendet`, `#zustand-vergeben`, `#zustand-ohne-adresse`, `#zustand-fehlgeschlagen`, `#zustand-angelegt`), je hell, dunkel und 360 px | `/wireframe verfeinern`: Zustände eines Dialogs sind Zustände **innerhalb** desselben Artboards; R00006 nennt genau diese Zustände |
| 2026-11-28 | Umschalter in der Kopfzeile | Top App Bar „small“ mit Marke und Adresse, Board-Umschalter, Navigation und Konto; ohne Board nennt der Umschalter „Kein Board“, mit Board den Titel des aktuellen Boards | Vorlage `Board.html` / `BoardHandy.html`; R00006 und WBS-B0089 verlangen den Umschalter in der Kopfzeile und nennen „Kein Board“ als Ausgang |
| 2026-11-28 | Popover „Boards“ | non-modaler Dialog am Umschalter (`role="dialog"`, `aria-haspopup="dialog"`, `aria-expanded`, `aria-controls`), im Menüzustand nur „Noch kein Board.“ und die eine Aktion „Board anlegen“; die Aktion ersetzt den Inhalt durch das Formular (Titel, Anlegen, Abbrechen) | Vorlage kanbanD `web/ansicht.js`, Popover „Boards“; Material 3 trennt Menüs (Aktionen) und Dialoge (Eingaben) — die Liste und Suche kommen mit I0051 in dieselbe Fläche |
| 2026-11-28 | Keine Adressvorschau im Formular | das Formular zeigt nur „1 bis 100 Zeichen. Aus dem Titel entsteht die Adresse.“; die Adresse entsteht allein auf dem Server aus der Antwort | eine zweite Adressregel im Browser hätte eigene Grenzwerte („Regel in zwei Sprachen — Grenzwerte abgleichen“); R00006 legt die Regel beim Server ab |
| 2026-11-28 | Erfolg und Fehler | 201: Popover zu, Umschalter nennt „Entwicklung“ und trägt den Fokus, Adresse `#/board/<slug>`, Live-Region sagt es an; 409 nennt nur die Adresse, nie den Titel des fremden Boards; 400 nennt den Grund; 5xx behält die Eingabe und setzt den Fokus auf die Meldung | Akzeptanzkriterien R00006 (Anlegen, Vergeben, „Fehler sichtbar“); Lehren aus #12/#14: widerspruchsfreie Texte, Fokus nach der Antwort, Live-Regionen |
| 2026-11-28 | Board-Ansicht im Artboard | als markierte Lücke gezeichnet, nicht entworfen | I0050 ist nicht beauftragt; ohne Markierung behauptete das Bild einen Bildschirm, den es nicht gibt |
| 2026-11-28 | Board-Sicht in D0007 (I0050) | sieben weitere Zustände im selben Artboard (`#zustand-board-laedt`, `#zustand-board-leer`, `#zustand-board-karten`, `#zustand-board-nicht-gefunden`, `#zustand-seite-nicht-gefunden`, `#zustand-board-ladefehler`, `#zustand-board-kein-board`), je hell, dunkel und 360 px; Zustände des Anlegens unverändert | Zeichenauftrag des planer (Karte #50); R00007 nennt diese Zustände; Zustände eines Dialogs gehören in sein Artboard |
| 2026-11-28 | Spalten und Karten | Namen und Maße der Vorlage `Board.html` (`bahnen`, `bahn`, `bahn-kopf`, 272 px); Zahl im Kopf = `anzahl` aller Karten, `Intl.NumberFormat("de-DE")`; Platzhalterkarte eine Zeile mono mit 8 Zeichen der Kennung, Name „Karte <Kürzel>“, kein Klickziel; Fortsetzung als Fußzeile „50 von 10.000 angezeigt“ ohne Knopf; Abschlussspalte ohne eigenes Zeichen | PO-Entscheidung #50 (Platzhalter); Nachladen ist I0061; die Vorlage markiert die Abschlussspalte nicht |
| 2026-11-28 | Scrollen | jede Kartenliste scrollt senkrecht in sich (`tabindex="0"`, Name der Spalte), die Bahnen waagrecht, die Seite nie | Köpfe mit Zahl bleiben sichtbar; nicht fokussierbare Karten brauchen eine fokussierbare Liste zum Scrollen per Tastatur; I0061 hängt sich an diese Liste |
| 2026-11-28 | Umschalter in der Board-Sicht | nennt den Titel aus einer bestätigenden Antwort (200 der Sicht, 201 beim Anlegen), sonst „Kein Board“ — auch beim ersten Laden und in allen Fehlerzuständen; immer bedienbar | eine Regel statt Sonderfälle; R00007 „Fehler sichtbar“ (Umschalter bedienbar) |
| 2026-11-28 | Meldungsseiten | „Board nicht gefunden“ / „Seite nicht gefunden“ mit einem Satz und dem Link „Zur Startseite“ (`#/`); Ladefehler nach PO-Entscheidung mit Fokus auf „Erneut versuchen“ (wie D0003); „Noch kein Board“ mit Hinweis auf den Umschalter; keine Bilder | der Umschalter bietet bis I0051 keine Liste — erst der Link ist ein echter Ausweg; dichte Richtung ohne Illustrationen |

## Offene Fragen

- Die Board-Ansicht (I0050) ist in eigenen Zuständen gezeichnet; in den Zuständen des Anlegens steht unter
  der Kopfzeile weiter die markierte Lücke. Liste und Suche im Umschalter (I0051) und das Kürzel `b` (I0161) fehlen bewusst.
  Die Meldung „Anlegen nicht bestätigt“ („Das Anlegen konnte nicht bestätigt werden. Das Board kann trotzdem
  angelegt worden sein.“, Frist 15 s, F21) verweist deshalb nicht auf eine Board-Liste.
