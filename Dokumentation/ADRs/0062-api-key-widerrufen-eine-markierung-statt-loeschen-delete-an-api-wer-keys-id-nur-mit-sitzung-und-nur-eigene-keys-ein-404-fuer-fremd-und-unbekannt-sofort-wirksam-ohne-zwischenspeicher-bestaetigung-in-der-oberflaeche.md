# ADR-0062: API-Key widerrufen — eine Markierung statt Löschen, `DELETE /api/wer/keys/{id}` nur mit Sitzung und nur für eigene Keys, ein 404 für fremd und unbekannt, sofort wirksam ohne Zwischenspeicher, Bestätigung in der Oberfläche

**Status**: Akzeptiert
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #29 I0029; Fragen an den PO unten mit Empfehlung)
**Kontext-Anforderung**: — (WBS D0005 I0029; Auftrag Abschnitt „API-Keys“ (Widerruf), Vision Leitplanken 2, 6, 11)
**Erprobt durch**: — (Bestand per Lesen belegt, siehe Kontext; jede Festlegung ist am Bau prüfbar)
**Ergänzt**: ADR-0042 (Spalte `WiderrufenAm`, Pflege nur mit Sitzung, `DELETE` am selben Pfad vorgemerkt), ADR-0043 (`WiderrufeAlle`), ADR-0045 (Passwortpflicht)

## Kontext

**Bestand (Code auf `main` 64bb311a, gelesen 2026-12-08)**:

- `dbo.ApiKey` hat `KeyId` (GUID, öffentlich), `WiderrufenAm NULL` und den gefilterten eindeutigen Index `(BenutzerId, Name) WHERE WiderrufenAm IS NULL` (`Migrationen/0012_api_key.sql`); der Widerruf braucht **keine Migration**.
- Gesetzt wird `WiderrufenAm` heute nur von `ApiKeyRepository.WiderrufeAlleAsync` (Löschen und Anmeldung entziehen, ADR-0043/0051); einen Einzelwiderruf gibt es nicht. `LiesEigeneAsync` liefert widerrufene Keys schon mit `widerrufenAm`, aktive zuerst; die Maske `wwwroot/api-keys.js` zeigt nur Name und Anlagezeit (Artboard D0005: „I0030 und I0029 ergänzen später … widerrufene Einträge bleiben dann in der Liste“).
- **Kein Zwischenspeicher**: `Schluesselaufloesung` → `ApiKeyRepository.FindeAktivenBenutzerAsync` fragt bei **jeder** Anfrage `dbo.ApiKey` JOIN `dbo.Benutzer` mit `WiderrufenAm IS NULL AND GeloeschtAm IS NULL` (kein `MemoryCache`, keine Merkliste im Code). Ein Widerruf wirkt also mit seinem Commit.
- Der Grund der Abweisung im Protokoll heißt heute für widerrufene Keys `key.unbekannt` (Abfrage filtert), ADR-0042 nennt `key.widerrufen`: eine kleine Lücke zwischen ADR und Code.
- Pflege der Keys ist nur mit Sitzung (`Keyendpunkt` ohne `.AuchMitKey()`; `Anmeldepflicht` weist Key mit 403 `anmeldung.sitzung-erforderlich` vor dem Endpunkt ab). Der Ereignisstrom trägt kein `.AuchMitKey()`: ein Key erreicht ihn heute nicht (403), das in ADR-0042 benannte „Fenster offener Verbindung“ ist für I0029 nicht erreichbar.
- Verweis auf Keys geschieht per `KeyId` (GUID), nie per Name; Namen widerrufener Keys werden frei, es können also zwei Zeilen „factory“ existieren (eine widerrufen).

**Kräfte**: Fertig-Kriterium: nach dem Widerruf von „factory“ bekommt **jeder** Aufruf mit diesem Key 401, „sensor“ arbeitet weiter. Ein gestohlener Key darf weder fremde Keys widerrufen (Aussperren) noch sich selbst unwiderruflich machen lassen; fremde Key-Ids dürfen kein Orakel sein.

