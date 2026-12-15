---
id: A00120
name: Handelnde Person
code: KanbanE.BL/Benutzer/Handelnde
ebene: Komponente
eltern: A00021
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Handelnde/
  - Source/KanbanE.BL/Benutzer/AngemeldeterBenutzer.cs
  - Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs
  - Source/KanbanE.Web/Anmeldung/Anmeldeendpunkt.cs
verwandt:
  - A00022
  - A00052
  - A00091
  - A00110
  - A00111
  - A00026
domaene:
  - D00018
  - D00019
---

# Handelnde Person

## Verantwortung

Die Komponente löst bei einem Aufruf mit Key den Kopf `X-KanbanE-Wer` zur handelnden Person auf, entscheidet, ob der Eigentümer des Keys als diese Person handeln darf, und gibt sie als Wert neben dem Benutzer an jede Schreibstelle weiter — Rechte, Sichtbarkeit und Eigentum bleiben dabei allein am Benutzer.

## Schnittstellen

- eingehend: `Handelndenaufloesung.AufloesenAsync(AngemeldeterBenutzer key, StringValues kopf, ct)` aus `Anmeldepflicht` ([A00022](A00022-einrichtungssperre-und-sitzung-im-host.md)), nach 401, Key-Freigabe und Passwortpflicht; Ergebnis `Handelnder(PersonId, Kuerzel, Name, Art, IstEigene)` oder `Abweisung(code)` mit `wer.ungueltig` (400), `wer.unbekannt`, `wer.keine-vertretung`, `wer.stillgelegt`, `wer.umbenannt` (je 403) ([ADR-0072](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md))
- Regel: Kopf höchstens einmal, nicht leer, Kürzelregel (1–8 aus `a–z0–9`, ordinal; Rand-Leerraum ⇒ `wer.ungueltig` in der Einheit und über HTTP/2, über HTTP/1.1 schneidet Kestrel ihn ab und der Wert gilt als das Kürzel ohne Leerraum); eigene Person immer erlaubt; jede aktive Person der Art Agent erlaubt; jede andere Person der Art Mensch verboten; Sitzung und Aufruf ohne Kopf ⇒ eigene Person; der Kopf wird bei Sitzung und an anonymen Wegen nicht gelesen
- eingehend: `AngemeldeterBenutzer.Handelnde` (neuer Wert; die bisherige Eigenschaft `PersonId` heißt `EigenePersonId`) für jede Schreibstelle der Historie, Kommentare, Teilaufgaben, Fortschritt und Board-Info; Rechte, `Instanzrecht` und Mandant lesen ihn nie
- ausgehend: Lesefrage „Person und Kürzelregister zu diesem Kürzel“ im Topic Personen ([A00052](A00052-personen.md)), dieselbe Vergleichsfunktion wie bei Zuständigen und Anwendungen; keine Schreibung; **kein Zwischenspeicher** (Stilllegen, Zurückholen, Umbenennen wirken am nächsten Aufruf)
- ausgehend: `Schluesselaufloesung.VermerkeNutzung(key, personId?)` genau einmal je Aufruf, **nach** der Kopfauflösung und **vor** der Abweisung ([A00110](A00110-letzte-nutzung-der-api-keys.md), ADR-0072 Frage 8): `Anmeldepflicht` ermittelt alle Ergebnisse (Freigabe, Passwortpflicht, Kopf — der Kopf nur, wenn beide bestanden), vermerkt einmal (`personId` nur bei zugelassenem Aufruf, sonst `null`), schickt dann die erste Abweisung; der Zeitpunkt wird so auch bei abgewiesenem Kopf nach gültigem Key vermerkt, „zuletzt als“ ändert nur ein zugelassener Aufruf; höchstens 1 Schreibung je Key und Minute
- ausgehend (lesend): `GET /api/wer` bekommt `person {kuerzel, name, art}` und `ueberKey`; Leseantworten für Kommentare, Fortschritt und Board-Info bekommen `ueber` (Eigentümer, wenn nicht dieselbe Person)
- Protokoll: Feld `handelnde` (Person-Id) an `api.endpunkt`; Abweisung nur als Code; der Kopfwert steht nie in einer Zeile ([A00036](A00036-protokollzeile.md), [A00037](A00037-abweisungsprotokoll.md))

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Eltern; `AngemeldeterBenutzer`)
- [A00052 Personen](A00052-personen.md) (Lesefrage Person und Kürzelregister; Datenhoheit bleibt dort)
- [A00091 API-Keys](A00091-api-keys.md) (Auflösung des Eigentümers), [A00111 Key-Zugang an den Datenwegen](A00111-key-zugang-an-den-datenwegen.md) (Kopf in der Beschreibung)

