---
id: A00015
name: Rechte
code: KanbanE.BL/Boards/Rechte
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Rechte/
verwandt:
  - A00092
  - A00096
  - A00116
  - A00143
  - A00144
  - A00146
domaene: []
---

# Rechte

## Verantwortung

Die Komponente Rechte entscheidet an genau einer Stelle, ob ein Benutzer oder Agent ein Board sehen oder ändern darf.

## Schnittstellen

- eingehend: `Darf(benutzer, board, recht)`, `SichtbareBoards(benutzer)`, `Zusatzregeln(agent)` aus den Integrationen der Fachlogik
- eingehend: Benutzer, Person aus `X-KanbanE-Wer` und Key von der Systemgrenze ([A00003](A00003-host-und-api.md))
- ausgehend: Sichtbarkeitsfilter für Abfragen an [A00005 Datenzugriff](A00005-datenzugriff.md); Rechteauskunft für `GET /api/wer` und die Oberfläche
- ausgehend: Ereignisse des Verteilers werden mit derselben Prüfung gefiltert ([ADR-0007](../ADRs/0007-rechtepruefung-und-ereignisstrom.md))

- eingehend: `Gewaehren(tx, board, benutzer, stufe)` und `Darf(benutzer, board, recht)` mit der Stufe aus `dbo.BoardRecht (BoardId, BenutzerId, Stufe)`; der Superadmin hat keine Zeilen ([ADR-0013](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md)); `Boards` ruft `Gewaehren` in seiner Transaktion, schreibt nie selbst in die Tabelle

- Instanzweite Rechte (Benutzer verwalten, später Register, Ablageordner, boardübergreifende Nummernkreise) entscheidet `Instanzrecht` im Topic `Benutzer` ([A00051](A00051-benutzer-anlegen.md)), nicht diese Komponente: `Rechte` liegt in `Boards` und hängt vom Benutzertyp ab, ein Aufruf von `Benutzer` in `Boards` wäre ein Zyklus; der Superadmin ist an beiden Orten dieselbe Tatsache (`IstSuperadmin`)

- eingehend (I0021, ADR-0043): `EntziehenAlle(tx, benutzerId)` löscht alle `BoardRecht`-Zeilen eines Benutzers, hängt je Board ein Ereignis `recht.entzogen` an und liefert die betroffenen Boards (verwaist = ohne Stufe Administrator); `Gewaehren` (I0087) sperrt zuerst die Benutzerzeile, dann die Board-Zeile (Reihenfolge Benutzer → Board → BoardRecht) und weist Gelöschte mit 404 `benutzer.unbekannt` ab; die Suche für das Einladen liegt in [A00092](A00092-benutzerverwaltung.md) (`GET /api/benutzer-suche`), nicht hier

- eingehend (I0087, [ADR-0046](../ADRs/0046-rechte-vergeben-und-entziehen-ein-weg-je-berechtigtem-nur-mit-sitzung-letzter-administrator-unter-der-boardsperre-ereignisse-recht-und-strom-endet-sofort-eigenes-artboard-d0009.md)): `Setzen(tx, board, benutzerId, stufe, zeit)` (neue Zeile oder Stufenwechsel, setzt `StufeSeit`), `Entziehen(tx, board, benutzerId)` und `ZaehleAdministratoren(tx, board)` für die Integrationen von [A00096](A00096-rechte-verwalten.md); „mindestens ein Administrator“ wird dort unter `UPDLOCK` auf der Board-Zeile mit dem Zähler geprüft (409 `recht.letzter-administrator`, für jeden Aufrufer, nicht für `EntziehenAlle`); Spalte `StufeSeit` in `dbo.BoardRecht`

