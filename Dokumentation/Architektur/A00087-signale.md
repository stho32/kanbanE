---
id: A00087
name: Signale
code: KanbanE.BL/Signale
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Signale/
  - Source/KanbanE.Web/Signale/
verwandt:
  - A00021
  - A00022
  - A00031
domaene:
  - D00006
  - D00008
---

# Signale

## Verantwortung

Das Topic Signale besitzt die in der Instanz eingerichteten Signale (Schlüssel, Bezeichnung, Farbe, Reihenfolge) und ihre Pflege durch den Superadmin; das eingebaute Signal `due` gehört ihm als feste Zeile der Antwort, nicht der Tabelle.

## Schnittstellen

- eingehend: `SignaleLesen.LiesAsync()` aus `GET /api/signale` (jeder angemeldete Aufrufer), auch für I0067, I0069, I0110 als `SignalAuskunft`; Ergebnis: eingerichtete Signale in Anlegereihenfolge, `due` zuletzt
- eingehend: `SignalAnlegen`, `SignalAendern`, `SignalEntfernen` (je ein Einstieg, Ausgänge: `Angelegt | Geaendert | Entfernt | KeinRecht | SchluesselUngueltig | SchluesselReserviert | BezeichnungUngueltig | FarbeUngueltig | Unbekannt | SchluesselVergeben | BezeichnungVergeben | ZuViele | Eingebaut`) aus `POST/PUT/DELETE /api/signale[/{schluessel}]` ([A00003](A00003-host-und-api.md))
- ausgehend: `dbo.Signal` über [A00005 Datenzugriff](A00005-datenzugriff.md); `Instanzrecht.DarfSignalePflegen(benutzer)` aus [A00021 Benutzer](A00021-benutzer.md) (rein, `IstSuperadmin`); Zeit über `TimeProvider`; Protokollzeilen `signal.*` ([X00001](Aspekte/X00001-logging-und-diagnose.md))
- rein: `Signalschluessel`, `Signalbezeichnung`, `Signalfarbe` (Palette der 16 Klassenfarben)

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Recht, Fremdschlüssel auf den Benutzer)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00031 Aufgaben](A00031-aufgaben.md) nur als **Leser** von `SignalAuskunft` ab I0110; kein Fremdschlüssel von Aufgaben auf `dbo.Signal`

## Entscheidungen

- [ADR-0038: Signale der Instanz pflegen](../ADRs/0038-signale-der-instanz-pflegen-eigene-tabelle-schluessel-fest-farbe-aus-der-palette-entfernen-laesst-karten-unberuehrt-und-pflege-nur-mit-sitzung.md) — Akzeptiert, 2026-12-01

## Offene Fragen

- Bleiben Karten mit entferntem Signal als Text ohne Farbe stehen? Empfehlung: ja (ADR-0038, Fragen an den PO).
- Nur Palettenfarben für Signale, freie Farbe erst mit I0023? Empfehlung: ja (ADR-0038). Mit I0023 ([ADR-0039](../ADRs/0039-klassen-vorgabe-der-instanz-pflegen-eigene-tabelle-freie-farbe-als-hex-mit-kontrastprobe-gegen-die-abgeleitete-kartenflaeche-vorgabe-gilt-live-fuer-boards-ohne-eigene-klassen-und-entfernen-laesst-karten-unberuehrt.md)) ist die Kontrastprobe geklärt (Text auf abgeleiteter Kartenfläche); die freie Farbe gilt dort nur für Klassen, Signale bleiben bei der Palette, die Palette (`Farbpalette`) wird mit I0023 gemeinsam genutzt.
- Mit I0110 bekommt `dbo.Signal` eine `Id` als Primärschlüssel-Ziel, `AufgabeSignal` verweist darauf (ADR-0048, Entscheidung 5; Betreiber-Regel 2026-12-02).

## Notizen / Quellen

Topic-Ordner mit je einem Einstieg je Operation; rein: die drei Wertprüfungen. Datenhoheit: nur dieses Topic schreibt `dbo.Signal`. Erster Test (Einheit): `Signalschluessel` — „fragen“ gültig, „Fragen“, „1a“, „a-“, 25 Zeichen ungültig, „due“ und „any“ reserviert. Danach `Signalbezeichnung` (Trimmen, 1–60, Steuerzeichen) und `Signalfarbe` (16 Namen, Test liest `kd-tokens.css`). Integration gegen SQL Server: Anlegen, Umbenennen, Entfernen, zwei parallele Anlegungen desselben Schlüssels (eine 201, eine 409), Obergrenze 50. Akzeptanz: Kriterium von I0022 (Superadmin legt an, `GET` zeigt genau diese plus `due`; Nicht-Superadmin und Key beim Pflegen 403). Betrieb: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen, nie die Bezeichnung im Protokoll. Keine Zugriffsgrenze neu: gleiche wie Benutzer anlegen.
