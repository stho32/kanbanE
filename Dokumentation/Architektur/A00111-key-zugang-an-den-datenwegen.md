---
id: A00111
name: Key-Zugang an den Datenwegen
code: KanbanE.Web/Anmeldung/Keyfreigabe.cs
ebene: Komponente
eltern: A00022
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Anmeldung/Keyfreigabe.cs
  - Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs
  - Source/KanbanE.Web/ApiWege.cs
  - Source/KanbanE.Web/Api/Wegtransformer.cs
  - Source/KanbanE.Web/Api/Dokumenttransformer.cs
  - Source/KanbanE.Web/Api/Wegliste.cs
  - Source/KanbanE.AcceptanceTests/Testsprache/Api/FalscheMethode.Keys.cs
verwandt:
  - A00091
  - A00062
  - A00063
  - A00015
  - A00143
domaene:
  - D00019
  - D00018
---

# Key-Zugang an den Datenwegen

## Verantwortung

Der Baustein legt fest und zeigt, welche Wege der API einen Key annehmen: ein Metadatum je Weg mit einer Regel dahinter, eine einzige Berechnung der Zugangsgrenze und deren Darstellung in der API-Beschreibung — die Rechte entscheiden weiter allein die Interactors.

## Schnittstellen

- eingehend: `.AuchMitKey()` an einem Endpunkt (Bestand `Keyfreigabe`); Vorgabe ohne Metadatum ist „nur Sitzung“ (403 `anmeldung.sitzung-erforderlich` vor dem Endpunkt, [ADR-0042](../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md))
- Soll (I0031, [ADR-0064](../ADRs/0064-mit-api-key-aufrufen-datenwege-einzeln-per-auchmitkey-nach-regel-rechte-des-eigentuemers-key-schema-und-zugangsgrenze-in-der-beschreibung-strom-eigene-interaction.md)): `Zugangsgrenze.Von(endpunkt | metadaten)` → `anonym | auch-key | sitzung`; die **einzige** Berechnung, aus `ApiWege` herausgelöst; Leser: Protokollzeile `api.endpunkt`, `Wegtransformer` (`security`, 403), `Wegliste` (Feld `zugangsgrenze`), `Beschreibungsseite` (Spalte „Zugang“)
- Soll: Schema `Key` (`http`, `bearer`, `kbe_…`) neben `Sitzung` in `components.securitySchemes`; `security` je Weg: `auch-key` ⇒ Key oder Sitzung, `sitzung` ⇒ Sitzung, `anonym` ⇒ leer; Kopf `ausweis` in `GET /api/endpunkte`
- Soll: jede 401 trägt `WWW-Authenticate: Bearer realm="kanbanE"` (`Anmeldepflicht.WeiseAbAsync`)
- ausgehend: nichts; die Rechte kommen aus [A00015](A00015-rechte.md) über denselben `AngemeldeterBenutzer` wie bei der Sitzung

## Regel für `.AuchMitKey()`

Ein Weg bekommt sie, wenn **alle** gelten: (1) er arbeitet an Fachdaten, über die ein Boardrecht oder „jeder Angemeldete“ entscheidet; (2) ein Agent braucht ihn für die Arbeit an Karten oder zum Nachschlagen von Personen und Anwendungen; (3) der größte Schaden eines gestohlenen Keys bleibt, was die Boardrechte des Meisters erlauben — Ausweis, Rechte und Instanz ändert er nie. Nur Sitzung bleiben: Ausweis (Passwort, Keys, Anmelden, Vorlieben), `benutzt`, Rechte (PO 2026-12-02), Instanzverwaltung des Superadmin, Pflege der Menschen. Die feste Liste im Abtasttest `FalscheMethode.Keys.cs` ist die Durchsetzung; jede Änderung ist ein sichtbarer Diff. **Seit I0046 ([ADR-0101](../ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md), [A00156](A00156-agentensperre-der-board-einstellungen.md))**: Bedingung 3 gilt nicht mehr für Spalten, Klassen, Termine und Rechte — dort richtet ein Key als eigene Person ein, ein Agent (Kopf `X-KanbanE-Wer`) nie (403 `agent.einstellung-gesperrt` vor dem Körper); „Rechte“ in der Aufzählung der Nur-Sitzung-Wege meint seitdem nur Rechte lesen.

## Abhaengigkeiten

- [A00022 Einrichtungssperre und Sitzung im Host](A00022-einrichtungssperre-und-sitzung-im-host.md) (Eltern; `Anmeldepflicht`)
- [A00091 API-Keys](A00091-api-keys.md) (Auflösung, Widerruf, Eigentümer)
- [A00062 API-Beschreibung](A00062-api-beschreibung.md) und [A00063 Beschreibungsprüfung](A00063-beschreibungspruefung.md)

## Entscheidungen

- [ADR-0101: Board-Einstellungen für Agenten gesperrt](../ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md) — Akzeptiert, 2026-12-15 (I0046)
- [ADR-0064: Mit API-Key aufrufen](../ADRs/0064-mit-api-key-aufrufen-datenwege-einzeln-per-auchmitkey-nach-regel-rechte-des-eigentuemers-key-schema-und-zugangsgrenze-in-der-beschreibung-strom-eigene-interaction.md) — Akzeptiert, 2026-12-08
- [ADR-0042: API-Key anlegen](../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md) — Akzeptiert, 2026-12-01 (Vorgabe Sitzung)

## Offene Fragen

- Das Kriterium „nur die API-Beschreibung antwortet ohne Key“ um die anonymen Wege Instanzzustand, Anmelden, Einrichtung und Stammzertifikat lesen? Empfehlung ja (ADR-0064, Frage 1 an den PO).
- Key an `PUT /api/personen/{k}/zustand` (Agenten stilllegen)? Empfehlung nein in I0031 (Frage 2).
- Stromplätze je Key statt je Benutzer? Empfehlung belassen bis I0047 (Frage 4).

## Notizen / Quellen

Ereignisstrom mit Key ist eine eigene Interaction (I0238, [ADR-0068](../ADRs/0068-ereignisstrom-mit-key-oeffnen-per-auchmitkey-herzschlag-und-rechtepruefung-ueber-eine-ausweispruefung-ohne-vermerk-und-zwischenspeicher-widerruf-spaetestens-am-herzschlag-schlussrahmen-nur-solange-der-ausweis-lebt-letzte-nutzung-nur-beim-oeffnen.md), [A00115](A00115-ausweispruefung-im-strom.md)): der Herzschlag prüft bei einem Key den Eigentümer über `KeyId` (`Schluesselaufloesung.PruefeAsync`, ohne Zwischenspeicher, ADR-0062), Schlussgrund `key` ohne Schlussrahmen; erst danach trägt der Weg `.AuchMitKey()` und steht in der festen Liste. Bis I0032 handelt ein Key als die Person seines Benutzers; der Kopf `X-KanbanE-Wer` wird nicht ausgewertet. Ab I0032 ([ADR-0072](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md), [A00120](A00120-handelnde-person.md)) wertet `Anmeldepflicht` ihn für jeden Key-Aufruf aus, die Beschreibung nennt ihn im Kopf `ausweis` und als Parameter an jedem Key-Weg. Betriebsfragen: kein Start- oder Gesundheitsschritt, keine Konfiguration; Fehlerpfad Datenbank nicht erreichbar ⇒ 503 wie bei der Sitzung. Erster Test: der Abtasttest über alle Wege mit der festen Liste und die Gleichheit von Dokument, Liste und Protokollzeile.
