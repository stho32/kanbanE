---
id: A00016
name: Instanz
code: KanbanE.BL/Instanz
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Instanz/
verwandt:
  - A00086
domaene: []
---

# Instanz

## Verantwortung

Das Topic Instanz liefert Auskunft über die laufende Instanz: Adresse samt Version und den Gesundheitszustand von Datenbank und Ablageordner (I0009, ADR-0058).

## Schnittstellen

- eingehend: `InstanzInteractor.Auskunft()` aus `GET /api/instanz` ([A00003](A00003-host-und-api.md))
- ausgehend: die Programmversion aus `Programmversion` (Assembly-Metadaten, keine Datei); im Entwicklungsstand `0.1.0` aus `Directory.Build.props`, im ausgelieferten Programm die Version des Tags über `-p:Version` ([A00058 Auslieferung](A00058-auslieferung.md))
- eingehend (I0013, ADR-0036): `Einrichtungsstand.LiesAsync()` — `Superadmin | Ablage | Abgeschlossen`, gebildet aus `Einrichtung.Zustand()` ([A00021](A00021-benutzer.md)) und `Ablageordner.LiesAsync()` ([A00086](A00086-ablageordner.md)); ein positives Ergebnis wird gemerkt; `GET /api/instanz` nennt ihn im Feld `einrichtung` als `offen | ablage | abgeschlossen`; die Einrichtungssperre ([A00022](A00022-einrichtungssperre-und-sitzung-im-host.md)) fragt ihn
- ausgehend: Adresse und Schema aus [A00017 Konfiguration](A00017-konfiguration.md)
- eingehend (I0009, ADR-0058, geplant): `Instanzgesundheit.LiesAsync()` — `datenbank: ok|fehler`, `ablage: ok|fehler|offen`; ein gemeinsames Gedächtnis von 2 s, eine Prüfung zugleich, Gesamtfrist 3 s; Datenbank über `IDatenbankpruefung` (`SELECT 1`, Verbindungszeit 3 s, Fake im Test), Ablage über `Ablageordner.GesundheitAsync()` → `Ablagezustand` ([A00086](A00086-ablageordner.md)), nie der Pfad; `GET /api/instanz` antwortet immer 200, additiv um `datenbank` und `ablage`, bei toter Datenbank und nicht gemerktem Abschluss ist `einrichtung` = `unbekannt`; Protokollzeilen nur bei Wechsel: `datenbank.nicht-erreichbar ursache={Typ}`, `datenbank.wieder-erreichbar`

## Abhaengigkeiten

- [A00017 Konfiguration](A00017-konfiguration.md) (geplant)
- [A00086 Ablageordner](A00086-ablageordner.md) (Zustand ohne Pfad, I0009)
- Extern: Microsoft SQL Server (Probe `SELECT 1`) und der Ablageordner über `Ablagezustand` (I0009)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0005: HTTPS mit eigener Zertifizierungsstelle](../ADRs/0005-https-mit-eigener-ca.md) — Akzeptiert, 2026-11-28 (die Auskunft nennt `https://`)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0047: Ablageordner ändern](../ADRs/0047-ablageordner-aendern-neue-ablage-im-neuen-ordner-jede-datei-verweist-ueber-den-schluessel-auf-ihren-ordner-kein-umzug-durch-kanbane-nur-superadmin-mit-sitzung.md) — Akzeptiert, 2026-12-02 (die Zustandsoperation für I0009 entsteht in A00086; `GET /api/instanz` nennt nie den Pfad)
- [ADR-0058: Zustand in GET /api/instanz](../ADRs/0058-zustand-in-get-api-instanz-datenbank-mit-select-1-und-3-s-ablage-ueber-ablagezustand-ein-gemeinsames-gedaechtnis-von-2-s-mit-einer-pruefung-zugleich-immer-200-nur-ok-oder-fehler.md) — Akzeptiert, 2026-12-08 (Gedächtnis beim Verbraucher, 200 immer, kein Pfad)
- [ADR-0036: Ablageordner festlegen](../ADRs/0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md) — Akzeptiert, 2026-12-01 (Einrichtungsstand mit drei Schritten)
- [ADR-0023: Release ausliefern](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md) — Akzeptiert, 2026-11-30 (die Version kommt im Release nur aus dem Tag; `Programmversion` bleibt unverändert)

## Offene Fragen

- Keine für I0001.

## Notizen / Quellen

Erster Topic der Fachlogik und der einzige ohne Datenbank — damit der Walking Skeleton einen echten Weg durch alle Schichten hat (I0001, B0006). Topic-Root trägt den Einstieg (`InstanzInteractor`, eine Integration); `Instanzauskunft` und `Programmversion` liegen daneben, solange der Ordner klein ist. Unit-Tests in `KanbanE.BL.Tests/Instanz/` (D0001, D0002, D0004: Programmversion, Instanzauskunft, später Einstellungen).
