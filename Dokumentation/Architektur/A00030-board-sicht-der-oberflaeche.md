---
id: A00030
name: Board-Sicht der Oberfläche
code: wwwroot/board
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
verwandt:
  - A00028
  - A00029
  - A00033
  - A00034
  - A00057
  - A00123
  - A00124
  - A00125
  - A00126
  - A00150
domaene: []
---

# Board-Sicht der Oberfläche

## Verantwortung

Die Komponente ist der Adressrouter der Oberfläche und die Sicht eines Boards: Spalten in Reihenfolge, je Spalte die Zahl im Kopf und die geladenen Karten, nachgeladen seitenweise.

## Schnittstellen

- eingehend: Adresse hinter `#` — `#/` (Start), `#/board/<slug>`, später `#/board/<slug>/aufgabe/<guid>` und `#/aufgaben/aufgabe/<guid>` (I0099); `#/boards/…` ist keine Route, `#/archiv` kommt mit I0085 dazu ([A00117](A00117-archiv-seite-der-oberflaeche.md)), `#/boards` (Boardübersicht, [A00132](A00132-board-uebersicht-seite-der-oberflaeche.md), [ADR-0081](../ADRs/0081-board-uebersicht-eigener-dialog-d0020-unter-boards-eigener-lese-weg-board-uebersicht-nur-mit-sitzung-eine-zeile-je-board-mit-eigener-rolle-karten-und-letzter-nutzung-aktionen-ueber-die-bestehenden-wege-archivseite-wird-zum-reiter.md)) kommt mit Karte #268 dazu
- ausgehend: `GET /api/boards?sortierung=zuletzt&proSeite=1`, `GET /api/boards/{slug}`, `GET /api/boards/{slug}/spalten/{id}/karten`, `POST /api/boards/{slug}/benutzt` ([A00003](A00003-host-und-api.md), [A00028](A00028-board-ansehen.md), [A00029](A00029-boardnutzung.md))
- ausgehend: `POST /api/boards/{slug}/bewegen` über [A00057 Karte ziehen](A00057-karte-ziehen.md) (I0062)
- ausgehend (geplant, ADR-0030): `EventSource` auf `/api/ereignisse?board=<slug>` über [A00084](A00084-strom-anschluss-der-oberflaeche.md) (I0070/I0071 ergänzen Karten und sichtbaren Abriss); der Info-Bereich [A00082](A00082-info-bereich-der-oberflaeche.md) hängt an der Sicht
- ausgehend (geplant, ADR-0048): `#/board/<slug>/aufgabe/<guid>` öffnet [A00100 Aufgabenfenster](A00100-aufgabenfenster-der-oberflaeche.md) über dem geladenen Board; ändert sich nur der Zusatz, wird das Board nicht neu gelesen und der Strom bleibt; Klick unter der Zugschwelle oder Enter auf der Karte öffnet
- ausgehend (geplant, ADR-0075): Menüknopf im Spaltenkopf neben „+“ über [A00124](A00124-spaltenkopf-menue.md) und den Baustein [A00123](A00123-menue-baustein.md); die Sicht liest nach `spalte.archiviert`/`spalte.zurueckgeholt` die betroffene Spalte neu
- ausgehend (geplant, ADR-0076): zugeklappte Spalten als Streifen über [A00125](A00125-spaltenlage-der-oberflaeche.md) (Browserspeicher je Gerät und Board, nach Spalten-Id)

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)
- [A00003 Host und API](A00003-host-und-api.md)

## Entscheidungen

- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28
- [ADR-0012: Anmelden und Abmelden](../ADRs/0012-anmelden-und-abmelden.md) — Akzeptiert, 2026-11-28 (Rückkehr zur zuletzt geöffneten Adresse)
- [ADR-0030: Info-Bereich am Board — ein Text je Board ohne Historie, Version statt Sperre, eigener Markdown-Renderer, live über den gemeinsamen Ereignisstrom, Lage je Betrachter](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30 (Knopf „Info“ in der Kopfzeile, `EventSource` je Boardsicht)
- [ADR-0048: Aufgabenfenster — Dialog über dem Board, eine Leseantwort je Aufgabe, PATCH mit freiwilliger Version, Verweise per Primärschlüssel, Meldung je Board](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Router für die Fensteradresse, Öffnen von der Karte)
- [ADR-0075: Kontextmenü des Spaltenkopfs](../ADRs/0075-kontextmenue-des-spaltenkopfs-ein-menue-baustein-fuer-alle-menues-ausgeblendet-nach-recht-deaktiviert-nach-zustand-spalte-archivieren-als-ein-weg-mit-erwartungszahl-rueckgaengig-per-lauf-kennung.md) — Vorgeschlagen, 2026-12-11
- [ADR-0076: Spalte zusammenklappen](../ADRs/0076-spalte-zusammenklappen-betrachterzustand-je-geraet-und-board-nach-spalten-id-im-browserspeicher-hinter-einer-zugriffsstelle-ein-schalter-im-spaltenkopf-der-streifen-ist-der-aufklapper-kein-ablageziel.md) — Akzeptiert, 2026-12-11
- [ADR-0077: Board auf dem Handy](../ADRs/0077-board-auf-dem-handy-unter-600-px-eine-spalte-je-bildschirm-in-einer-einrastenden-reihe-mit-spaltenwaehler-dieselbe-oberflaeche-per-css-kopfzeile-nach-dem-budget-pruefung-als-allquantor-ueber-alle-bedienziele.md) — Akzeptiert, 2026-12-11 ([A00126](A00126-handy-sicht-der-board-sicht.md))
- [ADR-0095: Sitzungsende der Oberfläche](../ADRs/0095-sitzungsende-der-oberflaeche-ein-tor-mit-anmeldung-der-verwirf-funktionen-und-speicherpraefixe-statt-neuladen-ein-abtasttest-liest-das-ganze-dom-und-den-speicher-mit-fremden-markern.md) — Vorgeschlagen, 2026-12-14 (`verberge` leert die Sicht, statt sie zu verstecken; [A00150](A00150-sitzungsende-der-oberflaeche.md))

## Offene Fragen

- Mit I0094 hängt die Sicht das Tastenregister ([A00034](A00034-tastenregister.md)) und den Dialog ([A00033](A00033-neue-aufgabe-dialog.md)) ein; nach `201` liest sie die betroffene Spalte neu.
- Obergrenze der Karten im DOM je Spalte und Entladen entfernter Seiten: Wert aus der ersten Messung mit 10 000 Karten im Browser; Wireframe D0007 und Handy-Sicht (I0073, [A00126](A00126-handy-sicht-der-board-sicht.md)) liefert der gestalter.

## Notizen / Quellen

Eine unbekannte Adresse bleibt in der Adresszeile stehen und zeigt „Seite nicht gefunden“ in der Seite, ohne umzuschreiben; nach dem Anmelden gilt die zuletzt geöffnete Adresse unverändert ([ADR-0012](../ADRs/0012-anmelden-und-abmelden.md)). Ein Board, das 404 liefert, zeigt „Board nicht gefunden“ ohne zu verraten, ob es das gibt. Nach dem ersten erfolgreichen Zeichnen eines Boards ruft die Sicht `…/benutzt`; ein Fehler dort ändert nichts an der Ansicht.

Erster Test (Browser, Hot Path): anmelden → `#/` öffnet `#/board/entwicklung` mit drei Spalten in Reihenfolge, Zahl im Kopf; Neuladen zeigt dasselbe; `#/board/gibtsnicht` zeigt die Meldung, die Adresse bleibt. Der Rest als Test gegen die Module (Treiber in-process). Verzögert antwortender Fake für das Nachladen einer Seite (Gelerntes „UI-Tests mit verzögert antwortendem Fake“).

Betrieb: keine Konfiguration; Fehlerpfad: 401 → Anmeldeseite (Adresse merken), 404 → Meldung, 5xx → Meldung mit „Erneut versuchen“, Zustand bleibt.