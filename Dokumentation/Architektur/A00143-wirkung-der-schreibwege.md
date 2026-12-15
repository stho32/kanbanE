---
id: A00143
name: Wirkung der Schreibwege
code: KanbanE.Web/Api/Wegmetadaten.cs
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: code
quellen:
  - Source/KanbanE.Web/Api/Wegmetadaten.cs
  - Source/KanbanE.Web/Api/Wegliste.cs
  - Source/KanbanE.Web/Anmeldung/Keyfreigabe.cs
  - Source/KanbanE.BL/Boards/Rechte/RechteRepository.cs
  - Source/KanbanE.BL/Benutzer/Instanzrecht.cs
  - Source/KanbanE.AcceptanceTests/Testsprache/Api/FalscheMethode.Keys.cs
verwandt:
  - A00015
  - A00062
  - A00063
  - A00111
  - A00132
domaene: []
---

# Wirkung der Schreibwege

## Verantwortung

Der Baustein macht die Wirkung jedes Schreibwegs der API (Board mit Stufe, Aufgabe mit Stufe, Instanz, eigene Daten, jeder Angemeldete, vor der Anmeldung) zur Pflichtangabe des Wegs, über die die Interactors weiter allein nach den Rechten entscheiden.

## Schnittstellen

- eingehend (Soll, I0089, [ADR-0088](../ADRs/0088-eingeladen-heisst-nur-sehen-jeder-schreibweg-nennt-seine-wirkung-als-pflichtangabe-der-start-verweigert-wege-ohne-sie-ein-allquantor-test-faehrt-jeden-board-und-aufgabenweg-als-eingeladener-mit-sitzung-und-key.md)): ein Metadatum je Weg mit Schreibmethode, `Wirkung ∈ { board(stufe) | aufgabe(stufe) | instanz | eigen | offen | anonym }`, gesetzt neben `.AuchMitKey()` am Endpunkt; `stufe ∈ { bearbeiten | administrator }`, bei zwei Stufen am Weg die niedrigere plus Zusatz „Nachtrag“
- ausgehend (Soll): Startprüfung `PruefeWirkungen(app)` — ein Weg mit Schreibmethode ohne Wirkung verweigert den Start (`StartVerweigertException`, Muster `Wegmetadaten.PruefeHandlersignaturen`); Feld `wirkung` und `mindeststufe` je Weg in `GET /api/endpunkte` ([A00062](A00062-api-beschreibung.md)), Spalte „Wirkung“ in der Beschreibungsseite
- Test (Soll): Allquantor „Eingeladener“ über alle Wege mit Wirkung `board` oder `aufgabe` (Sitzung und Key), Positivkontrolle als Administratorin, Zustand unverändert; feste Listen für `eigen`, `offen`, `anonym`; Kontrollfall „gemischt“ (siehe unten); Klickabtastung in der Oberfläche
- nicht Sache dieses Bausteins: die Entscheidung selbst (`RechteRepository.Darf`, `Bearbeitungsrecht`, `Nachtragsrecht`, `Instanzrecht` — [A00015](A00015-rechte.md)), die Zugangsgrenze Sitzung/Key ([A00111](A00111-key-zugang-an-den-datenwegen.md))

## Abhaengigkeiten

- [A00111 Key-Zugang an den Datenwegen](A00111-key-zugang-an-den-datenwegen.md) (selbe Bauart des Metadatums, selbe Beschreibung, selbe Wegliste)
- [A00015 Rechte](A00015-rechte.md) (liefert die Stufen; kein Aufruf von hier)
- [A00063 Beschreibungsprüfung](A00063-beschreibungspruefung.md) (das neue Feld ist Teil des Dokuments und wird dort mitgeprüft)

## Entscheidungen

- [ADR-0101: Board-Einstellungen für Agenten gesperrt](../ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md) — Akzeptiert, 2026-12-15 (I0046)
- [ADR-0088: Eingeladen heißt nur sehen](../ADRs/0088-eingeladen-heisst-nur-sehen-jeder-schreibweg-nennt-seine-wirkung-als-pflichtangabe-der-start-verweigert-wege-ohne-sie-ein-allquantor-test-faehrt-jeden-board-und-aufgabenweg-als-eingeladener-mit-sitzung-und-key.md) — Akzeptiert, 2026-12-12

## Offene Fragen

- Dürfen Nur-Eingeladene Personen anlegen und Agenten stilllegen? Empfehlung ja (`offen`, ADR-0088 Frage 1, an den PO).
- Bleibt das Aufgabenrecht „bearbeiten auf mindestens einem Board“ für Eingeladene auf dem Ansichtsboard? Empfehlung ja (ADR-0088 Frage 2, an den PO).