## Optionen

### Frage 1 — Löschen oder Markieren

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Markierung: `WiderrufenAm` setzen, Zeile bleibt, Liste zeigt „widerrufen am …“.** Gewählt | Spur ohne neue Tabelle („welcher Key wurde wann ungültig“, auch nach Verdacht); gleiche Operation wie bei Benutzerlöschen und Entzug (eine Spalte, eine Bedeutung); Auflösung kennt die Spalte schon; kein Hash geht verloren, der einen wiederverwendeten Schlüssel als „widerrufen“ erkennbar macht | die Liste wächst; zwei Zeilen mit gleichem Namen möglich (Anzeige muss unterscheiden) |
| B | Zeile löschen | Liste bleibt klein, Name sofort frei (ist durch den gefilterten Index ohnehin frei) | keine Spur, Grund im Protokoll nicht mehr unterscheidbar; widerspricht Auftrag und Vorlage (`ApiKeys.html`: widerrufene Keys bleiben in der Liste), ADR-0042 und -0043 |
| C | Markierung plus Zeile im `BenutzerEreignis`-Verlauf und Spalte `WiderrufenVon` | wer widerrufen hat, nachlesbar | der Verlauf gehört der Benutzerverwaltung (Topic `Ereignisse`, Superadmin-Sicht); der Eigentümer ist der einzig mögliche Widerrufer, `WiderrufenVon` wäre eine konstante Spalte |

### Frage 2 — Weg und Antworten

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **`DELETE /api/wer/keys/{id}` (Pfad schon in ADR-0042 vorgemerkt), 204 ohne Körper, `Cache-Control: no-store`.** Gewählt | passt zu `DELETE /api/wer/…`-Wegen im Bestand (Entzug, Abmelden); kein Körper, also nichts zu lesen oder zu begrenzen; die Beschreibung sagt „widerruft“ | `DELETE` verspricht Löschen, die Zeile bleibt (in der Beschreibung ausdrücklich genannt) |
| B | `POST /api/wer/keys/{id}/widerruf` | ehrlicher Name | ein zweiter Pfad neben dem Pfad aus ADR-0042; kein Gewinn |
| C | `PATCH` mit `{widerrufen: true}` | erweiterbar | Körper, Feldregeln, „widerrufen: false“ müsste abgewiesen werden; mehr Fläche für nichts |

Antworten, in dieser Reihenfolge (Herkunftsprüfung für schreibende Wege wie bisher davor): 401 `anmeldung.erforderlich` → 403 `anmeldung.sitzung-erforderlich` (jeder Key, auch der betroffene) → 403 `passwort.wechsel-erforderlich` (ADR-0045-Muster: der Weg trägt kein `.AuchBeiPasswortpflicht()`) → **404 `key.unbekannt`** für jede Kennung, die kein Key des Aufrufers ist (fremd, nie vergeben, keine GUID — **byte-gleich**, nichts Neues im Körper) → 204. **Ein eigener, schon widerrufener Key antwortet erneut 204** (idempotent, der erste Zeitpunkt bleibt). Ein Körper am `DELETE` wird **nie gelesen** (keine Byte-Grenze nötig, kein Puffern; die Probe sendet einen großen Körper mit `Content-Length` und `chunked` und erwartet dieselbe Antwort wie ohne).

### Frage 3 — Fremder Key und Eigentum (BOLA)

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigentum steckt im Statement: `UPDATE dbo.ApiKey SET WiderrufenAm=@Zeit WHERE KeyId=@KeyId AND BenutzerId=@Aufrufer AND WiderrufenAm IS NULL`; bei 0 Zeilen genau eine zweite Abfrage `WHERE KeyId AND BenutzerId` („eigener, schon widerrufen“ → 204, sonst 404).** Gewählt | kein „lesen, prüfen, schreiben“ mit Lücke; fremd und unbekannt sind **dieselbe** leere Menge, also dieselbe Antwort ohne Sonderzweig; zwei gleichzeitige Widerrufe: einer setzt, der andere sieht „schon widerrufen“ — beide 204, `WiderrufenAm` bleibt der erste Zeitpunkt (Muster atomar-pruefen-und-schreiben) | zwei Abfragen im Sonderfall (selten, eigene Zeile) |
| B | Key laden, `BenutzerId` vergleichen, dann schreiben | lesbarer | Lücke zwischen Lesen und Schreiben; verführt zu 403 für fremd (Orakel) |
| C | 403 für fremde Keys | „ehrlicher“ | verrät, dass die Id existiert |

