---
id: A00088
name: Klassen-Vorgabe
code: KanbanE.BL/Klassenvorgabe
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Klassenvorgabe/
  - Source/KanbanE.Web/Klassenvorgabe/
verwandt:
  - A00021
  - A00028
  - A00087
  - A00133
domaene:
  - D00008
  - D00001
---

# Klassen-Vorgabe

## Verantwortung

Das Topic Klassenvorgabe besitzt die in der Instanz eingerichteten Klassen (Schlüssel, Bezeichnung, Farbe, Reihenfolge) und ihre Pflege durch den Superadmin; es entscheidet, ob eine Farbe zulässig ist (Palettenname oder `#rrggbb` mit Kontrastprobe). Es ist die eine Lesestelle für „welche Klassen gelten für ein Board“.

## Schnittstellen

- eingehend: `KlassenAuskunft.LiesVorgabeAsync()` aus `GET /api/klassen` (jeder angemeldete Aufrufer); `KlassenAuskunft.WirksamFuerBoardAsync(boardId)` für [A00028 Board ansehen](A00028-board-ansehen.md) (Feld `klassen`; heute = Vorgabe, ab I0077 die eigene Liste des Boards, wenn es eine hat, sonst die Vorgabe — [A00133](A00133-boardklassen.md)); auch für I0069, I0099
- eingehend: `KlasseAnlegen`, `KlasseAendern`, `KlasseEntfernen` (je ein Einstieg, Ausgänge: `Angelegt | Geaendert | Entfernt | KeinRecht | SchluesselUngueltig | SchluesselReserviert | BezeichnungUngueltig | FarbeUngueltig | FarbeKontrast | Unbekannt | SchluesselVergeben | BezeichnungVergeben | ZuViele`) aus `POST/PUT/DELETE /api/klassen[/{schluessel}]` ([A00003](A00003-host-und-api.md))
- ausgehend: `dbo.Klassenvorgabe` über [A00005 Datenzugriff](A00005-datenzugriff.md); `Instanzrecht.DarfKlassenvorgabePflegen(benutzer)` aus [A00021 Benutzer](A00021-benutzer.md) (rein, `IstSuperadmin`); Zeit über `TimeProvider`; Protokollzeilen `klasse.*` ([X00001](Aspekte/X00001-logging-und-diagnose.md))
- rein: `Klassenschluessel`, `Klassenbezeichnung`, `Klassenfarbe` mit `Kontrastprobe` (WCAG-Verhältnis von `--kd-text` gegen `mix_sRGB(farbe, anteil, --kd-surface)`, je Thema, beide ≥ 4,5; Themenwerte als Daten, Test gegen `kd-tokens.css`) und die gemeinsame `Farbpalette` (16 Namen; auch von `Signalfarbe`, [A00087](A00087-signale.md))
- ausgehend (geplant, ADR-0048, mit I0101): `dbo.Klasse (Id, Schluessel)` als instanzweite Identität einer Klasse, geschrieben nur von diesem Topic; `Klassenvorgabe.KlasseId` zeigt darauf, künftige Board-Klassen (I0077) ebenso; `Aufgabe.KlasseId` verweist auf die Identität, nicht auf die Vorgabe
- eingehend (geplant): `KlassenAuskunft.KlasseFuerBoardsAsync(schluessel, boardIds)` → `KlasseId` oder unbekannt, für [A00099 Aufgabe ändern](A00099-aufgabe-aendern.md)

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Recht, Fremdschlüssel auf den Benutzer)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00028 Board ansehen](A00028-board-ansehen.md) nur als **Leser** von `KlassenAuskunft`; kein Fremdschlüssel von Aufgaben auf `dbo.Klassenvorgabe`
- [A00087 Signale](A00087-signale.md) teilt die Palette (`Farbpalette`), sonst keine Kopplung

## Entscheidungen

- [ADR-0039: Klassen-Vorgabe der Instanz pflegen](../ADRs/0039-klassen-vorgabe-der-instanz-pflegen-eigene-tabelle-freie-farbe-als-hex-mit-kontrastprobe-gegen-die-abgeleitete-kartenflaeche-vorgabe-gilt-live-fuer-boards-ohne-eigene-klassen-und-entfernen-laesst-karten-unberuehrt.md) — Akzeptiert, 2026-12-01
- [ADR-0048: Aufgabenfenster — Dialog über dem Board, eine Leseantwort je Aufgabe, PATCH mit freiwilliger Version, Verweise per Primärschlüssel, Meldung je Board](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Klassen-Identität `dbo.Klasse`)

- [ADR-0082: Klassen des Boards](../ADRs/0082-klassen-des-boards-eigene-liste-als-kopie-der-vorgabe-wahltabelle-und-zeilentabelle-beim-klassen-topic-wege-je-handlung-nur-administrator-mit-sitzung-wirksam-ist-eine-lesestelle-obergrenzen-50-je-board-und-1000-schluessel.md) — Akzeptiert, 2026-12-11 (Board-Listen als Unterbaustein [A00133](A00133-boardklassen.md); Obergrenze 1000 Schlüssel in `dbo.Klasse` gilt auch für die Pflege der Vorgabe)

## Offene Fragen

- Genügt die Kontrastprobe, die mit den heutigen Tokens keine Farbe abweist (Minimum 4,68:1)? Empfehlung: ja (ADR-0039, Frage 1).
- Leere Vorgabe in einer neuen Instanz? Empfehlung: ja (ADR-0039, Frage 2).
- Sofortige Wirkung von Ändern und Entfernen auf alle Boards ohne eigene Klassen? Empfehlung: ja (ADR-0039, Frage 3).

## Notizen / Quellen

Topic-Ordner mit je einem Einstieg je Operation, Form wie [A00087](A00087-signale.md). Datenhoheit: nur dieses Topic schreibt `dbo.Klassenvorgabe`. Erster Test (Einheit): `Kontrastprobe` — Themenwerte hell `#fcfdff`/`#192029`/14 %, dunkel `#1d2228`/`#e1e5ea`/30 %: `#ffffff` besteht (dunkel 4,68:1), `#000000` besteht; mit ausgetauschten Themenwerten (Anteil 100 %) wird `#808080` abgewiesen (dunkel 3,12:1, hell 4,16:1); Grenze 4,5 gegen 4,49 ohne Runden. Danach `Klassenfarbe`: 16 Namen gültig, `#B04A8C` → `#b04a8c`, `#abc`, `#12345`, `#1234567`, `rgb(0,0,0)`, `red`, `#ff0000;x`, Zeilenumbruch, Unicode-Ziffern → ungültig; Test hält Palette und Themenkonstanten gleich `kd-tokens.css`. Integration gegen SQL Server: Anlegen, Umbenennen, Entfernen, zwei parallele Anlegungen desselben Schlüssels (eine 201, eine 409), Obergrenze 50, Board-Antwort zeigt die Vorgabe. Akzeptanz: Kriterium von I0023 (Superadmin setzt `bug`, `feature`; `GET /api/boards/{slug}` nennt genau diese; freie Farbe 400 bei Form- und Kontrastfehler; Nicht-Superadmin und Key beim Pflegen 403). Betrieb: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen, nie die Bezeichnung im Protokoll. Keine Zugriffsgrenze neu; der Farbwert gelangt in ein `style`-Attribut, daher strenge Form (Prüfpunkt für den security-reviewer).
