---
id: D00055
name: Folgenwarnung
status: Aktiv
sprache: de
verwandt: [D00008, D00041, D00056, D00057]
gebiet: Zugang und Rechte
code: [Kuerzelfolgen, KuerzelAendern.LiesFolgenAsync]
---

# Folgenwarnung

## Definition

Die Folgenwarnung ist die Vorschau, die dem Superadmin vor einem beabsichtigten Kürzelwechsel zeigt, welche Verknüpfungen erhalten bleiben und was mit dem bisherigen Kürzel nicht mehr funktioniert. Sie ist noch keine Änderung: Erst die ausdrückliche Bestätigung erlaubt den Wechsel.

## ELI14

Bevor du ein Kürzel änderst, siehst du, was von allein mitgeht, was du selbst nachziehen musst und warum das alte Kürzel nie wieder frei wird.

## Bestandteile

- „Folgt ohne Zutun“: Zahl der Zuständigkeiten; Rechte, API-Keys und Verlauf bleiben zugeordnet.
- „Bleibt als Text stehen“: getrennte Zahlen der Aufgaben und Info-Bereiche mit mindestens einer Erwähnung; keine Aufgabentitel, Board-Namen oder gefundenen Texte.
- „Läuft ins Leere“: feste Hinweise zu Agenten und Skripten mit dem bisherigen Wer-Kopf, Adressen, Lesezeichen, Schnelleingaben und Filtern mit dem bisherigen Kürzel. Diese Angaben werden nicht umgeschrieben oder gezählt. Bei Agenten steht dieser Hinweis zuerst; bei Menschen mit Benutzer steht „Folgt ohne Zutun“ zuerst, und Anmeldename und Passwort bleiben unverändert.
- Hinweis auf die dauerhafte Sperre, auch wenn nichts gefunden wurde; danach eine eigene Bestätigung.

## Beziehungen

- Geht dem Wechsel eines [Kürzels](D00041-kuerzel.md) durch den [Superadmin](D00008-superadmin.md) mit Sitzung voraus.
- Zählt Inhalte mit [Erwähnungen](D00057-erwaehnung.md) und kündigt an, dass der bisherige Wert ein [abgelöstes Kürzel](D00056-abgeloestes-kuerzel.md) wird.

## Wechselwirkungen

- Abbrechen oder nicht bestätigen lässt das Kürzel unverändert. Ein anderes neues Kürzel nach der Warnung verwirft die Bestätigung.

## Vorkommen in Anforderungen

- [R00052 Kürzel ändern mit Folgenwarnung](../../Anforderungen/R00052-kuerzel-aendern-mit-folgenwarnung.md)

## Notizen / Quellen

- Abgrenzung: Die Folgenwarnung ist weder eine Fehlermeldung noch schon die Bestätigung. Sie zählt betroffene gespeicherte Inhalte, nicht externe Verweise.
- Bestätigt: R00052, US-2, K2–K3 und „Hinweise für den gestalter“; [PO #202](../../AI-Team/po-entscheidungen.md), 2026-12-03, Zeilen 162 und 164; Artboards [D0015](../Wireframes/D0015.dc.html#kuerzel-warnung) und [D0004](../Wireframes/D0004.dc.html#benutzer-kuerzel-warnung).
- Oberfläche (de): „Folgen der Änderung“; Ankreuzfeld „Ich habe die Folgen gelesen und will das Kürzel ändern.“; Leerfall „Keine Zuständigkeiten.“ und z. B. „Keine Erwähnungen von @entw gefunden.“
