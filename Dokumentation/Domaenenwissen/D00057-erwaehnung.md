---
id: D00057
name: Erwähnung
status: Aktiv
sprache: de
verwandt: [D00006, D00041, D00055]
gebiet: Aufgabe
code: [Kuerzelfolgen.AufgabenMitErwaehnung, Kuerzelfolgen.InfobereicheMitErwaehnung, KuerzelwechselRepository.ZaehleFolgenAsync]
---

# Erwähnung

## Definition

Eine Erwähnung ist hier eine Stelle im Freitext, an der `@` unmittelbar vor einem Personenkürzel steht. Sie wird ohne Unterscheidung von Groß- und Kleinschreibung erkannt: Nach dem Kürzel folgt das Textende oder ein Zeichen außerhalb von `a–z` und `0–9`, nachdem der Text kleingeschrieben wurde.

## ELI14

Wenn `pk` sein Kürzel wechselt, zählt `@PK` im Satz als Erwähnung, `@pkx` aber nicht, und der Satz bleibt unverändert.

## Bestandteile

- Für die Zählung wird der gespeicherte Text mit `LOWER` kleingeschrieben und dann binär verglichen (`Latin1_General_100_BIN2`, E5). Es gibt keine Grenze vor `@`: `mail@pk`, `@pk_` und `@pké` zählen für `pk`; `@pkx`, `@pk1`, `@pkX` und `@ｐｋ` zählen nicht.
- Gezählt wird je betroffener Aufgabe (Titel oder Beschreibung) und getrennt je betroffenem Info-Bereich, jeweils höchstens einmal. Mehrere Treffer im selben Inhalt oder in Titel und Beschreibung derselben Aufgabe erhöhen die Zahl nicht.

## Beziehungen

- Nennt ein [Kürzel](D00041-kuerzel.md) im Freitext einer [Aufgabe](D00006-aufgabe.md) oder eines Info-Bereichs.
- Geht als Anzahl betroffener Inhalte in die [Folgenwarnung](D00055-folgenwarnung.md) ein.

## Wechselwirkungen

- Ein Kürzelwechsel schreibt keine Erwähnung um. Die Zählung verändert weder den Text noch die Zuständigkeit.

## Vorkommen in Anforderungen

- [R00052 Kürzel ändern mit Folgenwarnung](../../Anforderungen/R00052-kuerzel-aendern-mit-folgenwarnung.md)

## Notizen / Quellen

- Abgrenzung: Eine Erwähnung ist keine per Id gespeicherte Zuständigkeit und kein auszuwertender `@`-Ausdruck in Schnelleingabe oder Filter. E5 beschreibt hier die Warnungszählung, nicht das Verhalten dieser anderen Eingaben.
- Bestätigt: R00052, „Funktionale Anforderungen“ (Erwähnung) und K2. Konkretisierung E5: [Angriffsmatrix I0199](../Sicherheit/Angriffsmatrix-I0199.md), Zeile 181.
- Beobachtet: `KuerzelwechselRepository.ZaehleFolgenAsync` und die Abfrage `ZaehleFolgen`; Regeltabelle in `KuerzelfolgenZaehlenTests`, Zeilen 34–49.
- Oberfläche (de): „Bleibt als Text stehen: Erwähnungen von @pk in 2 Aufgaben und 1 Info-Bereich.“ (Beispiel aus PO #202 und D0015).
