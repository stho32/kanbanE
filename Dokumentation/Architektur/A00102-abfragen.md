---
id: A00102
name: Abfragen
code: KanbanE.BL/Abfragen
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Abfragen/
verwandt:
  - A00092
  - A00094
  - A00028
  - A00053
  - A00003
domaene: []
---

# Abfragen

## Verantwortung

Das Topic `Abfragen` bringt einen einzelnen Abfrageparameter (Hülle, Zahl oder Suchtext) in seine Leseform oder meldet ihn als ungültig.

## Schnittstellen

- eingehend: `Abfragewert.Aus(IReadOnlyList<string?>)` → `Abfragewert(Text, KommtMehrfach)`; aufgerufen von jedem Endpunkt, der Abfrageparameter liest ([A00003](A00003-host-und-api.md))
- eingehend: `Ziffernspanne.Lies(Abfragewert, long vorgabe, long kleinste, long groesste)` → Zahl oder ungültig; aufgerufen von `Benutzerlistenpruefung`, `Verlaufsgrenze` ([A00092](A00092-benutzerverwaltung.md)), `Personenlistenpruefung` ([A00094](A00094-personen-lesen.md)), `Leseformpruefung` ([A00028](A00028-board-ansehen.md)), später `Kommentarseitenwahl` (I0105)
- eingehend: `Suchtext.Lies(Abfragewert, int hoechsteLaenge)` → `Fehlt | Leer | Text(wert, laenge) | Ungueltig`; aufgerufen von den Listen- und Suchprüfungen derselben Topics
- ausgehend: Zeichenfolgen-Prüfung des Topics `Fremdtext` (A00101, ADR-0052, Zweig `karte/208`) — erst ab Schritt 3 der ADR-0053; vorher die eine eigene Zeichenprüfung in `Suchtext`
- keine Datenbank, keine Uhr, keine Konfiguration

## Abhaengigkeiten

- nur `Fremdtext` (ab Schritt 3); kein anderes Topic. Alle Topics mit Listen hängen von `Abfragen` ab, nie umgekehrt (R6 Blatt, [ADR-0053](../ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md))

## Entscheidungen

- [ADR-0053: Leseform der Abfrageparameter — neutrales Topic `Abfragen`, Suchtext nach der Einzeilerregel, Zahlen ohne führende Null, Zyklenprobe transitiv](../ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md) — Akzeptiert, 2026-12-03

## Offene Fragen

- Fragen 1–4 der ADR-0053 an den product-owner (Rand-Leerraum mit Zeilenwechsel, Obergrenze der Seite, Akzente, `Cf` im Suchtext); bis zur Antwort gilt die Empfehlung.

## Notizen / Quellen

Löst ab: `Benutzerverwaltung/Abfragewert.cs`, `Benutzerverwaltung/Suchtextregel.cs`, `Personen/Verzeichnis/Lesewert.cs`, `Personen/Verzeichnis/Personensuchtext.cs`, die privaten `LiesZahlInSpanne` in `Benutzerlistenpruefung.cs`, `Personenlistenpruefung.cs`, `Boards/Ansicht/Leseformpruefung.cs`, `Benutzerverwaltung/Verlauf/Verlaufsgrenze.cs` und `Boardleseendpunkt.Wert` (Komma-Verbindung). Codes, Vorgaben, Grenzen und Rangfolge bleiben beim Weg.

Erster Test (Einheit, kein Provider): `Ziffernspanne.Lies(new("01", false), 1, 1, 100)` → ungültig; `new("100", false)` → 100; `new(null, false)` → 1; `new(null, true)` → ungültig. `Suchtext.Lies(new("\tJonas ", false), 64)` → `Text("Jonas", 5)`; `new("a\tb", false)` → ungültig; `new("\n", false)` → `Leer`; 64 UTF-16-Einheiten → Text, 65 → ungültig.

Betrieb: nichts zu starten, nichts zu konfigurieren; Abweisungen protokolliert der Weg (Code, nie der Suchtext im Wortlaut).
