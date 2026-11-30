---
id: D00047
name: Release
status: Aktiv
sprache: de
verwandt: [D00012, D00048, D00049, D00050, D00051]
gebiet: Betrieb/Auslieferung
code: [.github/workflows/release.yml, veroeffentlichen, gh release create]
---

# Release

## Definition

Ein Release ist die Veröffentlichung genau einer Version zu einem Tag auf `main`: zwei Pakete (Windows und Linux), eine Prüfsummendatei und je Paket eine Herkunftsbescheinigung, an einem Ort auf GitHub. Es entsteht nur, wenn beide Programme gebaut und gestartet sind; ein Tag, der keine Version ist oder dessen Commit nicht auf `main` liegt, erzeugt keines.

## ELI14

Ein Release ist das Regal im Internet, in dem zu einer Versionsnummer das fertige Programm für Windows und für Linux samt Prüfsummen zum Herunterladen liegt.

## Bestandteile

- der Tag `v<version>` als Name des Release; er trägt die [Version](D00049-version.md)
- zwei [Pakete](D00048-paket.md): `kanbanE-<version>-win-x64.zip` und `kanbanE-<version>-linux-x64.tar.gz`
- eine [Prüfsummendatei](D00050-pruefsummendatei.md) `SHA256SUMS.txt` über beide Pakete
- je Paket eine [Herkunftsbescheinigung](D00051-herkunftsbescheinigung.md)
- die von GitHub erzeugten Anmerkungen (`--generate-notes`)

## Beziehungen

- gehört zu genau einem Tag und trägt genau eine [Version](D00049-version.md)
- besteht aus genau zwei [Paketen](D00048-paket.md), einer [Prüfsummendatei](D00050-pruefsummendatei.md) und zwei [Herkunftsbescheinigungen](D00051-herkunftsbescheinigung.md)
- liegt im Repository `stho32/kanbanE` auf GitHub; die Pakete führen nach dem Entpacken in die [Einrichtung](D00012-einrichtung.md)

## Wechselwirkungen

- entsteht erst, wenn der Job `pruefen` und der Bau beider Plattformen grün sind; ein halbes Release gibt es nicht
- scheitert eine Herkunftsbescheinigung, entsteht kein Release; der Lauf wird auf demselben Tag wiederholt, der Tag nie verschoben
- ein Probelauf per Hand (`workflow_dispatch`, Version `0.0.0`) baut und prüft, erzeugt aber weder Release noch Tag
- `gh release create --verify-tag` bricht ab, wenn der Tag fehlt oder das Release schon besteht
- ein Tag, dessen Commit nicht auf `origin/main` liegt, erzeugt kein Release

## Vorkommen in Anforderungen

- [R00015 Release ausliefern](../../Anforderungen/R00015-release-ausliefern.md) (US-1, US-4, funktionale Anforderungen, Kriterium „Workflow“)

## Notizen / Quellen

- Bestätigt: R00015, Beschreibung, US-1 „Ein Tag wird zum Release“, US-4 „Probelauf ohne Release“, funktionale Anforderungen und Akzeptanzkriterien unter „Workflow“.
- Belegt: [ADR-0023](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md), Entscheidungen 1 und 5, und [A00058 Auslieferung](../Architektur/A00058-auslieferung.md), [A00059 Release-Workflow](../Architektur/A00059-release-workflow.md).
- Abgrenzung: Die **Auslieferung** ([A00058](../Architektur/A00058-auslieferung.md), Verzeichnis `Auslieferung/`) ist der Ablauf und sein Ort, der aus einem Tag ein Release macht; das Release ist das veröffentlichte Ergebnis. Die **Veröffentlichung** ist der Vorgang (Job `veroeffentlichen`, `Auslieferung/veroeffentlichen.sh`), nicht das Ergebnis.
- Nicht verwenden: „Veröffentlichung“ für das Release — das ist der Vorgang; „Tag“ für das Release — der Tag ist der Auslöser im Git, das Release das Ergebnis.
- Oberfläche (de): keine Oberfläche; den Betreiber erreichen der Release-Text auf GitHub und das `LIESMICH.md`. Vorschlag Release-Text: „Release v1.2.3 — Programm für Windows und Linux, Prüfsummen und Herkunftsbescheinigung“; Vorschlag `LIESMICH.md`: „Dieses Paket gehört zum Release v1.2.3.“ (Wortlaut bis zur Textfreigabe ein Vorschlag).
