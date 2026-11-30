---
id: D00048
name: Paket
status: Aktiv
sprache: de
verwandt: [D00012, D00047, D00049, D00050, D00051, D00054]
gebiet: Betrieb/Auslieferung
code: [Auslieferung/veroeffentlichen.sh, kanbanE-<version>-<rid>, kanbanE.beispiel.json]
---

# Paket

## Definition

Ein Paket ist das herunterladbare Archiv einer Plattform aus einem Release: unter Windows ein `zip`, unter Linux ein `tar.gz`, das genau einen Ordner `kanbanE-<version>-<rid>/` mit dem Programm, der Beispielkonfiguration, `LIESMICH.md`, `LICENSE` und den [Lizenzhinweisen](D00054-lizenzhinweise.md) `LIZENZEN.md` enthält und sonst nichts.

## ELI14

Ein Paket ist der Umschlag, in dem das fertige Programm für einen Rechner zum Herunterladen liegt.

## Bestandteile

- das Archiv `kanbanE-<version>-<rid>.zip` bzw. `.tar.gz`, benannt nach [Version](D00049-version.md) und Plattformkennung `win-x64` oder `linux-x64`
- darin genau ein Ordner `kanbanE-<version>-<rid>/` mit
  - der Programmdatei `kanbanE.exe` bzw. `kanbanE` (ausführbar)
  - `kanbanE.beispiel.json` (alle fünf Konfigurationsschlüssel mit Platzhaltern)
  - `LIESMICH.md` (Voraussetzungen, Start von Hand, Vertrauen des Stammzertifikats, kein Dienst, SmartScreen-Hinweis, `DOTNET_BUNDLE_EXTRACT_BASE_DIR`)
  - `LICENSE` (MIT)
  - `LIZENZEN.md` (die [Lizenzhinweise](D00054-lizenzhinweise.md); dieselben Bytes, die das Programm unter `/LIZENZEN.md` ausliefert)
- nichts sonst: kein `.pdb`, keine `web.config`, keine `*.staticwebassets.endpoints.json`, kein Geheimnis

## Beziehungen

- genau zwei Pakete je [Release](D00047-release.md); jedes trägt dieselbe [Version](D00049-version.md)
- enthält das Programm und die Beispielkonfiguration zur [Einrichtung](D00012-einrichtung.md)
- trägt die [Lizenzhinweise](D00054-lizenzhinweise.md) unverändert neben `LICENSE`; dieselben Bytes liefert das Programm unter `/LIZENZEN.md` aus
- wird von der [Prüfsummendatei](D00050-pruefsummendatei.md) und der [Herkunftsbescheinigung](D00051-herkunftsbescheinigung.md) geprüft

## Wechselwirkungen

- unter Linux braucht das Paket glibc, `libicu` und OpenSSL; ein erreichbarer SQL Server ist Voraussetzung und liegt nie im Paket
- der erste Start erzeugt die Zertifikate neben der Konfiguration; ohne Code-Signatur warnt SmartScreen unter Windows
- ein verändertes Byte lässt `sha256sum -c` `FAILED` melden
- `LIZENZEN.md` im Paket und die Antwort auf `/LIZENZEN.md` sind byte-gleich; weicht eines ab, wird der Auslieferungstest rot
- belegter Port → Exit-Code 4; unerreichbare Datenbank → Exit-Code 5

## Vorkommen in Anforderungen

- [R00015 Release ausliefern](../../Anforderungen/R00015-release-ausliefern.md) (Beschreibung, US-2, funktionale Anforderungen „Ein Paket enthält genau einen Ordner“, Kriterium „Paket und Prüfsumme“)
- [R00017 Lizenzhinweise mitliefern](../../Anforderungen/R00017-lizenzhinweise-mitliefern.md) (US-2, funktionale Anforderungen „Das Paket jedes Release enthält `LIZENZEN.md`“, Kriterium „Paket“)

## Notizen / Quellen

- Bestätigt: R00015, Beschreibung („Ein **Paket** ist das Archiv einer Plattform“), US-2, funktionale Anforderungen und Akzeptanzkriterien unter „Paket und Prüfsumme“; R00017, US-2, funktionale Anforderungen („Das Paket jedes Release enthält `LIZENZEN.md` neben `LICENSE`“) und Kriterium „Paket“.
- Belegt: [ADR-0023](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md), Entscheidung 2 (Inhalt und Voraussetzungen des Pakets), [ADR-0025](../ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md), Entscheidung 6 (Kopie von `LIZENZEN.md` in den Paketordner), [A00058 Auslieferung](../Architektur/A00058-auslieferung.md) und [A00060 Veröffentlichungsskript](../Architektur/A00060-veroeffentlichungsskript.md).
- Abgrenzung: Das entpackte Verzeichnis `kanbanE-<version>-<rid>/` ist der **Inhalt** des Pakets, nicht das Paket. Das Programm allein (eine Datei) ist kein Paket; das Paket ist der Umschlag samt Beispielkonfiguration, `LIESMICH.md`, `LICENSE` und [Lizenzhinweisen](D00054-lizenzhinweise.md). „Archiv“ meint umgangssprachlich dasselbe, bleibt aber mehrdeutig.
- Homonym: „Paket“ heißt in R00017, ADR-0025 und der WBS an vielen Stellen auch das **NuGet-Paket** (Serilog 4.4.0, Azure.Core 1.38.0), also eine Abhängigkeit im Programm; dieser Eintrag meint nur das Auslieferungspaket. Die Trennung ist offen (Bericht Karte #165 an den architekt).
- Nicht verwenden: „Archiv“ für das entpackte Verzeichnis; „Installationspaket“ — nichts wird installiert, die Migrationen spielt das Programm beim Start selbst ein (wie [Einrichtung](D00012-einrichtung.md)).
- Oberfläche (de): keine Oberfläche; Vorschlag `LIESMICH.md`: „`kanbanE-1.2.3-linux-x64.tar.gz` ist das Paket für Linux x64; es enthält das Programm, eine Beispielkonfiguration, diese Anleitung, die Lizenz und die Lizenzhinweise.“ Der Release-Text nennt die beiden Dateinamen.