## Entscheidungen

- [ADR-0101: Board-Einstellungen für Agenten gesperrt](../ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md) — Akzeptiert, 2026-12-15 (I0046)
- [ADR-0072: Als Agent handeln](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md) — Akzeptiert, 2026-12-11 (I0032)
- [ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — altes Kürzel abweisen statt umleiten

## Offene Fragen

- Keine. PO-Fragen 1–5 aus ADR-0072 und die Nachfragen 6–10 sind am 2026-12-11 entschieden (alle gleich der Empfehlung; `AI-Team/po-entscheidungen.md`): jeder aktive Agent; „über Key von …“ für alle mit Leserecht; `wer.umbenannt` nennt das neue Kürzel nicht, verrät aber die frühere Vergabe; Kopf bei Sitzung nicht gelesen; „zuletzt als“ = erster Aufruf der Minute; `GET /api/wer` prüft den Kopf auch bei Passwortpflicht; offener Strom läuft nach Stilllegung weiter.

## Notizen / Quellen

**Ist** (main 375e7f1a): kein Baustein liest den Kopf; `AngemeldeterBenutzer.PersonId` ist die Person des Eigentümers und wird von rund zehn Stellen in `EreignisRepository` und vier Interactors in die Historie geschrieben; `KommentarRepository`, `TeilaufgabenRepository` und `FortschrittRepository` leiten die Person per SQL aus `dbo.Benutzer` ab und würden `entw` still als `st` führen. **Soll**: ein Wert `Handelnde`, eine Auflösung, vier SQL-Stellen mit Parameter, eine Migration (`AufgabeFortschritt.GesetztVonPersonId`), Allquantor über alle 25 Key-Schreibwege.

Datenhoheit: der Baustein besitzt keine Tabelle; `Person` und `Kuerzelregister` gehören A00052, die Spalten der Handlung den Topics, die sie schreiben. **Invarianten**: (1) Benutzer des Keys steht überall, wo er heute steht; die Person steht in jeder Zeile mit Personenspalte; (2) die Person der Handlung wird nie aus `dbo.Benutzer` abgeleitet (Architekturtest); (3) `Handelnde` fließt nie in Rechte, Sichtbarkeit, Mandant oder `Instanzrecht` (Architekturtest); die Agentenregeln lesen die Art der handelnden Person nur über das Prädikat `AngemeldeterBenutzer.HandeltAlsAgent`, die Sperre der Board-Einstellungen in der Anmeldepflicht ([A00156](A00156-agentensperre-der-board-einstellungen.md), ADR-0101) ist die erste solche Stelle und nur verengend; (4) ein altes Kürzel wird abgewiesen, nie umgeleitet; (5) ein leerer oder mehrfacher Kopf ist 400, nie „kein Kopf“.

Betriebsfragen: kein Start- oder Gesundheitsschritt, keine Konfiguration; Fehlerpfad Datenbank nicht erreichbar bei der Auflösung des Kopfes wie bei der Key-Auflösung; eine Abfrage mehr je Aufruf mit Kopf (zwei bei unbekanntem Kürzel), keine ohne. Erster Test (Einheit mit Nähten, ohne Datenbank): Kopf leer, doppelt, `ENTW`, `entw ` (Rand-Leerraum, nur Einheit und HTTP/2) ⇒ `wer.ungueltig`; Vermerk: abgewiesener Kopf als erster Aufruf der Minute ⇒ genau ein Vermerk (Zeitpunkt, Person `null`); Naht liefert Agent aktiv ⇒ `Handelnder(IstEigene = false)`; Naht liefert eigene Person ⇒ `IstEigene = true`; Mensch fremd ⇒ `wer.keine-vertretung`; stillgelegt ⇒ `wer.stillgelegt`; Register trifft ⇒ `wer.umbenannt`; kein Treffer ⇒ `wer.unbekannt`; kein Kopf ⇒ eigene Person ohne Abfrage. Danach Integration gegen SQL Server (Kürzel in BIN2 mit Länge, Wettlauf Umbenennen), dann Akzeptanz über den API-Treiber (Allquantor über die feste Liste). Ersetzte Provider: Nähte `LiesPersonZuKuerzel` und `LiesAbgeloestes`. Planung: WBS I0032, Schnitte siehe ADR-0072 „Konsequenzen“.
