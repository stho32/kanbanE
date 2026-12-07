---
id: A00086
name: Ablageordner
code: KanbanE.BL/Ablage
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Ablage/
  - Source/KanbanE.Web/Einrichtung/
verwandt:
  - A00016
  - A00017
  - A00019
  - A00021
  - A00022
domaene: []
---

# Ablageordner

## Verantwortung

Das Topic Ablage besitzt die Ablageordner der Instanz: es nimmt den Pfad des Superadmins an, prüft ihn gegen verbotene Ziele und mit einer Schreibprobe, vermerkt den aufgelösten Pfad beim Festlegen genau einmal und führt jede spätere Änderung als neue Zeile (frühere Ordner bleiben als Zeilen, genau eine ist aktuell); es meldet den Zustand des aktuellen Ordners.

## Schnittstellen

- eingehend: `Ablageordner.FestlegenAsync(benutzer, pfad)` aus `POST /api/einrichtung/ablage` ([A00022](A00022-einrichtungssperre-und-sitzung-im-host.md)); Ergebnis: festgelegt mit aufgelöstem Pfad, ein Ausgang (`PfadUngueltig`, `NichtVorhanden`, `KeinOrdner`, `NichtErlaubt`, `NichtSchreibbar`, `Abgeschlossen`, `RechtFehlt`)
- eingehend: `Ablageordner.LiesAsync()` — der vermerkte Pfad oder keiner; Aufrufer: `Einrichtungsstand` ([A00016](A00016-instanz.md)), später I0009 und I0027
- eingehend (I0009): `Ablagepruefung.Pruefe(pfad, stufe)` — dieselbe Operation wie bei der Festlegung, mit der Stufe „Erreichbarkeit“ (kein Schreiben) oder „Schreibprobe“
- eingehend (ADR-0047, Karte #197, geplant): `Ablageordner.AendernAsync(benutzer, bisher, pfad)` aus `PUT /api/ablage` (nur Superadmin mit Sitzung); Ergebnis wie Festlegen plus `Ineinander`, `Unveraendert`, `InzwischenGeaendert`, `ZuViele`; eine Transaktion, kein Dateizugriff außer der Prüfung
- eingehend (ADR-0047, geplant): `Ablagezustand.LiesAsync()` — `erreichbar` (billig, jedes Mal), `schreibbar` (gemerkt, höchstens 60 s alt), Pfad nur für den Superadmin-Weg `GET /api/ablage`; Aufrufer später I0009 (ohne Pfad, anonym) und I0027
- eingehend (I0009, ADR-0058, geplant): `Ablageordner.GesundheitAsync()` → `Offen | Ok | Fehler` (liest die aktuelle Zeile, ruft `Ablagezustand`; `Ok` = erreichbar und schreibbar; kein Pfad); Aufrufer `Instanzgesundheit` ([A00016](A00016-instanz.md)) höchstens alle 2 s. Auflage im Bau: `Ablagezustand` startet je `AblageId` höchstens eine Untersuchung zugleich (heute je Aufruf ein neuer Arbeitsfaden, bei hängendem Dateisystem bleiben sie hängen)
- eingehend (ADR-0047, bindend für I0107/I0125/I0112/I0027): Dateieinträge tragen `AblageId` (Fremdschlüssel), nie den Pfad; sie fragen den Einstieg nach dem Pfad der Zeile
- ausgehend: `dbo.Ablage` (bis ADR-0036: eine Zeile `Id = 1`; ab ADR-0047: eine Zeile je Ordner mit Surrogat-Schlüssel, `Pfad` eindeutig, `AbgeloestAm`/`AbgeloestVonBenutzerId`, höchstens eine aktuelle Zeile durch gefilterten Index; Spalten `Pfad`, `FestgelegtAm`, `FestgelegtVonBenutzerId`) über [A00005 Datenzugriff](A00005-datenzugriff.md)
- ausgehend: `IAblagedateisystem` (Ort vorhanden und Ordner, Verweise auflösen, Probe anlegen/schreiben/lesen/löschen mit Zeitgrenze 10 s) — API-Klasse mit Interface, Fake im Test
- ausgehend: `Instanzrecht.DarfAblageFestlegen(benutzer)` aus dem Topic `Benutzer` ([A00021](A00021-benutzer.md), rein, `IstSuperadmin`)
- ausgehend: `GeschuetzteOrte` (Zertifikatsordner, Log-Ordner, Konfigurationsdatei, Programmordner, Systemordner) — ein Wert aus der Startkonfiguration, am Start gebildet ([A00019](A00019-zertifikate.md), [A00017](A00017-konfiguration.md))
- ausgehend: Zeit über `TimeProvider`; Protokollzeilen `einrichtung.ablage-festgelegt`, `einrichtung.abgewiesen`, `ablage.probe-rest` ([X00001](Aspekte/X00001-logging-und-diagnose.md))

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (`Instanzrecht`, Tabelle `Benutzer` für den Fremdschlüssel)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00017 Konfiguration](A00017-konfiguration.md) — nur die Orte, die geschützt sind; **kein** Schlüssel `ablage`
- Extern: Dateisystem des Servers

