---
id: X00014
name: Texteingaben an der Grenze
art: Aspekt
geltung: Makro
befund: Uneinheitlich
hausantwort: ""
betrifft:
  - A00003
  - A00101
  - A00031
  - A00024
  - A00052
  - A00021
  - A00087
  - A00088
  - A00089
  - A00086
  - A00096
  - A00155
  - A00159
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Jsonanfrage.cs
  - Source/KanbanE.BL/Aufgaben/Einzeilertext.cs
  - Dokumentation/ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md
---

# Texteingaben an der Grenze

## Hausantwort

Keine — die Vorlage legt nur die Fehlerform fest ([X00004](X00004-fehlerbehandlung.md)); entschieden in [ADR-0052](../../ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md).

## Systemantwort

- Jeder JSON-Körper geht durch die Tür `Jsonanfrage.LiesObjekt` (bzw. `Jsonanfrage.IstTextgueltig` für Leser mit eigenem `Utf8JsonReader`): eine Zeichenkette oder ein Feldname ohne gültiges Unicode (einzelnes Surrogat, ungültiges UTF-8) ist 400 `anfrage.ungueltig`, vor jeder Fachlogik.
- Jeder einzeilige Fremdtext läuft durch `Einzeiler` im Topic Fremdtext ([A00101](../A00101-fremdtext.md)): verboten `Cc`, `Zl`, `Zp`, `Cf`, Surrogate; einzige Ausnahme ZWJ/ZWNJ zwischen sichtbaren Zeichen; NFC, Trim, ein sichtbares Zeichen. Code und Länge gehören dem Feld.
- Der Fremdschlüssel `key` beim Anlegen (I0039, [A00155](../A00155-aufgabe-schluessel.md)) ist ein einzeiliges Feld: `Einzeiler`, 1 bis 128 Codepunkte, gespeichert binär verglichen (`COLLATE Latin1_General_100_BIN2`); Form und Speicherform macht eine Funktion für Vorabfrage und Einfügen.
- Der Rohtext der Schnelleingabe ([A00159](../A00159-schnelleingabe.md), ADR-0104) geht als Einzeiler durch dieselbe Tür, ist auf 2 000 Codepunkte begrenzt (vor jeder Abfrage) und wird von einem linearen Scanner zerlegt; Schlüsselwörter und Datumswörter ordinal-invariant, Bezüge binär.
- Mehrzeilige Texte (`beschreibung`, Info `text`) und Geheimnisse (`passwort`) haben eigene Regeln; für sie gilt nur die Tür.
- Gespeicherte Altwerte werden nicht umgeschrieben und beim Lesen nicht geprüft.

## Abweichungen

Stand `main` 4408caf, bis die Karten #208 und #193/#207 gebaut sind:

- A00003, `Source/KanbanE.Web/Aufgaben/Aufgabenendpunkt.cs:104`: `GetString()` ohne Schutz — Surrogat in `zustaendige` → 500 (#208).
- A00003, `Source/KanbanE.Web/Jsonanfrage.cs:88`: `TryGetProperty` wirft, wenn ein Feldname ein Surrogat trägt → 500 für jeden Weg über `Textfeld` (#208).
- A00021, `Source/KanbanE.Web/Benutzer/Keyendpunkt.cs:72`: `feld.Name` und `NameEquals` ohne Schutz → 500.
- A00003, `Source/KanbanE.Web/Aufgaben/Aenderungsanfrageleser.cs:153`: eigener Schutz für Namen und Werte (#102) mit Feldcodes statt Tür.
- A00096, `Source/KanbanE.BL/Boards/Rechte/Verwaltung/Stufeneingabe.cs:40`: eigener `Utf8JsonReader` über den Körper in der Fachlogik, eigener Schutz.
- A00024, `Source/KanbanE.BL/Boards/Boardtitelpruefung.cs:87`: keine Zeichenprüfung — Steuerzeichen, Zeilentrenner und Bidi im Boardtitel werden angenommen.
- A00088, `Source/KanbanE.BL/Klassenvorgabe/Klassenwerte.cs:36` und A00087, `Source/KanbanE.BL/Signale/Signalwerte.cs:50`: Prüfung je `char`, Bidi und Cf erlaubt (#207).
- A00089, `Source/KanbanE.BL/Anwendungsregister/Wertregeln.cs:75`: Prüfung je `char`, Bidi und Cf erlaubt.
- A00052, `Source/KanbanE.BL/Personen/Personenname.cs:10`: nur `char.IsControl`, U+2028/9, Bidi und Cf erlaubt (#193).
- A00021, `Source/KanbanE.BL/Benutzer/Keys/Keyname.cs:9`: nur `char.IsControl`.
- A00031, `Source/KanbanE.BL/Aufgaben/Einzeilertext.cs:65`: Bidi-Steuer verboten, übrige Cf (U+200B, U+FEFF, LRM/RLM) erlaubt; `Labelregel.cs:43` prüft zusätzlich je `char`.

## Offene Fragen

- Fragen 1–4 der ADR-0052 an den product-owner (Code für Surrogate, ZWJ/ZWNJ-Ausnahme, LRM/RLM in Titeln, Altwerte); bis zur Antwort gilt die Empfehlung.

## Notizen / Quellen

Durchsetzung (Makro): (a) Architekturtest R10 — JSON-Parser (`JsonDocument.Parse`, `Utf8JsonReader`, `JsonNode.Parse`, `JsonSerializer.Deserialize`, `ReadFromJsonAsync`) in `KanbanE.Web` und `KanbanE.BL` nur in `Jsonanfrage.cs` und benannten Lesern eigener Dokumente; Mutant: Endpunkt parst selbst → rot. (b) Architekturtest R11 — `char.IsControl`, `GetUnicodeCategory`, U+2028/U+2029-Literale und Bidi-Bereiche in `KanbanE.BL` nur unter `Fremdtext/` (benannte Ausnahmen mit Grund); Mutant: `Personenname` prüft selbst → rot. (c) Akzeptanz-Abtastung über die Beispieltabelle der Beschreibungsprüfung ([A00063](../A00063-beschreibungspruefung.md)), je Weg mit Körper Surrogat im Namen, in jedem Wert und als rohes UTF-8 → 400 `anfrage.ungueltig`; je als einzeilig markiertem Feld U+202E, U+200B, U+2028, U+0007 → 400 mit Feldcode; ein Feld ohne Art lässt den Test scheitern. (d) Review-Punkt des security-reviewer. Nummern R10/R11 sind über `main` und alle `karte/*` frei (Stand 2026-12-03, höchste R9).