Der Aufrufer ist immer `AngemeldeterBenutzer.Id` der Sitzung; es gibt **keinen** Pfad, auf dem ein Benutzer einen fremden Key widerruft (auch der Superadmin mit Sitzung bekommt 404, Frage 1 an den PO).

### Frage 4 — Wirkung sofort

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Kein Zwischenspeicher der Key-Auflösung (Invariante).** Gewählt | Widerruf wirkt mit dem Commit, kein Fenster, keine Invalidierung, die ein anderer Knoten vergessen könnte; belegt im Bestand; 50 Anfragen/s im Lastprofil sind eine Indexsuche je Anfrage | jede Anfrage trägt eine Abfrage; I0030 (zuletzt benutzt) und I0047 (Flut) dürfen keinen Zwischenspeicher einführen |
| B | Zwischenspeicher mit Invalidierung beim Widerruf | spart Abfragen | ein Prozess hätte die Invalidierung, jeder zweite nicht; heute ein Prozess, aber das Muster würde mit dem ersten Zweitknoten falsch; Löschen des Benutzers und Entzug müssten ebenfalls invalidieren |
| C | Zwischenspeicher mit kurzer Lebensdauer (z. B. 5 s) | einfach | ein Fenster, in dem der widerrufene Key noch gilt — verletzt das Kriterium „jeder Aufruf“ |

**Festlegung**: ab dem Commit des Widerrufs löst **keine neue** Anfrage den Key mehr auf. Eine Anfrage, die ihre Auflösung vor dem Commit abgeschlossen hat, läuft zu Ende (nicht vermeidbar, ohne jede Zeile zu sperren; benannt). Wer später einen Zwischenspeicher für Keys vorschlägt, ändert diese ADR. Die Auflösung liest die Zeile **ohne** Filter auf `WiderrufenAm` und entscheidet im Code (`key.widerrufen` als Grund im Protokoll wie in ADR-0042; `key.unbekannt` bleibt für alles andere; nach außen unverändert ein 401).

Ereignisstrom: heute kein Key-Zugang (403). Gibt I0031 oder I0070 den Strom für Keys frei, prüft der Herzschlag den Key mit (wie die Sitzung, Schlussgrund `key`), und die Probe „Widerruf beendet den offenen Strom“ gehört dorthin; ohne sie bliebe genau das Fenster offen, das ADR-0042 benennt.

### Frage 5 — Oberfläche

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Bestätigungsdialog (modal, Basic dialog): Name als Text, Folge benannt („Aufrufe mit diesem Key bekommen sofort 401. Das lässt sich nicht rückgängig machen.“), Knöpfe „Abbrechen“ (Fokus) und „Widerrufen“, Sendesperre (A00105).** Gewählt | der Widerruf ist unumkehrbar und trifft Automatisierungen sofort; ein Dialog fängt den Fehlklick, kostet einen Schritt | ein Klick mehr beim Aufräumen von Keys |
| B | Sofort widerrufen mit „Rückgängig“ | schnell | unmöglich: ein widerrufener Key lebt nicht wieder auf (ein Wiederbeleben wäre ein Weg, der Keys aufweckt) |
| C | Namen tippen zum Bestätigen | stärkste Bremse | für höchstens 20 Keys und einen sichtbaren Name Aufwand ohne Gegenwert; Schaden eines Fehlklicks ist ein neuer Key |

