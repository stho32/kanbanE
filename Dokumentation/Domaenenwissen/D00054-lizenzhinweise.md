---
id: D00054
name: Lizenzhinweise
status: Aktiv
sprache: de
verwandt: [D00012, D00013, D00047, D00048]
gebiet: Betrieb/Auslieferung
code: [KanbanE.Web/wwwroot/LIZENZEN.md, KanbanE.Tools lizenzen, KanbanE.Tools/Lizenztexte]
---

# Lizenzhinweise

## Definition

Die Lizenzhinweise sind die eine Datei `LIZENZEN.md`, die das Programm ohne Anmeldung unter `/LIZENZEN.md` ausliefert und die im [Paket](D00048-paket.md) jedes [Release](D00047-release.md) neben `LICENSE` liegt. Sie nennen kanbanE unter der MIT-Lizenz, jede eingebettete Schriftfamilie und jedes im Programm enthaltene NuGet-Paket mit Lizenzausdruck, Urheber und vollem Lizenztext; sie entstehen aus dem Programm selbst und werden nie von Hand geschrieben.

## ELI14

Die Lizenzhinweise sind der Beipackzettel des Programms: eine Datei, die für jeden fremden Bestandteil sagt, unter welchen Bedingungen er mitgegeben werden darf — mit dem ganzen Lizenztext, nicht nur dem Namen.

## Bestandteile

- Kopf: die MIT-Lizenz von kanbanE, wörtlich wie `LICENSE` („Copyright (c) 2026 Stefan Hoffmann“)
- „Schriften“: jede Schriftfamilie (heute IBM Plex Sans und IBM Plex Mono) mit Urheber und der SIL Open Font License 1.1 im Volltext
- „Übernommene Gestaltung“: die aus kanbanD übernommenen Teile mit ihrer MIT-Lizenz
- „Pakete“: je NuGet-Paket Name, Version, Lizenzausdruck und Urheber, wo die Quelle einen nennt (die Serilog-Senken nennen keinen); die Hinweisdateien eines Pakets (`NOTICE*`, `LICENSE*`) stehen unter ihm
- „Lizenztexte“: jeder verschiedene Lizenztext einmal vollständig — MIT-Vorlage, Apache License 2.0 und die „MICROSOFT SOFTWARE LICENSE TERMS“ der SNI-Bibliothek
- „Laufzeit“: die `THIRD-PARTY-NOTICES.TXT` der Laufzeitpakete für `win-x64` und `linux-x64` wörtlich, mit Name und Version
- die Liste ist eine Obermenge über Windows und Linux: ein nur auf einer Plattform vorkommendes Paket steht trotzdem darin
- die Datei wird committet und als `wwwroot/LIZENZEN.md` eingebettet; ausgeliefert wird sie als `text/plain; charset=utf-8`

## Beziehungen

- genau eine Datei je Programmstand; ihr Text ist im Repository sichtbar
- dieselben Bytes liegen im [Paket](D00048-paket.md) jedes [Release](D00047-release.md) neben `LICENSE` und antworten unter `/LIZENZEN.md`
- entstehen aus der Programmbeschreibung `KanbanE.Web.deps.json` (NuGet-Pakete), `wwwroot/fonts/`, `LICENSE` und den Standardtexten, nicht aus einer Liste von Hand
- sind ohne [Sitzung](D00013-sitzung.md) und bei offener [Einrichtung](D00012-einrichtung.md) lesbar
- jede Seite der Oberfläche (Einrichtung, Anmeldung, Board) trägt einen Verweis „Lizenzen“, der sie in einem neuen Tab öffnet

## Wechselwirkungen

- kommt ein NuGet-Paket oder eine Schriftfamilie dazu, ohne dass die Datei erneuert wird, wird der Akzeptanztest gegen die Programmbeschreibung rot und damit das Gate
- ein unbekannter Lizenzausdruck bricht die Erzeugung ab und nennt das Paket; nichts wird still übersprungen, die bisherige Datei bleibt unverändert
- ein geändertes Zeichen in der committeten Datei lässt `lizenzen --pruefen` mit Ausgang 1 enden; die Datei bleibt dabei unverändert
- nur `text/plain; charset=utf-8` macht die Umlaute lesbar; ohne Zeichensatz zeigt der Browser „OberflÃ¤che“

## Vorkommen in Anforderungen

- [R00017 Lizenzhinweise mitliefern](../../Anforderungen/R00017-lizenzhinweise-mitliefern.md), Beschreibung, „Hinweis zum Domänenwissen“, US-1 bis US-3, funktionale Anforderungen und Kriterien

## Notizen / Quellen

- Bestätigt: R00017, Beschreibung („die eine Datei `LIZENZEN.md`“), US-1 bis US-3 und funktionale Anforderungen („Die Lizenzhinweise sind eine Datei …“); der Verweis in der Oberfläche heißt „Lizenzen“.
- Belegt: [ADR-0025](../ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md), Entscheidungen 1 bis 6, besonders 1 (Aufbau) und 4 (Prüfung); Bausteine [A00064](../Architektur/A00064-lizenzhinweise.md), [A00065](../Architektur/A00065-lizenzgenerator.md) und [A00066](../Architektur/A00066-lizenzpruefung.md).
- Beobachtet: im Stand 6d79326 (vor dem Bau der Karte) hat `Source/KanbanE.Web/wwwroot/LIZENZEN.md` 513 Byte, nennt nur die MIT-Lizenz von kanbanE und verweist für die Schriften auf `fonts/LICENSE-OFL.txt`, kein NuGet-Paket; `index.html` trägt keinen Verweis; `/LIZENZEN.md` antwortet 200 mit `text/markdown` ohne `charset` (Probe in ADR-0025, „Erprobt“).
- Abgrenzung: Die einzelne **Lizenz** (MIT, Apache-2.0, OFL 1.1, die Microsoft-Bedingungen) ist der Rechtstext eines Teils; die **Lizenzhinweise** sind die Datei, die alle diese Texte mit ihren Trägern zusammenführt. Nicht zu verwechseln mit der [Herkunftsbescheinigung](D00051-herkunftsbescheinigung.md), die belegt, woher ein Paket kommt, und der [Prüfsummendatei](D00050-pruefsummendatei.md), die belegt, dass es unverändert ist; die Lizenzhinweise sagen, unter welchen Bedingungen ein Teil weitergegeben werden darf.
- Homonym: „Paket“ heißt in R00017 und ADR-0025 an vielen Stellen auch das **NuGet-Paket**, also eine Abhängigkeit im Programm, nicht das Auslieferungspaket des Eintrags [Paket](D00048-paket.md). Die Trennung ist offen (Bericht Karte #165 an den architekt).
- Nicht verwenden: „Lizenzdatei“ — mehrdeutig (die `LICENSE` von kanbanE, eine `LICENSE.txt` im NuGet-Paket, die `LIZENZEN.md`); „Lizenzliste“ — nennt nur Namen und Ausdrücke, die Lizenzhinweise tragen die Volltexte; „Lizenzen“ als Leitform — das ist der Kurztext des Verweises in der Oberfläche.
- Oberfläche (de): Verweis „Lizenzen“ in der Fußzeile (neuer Tab), auf Einrichtung, Anmeldung und Board; die geöffnete Datei erscheint als Text. Aussehen und Stelle der Fußzeile legt der gestalter fest (R00017, Offene Fragen).
- Offen: ob „Paket“ künftig „NuGet-Paket“ heißen soll, entscheidet der architekt (Homonym, oben); ebenso, ob „Programmbeschreibung“ (`KanbanE.Web.deps.json`) und „Orakel“ eigene Einträge bekommen.