## Notizen / Quellen

**Ist-Inventar der Schreibwege** (Stand `main` 8475fe4e, 2026-12-12, `herkunft: code`; 66 Zuordnungen in `KanbanE.Web` und der Fangweg). Spalte „Recht“ nennt die Prüfung im Interactor; „Zugang“: K = nimmt einen Key (`.AuchMitKey()`), S = nur Sitzung. Antwort für einen Eingeladenen auf sichtbarem Board: 403 `recht.fehlt`; auf nicht sichtbarem Board 404 (ADR-0046).

*Wirkung `board` (14)*

| Weg | Recht (Fundstelle) | Zugang |
|---|---|---|
| `PUT /api/boards/{slug}/titel` | Administrator (`BoardUmbenennen.cs:42`) | S |
| `PUT /api/boards/{slug}/archivierung` | Administrator (`Boardarchivierung.cs:75`) | S |
| `DELETE /api/boards/{slug}/archivierung` | Administrator (`Boardarchivierung.cs:75`, Zurückholen) | S |
| `DELETE /api/boards/{slug}` | Administrator (`Boardloeschzugang.cs:57`) | S |
| `POST /api/boards/{slug}/kopien` | Administrator der Vorlage (`BoardDuplizieren.cs:85`) | S |
| `PUT /api/boards/{slug}/info` | bearbeiten (`BoardInfoSetzen.cs:35`) | K |
| `POST /api/boards/{slug}/bewegen` | bearbeiten, Nachtrag Administrator (`KarteBewegen.cs:44,52`) | K |
| `POST /api/aufgaben` (Board im Körper) | bearbeiten, Nachtrag Administrator (`AufgabeAnlegen.cs:41,49`) | K |
| `POST /api/boards/{slug}/spalten` | Administrator (`Spaltenzugang.cs:30`) | S |
| `PUT /api/boards/{slug}/spalten/{id}/name` | Administrator (`Spaltenzugang.cs:30`) | S |
| `PUT /api/boards/{slug}/spalten/{id}/stelle` | Administrator (`Spaltenzugang.cs:30`) | S |
| `DELETE /api/boards/{slug}/spalten/{id}` | Administrator (`Spaltenzugang.cs:30`) | S |
| `PUT /api/boards/{slug}/rechte/{kuerzel}` | Administrator (`RechtSetzen.cs:45`) | S |
| `DELETE /api/boards/{slug}/rechte/{kuerzel}` | Administrator (`RechtEntziehen.cs:43`) | S |

*Wirkung `aufgabe` (16)* — Recht: `Bearbeitungsrecht.Gilt` (bearbeiten auf mindestens einem sichtbaren, nicht archivierten Board der Aufgabe, oder Superadmin), je Weg entschieden in `Aenderungsentscheidung.cs:18` bzw. im Schreiber (`ZustaendigeTransaktion.cs:42`, `AufgabensignalTransaktion.cs:40`, `AufgabenherkunftTransaktion.cs:40`, `AufgabeFortschrittAendern.cs:60`); alle K.

| Weg | Besonderheit |
|---|---|
| `PATCH /api/aufgaben/{guid}` | — |
| `POST /api/aufgaben/{guid}/kommentare` | Nachtrag (Feld `zeitpunkt`): Administrator (`Nachtragsrecht.cs`, `KommentarTransaktion.cs:41`) |
| `PUT`, `DELETE …/herkunft/{element}` | — |
| `PUT`, `DELETE …/signale/{schluessel}` | — |
| `PUT`, `DELETE …/zustaendige/{kuerzel}` | — |
| `PUT`, `DELETE …/fortschritt` | — |
| `POST …/teilaufgaben`, `PATCH`, `DELETE …/teilaufgaben/{id}`, `POST …/entfernen`, `POST …/wiederherstellen` | `Teilaufgabentransaktion` über `Schreibausgang.OhneBearbeitungsrecht` |
| `POST …/teilaufgaben/{id}/ausgliedern` | Quelle wie oben **und** Zielboard `bearbeitbar` (`TeilaufgabeAusgliedern.cs:76`) |

*Wirkung `instanz` (25)* — entschieden von `Instanzrecht` (`Benutzer/Instanzrecht.cs`): Superadmin, meist **und** Sitzung; alle S. `POST|PUT|DELETE /api/nummernkreise[/{praefix}]` (3, davon `PUT /api/boards/{slug}/nummernkreis`), `POST|PUT|DELETE /api/anwendungen[/{kuerzel}]`, `PUT …/{kuerzel}/kuerzel`, `PUT …/{kuerzel}/remotes` (5), `POST|PUT|DELETE /api/git-remotes[/{kuerzel}]` (3), `POST|PUT|DELETE /api/signale[/{schluessel}]` (3), `POST|PUT|DELETE /api/klassen[/{schluessel}]` (3), `PUT /api/transkripte/vorgabe`, `PUT /api/ablage`, `POST /api/einrichtung/ablage`, `POST /api/benutzer`, `DELETE /api/benutzer/{kuerzel}`, `PUT /api/benutzer/{kuerzel}/passwort`, `POST /api/personen/{kuerzel}/anmeldung`, `PUT /api/personen/{kuerzel}/kuerzel`.