Verweis aus der Liste auf den Key **nur per `KeyId`** (Name ist Text und kann doppelt sein). Widerrufene Zeilen: Zeile bleibt, Name und Anlagezeit, „widerrufen am …“, kein Knopf; aktive zuerst (Bestand der Sortierung).

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A, 5 A.**

- **Markierung**: `ApiKeyRepository.WiderrufeEinenAsync(benutzerId, keyId, zeit)` (ein Statement, Eigentum und „noch aktiv“ im `WHERE`; bei 0 Zeilen die Prüfung „eigener Key schon widerrufen“); der Interactor `ApiKeyWiderrufen` (oder Methode an `ApiKeyAnlegen`; Name entscheidet der Bau) ruft sie mit `TimeProvider`, schreibt `key.widerrufen keyId=…` (nur die GUID, nie Name, Schlüssel oder Hash) und liefert `Widerrufen | Unbekannt`. Keine Migration.
- **Weg** `DELETE /api/wer/keys/{id}`: Beschreibung „Widerruft einen eigenen API-Key; die Zeile bleibt in der Liste“, `Fehler(403, "anmeldung.sitzung-erforderlich | passwort.wechsel-erforderlich")`, `Fehler(404, "key.unbekannt")`, `.Produces(204)`; Kennung wird im Weg als GUID gelesen (`Guid.TryParse`), nicht als Routen-Einschränkung (sonst antwortet das Routing ohne JSON-Körper — es soll dasselbe 404 mit Körper sein).
- **Rechte**: nur Eigentümer mit Sitzung; **ein Key kann nie widerrufen, auch nicht sich selbst** (403 vor dem Endpunkt, der Key bleibt gültig); kein Superadmin-Weg für fremde Keys. Der Weg bleibt unter Passwortpflicht gesperrt (nach dem Wechsel ein Schritt weiter).
- **Namen**: gefilterter Index gibt den Namen mit dem Widerruf frei; die Obergrenze 20 zählt nur aktive (Bestand `ZaehleAktive`). Folge: ein neuer Key „factory“ neben dem widerrufenen ist erlaubt.
- **Liste**: `GET /api/wer/keys` liefert widerrufene Keys weiter (Bestand); unbegrenzt (siehe Frage 3 an den PO).

## Konsequenzen

- Komponente A00091: Widerruf einzeln als eingehende Schnittstelle; Auflösung mit Grund `key.widerrufen`; Invariante „kein Zwischenspeicher“; Datenhoheit unverändert (`dbo.ApiKey` allein bei `Benutzer/Keys`).
- Der Abtasttest „jeder Weg ist anonym, nur Sitzung oder auch Key“ (ADR-0042) deckt den neuen Weg als „nur Sitzung“ ohne eine Zeile Code; die Beschreibung (`GET /api/openapi.json`) nennt ihn mit `security` der Sitzung.
- Betrieb: kein neuer Start-, Gesundheits- oder Konfigurationsschritt; Fehlerpfad Datenbank nicht erreichbar ⇒ 500 `server.fehler` wie an jedem Weg (PO 2026-12-08: 503 bleibt der Flut vorbehalten, Vision); die Zusagen „nie 204“ (der Widerruf ist dann nicht erfolgt) und „Wiederholen widerruft“ bleiben.
- Oberfläche (`api-keys.js`, A00105): Spalte „Widerruf“ mit Knopf je aktiver Zeile (Name im Zugänglichkeitsnamen), Bestätigungsdialog, Zeilen „widerrufen“ ohne Knopf; Artboard D0005 muss um diese Zustände erweitert und vom product-owner freigegeben werden.
- I0030 (zuletzt benutzt) und I0047 (Flut) dürfen keinen Zwischenspeicher einführen, der die Auflösung ersetzt; I0031/I0070 tragen die Strom-Probe (Frage 4).
- **Akzeptierte Schwächen**: Anfragen, die ihre Auflösung vor dem Commit beendet haben, laufen zu Ende; die Liste widerrufener Keys wächst; `DELETE` löscht nicht.

## Pre-Mortem

