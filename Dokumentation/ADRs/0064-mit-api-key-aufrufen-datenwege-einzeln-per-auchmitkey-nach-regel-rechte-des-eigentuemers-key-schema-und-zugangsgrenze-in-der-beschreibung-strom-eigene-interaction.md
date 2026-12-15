# ADR-0064: Mit API-Key aufrufen — Datenwege einzeln mit `.AuchMitKey()` nach einer Regel statt einer Aufzählung, Rechte des Eigentümers bei jedem Aufruf, Key-Schema und Zugangsgrenze in der API-Beschreibung, `WWW-Authenticate: Bearer` an jedem 401, Ereignisstrom mit Key als eigene Interaction

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung) **Teilweise überholt durch ADR-0101**: Bedingung 3 und die „Nur Sitzung“-Liste: Spalten, Klassen, Termine und Rechte (setzen, entziehen) sind seit ADR-0101 (I0046) für den Key als eigene Person offen.
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #31 I0031, Lauf 31-architekt-1)
**Kontext-Anforderung**: — (WBS I0031 Mit API-Key aufrufen; Auftrag Abschnitte „API-Keys“, „Agenten“, „Regeln für Agenten“; Vision Leitplanken 2, 6, 11, 12; Kartenkommentar des Entwicklertests #28)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist am Bau je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0042 (Frage 3 „Wo gilt ein Key“: Vorgabe Sitzung, Freigabe je Weg), ADR-0024 (offene Frage 2: Schema des Keys im Dokument), ADR-0062 (Frage 4: Herzschlag prüft den Key), ADR-0045, ADR-0046

## Kontext

**Bestand (`main` 1cda7678, gelesen 2026-12-08; `karte/29` und `karte/30` mitgelesen)**:

- Ein Key wird heute **aufgelöst** (`Schluesselaufloesung`, ADR-0042) und von `Anmeldepflicht` an jedem Weg ohne `.AuchMitKey()` mit 403 `anmeldung.sitzung-erforderlich` abgewiesen (`Anmeldepflicht.cs`, Zeile `verlangtSitzung`). Offen für Keys sind nur: `GET /api/wer`, `/api/benutzer-suche`, `/api/personen`, `/api/personen-suche`, `/api/git-remotes`, `/api/anwendungen` (und `/{kuerzel}`), `/api/transkripte/vorgabe`, `/api/boards/{slug}/transkripte` und der Fangweg `/api/{**rest}` (feste Erwartung `FalscheMethode.Keys.cs`, Abtastung über die Zeile `api.endpunkt … zugangsgrenze=auch-key`). **`GET /api/boards` und jeder Weg unter `/api/aufgaben` sind mit Key zu** (403) — die Kriterien von I0031 sind heute nicht herstellbar.
- Die Rechte hängen am `AngemeldeterBenutzer` (Benutzer, `PersonId`, `IstSuperadmin`); die Auflösung des Keys füllt dieselbe Form. Kein Interactor liest `IdHash` außer Passwort und Strom; „zweite Schlösser“ (`Instanzrecht`: Superadmin **und** Sitzung) bestehen für Instanzwege.
- Die API-Beschreibung nennt **nur die Sitzung**: `Dokumenttransformer` kennt ein Schema `Sitzung` (ApiKey im Cookie), `Wegtransformer.ErgaenzeZugang` setzt `security` je Weg auf `[Sitzung]`, `x-anonym` trägt die Anonymität; `GET /api/endpunkte` liefert je Weg `methode, pfad, anonym, zusammenfassung`. Ein Agent erfährt weder, dass es einen Key gibt, noch den Kopf, noch welcher Weg ihn annimmt (Kartenkommentar #28; R00016 und ADR-0024 Frage 2 verlegen das hierher). Die Zugangsgrenze (`anonym | auch-key | sitzung`) steht nur in der Protokollzeile `api.endpunkt` (`ApiWege.cs`).
- Der Ereignisstrom (`/api/ereignisse`) trägt kein `.AuchMitKey()`; sein Herzschlag prüft die **Sitzung** über `IdHash` (`EreignisstromEndpunkt.PruefeHerzschlagAsync`) — bei einem Key (leerer `IdHash`) würde er sofort mit Grund `sitzung` enden. Plätze: 10 je Benutzer, gemeinsam für alle Zugänge.
- `karte/29` (ADR-0062) lässt die Auflösung die Zeile ohne Filter lesen und `key.widerrufen` im Code entscheiden, **ohne Zwischenspeicher**; `karte/30` (ADR-0063) hängt ein gedrosseltes `UPDATE` an dieselbe Auflösung. Beide ändern `Schluesselaufloesung`/`ApiKeyRepository`, **nicht** `Anmeldepflicht`, `Wegtransformer`, `Dokumenttransformer` oder die Endpunkte.
- PO-Entscheidungen, die den Umfang schon festlegen: Agent darf Boards anlegen (2026-11-28, #49); Agent setzt den Info-Text mit `bearbeiten` (2026-11-30, #176); Rechte lesen/setzen/entziehen nur mit Sitzung (2026-12-02, #87, ADR-0046); Kürzel ändern nur Superadmin mit Sitzung (2026-12-03, #202); Superadmin-Key ohne Instanzwege (2026-12-01, #28); Anmeldeangaben der Personenliste nur Superadmin mit Sitzung (2026-12-05, #238).

**Kräfte**: Der Auftrag verlangt, dass **jeder** Aufruf einen Key trägt („ohne gültigen Key 401, ausgenommen die Beschreibung“) und ein Key „alle Rechte seines Benutzers erbt“. Ein verlorener Key darf weder den Ausweis (Passwort, Keys) noch die Instanz noch die Rechte anderer verändern (ADR-0042). Ein neuer Weg, den niemand bedenkt, soll für Keys **zu** sein (Fehler in die sichere Richtung). Agenten lesen die Beschreibung, bevor sie etwas aufrufen; sie ist ihre einzige Quelle für Kopf und Wege.

## Optionen

### Frage 1 — Wie wird bestimmt, welche Wege einen Key annehmen

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Bleibt ADR-0042: Sitzung ist die Vorgabe, jeder Datenweg trägt einzeln `.AuchMitKey()`. Die Auswahl folgt einer Regel (siehe Entscheidung), die Liste steht als feste Erwartung im Abtasttest.** Gewählt | ein vergessener Weg ist zu (403) statt offen; jede Erweiterung der Liste ist ein sichtbarer Diff im Test und im Review; die Zeile steht am Weg, wo der Leser sie findet | etwa 25 Wege bekommen je eine Zeile; wer einen neuen Datenweg baut, muss die Frage stellen (ein Agent merkt es sonst als 403) |
| B | Umkehr: Key überall, `.NurMitSitzung()` an den Ausnahmen | I0031 ohne Kennzeichnung der Datenwege | ein vergessener Instanzweg ist offen für Keys, ohne dass ein Test es merkt (von ADR-0042 Frage 3 B verworfen); die Gründe stehen nirgends am Weg |
| C | Gruppe nach Pfadfamilie (`MapGroup("/api/boards")`, `/api/aufgaben`) mit `.AuchMitKey()`, Ausnahmen je Weg | wenige Zeilen; neue Aufgabenwege sind sofort offen | ein neuer Weg in der Familie erbt die Freigabe, ohne dass jemand entschieden hat (`/api/boards/{slug}/benutzt` und `/rechte` liegen in `/api/boards` und müssen Ausnahmen sein — zwei Ausnahmen heute, mit jeder Karte mehr); die Familie ist ein Schnitt nach Pfad, nicht nach Zugriffsgrenze |
| D | Pflichtkennzeichnung je Weg (Enum `Sitzung \| Key \| Anonym` als Metadatum, Start bricht bei fehlender) | jeder Weg trägt eine ausdrückliche Entscheidung | ~120 Wege werden angefasst, um 95 mal „Sitzung“ zu schreiben; A erreicht dieselbe Sicherheit durch die Vorgabe und die Pflicht der Abtastung, die Liste fest zu halten |

**Regel** (steht als Kommentar an `Keyfreigabe` und in A00111): Ein Weg trägt `.AuchMitKey()`, wenn **alle drei** gelten:
1. Er arbeitet an Fachdaten, über die ein Boardrecht oder „jeder Angemeldete“ entscheidet (Boards, Aufgaben, Personen, Anwendungen, Transkripte) — nicht an der Instanz, nicht am Ausweis.
2. Ein Agent braucht ihn für die Arbeit an Karten (Auftrag „Agenten“, „Software Factory“) oder um Personen und Anwendungen nachzuschlagen.
3. Der größte Schaden eines gestohlenen Keys bleibt, was der Meister dem Key mit seinen Boardrechten erlaubt hat; der Weg ändert weder Ausweis noch Rechte noch Instanz.

Bleibt **nur Sitzung** (Ausnahmen, je mit Grund): der Ausweis (`PUT /api/wer/passwort`, `/api/wer/keys`, Anmelden/Abmelden, Vorlieben), das Merken im Browser (`POST /api/boards/{slug}/benutzt`), die Rechte (`/api/boards/{slug}/rechte…`, PO #87), die Instanzverwaltung des Superadmin (Benutzer, Ablage, Einrichtung, Klassen- und Signal-Vorgabe lesen und pflegen, Register pflegen, Kürzel, Transkriptvorgabe setzen, Zertifikat) und die Pflege der Menschen (`PUT /api/personen/{k}/zustand`, Anmeldung einrichten — Frage 2 an den PO).

**Zu öffnen in I0031** (Soll, Liste fest im Test): `GET /api/boards`, `POST /api/boards`, `GET /api/boards/{slug}`, `GET …/spalten/{id}/karten`, `POST …/bewegen`, `GET` und `PUT …/info`; `POST /api/aufgaben` und jeder Weg unter `/api/aufgaben/{guid}` (lesen, ändern, Teilaufgaben, Ausgliedern, Herkunft, Signale, Zuständige, Kommentare lesen und anhängen); `POST /api/personen`. Der Ereignisstrom folgt in einer eigenen Interaction (Frage 5).

### Frage 2 — Rechte des Keys

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Der Key hat bei jedem Aufruf genau die Rechte seines Eigentümers in diesem Augenblick; dieselben Interactors, dieselbe Prüfung, kein Zugangszweig in der Fachlogik.** Gewählt | Auftrag wörtlich („erbt alle Rechte“); ein Entzug des Rechts (ADR-0046) wirkt am nächsten Aufruf des Keys ohne weiteren Schritt; keine zweite Rechtewelt; „nie mehr als der Benutzer“ gilt von Natur | ein Superadmin-Key sieht und bearbeitet **alle** Boards (der Superadmin tut es auch); Instanzwege schützt Frage 1, nicht die Rechte |
| B | Rechte beim Anlegen des Keys einfrieren | ein Entzug trifft den Key nicht | ein Key mit mehr Rechten als der Meister; verletzt „nie mehr“ |
| C | Rechte je Key beschneiden (Umfang) | kleinerer Schaden bei Verlust | von ADR-0042 Frage 2 B und PO #28 verworfen (Vision: keine Rechte unterhalb eines Boards) |

**Festlegung**: Rechte hängen am `AngemeldeterBenutzer`, nie am Zugang. Die **Ausnahmen** sind ausdrücklich und tragen eine Sperre am Weg **und** ein zweites Schloss im Baustein (Muster `Instanzrecht`: `Zugang == Sitzung`), nicht nur im Metadatum. Ein neues Merkmal, das einem Key weniger zeigt als der Sitzung desselben Benutzers (Beispiel: `anmeldung` der Personenliste, PO #238), ist am Weg benannt und mit Positivkontrolle getestet; eine Prüfung „der Zugang ist `Key`“ im Interactor kommt nur so vor.

### Frage 3 — Darstellung des Zugangs in der API-Beschreibung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eine Wahrheit, drei Sichten.** Eine Funktion `Zugangsgrenze.Von(metadaten)` (`anonym \| auch-key \| sitzung`, heute in `ApiWege`) speist die Protokollzeile, `GET /api/endpunkte` (neues Feld `zugangsgrenze` je Weg, **dieselben Wörter**), und das OpenAPI-Dokument: Schema `Key` (`type: http`, `scheme: bearer`, `bearerFormat: kbe_…`, Beschreibung mit Kopf, Beispielaufruf, 401 und 403) neben `Sitzung` in `components.securitySchemes`; `security` je Weg: `auch-key` ⇒ `[{Key}, {Sitzung}]`, `sitzung` ⇒ `[{Sitzung}]`, `anonym` ⇒ `[]` (Einrichtung wie bisher mit leerer Alternative); Weg mit `sitzung` nennt zusätzlich `403 anmeldung.sitzung-erforderlich`; `GET /api/endpunkte` bekommt einen Kopf `ausweis` (Kopfzeile, Form des Keys, Seite „Eigene API-Keys“, 401 ohne und mit ungültigem Key, 403 an „nur Sitzung“-Wegen); die HTML-Seite zeigt denselben Abschnitt und die Spalte „Zugang“ statt „Anonymität“. Gewählt | ein Agent, der nur `GET /api/endpunkte` liest, kennt Kopf und Weg-Eignung (Abnahme #28); keine zweite Liste, die abweichen kann; der Abtasttest (A00063) vergleicht Dokument und Protokollzeile weiter unabhängig | die knappe Liste wächst um ein Feld je Weg und einen Kopf (Budget 32 KiB, ADR-0024: messen und melden); das Dokument wächst um die Alternativen je Weg (rund 1,5 bis 3 KB; Budget 320 KiB, ADR-0024 Ergänzung 2026-12-07: bei Erreichen Frage an den PO) |
| B | Nur das Schema im Dokument, die Liste unverändert | kleinster Umbau | die knappe Liste (der Weg für Agenten, ADR-0024 Frage 3) bleibt stumm; Kartenkommentar #28 nicht erfüllt |
| C | Freitext im Kopf (`info.description`) statt Schema | eine Zeile | Werkzeuge lesen `securitySchemes`, nicht Prosa; die Wegeignung ginge verloren |

**Festlegung**: A. Das Beispiel steht dort, wo der Agent zuerst liest: im Kopf `ausweis` von `/api/endpunkte`, in `info.description` des Dokuments und im Abschnitt „Anmelden“ der Seite — immer derselbe Satz (`Authorization: Bearer kbe_…`, Beispiel `GET /api/wer`). `Beschreibe` an `GET /api/wer` nennt den Key als Weg des ersten Aufrufs. Kein Beispielwert, der wie ein Key aussieht und einer ist: der Platzhalter ist `kbe_<43 Zeichen>`.

### Frage 4 — Die 401 für jeden Weg

**Festlegung** (Bestand bestätigt, kein neuer Mechanismus): `Anmeldepflicht` antwortet für jeden nicht anonymen Weg ohne gültigen Ausweis mit 401 `{fehler: "anmeldung.erforderlich"}` — ohne Ausweis, mit falschem Schema, falscher Form, unbekanntem, widerrufenem Key (ADR-0062) und gelöschtem Benutzer (I0021) **byte-gleich**; der Grund steht nur im Protokoll. Das gilt für die neu geöffneten Wege ohne Zusatz, weil die Prüfung **vor** dem Endpunkt sitzt. Neu: **jede** 401 trägt `WWW-Authenticate: Bearer realm="kanbanE"` (RFC 6750 Abschnitt 3 und RFC 9110 Abschnitt 11.6.1: eine 401 nennt das Schema). Ein Browser zeigt bei `Bearer` keinen Anmeldedialog (nur bei `Basic`, `Digest`); die Sitzungsoberfläche ändert sich nicht. Ein Ort: `Anmeldepflicht.WeiseAbAsync` für 401, sonst nirgends.

Ohne Ausweis antworten nur die **anonymen** Wege: die drei Beschreibungswege, `GET /api/instanz` (Zustand), Anmelden (`POST /api/sitzung`), die Ersteinrichtung (nur solange offen) und das Stammzertifikat. Das Kriterium „nur die API-Beschreibung antwortet ohne Key“ ist in diesem Sinn zu lesen (Frage 1 an den PO); die Liste steht fest im Abtasttest.

### Frage 5 — Ereignisstrom mit Key

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigene Interaction nach I0031 und I0029: `.AuchMitKey()` am Strom, der Herzschlag und die Rechteprüfung gehen über `Ausweisprüfung.PruefeOhneVermerk(benutzer)` — Sitzung über `IdHash`, Key über `KeyId` (Gültigkeit **und** Eigentümer wie in der Auflösung, ohne Zwischenspeicher).** Gewählt | die Probe „Widerruf beendet den offenen Strom“ (ADR-0062 Frage 4) und „Benutzer gelöscht“ liegen an einem Ort; I0031 bleibt ohne die Dauerverbindung klein; die Auslieferung von I0031 hängt nicht an #29 | Agenten ohne Strom müssten bis dahin lesen; die Reihenfolge ist Pflicht (siehe Konsequenzen) |
| B | Im selben Slice wie die Datenwege | ein Block | der Strom braucht den Widerruf und die Probe aus #29, eine zweite Zugriffsgrenze mit Dauer; die Karte wird zu groß für eine Abnahme |
| C | Strom nur für Sitzung lassen, Agenten fragen | nichts zu bauen | verletzt Auftrag „erfährt Änderungen über den Ereignisstrom“ |

**Festlegung für A**: Der Herzschlag prüft bei einem Key den Eigentümer mit (`Schlussgrund key`, ohne Schlussrahmen — der Agent sieht das Ende und bekommt beim Wiederöffnen 401; der Rahmen `zugriff.beendet` bleibt dem Grund `recht`). Der Platz zählt je Benutzer weiter gemeinsam (10); ein Key des Meisters kann dessen Browserströme verdrängen — benannt, nicht entschieden (I0047, Härtung).

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 (Bestand plus `WWW-Authenticate`), 5 A.**

### Auswirkung auf die Bausteine

- `KanbanE.Web`: etwa 25 Endpunkte tragen `.AuchMitKey()` (Frage 1); sonst keine Änderung an Interactors, Rechten oder Antworten. Ein Key handelt als die **Person seines Benutzers** (`PersonId`); die Ereignisse und die Historie tragen sie wie bei der Sitzung. Der Hinweis „über Key von …“ und `X-KanbanE-Wer` sind **I0032**; bis dahin ignoriert die API den Kopf `X-KanbanE-Wer` (nicht geprüft, nicht abgewiesen) — das ist benannt (Pre-Mortem).
- `Keyfreigabe`: zweite Überladung `GiltFuer(IEnumerable<object>)` (wie `Passwortpflicht`), damit die Beschreibung die Freigabe liest; der Kommentar trägt die Regel.
- `Zugangsgrenze` (neue kleine Klasse im Host, aus `ApiWege` herausgelöst) ist die **einzige** Stelle, die `anonym | auch-key | sitzung` berechnet.
- `Dokumenttransformer`: Schema `Key`; `Wegtransformer`: `security` und 403 je Weg; `Wegliste` und `Beschreibungsseite`: Feld und Spalte `zugangsgrenze`, Kopf `ausweis`.
- Abtasttest `FalscheMethode.Keys.cs`: die feste Liste wächst um die Wege aus Frage 1; zusätzlich je geöffnetem Weg 401 ohne Ausweis, 401 byte-gleich mit erfundenem Key, widerrufenem Key (nach #29), Cookie plus ungültigem Key; Positivkontrolle „der Weg steht in der Liste“; Zugang des Protokolls `zugang=key`.
- Beschreibungstest (A00063): `securitySchemes` nennt `Key` und `Sitzung`; jeder Weg mit `auch-key` nennt beide unter `security`, jeder mit `sitzung` nur die Sitzung; die Liste in `/api/endpunkte` stimmt mit der Protokollzeile überein (unabhängiges Orakel, wie bisher).

### Reihenfolge der Karten

#29 (Widerruf) → #30 (letzte Nutzung) → **#31**; #31 ändert `Schluesselaufloesung` nicht, **verträgt** sich also mit beiden Zweigen ohne Konflikt in der Auflösung und darf **vor** #30 gemergt werden. Auf #29 aufbauend wird die Probe „widerrufener Key an einem Datenweg ⇒ 401“ echt; ohne #29 prüft #31 sie über „unbekannter Key“ und nimmt sie nach dem Merge von #29 in die Abtastung. Die Interaction „Ereignisstrom mit Key“ kommt **nach** #29 und #31.

## Konsequenzen

- **Neu zu planen** (Vorschlag an den planer): (1) I0031 in zwei vertikale Schnitte: Lesewege der Boards und Aufgaben samt Beschreibung (Kriterium wörtlich, Abnahme #28), dann Schreibwege (Boards, Aufgaben, Personen); (2) Strom als eigene Interaction „Ereignisstrom mit Key“ unter D0006 (Braucht I0031, I0029); (3) die Anforderung nimmt das Kriterium aus I0033 (`securitySchemes`, `security` je Weg) und die Abnahme des Entwicklertests #28 auf.
- **Durchsetzung**: die feste Liste im Abtasttest (Diff = Entscheidung), der Beschreibungstest (Dokument = Protokollzeile), Review-Punkt für `architektur-reviewer`: ein neuer Datenweg ohne Antwort auf Regel 1–3.
- **Sicherheitsmatrix vor dem Bau** (security-reviewer, Zugriffsgrenze): Ziele je neuem Weg — Key ohne Ausweisform, fremder Eigentümer, Rechte nach Entzug, Superadmin-Key an Instanzwegen (403 bleibt), Cookie plus ungültiger Key (kein Rückfall), Weg-Pfadvarianten (`/API/BOARDS`, `/api/boards/.`), `Origin` an einem Schreibweg mit Key, Marke im Protokoll (nie Key oder Kopf), Körpergrenzen an den geöffneten Schreibwegen (je Weg wie bisher), 401-Gleichheit (Rumpf, Kopfzeilen) über alle Gründe.
- **Strom** (spätere Interaction): `AngemeldeterBenutzer` bekommt keine neue Eigenschaft; `Schluesselaufloesung.PruefeAsync(keyId)` ist neu (eine Abfrage, kein Zwischenspeicher, derselbe Filter wie die Auflösung). Probe: Widerruf beendet einen offenen Strom bis zum nächsten Herzschlag; Entzug des Boardrechts beendet ihn sofort mit `zugriff.beendet`.
- **Offenes Fenster, benannt**: bis I0032 handelt jeder Key als sein Benutzer; ein Agent, der `X-KanbanE-Wer` sendet, glaubt als `entw` zu handeln, die Historie nennt den Benutzer. Gegenmittel: `GET /api/wer` und die Beschreibung nennen den Kopf nicht; I0032 folgt unmittelbar (sein Kriterium nimmt „Kopf mit fremdem Kürzel ⇒ 403“ auf).
- **Messung am Bau** (Gate, nicht Vermutung): Größe von `openapi.json` und `endpunkte` vor und nach; Erreichen von 320 KiB bzw. 32 KiB ⇒ Frage an den PO, die Grenze wird nicht still angehoben.
- Kein neues Datenmodell, keine Migration, keine neue Konfiguration. Betrieb: kein neuer Start- oder Gesundheitsschritt; der Fehlerpfad „Datenbank nicht erreichbar“ bleibt 503 wie bei der Sitzung.

## Pre-Mortem

- *Es ist gescheitert, weil* ein Weg der Instanz oder des Ausweises mitgeöffnet wurde (Regel nicht gelesen). Früh-Indikator: der Abtasttest „jeder Sitzungsweg ist mit Key 403 `anmeldung.sitzung-erforderlich`“ (besteht) wird rot. Gegenmittel: Liste fest; zweites Schloss in `Instanzrecht` bleibt.
- *…weil* die Beschreibung einen Weg als `auch-key` führt, den die Prüfung ablehnt (zwei Rechner derselben Frage). Früh-Indikator: Beschreibungstest vergleicht Dokument, Liste und Protokollzeile. Gegenmittel: `Zugangsgrenze.Von` ist die einzige Berechnung.
- *…weil* ein Rechteentzug einen Key nicht traf (zwischengespeicherte Rechte). Früh-Indikator: Akzeptanztest „Recht entziehen, nächster Aufruf desselben Keys 403/404“ (Key und Sitzung gleich). Gegenmittel: keine Zwischenspeicherung der Auflösung (ADR-0062), keine Rechte im Key.
- *…weil* `WWW-Authenticate` an der 401 einen Anmeldedialog im Browser auslöste. Früh-Indikator: Browser-Test der Anmeldeseite (bestehend) und der Abmeldung. Gegenmittel: nur das Schema `Bearer` (löst in keinem gängigen Browser einen Dialog aus); Rücknahme ist eine Zeile.
- *…weil* das Dokument durch die Alternativen je Weg das Budget sprengte. Früh-Indikator: Messung im Gate. Gegenmittel: `$ref`-Alternativen (rund 12 Byte je Eintrag); die Regel „bei Erreichen Frage an den PO“.
- *…weil* der Strom eines Keys den Widerruf überlebte (Herzschlag prüft die Sitzung, nicht den Key). Gegenmittel: Strom nicht öffnen, bevor die Prüfung gebaut und probiert ist (Frage 5 A, eigene Interaction).
- *…weil* ein Agent mit `X-KanbanE-Wer` falsch zugeordnet wurde (siehe Konsequenzen). Gegenmittel: I0032 folgt.

## Fragen an den PO (mit Empfehlung)

1. **Wortlaut des Kriteriums „nur die API-Beschreibung antwortet ohne Key“**: Ohne Ausweis antworten auch `GET /api/instanz`, Anmelden, die Ersteinrichtung (solange offen) und das Stammzertifikat — sie sind anonym aus Gründen, die der Auftrag selbst nennt (Zustand der Instanz, Anmelden, Zertifikat holen). Empfehlung: ja, das Kriterium so lesen und die Liste der anonymen Wege fest im Test halten.
2. **Darf ein Key einen Agenten stilllegen und zurückholen** (`PUT /api/personen/{kürzel}/zustand`)? Der Auftrag lässt jeden Benutzer Agenten stilllegen, R00054 verschob die Frage nach I0031. Empfehlung: **nein in I0031** (bleibt Sitzung, zweites Schloss in `Instanzrecht` besteht); eine Factory legt Agenten an (offen mit I0031) und stilllegt sie selten; sobald ein Agent es braucht, eigene Interaction mit eigener Matrix.
3. **Ereignisstrom mit Key als eigene Interaction nach I0031 und I0029** statt im selben Block? Empfehlung: ja (Frage 5 A).
4. **Stromplätze**: 10 je Benutzer gemeinsam für Sitzung und Keys, ein Key des Meisters kann dessen Browser-Strom verdrängen. Empfehlung: belassen, bis I0047 (Flut) es je Key begrenzt.

## Quellen / Bezüge

`Dokumentation/Auftrag/kanbanE-auftrag.md` (API-Keys, Agenten, Software Factory, Regeln für Agenten), Vision Leitplanken 2, 6, 11, 12, D00019 API-Key, D00018 Agent, WBS I0031, I0032, I0033, I0035, R00016, R00034, R00066, `AI-Team/po-entscheidungen.md` (2026-11-28 #49, 2026-11-30 #176, 2026-12-01 #28, 2026-12-02 #87, 2026-12-03 #202, 2026-12-05 #238), ADR-0007, ADR-0024, ADR-0042, ADR-0045, ADR-0046, ADR-0062 (`karte/29`), ADR-0063 (`karte/30`), `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`, `Keyfreigabe.cs`, `Source/KanbanE.Web/Api/Wegtransformer.cs`, `Dokumenttransformer.cs`, `Wegliste.cs`, `Source/KanbanE.Web/ApiWege.cs`, `Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs`, `Source/KanbanE.AcceptanceTests/Testsprache/Api/FalscheMethode.Keys.cs`; RFC 6750 Abschnitt 3, RFC 9110 Abschnitt 11.6.1 (Abruf nicht erneuert; aus dem Gedächtnis, vom entwickler vor dem Bau gegenzulesen).
