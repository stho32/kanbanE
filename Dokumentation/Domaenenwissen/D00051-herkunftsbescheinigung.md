---
id: D00051
name: Herkunftsbescheinigung
status: Aktiv
sprache: de
verwandt: [D00047, D00048, D00050]
gebiet: Betrieb/Auslieferung
code: [.github/workflows/release.yml, actions/attest-build-provenance]
---

# Herkunftsbescheinigung

## Definition

Die Herkunftsbescheinigung ist der von GitHub für ein Paket ausgestellte, signierte Nachweis, aus welchem Repository, Commit und Workflow-Lauf es gebaut wurde; sie hängt am Release und wird mit `gh attestation verify` geprüft. Sie belegt die Herkunft, nicht die Unversehrtheit — dafür steht die Prüfsummendatei.

## ELI14

Die Herkunftsbescheinigung ist der beglaubigte Zettel von GitHub, der sagt: Dieses Programm wurde wirklich aus diesem Stand dieses Projekts gebaut.

## Bestandteile

- je [Paket](D00048-paket.md) eine Bescheinigung, erzeugt im Job `veroeffentlichen` mit `actions/attest-build-provenance`
- Angaben zu Repository, Commit, Workflow-Lauf und dem Hash des Pakets, signiert von GitHub
- die Prüfung `gh attestation verify <paket> -R stho32/kanbanE`
- die Rechte `id-token: write` und `attestations: write`, nur in diesem Job

## Beziehungen

- gehört zum [Release](D00047-release.md); eine je [Paket](D00048-paket.md)
- ergänzt die [Prüfsummendatei](D00050-pruefsummendatei.md): Herkunft und Unversehrtheit
- entsteht vor `gh release create`

## Wechselwirkungen

- scheitert die Bescheinigung, entsteht kein Release; der Lauf wird auf demselben Tag wiederholt, der Tag nie verschoben
- `gh attestation verify` bestätigt beide Pakete nach dem ersten Tag
- sie setzt ein öffentliches Repository voraus; `stho32/kanbanE` ist öffentlich (Director, geprüft 2026-11-30)

## Vorkommen in Anforderungen

- [R00015 Release ausliefern](../../Anforderungen/R00015-release-ausliefern.md) (US-1, funktionale Anforderungen, Kriterien unter „Workflow“)

## Notizen / Quellen

- Bestätigt: R00015, Beschreibung, US-1, funktionale Anforderungen („die Herkunftsbescheinigung“) und Akzeptanzkriterien unter „Workflow“; WBS B0211 „Herkunftsbescheinigung“. Die Bezeichnung ist die deutsche Fassung von GitHubs „build provenance attestation“.
- Belegt: [ADR-0023](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md), Entscheidung 6 und offene Frage 1; [A00059 Release-Workflow](../Architektur/A00059-release-workflow.md).
- Beobachtet: Der Aufruf von `actions/attest-build-provenance` und `gh attestation verify` ist in ADR-0023 und R00015 aus dem Gedächtnis beschrieben, nicht abgerufen; der Probelauf auf GitHub ist die Gegenprobe (R00015, „Missing-Docs“).
- Abgrenzung: „Attestation“ ist GitHubs technischer Name und bleibt in Befehlen und Code stehen; das Fachwort ist Herkunftsbescheinigung. Sie ist weder das TLS-Zertifikat der Instanz (ADR-0005) noch eine Code-Signatur; eine Code-Signatur gibt es nicht (offene Frage in ADR-0023).
- Nicht verwenden: „Zertifikat“ für die Herkunftsbescheinigung — die Zertifikate der Instanz entstehen beim ersten Start; „Signatur“ — es gibt keine Code-Signatur.
- Oberfläche (de): keine Oberfläche; Vorschlag Release-Text: „Herkunft prüfen: `gh attestation verify kanbanE-1.2.3-linux-x64.tar.gz -R stho32/kanbanE`“.
