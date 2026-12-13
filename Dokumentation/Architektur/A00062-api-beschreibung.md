---
id: A00062
name: API-Beschreibung
code: KanbanE.Web/ApiBeschreibung.cs
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/ApiBeschreibung.cs
  - Source/KanbanE.Web/ApiWege.cs
  - Source/KanbanE.Web/Anmeldung/Anonymitaet.cs
verwandt:
  - A00022
  - A00063
domaene: []
blackbox: "Eine Handvoll kleiner Dateien im Root des Hosts (Metadatum, Transformer, drei Sichten); verfeinert wird erst, wenn sie wächst."
---

# API-Beschreibung

## Verantwortung

Die API-Beschreibung gibt jedem Aufrufer ohne Anmeldung eine einzige, aus der Routentabelle gewonnene Beschreibung aller Endpunkte in drei Sichten.

## Schnittstellen

- eingehend: `GET /api/openapi.json` → 200 `application/json`, OpenAPI `3.1.x` mit Pfaden, Parametern, Körpern, Antworten samt Fehlerform `{fehler}`, `security: []` und `x-anonym` je Operation; ohne `servers`
- eingehend: `GET /api/endpunkte` → 200 **Kurzform** `{ausweis, mehr, endpunkte: [{methode, pfad, anonym, zugangsgrenze, (wirkung, mindeststufe, nachtragsstufe wo belegt)}]}`, nach Pfad und Methode geordnet, nicht seitenweise, nur Felder mit endlichem Wertevorrat, höchstens 24 576 Byte und höchstens halb so groß wie die Vollform ([ADR-0090](../ADRs/0090-endpunkte-als-kurzform-ohne-freitext-einzelheiten-eines-wegs-mit-weg-die-bisherige-liste-mit-format-voll-eigene-grenzen-je-form.md))
- eingehend: `GET /api/endpunkte?format=voll` → 200 **Vollform** `{ausweis, endpunkte: […, zusammenfassung]}`, höchstens 49 152 Byte; `?format=kurz` = Standard
- eingehend: `GET /api/endpunkte?weg=<Pfad>` → 200 `{pfad, operationen: [{methode, anonym, zugangsgrenze, zusammenfassung, fehler, koerper?, abfragen?}]}` aus dem einmal gebauten Dokument, höchstens 16 384 Byte; unbekannter Pfad 404 `weg.unbekannt`; ungültige Abfrage (mehrfach, leer, über 256 Zeichen, `format` außer `kurz`/`voll`, `weg` mit `format`) 400 `anfrage.ungueltig`
- eingehend: `GET /api` → 200 `text/html`, vom Server aus demselben Dokument gerendert, ohne Skript und ohne Adresse außerhalb der Instanz, mit `Content-Security-Policy`
- eingehend (an die Endpunkte der anderen Komponenten): das Metadatum `.Beschreibe(zusammenfassung)`, `.Abfrage(name, text)`, `.Fehler(status, "code | code")` neben `Accepts<T>` und `Produces<T>`
- ausgehend: die Routentabelle des Hosts (`EndpointDataSource`) und `Anonymitaet` je Endpunkt; `Microsoft.AspNetCore.OpenApi` (≥ 10.0.11) erzeugt das Dokument
- ausgehend: Abfragewerte `weg` und `format` über `Abfragewert.Aus` ([A00102](A00102-abfragen.md), X00015); Kurzform, Vollform und die Tabelle Pfad → Bytes der Einzelheiten entstehen im selben einen Bau
- ausgehend: eine Zeile `api.beschreibung-gebaut anzahl=<n>` bei der ersten Erzeugung ([X00001](Aspekte/X00001-logging-und-diagnose.md))

## Abhaengigkeiten

- [A00003 Host und API](A00003-host-und-api.md)
- [A00022 Einrichtungssperre und Sitzung im Host](A00022-einrichtungssperre-und-sitzung-im-host.md) — die Pfadliste der freien Wege steht einmal in dieser Komponente
- [A00102 Abfragen](A00102-abfragen.md) — Leseform der Abfragewerte `weg` und `format`
- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md) — Stil der Seite aus `kd-tokens.css` und `kd-base.css`
- Extern: Paket `Microsoft.AspNetCore.OpenApi` (fest ≥ 10.0.11) mit `Microsoft.OpenApi`

## Entscheidungen

- [ADR-0090: Endpunkte als Kurzform](../ADRs/0090-endpunkte-als-kurzform-ohne-freitext-einzelheiten-eines-wegs-mit-weg-die-bisherige-liste-mit-format-voll-eigene-grenzen-je-form.md) — Akzeptiert, 2026-12-13 (Karte #287: Kurzform als Standard, `?weg=`, `?format=voll`, Grenzen je Form; Fragen 1–4 an den PO gelten nach Empfehlung)
- [ADR-0064: Mit API-Key aufrufen](../ADRs/0064-mit-api-key-aufrufen-datenwege-einzeln-per-auchmitkey-nach-regel-rechte-des-eigentuemers-key-schema-und-zugangsgrenze-in-der-beschreibung-strom-eigene-interaction.md) — Akzeptiert, 2026-12-08 (I0031: Schema `Key`, Zugangsgrenze je Weg, Kopf `ausweis`; Komponente [A00111](A00111-key-zugang-an-den-datenwegen.md))
- [ADR-0024: API-Beschreibung lesen](../ADRs/0024-api-beschreibung-lesen-openapi-aus-der-routentabelle-eigenes-metadatum-einmal-gebaut-und-seite-ohne-fremdcode.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Eigenes Wireframe für die Seite? Empfehlung: nein, schlichte Tabelle mit den Tokens (ADR-0024, offene Frage 1).
- Schema des API-Keys im Dokument kommt mit I0031 (ADR-0024, offene Frage 2); [ADR-0042](../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md) legt fest, woran die Beschreibung es erkennt: `.AuchMitKey()` am Weg ⇒ `security` nennt Sitzung und Key, sonst nur die Sitzung.

## Notizen / Quellen

Stand 2026-12-13: Schnittstelle `GET /api/endpunkte` oben beschreibt das Ziel nach ADR-0090 (noch nicht gebaut, Karte #287); gebaut ist die Vollform mit `ausweis`, `zugangsgrenze` und `zusammenfassung`. Die Kurzform trägt nur Felder mit endlichem Wertevorrat; ein Freitext gehört in Vollform und `?weg=`.

Der Baustein ersetzt den Helfer `ApiBeschreibung.cs` aus [A00003](A00003-host-und-api.md), der heute die drei Wege mit 404 mappt; `ApiWege.cs` bleibt als unabhängiger Leser der Routentabelle (Zeile `api.endpunkt`) das Orakel des Tests [A00063](A00063-beschreibungspruefung.md). Das Dokument wird beim ersten Aufruf einmal gebaut und als Bytes ausgeliefert; Bauen und Ausliefern gehören zusammen, weil der anonyme Weg keine Arbeit je Aufruf auslösen darf. Keine Fachregel, kein SQL (Grenzregel).
