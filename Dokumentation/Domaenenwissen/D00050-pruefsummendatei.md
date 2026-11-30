---
id: D00050
name: Prüfsummendatei
status: Aktiv
sprache: de
verwandt: [D00047, D00048, D00051]
gebiet: Betrieb/Auslieferung
code: [SHA256SUMS.txt, Auslieferung/veroeffentlichen.sh]
---

# Prüfsummendatei

## Definition

Die Prüfsummendatei ist die Textdatei `SHA256SUMS.txt` eines Release, die für jedes Paket eine Zeile mit dessen SHA-256-Prüfsumme und Dateinamen im Format von `sha256sum -c` enthält. Sie hat genau so viele Zeilen, wie das Release Pakete hat — heute zwei.

## ELI14

Die Prüfsummendatei ist die Liste der Fingerabdrücke, mit der man nach dem Herunterladen prüft, ob ein Paket unverändert angekommen ist.

## Bestandteile

- je [Paket](D00048-paket.md) eine Zeile `<64 Hexziffern>  <dateiname>`, getrennt durch zwei Leerzeichen
- der Dateiname `SHA256SUMS.txt`
- zwei Zeilen bei zwei Paketen (Windows und Linux)

## Beziehungen

- gehört zu genau einem [Release](D00047-release.md) und hat eine Zeile je [Paket](D00048-paket.md)
- prüft die Unversehrtheit der Pakete; die Herkunft belegt die [Herkunftsbescheinigung](D00051-herkunftsbescheinigung.md)
- entsteht im Job `veroeffentlichen` (Befehl im Skript oder eigenes Skript, entscheidet der entwickler)

## Wechselwirkungen

- `sha256sum -c --ignore-missing SHA256SUMS.txt` meldet für beide Pakete `OK`
- ein verändertes Byte in einem Paket lässt `FAILED` erscheinen und den Befehl mit Exit-Code ungleich 0 enden
- sie ist keine Signatur: sie belegt Unversehrtheit, nicht Herkunft

## Vorkommen in Anforderungen

- [R00015 Release ausliefern](../../Anforderungen/R00015-release-ausliefern.md) (US-2, funktionale Anforderungen, Kriterium „Paket und Prüfsumme“)

## Notizen / Quellen

- Bestätigt: R00015, Beschreibung, US-2, funktionale Anforderungen und Akzeptanzkriterien unter „Paket und Prüfsumme“; WBS B0204 „Prüfsummendatei bilden“.
- Belegt: [ADR-0023](../ADRs/0023-release-ausliefern-tag-workflow-selbststaendiges-programm-version-aus-dem-tag-und-pruefung.md), Entscheidung 6 (Format von `sha256sum -c`) und [A00059 Release-Workflow](../Architektur/A00059-release-workflow.md).
- Abgrenzung: Die **Prüfsumme** ist der einzelne SHA-256-Wert (Technik); die Prüfsummendatei ist der Fachgegenstand des Release, den der Betreiber prüft. Eine Signatur gibt es nicht (offene Frage Code-Signatur in ADR-0023).
- Nicht verwenden: „Signatur“ für die Prüfsummendatei — sie ist unsigniert; „Hash-Datei“ — die Leitform ist Prüfsummendatei.
- Oberfläche (de): keine Oberfläche; Vorschlag `LIESMICH.md`: „Prüfen Sie das Paket mit `sha256sum -c --ignore-missing SHA256SUMS.txt`; die Zeile muss `OK` melden.“ Der Release-Text nennt `SHA256SUMS.txt`.
