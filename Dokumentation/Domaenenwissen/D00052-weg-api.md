---
id: D00052
name: Weg (API)
status: Aktiv
sprache: de
verwandt: [D00010, D00013, D00019, D00024, D00026, D00053]
gebiet: API
code: [ApiWege, api.endpunkt]
---

# Weg (API)

## Definition

Ein Weg ist ein Aufrufpunkt der REST-API: das Paar aus HTTP-Methode und Pfad unter `/api`, das die Instanz annimmt. Beim Start meldet ihn die Protokollzeile `api.endpunkt`, und in der [API-Beschreibung](D00053-api-beschreibung.md) steht er in allen drei Sichten.

## ELI14

Ein Weg sagt einem Programm, wie es die Instanz anspricht: welche Methode (etwa `GET`) und welche Adresse (etwa `/api/boards`) zusammen einen Aufruf ergeben.

## Bestandteile

- die Methode: das HTTP-Verb, etwa `GET`, `POST` oder `DELETE`
- der Pfad: beginnt mit `/api`, Platzhalter ohne Einschränkung (`/api/boards/{slug}/spalten/{id}/karten`, nicht `{id:int}`) und ohne Abfragezeichenkette
- in der Beschreibung je Weg: die Anonymität `immer` | `einrichtung` | `nein`, eine Zusammenfassung, Abfrageparameter, der gelesene Körper mit Schema und die Antworten samt Fehlercodes

## Beziehungen

- steht in der [API-Beschreibung](D00053-api-beschreibung.md) in jeder der drei Sichten genau einmal
- wird beim Start als [Protokollzeile](D00024-protokollzeile.md) mit dem [Ereignisnamen (Protokoll)](D00026-ereignisname-protokoll.md) `api.endpunkt` gemeldet; die Menge dieser Zeilen ohne den Fangweg ist das Orakel M des Vollständigkeitstests
- ist entweder anonym oder verlangt eine [Sitzung](D00013-sitzung.md) beziehungsweise einen [API-Key](D00019-api-key.md); das entscheidet die Anonymität am Weg
- die drei Wege der Beschreibung (`GET /api/openapi.json`, `GET /api/endpunkte`, `GET /api`) sind selbst Wege und stehen in ihr

## Wechselwirkungen

- ein neuer Weg erscheint ohne Handarbeit an einer zweiten Liste in allen drei Sichten, weil die Beschreibung aus der Routentabelle entsteht
- ein Weg ohne Zusammenfassung, ohne 2xx-Antwort oder ohne 401 bei `anonym` `nein` macht die Pflichtprüfung der Beschreibungsprüfung rot
- der Fangweg `/api/{**rest}` ist kein Weg und steht in keiner Sicht; er erscheint als einzige Zeile mit Methode `*` im Protokoll
- ändert sich die Anonymität eines Wegs, ändert sich `x-anonym` in der Beschreibung von selbst

## Vorkommen in Anforderungen

- [R00016 API-Beschreibung lesen](../../Anforderungen/R00016-api-beschreibung-lesen.md), „Beschreibung“, „Hinweis zum Domänenwissen“, funktionale Anforderungen und Kriterium „Vollständig“

## Notizen / Quellen

- Bestätigt: R00016, „Hinweis zum Domänenwissen“ — „Weg“ ist das Paar aus Methode und Pfad unter `/api`, so wie es die Protokollzeile `api.endpunkt` beim Start nennt; WBS I0033 und B0213.
- Belegt: [ADR-0024](../ADRs/0024-api-beschreibung-lesen-openapi-aus-der-routentabelle-eigenes-metadatum-einmal-gebaut-und-seite-ohne-fremdcode.md), Entscheidungen 2, 3 und 6 (Menge M, Fangweg als einzige Ausnahme); [A00062](../Architektur/A00062-api-beschreibung.md), [A00063](../Architektur/A00063-beschreibungspruefung.md).
- Beobachtet: `ApiWege.cs` schreibt je Methode und Pfad eine Zeile `api.endpunkt`; `MethodenDes` liefert `*`, wenn ein Endpunkt keine Methode nennt — so entsteht die Zeile des Fangwegs. `Anonymitaet` hält je Endpunkt `immer`, `einrichtung` oder `nein`.
- Abgrenzung: nicht der Netzwerk-Endpunkt (Kestrel lauscht auf einem Port, ADR-0005/A00019) und nicht der ASP.NET-Typ `RouteEndpoint` — der ist ein technischer Baustein der Routentabelle, kein Fachbegriff. Das allgemeine Wort „Weg“ (etwa ein Bedienweg) ist nicht gemeint.
- Nicht verwenden: „Endpunkt“ für den Weg — im Projekt bezeichnet Endpunkt auch den Netzwerk-Endpunkt und den Framework-Typ. Festgelegt und geduldet bleiben `api.endpunkt`, `/api/endpunkte` und das Antwortfeld `endpunkte` (Protokoll- und Antwortnamen, ROT; R00016 fixiert sie).
- Oberfläche (de): auf der lesbaren Seite je Weg eine Überschrift mit Methode und Pfad; der Wortlaut ist nicht festgelegt (R00016, nicht-funktionale Anforderungen; kein Wireframe).
