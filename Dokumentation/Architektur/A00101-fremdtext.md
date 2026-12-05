---
id: A00101
name: Fremdtext
code: KanbanE.BL/Fremdtext
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Fremdtext/
verwandt:
  - A00003
  - A00031
  - A00024
  - A00052
  - A00087
  - A00088
  - A00089
  - A00086
domaene: []
---

# Fremdtext

## Verantwortung

Das Topic Fremdtext bringt jeden einzeiligen Fremdtext in seine Speicherform (NFC, getrimmt) oder weist ihn wegen unzulässiger Zeichen ab.

## Schnittstellen

- eingehend: `Einzeiler.Pruefe(string? roh)` → gültiger Text oder „ungültig“, ohne Wurf; aufgerufen von den Feldregeln `Titelregel`, `Labelregel` ([A00031](A00031-aufgaben.md)), `Boardtitelpruefung` ([A00024](A00024-boards.md)), `Klassenbezeichnung` ([A00088](A00088-klassen-vorgabe.md)), `Signalbezeichnung` ([A00087](A00087-signale.md)), `Anwendungsname` ([A00089](A00089-anwendungsregister.md)), `Personenname` ([A00052](A00052-personen.md), auch für Benutzer), `Keyname` ([A00021](A00021-benutzer.md))
- eingehend: `Zeichenklasse.IstVerboten(Rune)` bzw. eine Prüfung einer Zeichenfolge ohne NFC und Trim für Felder mit eigener Form (`Repositorytext`, `Ablagepfad` [A00086](A00086-ablageordner.md))
- ausgehend: keine — rein, ohne Datenbank, Uhr oder Konfiguration

## Abhaengigkeiten

- keine; die Topics der Felder hängen von Fremdtext ab, nie umgekehrt (R6)

## Entscheidungen

- [ADR-0052: Texteingaben härten — JSON-Tür, eine Einzeilerregel im Topic Fremdtext, Abtastung über jeden Weg mit Körper](../ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md) — Akzeptiert, 2026-12-03

## Offene Fragen

- ZWJ/ZWNJ zwischen sichtbaren Zeichen in Namen erlaubt (Empfehlung ja) und LRM/RLM/ALM auch in Titeln verboten (Empfehlung ja) — Fragen 2 und 3 der ADR an den product-owner.

## Notizen / Quellen

Ablauf: je `Rune` über `Rune.DecodeFromUtf16` mit Status (nie `EnumerateRunes`, das ersetzt ein einzelnes Surrogat still durch U+FFFD) → NFC → Trim → verboten `Cc`, `Zl`, `Zp`, `Cf`, ungültige Surrogate → einzige Ausnahme ZWJ/ZWNJ zwischen zwei sichtbaren Zeichen → mindestens ein Zeichen aus `L*`, `N*`, `P*`, `S*`. Länge, Eindeutigkeit und Fehlercode gehören der Feldregel. Löst `KanbanE.BL/Aufgaben/Einzeilertext.cs` ab (wandert hierher). Erster Test (Einheit, kein Provider): `"Alpha​"` ungültig, `"👨‍👩"` gültig, `"‍Alpha"` ungültig, `"a\ud800"` ungültig ohne Wurf, `"  Ä  "` (zerlegt) → `"Ä"` (NFC). Durchsetzung: Architekturtest R11 ([X00014](Aspekte/X00014-texteingaben-an-der-grenze.md)). Betrieb: nichts zu starten, nichts zu konfigurieren.

Client-Spiegel (Soll, Karte #230): `Source/KanbanE.Web/wwwroot/fremdtext.js` spiegelt nur die Anzeigeseite von `Zeichenklasse.IstSichtbar` (Füllzeichen U+115F, U+1160, U+3164, U+FFA0, U+2800 plus `L*`, `N*`, `P*`, `S*`) für Altwerte, die vor R00061 gespeichert wurden; die Regeln der Abweisung bleiben ausschließlich hier. Drift-Wächter: ein Test in `KanbanE.BL.Tests/Architektur` liest die Liste aus der Client-Datei und vergleicht sie mit `Zeichenklasse.IstFuellzeichen`.
