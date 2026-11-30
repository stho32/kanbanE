---
id: D00048
name: Paket
status: Aktiv
sprache: de
verwandt: [D00012, D00047, D00049, D00050, D00051]
gebiet: Betrieb/Auslieferung
code: [Auslieferung/veroeffentlichen.sh, kanbanE-<version>-<rid>, kanbanE.beispiel.json]
---

# Paket

## Definition

Ein Paket ist das herunterladbare Archiv einer Plattform aus einem Release: unter Windows ein `zip`, unter Linux ein `tar.gz`, das genau einen Ordner `kanbanE-<version>-<rid>/` mit dem Programm, der Beispielkonfiguration, `LIESMICH.md` und `LICENSE` enthält und sonst nichts.

## ELI14

Ein Paket ist der Umschlag, in dem das fertige Programm für einen Rechner zum Herunterladen liegt.

## Bestandteile

- das Archiv `kanbanE-<version>-<rid>.zip` bzw. `.tar.gz`, benannt nach [Version](D00049-version.md) und Plattformkennung `win-x64` oder `linux-x64`
- darin genau ein Ordner `kanbanE-<version>-<rid>/` mit
  - der Programmdatei `kanbanE.exe` bzw. `kanbanE` (ausführbar)
  - `kanbanE.beispiel.json` (alle fünf Konfigurationsschlüssel mit Platzhaltern)
  - `LIESMICH.md` (Voraussetzungen, Start von Hand, Vertrauen des Stammzertifikats, kein Dienst, SmartScreen-Hinweis, `DOTNET_BUNDLE_EXTRACT_BASE_DIR`)
  - `LICENSE` (MIT)
- nichts sonst: kein `.pdb`, keine `web.config`, keine `*.staticwebassets.endpoints.json`, kein Geheimnis

## Beziehungen

- genau zwei Pakete je [Release](D00047-release.md); jedes trägt dieselbe [Version](D00049-version.md)
- enthält das Programm und die Beispielkonfiguration zur [Einrichtung](D00012-einrichtung.md)
- wird von der [Prüfsummendatei](D00050-pruefsummendatei.md) und der [Herkunftsbescheinigung](D00051-herkunftsbescheinigung.md) geprüft

## Wechselwirkungen

- unter Linux braucht das Paket glibc, `libicu` und OpenSSL; ein erreichbarer SQL Server ist Voraussetzung und liegt nie im Paket
- der erste Start erzeugt die Zertifikate neben der Konfiguration; ohne Code-Signatur warnt SmartScreen unter Windows
- ein verändertes Byte lässt `sha256sum -c` `FAILED` melden
- belegter Port → Exit-Code 4; unerreichbare Datenbank → Exit-Code 5

## Vorkommen in Anforderungen

- [R00015 Release ausliefern](../../Anforderungen/R00015-release-ausliefern.md) (Beschreibung, US-2, funktionale Anforderungen „Ein Paket enthält genau einen Ordner“, Kriterium „Paket und Prüfsumme“)

## Notizen / Quellen

- Bestätigt: R00015, Beschreibung („Ein **Paket** ist das Archiv einer Plattform“), US-2, funktionale Anforderungen und Akzeptanzkriterien unter „Paket und Prüfsumme“.
- Belegt: [ADR-0023](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md), Entscheidung 2 (Inhalt und Voraussetzungen des Pakets), [A00058 Auslieferung](../Architektur/A00058-auslieferung.md) und [A00060 Veröffentlichungsskript](../Architektur/A00060-veroeffentlichungsskript.md).
- Abgrenzung: Das entpackte Verzeichnis `kanbanE-<version>-<rid>/` ist der **Inhalt** des Pakets, nicht das Paket. Das Programm allein (eine Datei) ist kein Paket; das Paket ist der Umschlag samt Beispielkonfiguration, `LIESMICH.md` und `LICENSE`. „Archiv“ meint umgangssprachlich dasselbe, bleibt aber mehrdeutig.
- Nicht verwenden: „Archiv“ für das entpackte Verzeichnis; „Installationspaket“ — nichts wird installiert, die Migrationen spielt das Programm beim Start selbst ein (wie [Einrichtung](D00012-einrichtung.md)).
- Oberfläche (de): keine Oberfläche; Vorschlag `LIESMICH.md`: „`kanbanE-1.2.3-linux-x64.tar.gz` ist das Paket für Linux x64; es enthält das Programm, eine Beispielkonfiguration, diese Anleitung und die Lizenz.“ Der Release-Text nennt die beiden Dateinamen.