- *Es ist gescheitert, weil* jemand einen Zwischenspeicher für die Auflösung einführte und der widerrufene Key noch Sekunden galt. Gegenmittel: Invariante in A00091 und ADR; Probe „Widerruf, nächster Aufruf im selben Prozess sofort 401“ mit Zähler „eine Abfrage je Aufruf“ (Positivkontrolle).
- *…weil* ein gestohlener Key fremde oder eigene Keys widerrief und den Meister aussperrte. Gegenmittel: Key an `DELETE` ⇒ 403 durch Vorgabe, auch der eigene Key; Probe mit Key von `mi` an `DELETE` auf „sensor“ und auf sich selbst.
- *…weil* fremde Key-Ids unterscheidbar waren (403/404, Zeit, Länge). Gegenmittel: ein Zweig, ein Körper, Abtasttest über fremd/unbekannt/keine GUID mit Byte-Vergleich der Antworten.
- *…weil* ein Fehlklick eine Automatisierung ausschaltete. Gegenmittel: Bestätigungsdialog mit Name und Folge; der Schaden ist behebbar (neuer Key).
- *…weil* der Widerruf und das gleichzeitige Löschen des Benutzers den Zeitpunkt überschrieben. Gegenmittel: beide setzen `WiderrufenAm` nur dort, wo es `NULL` ist.
- *…weil* die Zeile des Widerrufs den Namen im Protokoll preisgab. Gegenmittel: nur `keyId`; Marke-Test mit Namen wie bei I0028.

## Fragen an den PO — entschieden

Alle fünf Fragen sind vom PO am 2026-12-08 gemäß Empfehlung entschieden (`AI-Team/po-entscheidungen.md`, Zeilen zu #29 I0029, Z. 303–316):

1. Superadmin widerruft fremde Keys einzeln? **Nein**; auch der Superadmin bekommt 404 `key.unbekannt`, der Notweg ist eine eigene Anforderung nach I0029.
2. Widerruf endgültig? **Ja**; der Weg zurück ist ein neuer Key unter demselben Namen.
3. Widerrufene Keys unbegrenzt in der Liste? **Ja**, Aufräumen gehört nicht zu I0029 (Härtung bei I0047).
4. Widerruf unter Passwortpflicht gesperrt? **Ja**, 403 `passwort.wechsel-erforderlich` vor jeder Prüfung der Kennung.
5. Bestätigungsdialog? **Ja** (Abbrechen mit Fokus, Esc und Klick daneben brechen ab); kein Namentippen, kein Sofortwiderruf. Wortlaute: Artboard D0005 `#widerruf` (freigegeben).

Zusätzlich entschieden (PO 2026-12-08): Datenbank nicht erreichbar ⇒ **500 `server.fehler`** statt 503 (Abweichung von der ersten Fassung dieser ADR); „nie 204“ und „Wiederholen widerruft“ bleiben. Matrix-Entscheidungen E1–E7 siehe `Dokumentation/Sicherheit/Angriffsmatrix-I0029.md`.

## Quellen / Bezuege

`Dokumentation/Auftrag/kanbanE-auftrag.md` (API-Keys), `Dokumentation/Auftrag/Wireframes/ApiKeys.html`, Vision Leitplanken 2, 6, 11, D00019 API-Key, WBS I0029 (Braucht I0028), ADR-0042, ADR-0043, ADR-0045, ADR-0046 (DELETE an Rechten, ein 404 für fremd und unbekannt), ADR-0051, A00091, A00105, X00003, `Source/KanbanE.BL/Benutzer/Keys/ApiKeyRepository.cs` (Zeilen `LiesIdentitaet`, `WiderrufeAktiveDesBenutzers`), `Schluesselaufloesung.cs`, `Source/KanbanE.Web/Benutzer/Keyendpunkt.cs`, `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs` (Sperre für Key an Wegen ohne `.AuchMitKey()`), `Source/KanbanE.BL/Migrationen/0012_api_key.sql`, `Dokumentation/Wireframes/D0005.dc.html`, Angriffsmatrix I0028.
