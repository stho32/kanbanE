---
id: A00110
name: Letzte Nutzung der API-Keys
code: KanbanE.BL/Benutzer/Keys
ebene: Komponente
eltern: A00091
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Keys/Schluesselaufloesung.cs
  - Source/KanbanE.BL/Benutzer/Keys/ApiKeyRepository.cs
  - Source/KanbanE.Web/wwwroot/api-keys.js
verwandt:
  - A00091
  - A00005
  - A00022
domaene:
  - D00019
  - D00018
---

# Letzte Nutzung der API-Keys

## Verantwortung

Hält je Key den Zeitpunkt der letzten gelungenen Auflösung auf die Minute und die Person, als die zuletzt gehandelt wurde, und liefert beide mit der Key-Liste an den Eigentümer; die Auflösung wird dadurch nie langsamer im Normalfall und nie fehlbar.

## Schnittstellen

- eingehend: `Schluesselaufloesung.AufloesenAsync` ruft nach gelungener Auflösung (Key aktiv, Benutzer nicht gelöscht) `ApiKeyRepository.VermerkeNutzungAsync(keyId, minute, personId, ct)`, nur wenn der mitgelesene Zeitpunkt leer oder älter als die laufende Minute ist (oder die Person abweicht)
- ausgehend: ein bedingtes `UPDATE dbo.ApiKey` über `KeyId` (Anweisung in [ADR-0063](../ADRs/0063-letzte-nutzung-je-api-key-zeitpunkt-auf-die-minute-in-der-keyzeile-gelesen-mit-der-aufloesung-hoechstens-ein-bedingtes-update-je-key-und-minute-fehler-beim-schreiben-lassen-den-aufruf-gelten-person-der-handlung-mitgefuehrt.md)); Zeit über `TimeProvider`
- ausgehend (Lesen): `GET /api/wer/keys` liefert `zuletztBenutztAm` (`null` = nie) und `zuletztAls` (`{kuerzel, art}` oder `null`); `LEFT JOIN dbo.Person`
- Ereignisstrom (I0238, [ADR-0068](../ADRs/0068-ereignisstrom-mit-key-oeffnen-per-auchmitkey-herzschlag-und-rechtepruefung-ueber-eine-ausweispruefung-ohne-vermerk-und-zwischenspeicher-widerruf-spaetestens-am-herzschlag-schlussrahmen-nur-solange-der-ausweis-lebt-letzte-nutzung-nur-beim-oeffnen.md)): das Öffnen vermerkt wie jeder Aufruf; der Herzschlag prüft über `PruefeAsync` und vermerkt **nie** (Zähler der `UPDATE`-Aufrufe über mehrere Takte 0)
- Soll I0032 ([ADR-0072](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md) Frage 8, [A00120](A00120-handelnde-person.md)): der Vermerk zieht aus `AufloesenAsync` heraus. **Reihenfolge**: Key auflösen → Freigabe und Passwortpflicht prüfen → nur wenn bestanden Kopf auflösen (Lesen) → **genau ein** `VermerkeNutzung(key, personId?)` → erst dann die erste Abweisung schicken oder den Aufruf freigeben. Der Zeitpunkt wird also nach gültigem Key auch bei Abweisung (Freigabe, Passwort, Kopf) vermerkt (PO 7, wie im Bestand `Schluesselaufloesung.cs:61`); `personId` ist die handelnde Person nur bei zugelassenem Aufruf, sonst `null`. **Bedingung**: `UPDATE … SET ZuletztBenutztAm = @Minute, ZuletztAlsPersonId = COALESCE(@PersonId, ZuletztAlsPersonId) WHERE KeyId = @KeyId AND (ZuletztBenutztAm IS NULL OR ZuletztBenutztAm < @Minute)`; die Bedingung „Person gewechselt“ entfällt (zehn Rollen an einem Key schrieben sonst bei jedem Aufruf). Folge: abgewiesener erster Aufruf der Minute schreibt nur den Zeitpunkt, die Person bleibt; spätere Aufrufe derselben Minute schreiben nicht nach; „zuletzt als“ ist die Person des ersten Aufrufs der letzten Minute, der zugelassen war und die Minute eröffnete. **Zählerobergrenze für die Tests: höchstens 1 `UPDATE` je Key und Minute in jeder Mischung aus zugelassenen und abgewiesenen Aufrufen** (K15-Zähler ≤ 1); Fälle: abgewiesener Kopf als erster Aufruf ⇒ Zeitpunkt neu, Person unverändert, Zähler 1; danach zugelassener Aufruf derselben Minute ⇒ Zähler 1, Person unverändert; zugelassener Erster ⇒ Zeitpunkt und Person; Herzschlag des Stroms 0.

## Abhaengigkeiten

- [A00091 API-Keys](A00091-api-keys.md) (Eltern; Zeile `dbo.ApiKey`, Auflösung)
- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0063: Letzte Nutzung je API-Key](../ADRs/0063-letzte-nutzung-je-api-key-zeitpunkt-auf-die-minute-in-der-keyzeile-gelesen-mit-der-aufloesung-hoechstens-ein-bedingtes-update-je-key-und-minute-fehler-beim-schreiben-lassen-den-aufruf-gelten-person-der-handlung-mitgefuehrt.md) — Akzeptiert, 2026-12-08

## Offene Fragen

- PO-Fragen 1–4 aus ADR-0063 (Empfehlung jeweils ja bzw. „nie“).
- (I0032: entschieden — PO 5 und 7 vom 2026-12-11, siehe ADR-0072 Frage 8; benannte Schwäche: ist der erste Aufruf einer Minute abgewiesen, zeigt „zuletzt als“ die Person einer früheren Minute.)

## Notizen / Quellen

Datenhoheit: die Spalten `ZuletztBenutztAm` und `ZuletztAlsPersonId` gehören `dbo.ApiKey` und damit A00091. **Invarianten**: kein Zwischenspeicher der Auflösung (ADR-0062); ein Schreibfehler des Vermerkens lässt den Aufruf gelten und steht als `key.nutzung-nicht-vermerkt` im Protokoll; der Wert wandert nie rückwärts; nur gelungene Auflösungen schreiben (ein widerrufener Key behält den Stand vor dem Widerruf). Leserecht nur der Eigentümer über die Sitzung (`LiesEigeneAsync`). Reihenfolge: nach I0029 (`karte/29`), weil beide Karten Auflösung, Repository und Maske ändern. A00091 trägt die Zeile „später: `ZuletztBenutztAm` gedrosselt (I0030)“ — beim Merge auf „siehe A00110“ ändern (hier nicht berührt, um Konflikte mit `karte/29` zu meiden).