**Feste Listen** (Soll; jede Änderung ein sichtbarer Diff des Tests, jeder Eintrag mit Grund):

| Wirkung | Weg | Grund |
|---|---|---|
| `eigen` | `POST /api/boards/{slug}/benutzt` | schreibt nur die eigene Nutzungsmarke (`BoardNutzung`), keinen Boardinhalt; Sitzung; **einziger** Weg mit `{slug}` ohne Stufe |
| `eigen` | `PATCH /api/wer/vorlieben` | eigene Anzeigeeinstellungen |
| `eigen` | `POST /api/wer/keys`, `DELETE /api/wer/keys/{id}` | eigene Keys, nur Sitzung (ADR-0042, ADR-0062) |
| `eigen` | `PUT /api/wer/passwort` | eigenes Passwort, auch bei Passwortpflicht |
| `offen` | `POST /api/boards` | legt ein eigenes Board an; der Anleger wird Administrator (ADR-0013); K |
| `offen` | `POST /api/personen` | Agent oder Mensch ohne Konto; mit Key nur Agent (ADR-0057, R00054); K; **Frage 1 der ADR** |
| `offen` | `PUT /api/personen/{kuerzel}/zustand` | Agenten stilllegen/zurückholen mit Sitzung, Menschen nur Superadmin (`Instanzrecht.DarfPersonenzustandAendern`, `DarfMenschenStilllegen`); S; **Frage 1 der ADR** |
| `anonym` | `POST /api/sitzung` | Anmelden |
| `anonym` | `DELETE /api/sitzung` | Abmelden, idempotent |
| `anonym` | `POST /api/einrichtung/superadmin` | nur vor der Einrichtung anonym, danach 401/409 ([X00003](Aspekte/X00003-authentifizierung-und-sitzung.md)) |

**Kontrollfall „gemischt“** (ADR-0048 Entscheidung 8-A, ADR-0088 Frage 2): `jb` ist auf Board E eingeladen, auf Board B bearbeiten, die Aufgabe steht auf beiden Boards. Aufgabenwege sind für `jb` **erlaubt**, Boardwege auf E bleiben 403. Der Test hält beides fest.

**Befund Oberfläche** (Ist, `herkunft: code`, nur gelesen): siehe ADR-0088, Abschnitt Kontext; kein Änderungsangebot für Eingeladene gefunden. Die Abtastung steht aus. Stellen, an denen die Stufe aus verschiedenen Quellen kommt: `board.recht` (Boardsicht, Einrichten-Seiten), `aufgabe.darfBearbeiten` (Aufgabenfenster, Leseantwort); das Recht zum Bewegen im Aufgabenfenster kommt vom Board der Adresse, nie aus `darfBearbeiten` (`aufgabe-felder.js:187`).

**Noch nicht auf `main`** (tragen die Angabe mit ihrem Merge nach): `karte/77` Klassen des Boards (`POST|PUT|DELETE …/klassen`, `PUT …/klassenquelle`, `board`/administrator, Sitzung, `Boardeinstellungszugang`), `karte/78` Anwendungen am Board, `karte/79` Termine, `karte/80` Rechnen ab/erledigt, `karte/81` Fever-Einstellungen, `karte/82` Transkripte je Board.

Betriebsfragen: kein Start- oder Gesundheitsschritt über die Startprüfung hinaus (ein falsch angegebener Weg verweigert den Start mit `Startcode.Unerwartet` und benennt den Weg), keine Konfiguration, Fehlerpfad Datenbank nicht erreichbar unverändert 503. Erster Test: eine Welt mit `jb` (eingeladen), `mi` (Administratorin), einer Aufgabe und einem Key von `jb`; die Menge der Wege kommt aus `GET /api/endpunkte`.

Seit I0046 trägt die Wirkung auch die Agentensperre: `Wegwirkung.IstEinstellung` (Art `Board`, Mindeststufe `administrator`, Schreibweg) ist die eine Definition einer Board-Einstellung ([A00156](A00156-agentensperre-der-board-einstellungen.md), ADR-0101); die Unterdeklaration (Einstellung mit `bearbeiten`) fängt erst das Stufenraster I0253.