## Entscheidungen

- [ADR-0047: Ablageordner ändern](../ADRs/0047-ablageordner-aendern-neue-ablage-im-neuen-ordner-jede-datei-verweist-ueber-den-schluessel-auf-ihren-ordner-kein-umzug-durch-kanbane-nur-superadmin-mit-sitzung.md) — Akzeptiert, 2026-12-02
- [ADR-0058: Zustand in GET /api/instanz](../ADRs/0058-zustand-in-get-api-instanz-datenbank-mit-select-1-und-3-s-ablage-ueber-ablagezustand-ein-gemeinsames-gedaechtnis-von-2-s-mit-einer-pruefung-zugleich-immer-200-nur-ok-oder-fehler.md) — Akzeptiert, 2026-12-08 (Verbraucher des Zustands, Gedächtnis dort)
- [ADR-0036: Ablageordner festlegen](../ADRs/0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md) — Akzeptiert, 2026-12-01
- [ADR-0033: Stammzertifikat per Befehl ausgeben](../ADRs/0033-stammzertifikat-per-befehl-ausgeben-nur-ca-pem-ohne-konfigurationspruefung-keine-ausstellung-ziel-ausserhalb-des-zertifikatsordners.md) — Akzeptiert, 2026-12-01 (derselbe Pfadvergleich gegen den Zertifikatsordner)
- [ADR-0010: Einrichtung der Instanz, Passwort-Hash und serverseitige Sitzung](../ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- ~~Soll der Superadmin den Ordner später ändern können?~~ Ja (Auftrag des Betreibers 2026-12-02): ADR-0047, neue Ablage im neuen Ordner, kein Umzug durch kanbanE.
- Soll kanbanE Dateien später selbst umziehen? Empfehlung: nein, stattdessen „Ordner ist umgezogen“ mit I0027 (ADR-0047, Fragen an den PO).
- Darf kanbanE einen fehlenden Ordner anlegen? Empfehlung: nein (ADR-0036, Fragen an den PO).

## Notizen / Quellen

Topic-Ordner mit einem Einstieg (`Ablageordner`, eine Integration); rein: `Ablagepfad` (Zeichen, Länge, absolut, Normalisierung) und `GeschuetzteOrte` (Vergleich ganzer Pfadteile, nicht Zeichenketten-Anfang: `/srv/zertifikate-alt` liegt nicht in `/srv/zertifikate`); Dateisystemzugriff nur über `IAblagedateisystem`. Reihenfolge der Prüfung: billig vor teuer, die Verbotsprüfung zweimal (normalisiert, aufgelöst). Der Vermerk hängt nie an der Erreichbarkeit: ein späterer Wegfall des Ordners ändert den Zustand der Einrichtung nicht (I0009 meldet ihn, Dateizugriffe antworten 503 `ablage.nicht-erreichbar`). Erster Test: `Ablagepfad`-Einheitstest („relativer Pfad → `PfadUngueltig`, `/srv/a/../b/` → `/srv/b`“), danach `GeschuetzteOrte` und die Probe auf Wegwerf-Ordnern. Ändern (ADR-0047): kein Kopieren, kein Journal — Absturzfestigkeit kommt aus der einen Transaktion; ein laufender Schreibvorgang hält die `AblageId` der Zeile, die er zu Beginn las. Neue Eingabe an der Dateisystemgrenze: `PUT /api/ablage` (Angriffsmatrix durch den security-reviewer). Betrieb: kein eigener Start; Fehlerpfad sind die Codes und die Protokollzeilen. Sicherheitsgrenze: Eingabe von außen an einer Dateisystemgrenze, Angriffsmatrix durch den security-reviewer (`Dokumentation/Sicherheit/Angriffsmatrix-I0013.md`).
