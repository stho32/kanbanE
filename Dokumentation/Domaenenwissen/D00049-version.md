---
id: D00049
name: Version
status: Aktiv
sprache: de
verwandt: [D00026, D00047, D00048]
gebiet: Betrieb/Auslieferung
code: [Programmversion, Instanzauskunft, KANBANE_ERWARTETE_VERSION]
---

# Version

## Definition

Die Version ist die Zahl `<major>.<minor>.<patch>`, die ein Release, seine Pakete und das laufende Programm tragen; sie hat genau eine Quelle, den Tag `v<major>.<minor>.<patch>` auf `main`. Ein Stand ohne Tag meldet den Entwicklungsstand `0.1.0`.

## ELI14

Die Version ist die Nummer, an der der Betreiber erkennt, welcher geprüfte Stand gerade läuft.

## Bestandteile

- drei durch Punkte getrennte Zahlen ohne führende Nullen und ohne Vorabkennung: `v0.0.0` und `v10.0.27` sind gültig, `v1.2`, `1.2.3`, `v1.2.3-rc1`, `v1.2.3.4` und `v01.2.3` nicht
- im Programm das Feld `version` in `GET /api/instanz` und `version="…"` in der Protokollzeile `start.bereit`
- im Dateinamen jedes [Pakets](D00048-paket.md) und in `KANBANE_ERWARTETE_VERSION` der Auslieferungsprüfung; als Tag `v<version>` im Namen des [Release](D00047-release.md)

## Beziehungen

- genau eine Version je [Release](D00047-release.md); jedes [Paket](D00048-paket.md) und das Programm darin nennen dieselbe
- wird aus dem Tag abgeleitet (Technik), nicht gepflegt; `Source/Directory.Build.props` bleibt `0.1.0`
- erscheint in der Protokollzeile `start.bereit` ([Ereignisname (Protokoll)](D00026-ereignisname-protokoll.md))

## Wechselwirkungen

- ein Tag, der nicht der Form entspricht, bricht vor dem Bau ab; der Zielordner bleibt leer
- weil die Zahl nur aus dem Tag kommt, können Programm, Paketname und Release nicht auseinanderlaufen
- der Akzeptanztest prüft die genaue Zahl, nicht nur ihre Form; ein ohne Skript gebautes Programm meldet `0.1.0`

## Vorkommen in Anforderungen

- [R00015 Release ausliefern](../../Anforderungen/R00015-release-ausliefern.md) (Beschreibung, US-2, US-3, funktionale Anforderungen „Die Version hat genau eine Quelle“, Kriterien unter „Version“)

## Notizen / Quellen

- Bestätigt: R00015, Beschreibung, funktionale Anforderungen (Tag-Muster, eine Quelle) und Akzeptanzkriterien unter „Version“.
- Belegt: [ADR-0023](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md), Entscheidung 3 und Abschnitt „Erprobt“ (Probe `-p:Version=1.2.3` → `1.2.3` in Antwort und Startzeile); [A00016 Instanz](../Architektur/A00016-instanz.md).
- Beobachtet: `Programmversion.Lies()` liest `AssemblyInformationalVersion`; `Instanzauskunft.Version`; die Zeile `start.bereit … version=…` in `Webanwendung.cs`; `Source/Directory.Build.props` trägt `0.1.0`.
- Abgrenzung: Der **Tag** ist das Git-Mittel, mit dem der Betreiber die Version setzt; das Fachwort für die Zahl ist Version. Der Entwicklungsstand `0.1.0` ist keine Version eines Release.
- Nicht verwenden: „Tag“ als Name der Version; „Build-Nummer“ — gibt es nicht; „Release-Nummer“ — es gibt nur die Version; „Vorabversion“ — nicht vorgesehen.
- Oberfläche (de): keine Oberfläche; `GET /api/instanz` liefert `"version": "1.2.3"`, die Startzeile `start.bereit … version="1.2.3"`; Vorschlag `LIESMICH.md`: „Die Version dieses Pakets ist 1.2.3.“