- eingehend (I0085, [ADR-0069](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md)): die Sichtbarkeit schließt archivierte Boards aus — `Sichtbarkeitsfilter.QuelleFuerSuperadmin`, `QuelleMitBoardrecht` und `BoardBIstSichtbar` tragen `Boardzustand.Aktiv` statt `GeloeschtAm IS NULL`; neu daneben `QuelleArchivierteVerwaltbar` und `ArchiviertBIstVerwaltbar` (Superadmin: alle archivierten, sonst Stufe `Administrator`) für die Archivliste und das Zurückholen ([A00116](A00116-board-archivieren.md)); Rechte, Stufen und `StufeSeit` eines archivierten Boards bleiben unverändert und lassen sich nicht ändern (404, solange es archiviert ist)

- Durchgriff des Superadmin (I0093, [ADR-0091](../ADRs/0091-durchgriff-des-superadmin-ein-konto-merkmal-ohne-rechtezeilen-gilt-fuer-sitzung-und-key-auf-boards-nie-auf-der-instanzverwaltung-der-bestand-erfuellt-das-kriterium-eine-geschlossene-abtastung-und-ein-waechter-halten-es.md), [A00146](A00146-durchgriff-des-superadmin.md)): das Konto-Merkmal ohne Rechtezeilen bleibt die eine Ausnahme der Prüfung, geschlossen abgetastet und mit einem Wächter über die Menge der Dateien gehalten

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0101: Board-Einstellungen für Agenten gesperrt](../ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md) — Akzeptiert, 2026-12-15 (I0046)
- [ADR-0089: Nur Sichtbares, überall](../ADRs/0089-nur-sichtbares-ueberall-jeder-weg-auch-jeder-lesende-nennt-seine-wirkung-nicht-sichtbar-heisst-404-wie-nicht-vorhanden-ein-sichtbarkeitstest-liest-jede-ausgabe-mit-marker-und-differenz.md) — Akzeptiert, 2026-12-12 (Wirkung auch für Lesewege; nicht sichtbar heißt 404; Sichtbarkeitstest, [A00144](A00144-sichtbarkeit-der-lesewege.md))
- [ADR-0069: Board archivieren und zurückholen](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md) — Akzeptiert, 2026-12-09 (Sichtbarkeit schließt Archivierte aus)
- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0013: Boards — Schlüssel und Slug, Spalten, Nummernkreis als Zählerzeile, Rechte je Board, Anlegen als eine Transaktion](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) — Akzeptiert, 2026-11-28
- [ADR-0020: Benutzer anlegen — Person als eigene Tabelle, Kürzel eindeutig und unveränderlich, Anmeldename mit enger Form, Erstpasswort mit Pflicht zum Ersetzen](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md) — Akzeptiert, 2026-11-28
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28 (Lesen: 404 für nicht sichtbar, ein Helfer auch für die Sammlung)
- [ADR-0012: Anmelden und Abmelden](../ADRs/0012-anmelden-und-abmelden.md) — Akzeptiert, 2026-11-28 (Anmeldepflicht als Vorgabe: 401 vor 403, anonym nur gekennzeichnet)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0021: Board wechseln — Suche über sichtbare Boards, Sichtbarkeit als Quelle der Abfrage, Combobox im Popover](../ADRs/0021-board-wechseln-suche-ueber-sichtbare-boards-quelle-der-sichtbarkeit-und-combobox.md) — Akzeptiert, 2026-11-29 (Sichtbarkeit als Quelle der Suche)
- [ADR-0030: Info-Bereich am Board — ein Text je Board ohne Historie, Version statt Sperre, eigener Markdown-Renderer, live über den gemeinsamen Ereignisstrom, Lage je Betrachter](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30 (Info-Text: Lesen ab `eingeladen`, Setzen ab `bearbeiten`, keine Board-Einstellung, auch für Agenten)
- [ADR-0046: Rechte vergeben und entziehen — ein Weg je Berechtigtem, nur mit Sitzung, letzter Administrator unter der Boardsperre, Ereignisse `recht.*`, Strom endet sofort, eigenes Artboard D0009](../ADRs/0046-rechte-vergeben-und-entziehen-ein-weg-je-berechtigtem-nur-mit-sitzung-letzter-administrator-unter-der-boardsperre-ereignisse-recht-und-strom-endet-sofort-eigenes-artboard-d0009.md) — Akzeptiert, 2026-12-02
- [ADR-0088: Eingeladen heißt nur sehen](../ADRs/0088-eingeladen-heisst-nur-sehen-jeder-schreibweg-nennt-seine-wirkung-als-pflichtangabe-der-start-verweigert-wege-ohne-sie-ein-allquantor-test-faehrt-jeden-board-und-aufgabenweg-als-eingeladener-mit-sitzung-und-key.md) — Akzeptiert, 2026-12-12 (Rechte bleiben je Interactor unter der Sperre; Durchsetzung über [A00143](A00143-wirkung-der-schreibwege.md))

- [ADR-0091: Durchgriff des Superadmin](../ADRs/0091-durchgriff-des-superadmin-ein-konto-merkmal-ohne-rechtezeilen-gilt-fuer-sitzung-und-key-auf-boards-nie-auf-der-instanzverwaltung-der-bestand-erfuellt-das-kriterium-eine-geschlossene-abtastung-und-ein-waechter-halten-es.md) — Akzeptiert, 2026-12-13 (Konto-Merkmal ohne Zeilen, Sitzung und Key, Abtastung und Wächter)

## Offene Fragen

- Keine; Anmeldeform und Sitzung sind entschieden ([ADR-0010](../ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md), [X00003](Aspekte/X00003-authentifizierung-und-sitzung.md)); Benutzer und Sitzungen liefert [A00021](A00021-benutzer.md).

## Notizen / Quellen

**Bestand (I0049, ADR-0013):** `BoardRecht (BoardId, BenutzerId, Stufe TINYINT 1–3)`, Index `(BenutzerId) INCLUDE (BoardId, Stufe)`; der Sichtbarkeitshelfer ist ein `EXISTS` darauf (Superadmin: keine Einschränkung). „Mindestens ein Administrator“ prüft die Rechte-Operation nach `UPDLOCK` auf der Board-Zeile (I0087). `AngemeldeterBenutzer` braucht dafür den Schlüssel des Benutzers (heute nur Anmeldename und `IstSuperadmin`). Zuerst gebaut mit I0049: `Gewaehren` und `Darf` für die Stufe Administrator.

Rechte: eingeladen (sehen), bearbeiten, Administrator, Superadmin; Key erbt die Rechte seines Benutzers; Agenten zusätzlich WIP-Grenze, Menschen-Spalten, gesperrte Board-Einstellungen, `X-KanbanE-Wer` nur auf eigene Person. Reihenfolge der Abweisungen: 401 vor 403 vor 409.

Ablage nach [ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md): Die Rechte sind Teil des Topics `Boards` (D0007–D0009) und liegen dort im Unterordner `Boards/Rechte/` — als Gruppierung innerhalb eines Topics, nicht als eigener Topic; der Ordner `Boards/` entsteht mit dem ersten Board-Slice. Durchsetzung als Makro-Regel: Architekturtest (kein SQL außerhalb der Provider, R4 in [A00008](A00008-einheitstests.md)), Test je Route mit Board-Bezug auf den Sichtbarkeitshelfer, Review-Punkt bei neuen Routen.

**Sichtbarkeit als Quelle (I0051, ADR-0021):** `Sichtbarkeitsfilter` hält neben dem Prädikat (`EXISTS` auf `BoardRecht`, für Einzelabfragen) eine zweite Form für Listen: für Benutzer ohne Superadmin-Recht beginnt die Abfrage bei `BoardRecht` (Index `(BenutzerId) INCLUDE (BoardId, Stufe)`), für den Superadmin bei `Board`, damit Arbeit und Zeit nur an den sichtbaren Boards hängen. Ein Äquivalenztest hält beide Formen auf derselben Menge. Verwendet von [A00053 Boardsuche](A00053-boardsuche.md).
